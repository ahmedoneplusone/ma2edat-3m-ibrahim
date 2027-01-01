#!/usr/bin/env python3
"""عم إبراهيم's lines in a Google voice (Gemini 3.8 Flash TTS). Runs in the cloud, where the key is: see google-voices.yml.

request.json says what to do next:
    {"do": "check"}                                   only says whether the key is there
    {"do": "voices"}                                  designs the three voices below and has each say the sample lines
    {"do": "lines", "voice": "voice_…", "round": 1}   says every line once in that voice, into takes/<round>/
    {"do": "audition", "lines": [...], "round": "x"}  lists Google's Egyptian men's voices, and has up to four say the lines
A line that is already in the folder is not asked for again, so a run that stops at the day's limit can be run again.
Nobody's voice is copied here: Google does that only with the speaker's own recorded consent.
"""
import base64, json, os, sys, time, urllib.error, urllib.parse, urllib.request

HERE = os.path.dirname(os.path.abspath(__file__))
API = "https://generativelanguage.googleapis.com/v1beta/"
MODEL = "gemini-3.8-flash-tts"
KEY = os.environ.get("GEMINI_API_KEY", "").strip()

# he speaks high now, around 290 Hz (measured over his recorded lines); the first three designs came out at 120-200, too deep
VOICES = {
    "d_high_cracked": "An elderly Egyptian street cook from old Cairo with a strikingly high voice, almost falsetto, about 290 Hz, as high as a woman's and never low. Thin, reedy and a little cracked, cheerful, with a toothless grin and a broad Cairene accent. He calls his words out and stretches the last vowel.",
    "e_high_singsong": "A tiny old Cairo grandfather with a squeaky, very high-pitched, nasal voice that never drops low, about 290 Hz. Sing-song like a street seller's call, warm and funny, strong Egyptian accent.",
    "f_high_cartoon": "A cartoon old man from Egypt in a bright, very high head voice, about 300 Hz, raspy at the edges, bouncy, always excited and close to laughing, speaking Cairo street Arabic.",
}

# the words are the ones he says now; the marks keep the reading Egyptian, and رَبّ has no alif before it
LINES = {
    "sample": ("حاضِر!\n\nيَلّا بينا!\n\nبِالهَنا والشِّفا!\n\nمَعلِش.\n\nيا ساتِر يا رَبّ!",
               "very high, squeaky old man's voice from start to finish, never low: five short separate street calls, each a little stretched on its last vowel, with a clear silent pause of a second between them; the fourth is soft and kind, the last one startled"),
    "hader": ("حاضِر!", "quick, cheerful and eager, calling back to a customer, about one second"),
    "yalla": ("يَلّا بينا!", "a loud, high-pitched, cheerful call across the street, rousing everyone to start work, quick, about one second"),
    "bilhana": ("بِالهَنا والشِّفا!", "warm and proud, handing over the food, almost sung, under two seconds"),
    "maalesh": ("مَعلِش.", "soft and kind, comforting a friend, about one second"),
    "ya_sater_ya_rab": ("يا ساتِر يا رَبّ!", "startled, something is about to burn, voice jumping up, under two seconds"),
    "ya_waly": ("يا وَلي النِّعَم!", "a loud, high-pitched, happy street call, the last word drawn out a little, under two seconds"),
    "kol_elneam": ("يا وَلي النِّعَم، يا كُلّ النِّعَم!", "a happy street call in two halves, the second higher and longer, three seconds"),
    "madad": ("مَدَد، مَدَد، مَدَد يا الله!", "chanted like a singer at a mawlid, rising, long open vowels, seven seconds"),
    "madad_win": ("مَدَد، مَدَد، يا الله!", "a joyful chant of victory, rising, long open vowels, four seconds"),
}


def call(path, body):
    for turn in range(4):
        r = urllib.request.Request(API + path, json.dumps(body).encode(), {"Content-Type": "application/json", "x-goog-api-key": KEY})
        try:
            with urllib.request.urlopen(r, timeout=180) as f: return json.load(f)
        except urllib.error.HTTPError as e:
            text = e.read().decode("utf8", "replace")[:600].replace(KEY, "***")
            if e.code in (429, 500, 503) and turn < 3:
                print(e.code, "waiting"); time.sleep(25 * (turn + 1)); continue
            raise SystemExit("::error::Google answered %d: %s" % (e.code, text.replace("\n", " ")))


def get(path):
    r = urllib.request.Request(API + path, headers={"x-goog-api-key": KEY})
    try:
        with urllib.request.urlopen(r, timeout=60) as f: return json.load(f)
    except urllib.error.HTTPError as e:
        print("::warning::Google answered %d on the voice list: %s" % (e.code, e.read().decode("utf8", "replace")[:300].replace(KEY, "***")))
        return {}


