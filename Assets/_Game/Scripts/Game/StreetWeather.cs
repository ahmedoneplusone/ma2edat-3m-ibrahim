using UnityEngine;

namespace Maeda
{
    /// <summary>Weather chosen and animated from the web game's weather.ts inside the street SVG viewport.</summary>
    public sealed class StreetWeather : MonoBehaviour
    {
        const float U = .01f, SX = .573920f, SY = .512692f, OX = -8.44f, OY = -2.26f, H = 390f;
        static readonly string[] Months = { "clear", "clear", "spring", "spring", "spring", "summer", "summer", "summer", "breeze", "breeze", "mist", "clear" };
        static StreetWeather _live;
        readonly SpriteRenderer[] _rain = new SpriteRenderer[6], _ripples = new SpriteRenderer[14], _haze = new SpriteRenderer[3], _leaves = new SpriteRenderer[13];
        SpriteRenderer _rainTint;
        Sprite _gold, _green, _spring;
        string _kind = "clear";
        internal static string CurrentKind => _live == null ? "clear" : _live._kind;
        internal static bool Visible => _live != null && (_live._kind == "rain" ? _live._rain[0].gameObject.activeSelf && _live._rain[0].sprite != null
            : _live._kind == "mist" || _live._kind == "summer" ? _live._haze[0].gameObject.activeSelf && _live._haze[0].sprite != null
            : _live._kind == "breeze" || _live._kind == "spring" ? _live._leaves[0].gameObject.activeSelf && _live._leaves[0].sprite != null : false);
        internal static Vector3 Probe => _live == null ? Vector3.zero : _live._kind == "rain" ? _live._rain[0].transform.localPosition
            : _live._kind == "mist" || _live._kind == "summer" ? _live._haze[0].transform.localPosition : _live._leaves[0].transform.localPosition;

        public static string Kind(int day, int month)
        {
            if (day < 4) return "clear";
            if (day % 8 == 0 || day % 11 == 0) return "rain";
            if (day % 5 == 0) return "mist";
            if (day % 3 == 0) return "breeze";
            return Months[Mathf.Clamp(month, 0, 11)];
        }

        public static void Build(Transform parent, int order)
        {
            var node = new GameObject("street weather");
            node.transform.SetParent(parent, false);
            _live = node.AddComponent<StreetWeather>();
            _live.Make(order);
        }

        static Vector3 D(float x, float y) => new Vector3(x * U, (H - y) * U, 0f);
        static Sprite Art(string name) => Game.Load("Web/weather-" + name);
        static void Fit(SpriteRenderer sr, float x, float y, float w, float h)
        {
            if (sr == null || sr.sprite == null) return;
            var b = sr.sprite.bounds;
            sr.transform.localScale = new Vector3(w * U / b.size.x, h * U / b.size.y, 1f);
            sr.transform.localPosition = D(x, y) - Vector3.Scale(b.center, sr.transform.localScale);
        }
        static void PlaceSvg(SpriteRenderer sr, float x, float y, float w, float h)
            => Fit(sr, OX + SX * x, OY + SY * y, SX * w, SY * h);

        SpriteRenderer New(string name, Sprite sprite, int order)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite; sr.sortingOrder = order;
            sr.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            return sr;
        }

        void Make(int order)
        {
            var maskObject = new GameObject("street viewport"); maskObject.transform.SetParent(transform, false);
            var mask = maskObject.AddComponent<SpriteMask>();
            var texture = Texture2D.whiteTexture;
            mask.sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(.5f, .5f), 100f);
            mask.alphaCutoff = .5f;
            // only the weather is cut by it: the lesson's dark sheet has holes of its own
            mask.isCustomRangeActive = true; mask.backSortingOrder = order - 1; mask.frontSortingOrder = order + 2;
            var maskBounds = mask.sprite.bounds;
            maskObject.transform.localScale = new Vector3(1500f * SX * U / maskBounds.size.x, 450f * SY * U / maskBounds.size.y, 1f);
            maskObject.transform.localPosition = D(OX + 750f * SX, OY + 225f * SY);
            _rainTint = New("rain tint", mask.sprite, order);
            _rainTint.color = new Color(33f / 255f, 67f / 255f, 117f / 255f, .32f);
            for (int layer = 0; layer < 3; layer++)
            {
                var art = Art("rain-" + layer);
                _rain[layer * 2] = New("rain " + layer + "a", art, order + 1);
                _rain[layer * 2 + 1] = New("rain " + layer + "b", art, order + 1);
            }
            var ripple = Art("ripple");
            for (int i = 0; i < _ripples.Length; i++) _ripples[i] = New("ripple " + i, ripple, order + 1);
            for (int i = 0; i < _haze.Length; i++) _haze[i] = New("haze " + i, null, order + 1);
            _gold = Art("leaf-gold"); _green = Art("leaf-green"); _spring = Art("leaf-spring");
            for (int i = 0; i < _leaves.Length; i++) _leaves[i] = New("leaf " + i, null, order + 1);
            SetKind("clear");
        }

        public static void Set(int day, int month) { if (_live != null) _live.SetKind(Kind(day, month)); }
        public static void Advance(float elapsed) { if (_live != null) _live.Tick(elapsed); }

        void SetKind(string kind)
        {
            _kind = kind;
            bool rain = kind == "rain", haze = kind == "mist" || kind == "summer", leaves = kind == "breeze" || kind == "spring";
            _rainTint.gameObject.SetActive(rain);
            foreach (var sr in _rain) sr.gameObject.SetActive(rain);
            foreach (var sr in _ripples) sr.gameObject.SetActive(rain);
            var hazeArt = haze ? Art("haze-" + kind) : null;
            // the haze is weather, not a curtain: at full strength it greyed the customers and their faces
            foreach (var sr in _haze) { sr.sprite = hazeArt; sr.gameObject.SetActive(haze); sr.color = new Color(1f, 1f, 1f, kind == "mist" ? .4f : .55f); }
            for (int i = 0; i < _leaves.Length; i++)
            {
                _leaves[i].sprite = kind == "spring" ? _spring : i % 2 == 1 ? _gold : _green;
                _leaves[i].gameObject.SetActive(leaves);
            }
            Tick(0f);
        }

        void Tick(float time)
        {
            if (_kind == "rain")
            {
                PlaceSvg(_rainTint, 750f, 195f, 1500f, 390f);
                for (int layer = 0; layer < 3; layer++)
                {
                    float phase = Mathf.Repeat(time, 1.1f - layer * .25f) / (1.1f - layer * .25f);
                    float dx = 105f * (1f - phase), dy = -450f + 450f * phase;
                    PlaceSvg(_rain[layer * 2], 750f + dx, 225f + dy, 1500f, 450f);
                    PlaceSvg(_rain[layer * 2 + 1], 645f + dx, 675f + dy, 1500f, 450f);
                }
                for (int i = 0; i < _ripples.Length; i++)
                {
                    float phase = Mathf.Repeat(time + i * .24f, .85f) / .85f;
                    PlaceSvg(_ripples[i], i * 101f + 38f, 345f + i % 4 * 10f, Mathf.Max(.1f, 32f * phase), 6f);
                    _ripples[i].color = new Color(1f, 1f, 1f, .9f * (1f - phase));
                }
            }
            else if (_kind == "mist" || _kind == "summer")
            {
                for (int i = 0; i < _haze.Length; i++)
                {
                    float phase = Mathf.PingPong(time / (17f + i * 5f) * 2f, 1f);
                    PlaceSvg(_haze[i], i * 620f + Mathf.Lerp(-170f, 200f, phase), (_kind == "mist" ? 310f : 60f) - 40f * phase, 1280f, 500f);
                }
            }
            else if (_kind == "breeze" || _kind == "spring")
            {
                for (int i = 0; i < _leaves.Length; i++)
                {
                    float phase = Mathf.Repeat(time + i * 1.37f, 6f + i % 5) / (6f + i % 5);
                    float startY = 75f + i * 14f, controlY = i % 2 == 1 ? 410f : 40f;
                    float x, y;
                    if (phase < .5f)
                    {
                        float t = phase * 2f;
                        x = Bezier(-55f, 400f, 800f, t); y = Bezier(startY, controlY, 182f, t);
                    }
                    else
                    {
                        float t = (phase - .5f) * 2f;
                        x = Bezier(800f, 1200f, 1570f, t); y = Bezier(182f, 364f - controlY, 220f + i * 9f, t);
                    }
                    PlaceSvg(_leaves[i], x, y, 28f, 27f);
                    _leaves[i].transform.localRotation = Quaternion.Euler(0f, 0f, -360f * Mathf.Repeat(time, 1.3f + i * .2f) / (1.3f + i * .2f));
                }
            }
        }
        static float Bezier(float a, float b, float c, float t) => (1f - t) * (1f - t) * a + 2f * (1f - t) * t * b + t * t * c;
    }
}