def say(voice, text, style):
    body = lambda v: {"model": MODEL, "input": [{"type": "user_input", "content": [{"type": "text", "text": text,
                      "annotations": [{"type": "speech_metadata", "style": style}]}]}], "response_format": {"type": "audio"},
                      "generation_config": {"speech_config": [{"voice": v}]}}
    return sound(call("interactions", body(voice)))


def audition(ask):
    """Google's own men's voices for Egyptian Arabic, high and medium pitch first; each says the lines asked for."""
    out = os.path.join(HERE, "takes", str(ask["round"])); os.makedirs(out, exist_ok=True)
    q = urllib.parse.urlencode([("language_code", "ar-EG"), ("gender", "male"), ("page_size", "200")])
    found = [v for v in get("voices?" + q).get("voices", []) if str(v.get("type", "prebuilt")).lower() in ("prebuilt", "type_prebuilt", "")]
    with open(os.path.join(out, "library.json"), "w", encoding="utf8") as f:
        json.dump([{k: v.get(k) for k in ("id", "display_name", "accent", "pitch", "description", "language_code")} for v in found], f, ensure_ascii=False, indent=1)
    rank = {"high": 0, "medium": 1, "low": 2}
    found.sort(key=lambda v: (rank.get(str(v.get("pitch", "")).lower(), 3), "egypt" not in json.dumps(v, ensure_ascii=False).lower()))
    picks = [(v.get("display_name") or v.get("id"), v.get("id") or v.get("display_name")) for v in found][:ask.get("voices", 4)]
    for name in ask.get("also", []): picks.append((name, name))
    print("voices:", ", ".join(n for n, _ in picks))
    for name, vid in picks:
        for line in ask["lines"]:
            path = os.path.join(out, "%s__%s.wav" % (str(name).replace("/", "_"), line))
            if os.path.exists(path): continue
            text, style = LINES[line]
            got = say(vid, text, style)
            if got: save(path, got)
            else: print("::warning::no sound for %s %s" % (name, line))
            time.sleep(21)


def sound(x):
    """The first piece of audio anywhere in the answer."""
    if isinstance(x, dict):
        kind = str(x.get("mime_type") or x.get("mimeType") or "")
        if kind.lower().startswith("audio") and x.get("data"): return base64.b64decode(x["data"])
        x = list(x.values())
    if isinstance(x, list):
        for v in x:
            got = sound(v)
            if got: return got


def save(path, data):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "wb") as f: f.write(data)
    print("saved", os.path.relpath(path, HERE), len(data))


def main():
    with open(os.path.join(HERE, "request.json"), encoding="utf8") as f: ask = json.load(f)
    if not KEY:
        print("::notice title=Google key::the key is not set on this repository"); return
    print("::notice title=Google key::the key is set")
    if ask["do"] == "voices":
        known = os.path.join(HERE, "voices.json"); ids = json.load(open(known)) if os.path.exists(known) else {}
        for name, text in VOICES.items():
            if name in ids: continue
            v = call("voices", {"store": True, "voice": {"model": MODEL, "type": "prompted", "display_name": "Am Ibrahim " + name, "gender": "male",
                                                         "language_code": "ar-EG", "prompted": {"input": text}}})
            ids[name] = v.get("id") or v.get("voice", {}).get("id")
            with open(known, "w") as f: json.dump(ids, f, indent=1)
            if sound(v): save(os.path.join(HERE, "takes", "voices", name + ".wav"), sound(v))
    if ask["do"] == "audition": return audition(ask)
    if ask["do"] == "voices": ask.update(do="voices_say", line="sample", round="sample")
    if ask["do"] in ("lines", "voices_say"):
        rows = [(ask["voice"], n, n) for n in ask.get("only") or LINES if n != "sample" or ask.get("only")] if ask["do"] == "lines" else [(v, ask["line"], k) for k, v in json.load(open(os.path.join(HERE, "voices.json"))).items()]
        for voice, line, name in rows:
            path = os.path.join(HERE, "takes", str(ask["round"]), name + ".wav")
            if os.path.exists(path): continue
            text, style = LINES[line]
            a = call("interactions", {"model": MODEL, "input": [{"type": "user_input", "content": [{"type": "text", "text": text,
                     "annotations": [{"type": "speech_metadata", "style": style}]}]}], "response_format": {"type": "audio"},
                     "generation_config": {"speech_config": [{"voice": voice}]}})
            if sound(a): save(path, sound(a))
            else: print("::warning::no sound for " + name)
            time.sleep(21)                                                      # the free tier takes three a minute


if __name__ == "__main__": main()
