using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Maeda
{
    /// <summary>
    /// The whole first playable: the foul cart's kitchen, customers with order papers, the 24 levels of حي الحسين,
    /// a level map, and the start / pause / win / time-up panels. It builds itself from the sprites under
    /// Resources/Art when any scene loads, so the scene only has to exist.
    ///
    /// Coordinates are the play screen's design units (844 x 390, y measured down from the top, as in the canvas
    /// designs); D() turns them into world units (0.01 per design unit, y up). Sprites drawn in a design box have
    /// their pivot on the box's bottom-left corner (see ArtImport), so Box() places them by (left, bottom).
    /// </summary>
    public sealed class Game : MonoBehaviour
    {
        // ---------------------------------------------------------------- boot

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Object.FindAnyObjectByType<Game>() != null) return;
            _bootAt = Time.realtimeSinceStartup;
            StartFileLog();
            Debug.Log("[Maeda] boot: runtime initialised at " + _bootAt.ToString("0.00") + " s");
            new GameObject("Game").AddComponent<Game>();
        }

        /// <summary>
        /// Screenshot harness hook. The simulator has no way to tap, so a frame of the play screen needs the game to
        /// open a day by itself: the workflow launches with SIMCTL_CHILD_MAEDA_AUTOPLAY=1 and the first day starts.
        /// It is read from the environment only, so nothing ships with it on.
        /// </summary>
        static bool AutoPlay => Environment.GetEnvironmentVariable("MAEDA_AUTOPLAY") == "1";

        /// <summary>
        /// Writes every log line and exception to a file in the app's own container, so the harness can copy it out
        /// with simctl instead of depending on the device log, which came back empty.
        /// </summary>
        static void StartFileLog()
        {
            string path = System.IO.Path.Combine(Application.persistentDataPath, "maeda.log");
            Application.logMessageReceived += (condition, stack, type) =>
            {
                try
                {
                    System.IO.File.AppendAllText(path, DateTime.UtcNow.ToString("HH:mm:ss") + " [" + type + "] "
                        + condition + (string.IsNullOrEmpty(stack) ? "" : "\n" + stack) + "\n");
                }
                catch { }
            };
            Debug.Log("[Maeda] log file at " + path);
        }

        const float W = 844f, H = 390f, U = 0.01f;
        /// <summary>One level for every menu click: he asked for the buttons to be a little quieter than 0.8.</summary>
        const float ClickVolume = 0.55f;
        /// <summary>
        /// Ahmed's own splat for foul into bread, at 0.8 and not 1: his file peaks at 1.217, which clips at the
        /// output on a phone, and 0.8 brings it to 0.97, the level of breadSnap, the loudest effect already in the
        /// mix. The file itself is untouched - this is the playback gain, and it is here as a number he can see.
        /// </summary>
        const float SplatGain = 0.8f;
        static Vector3 D(float x, float y) => new Vector3(x * U, (H - y) * U, 0f);

        static readonly Color InkC = Hex(0x2b1a10), Cream = Hex(0xfff4dc), Green = Hex(0x2e9e5b), Orange = Hex(0xf08a2e),
            Red = Hex(0xd23a26), Teal = Hex(0x0f8f8a), Track = new Color(0.17f, 0.10f, 0.06f, 0.55f);
        /// <summary>Blends b over a by t, keeping a's alpha.</summary>
        static Color32 Mix(Color32 a, Color32 b, float t)
        {
            t = Mathf.Clamp01(t);
            return new Color32(
                (byte)Mathf.RoundToInt(a.r + (b.r - a.r) * t),
                (byte)Mathf.RoundToInt(a.g + (b.g - a.g) * t),
                (byte)Mathf.RoundToInt(a.b + (b.b - a.b) * t),
                a.a);
        }

        static Color Hex(int v) => new Color(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f, 1f);

        // sorting orders
        const int OCookFront = 35;
        const int OWall = 0, OCustomer = 10, OCook = 15, OFront = 20, OStation = 30, OStationTop = 33, OPlate = 34, OFood = 36,
            OTicket = 40, OTicketItem = 42, OBubble = 50, OHud = 60, OOverlay = 100, OPanel = 110, OPanelItem = 120;

        Camera _cam;
        Transform _root, _playRoot, _hudRoot, _overlayRoot, _mapRoot;
        Transform _homeCoins, _shopFunds;
        static Sprite _white;
        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        // How much of the boot is texture loading: counted here so the answer is a number and not a guess.
        static int _artLoads;
        static double _artLoadMs;
        static float _bootAt;

        /// <summary>
        /// Names that hold the same bytes as another picture in the tree. The art folder stores some pictures twice
        /// under different names (136 files, 38.6 MB of PNG, 110.4 MB once installed), so one file is kept and the
        /// other names resolve to it. Identical bytes by sha256, so nothing on screen can move.
        /// </summary>
        static readonly Dictionary<string, string> ArtAlias = new Dictionary<string, string>
        {
            { "Backgrounds/map_ground", "Web/street" },
            { "Backgrounds/play_front", "Web/street" },
            { "Backgrounds/play_rail", "Web/wood" },
            { "Backgrounds/play_wall", "Web/street" },
            { "Backgrounds/play_wall_ataba", "Web/street" },
            { "Backgrounds/play_wall_zeinab", "Web/street" },
            { "Dishes/icon_bread", "Web/loaf" },
            { "Dishes/icon_tea", "Web/tea" },
            { "Dishes/later_tea", "Web/tea" },
            { "Food/dish_eggplant", "Food/half_egg" },
            { "Food/dish_eggs_1", "Food/half_egg" },
            { "Food/dish_eggs_2", "Food/half_egg" },
            { "Food/dish_eggs_3", "Food/half_egg" },
            { "Food/dish_eggs_4", "Food/half_egg" },
            { "Food/dish_foul", "Web/foul" },
            { "Food/dish_foul_shatta", "Web/foul" },
            { "Food/dish_foul_tahini", "Web/foul" },
            { "Food/dish_foul_zeit", "Web/foul" },
            { "Food/dish_pickle", "Stations/station_pickle" },
            { "Food/dish_salad", "Web/greens" },
            { "Food/food_eggplant", "Food/half_egg" },
            { "Food/food_eggs_1", "Food/half_egg" },
            { "Food/food_eggs_2", "Food/half_egg" },
            { "Food/food_eggs_3", "Food/half_egg" },
            { "Food/food_eggs_4", "Food/half_egg" },
            { "Food/food_foul", "Web/foul" },
            { "Food/food_foul_shatta", "Web/foul" },
            { "Food/food_foul_tahini", "Web/foul" },
            { "Food/food_foul_zeit", "Web/foul" },
            { "Food/food_pickle", "Stations/station_pickle" },
            { "Food/food_salad", "Web/greens" },
            { "Food/food_taameya", "Food/dish_taameya" },
            { "Food/half_egg_fries", "Web/fries" },
            { "Food/half_egg_taameya", "Food/dish_taameya" },
            { "Food/half_egg_taameya_fries", "Web/fries" },
            { "Food/half_foul", "Web/foul" },
            { "Food/half_foul_egg", "Web/foul" },
            { "Food/half_foul_egg_fries", "Web/foul" },
            { "Food/half_foul_egg_taameya", "Web/foul" },
            { "Food/half_foul_egg_taameya_fries", "Web/foul" },
            { "Food/half_foul_fries", "Web/foul" },
            { "Food/half_foul_taameya", "Web/foul" },
            { "Food/half_foul_taameya_fries", "Web/foul" },
            { "Food/half_fries", "Web/fries" },
            { "Food/half_taameya", "Food/dish_taameya" },
            { "Food/half_taameya_fries", "Web/fries" },
            { "Food/loaf", "Web/loaf" },
            { "Food/order_bread", "Web/loaf" },
            { "Food/order_eggplant", "Food/half_egg" },
            { "Food/order_eggs_1", "Food/half_egg" },
            { "Food/order_eggs_2", "Food/half_egg" },
            { "Food/order_eggs_3", "Food/half_egg" },
            { "Food/order_eggs_4", "Food/half_egg" },
            { "Food/order_foul", "Web/foul" },
            { "Food/order_foul_shatta", "Web/foul" },
            { "Food/order_foul_tahini", "Web/foul" },
            { "Food/order_foul_zeit", "Web/foul" },
            { "Food/order_half_egg", "Food/half_egg" },
            { "Food/order_half_egg_fries", "Web/fries" },
            { "Food/order_half_egg_taameya", "Food/dish_taameya" },
            { "Food/order_half_egg_taameya_fries", "Web/fries" },
            { "Food/order_half_foul", "Web/foul" },
            { "Food/order_half_foul_egg", "Web/foul" },
            { "Food/order_half_foul_egg_fries", "Web/foul" },
            { "Food/order_half_foul_egg_taameya", "Web/foul" },
            { "Food/order_half_foul_egg_taameya_fries", "Web/foul" },
            { "Food/order_half_foul_fries", "Web/foul" },
            { "Food/order_half_foul_taameya", "Web/foul" },
            { "Food/order_half_foul_taameya_fries", "Web/foul" },
            { "Food/order_half_fries", "Web/fries" },
            { "Food/order_half_taameya", "Food/dish_taameya" },
            { "Food/order_half_taameya_fries", "Web/fries" },
            { "Food/order_pickle", "Stations/station_pickle" },
            { "Food/order_salad", "Web/greens" },
            { "Food/order_taameya", "Food/dish_taameya" },
            { "Food/order_tea", "Web/tea" },
            { "Stations/bin_basket", "Web/basket" },
            { "Stations/boil_pot_boiling", "Web/pot" },
            { "Stations/boil_pot_boiling3", "Web/pot" },
            { "Stations/boil_pot_idle", "Web/pot" },
            { "Stations/boil_pot_ready", "Web/pot" },
            { "Stations/boil_pot_ready3", "Web/pot" },
            { "Stations/fry_pan_fries_burnt", "Web/pan" },
            { "Stations/fry_pan_fries_cooking", "Web/pan" },
            { "Stations/fry_pan_fries_idle", "Web/pan" },
            { "Stations/fry_pan_taameya_burnt", "Web/pan" },
            { "Stations/fry_pan_taameya_cooking", "Web/pan" },
            { "Stations/fry_pan_taameya_idle", "Web/pan" },
            { "Stations/hold_plate_egg_0", "Web/plate" },
            { "Stations/hold_plate_egg_1", "Web/plate" },
            { "Stations/hold_plate_egg_2", "Web/plate" },
            { "Stations/hold_plate_egg_3", "Web/plate" },
            { "Stations/hold_plate_fries_0", "Web/plate" },
            { "Stations/hold_plate_fries_1", "Web/plate" },
            { "Stations/hold_plate_fries_2", "Web/plate" },
            { "Stations/hold_plate_fries_3", "Web/plate" },
            { "Stations/hold_plate_taameya_0", "Web/plate" },
            { "Stations/hold_plate_taameya_1", "Web/plate" },
            { "Stations/hold_plate_taameya_2", "Web/plate" },
            { "Stations/hold_plate_taameya_3", "Web/plate" },
            { "Stations/station_bread_basket", "Web/basket" },
            { "Stations/station_foul_pot", "Web/pot" },
            { "Stations/station_kettle", "Web/kettle" },
            { "Stations/station_salad", "Web/greens" },
            { "Stations/station_shatta", "Web/chili" },
            { "Stations/station_tahini", "Web/tahini" },
            { "Text/up_boil_desc_1", "Text/up_egg_desc_2" },
            { "Text/up_falafel_desc_0", "Text/up_fpan_desc_0" },
            { "Text/up_falafel_desc_1", "Text/up_fpan_desc_1" },
            { "Text/up_falafel_desc_2", "Text/up_fpan_desc_2" },
            { "Text/up_greens_desc_0", "Text/up_fpan_desc_1" },
            { "Text/up_greens_desc_2", "Text/up_foul_desc_2" },
            { "Text/up_tplate_desc_0", "Text/up_fpan_desc_0" },
            { "Text/up_tplate_desc_1", "Text/up_fpan_desc_1" },
            { "UI/UI/icon_star", "UI/icon_star" },
            { "UI/UI/icon_star_empty", "UI/icon_star_empty" },
            { "UI/bubble_3", "UI/bubble" },
            { "UI/icon_hourglass", "Web/glass" },
            { "Web/aubergine", "Stations/station_eggplant" },
            { "Web/cart-front", "Cart/foul_cart" },
            { "Web/coin", "UI/icon_coin" },
            { "Web/decorate-button-0-locked", "Web/decorate-button-0-open" },
            { "Web/decorate-button-0-selected-locked", "Web/decorate-button-0-open" },
            { "Web/decorate-button-0-selected", "Web/decorate-button-0-open" },
            { "Web/decorate-button-1-locked", "Web/decorate-button-1-open" },
            { "Web/decorate-button-1-selected-locked", "Web/decorate-button-1-selected" },
            { "Web/decorate-button-2-selected-locked", "Web/decorate-button-2-selected" },
            { "Web/decorate-button-3-selected-locked", "Web/decorate-button-3-selected" },
            { "Web/decorate-button-4-selected-locked", "Web/decorate-button-4-selected" },
            { "Web/decorate-button-5-locked", "Web/decorate-button-5-open" },
            { "Web/decorate-button-5-selected-locked", "Web/decorate-button-5-selected" },
            { "Web/decorate-button-6-selected-locked", "Web/decorate-button-6-selected" },
            { "Web/decorate-button-7-selected-locked", "Web/decorate-button-7-selected" },
            { "Web/decorate-button-8-selected-locked", "Web/decorate-button-8-selected" },
            { "Web/fryer", "Web/friestwo" },
            { "Web/pickles", "Stations/station_pickle" },
        };

        /// <summary>
        /// Every picture in the game comes through here: alias first, then the cache, then Resources. One choke
        /// point is what lets a name resolve to the file that actually holds those bytes.
        /// </summary>
        public static Sprite Load(string path)
        {
            if (path == null) return null;
            if (ArtAlias.TryGetValue(path, out var alias)) path = alias;
            if (Cache.TryGetValue(path, out var s)) return s;
            var watch = System.Diagnostics.Stopwatch.StartNew();
            s = Resources.Load<Sprite>("Art/" + path);
            watch.Stop(); _artLoads++; _artLoadMs += watch.Elapsed.TotalMilliseconds;
            if (s == null) Debug.LogWarning("[Maeda] missing sprite Art/" + path);
            Cache[path] = s;
            return s;
        }

        static Sprite Art(string path) => Load(path);

        static Sprite White()
        {
            if (_white != null) return _white;
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            t.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
            t.Apply();
            _white = Sprite.Create(t, new Rect(0, 0, 2, 2), new Vector2(0f, 0.5f), 2f);   // 1 x 1 world unit, pivot left-middle
            return _white;
        }

        static SpriteRenderer Spr(Transform parent, string path, int order)
        {
            var go = new GameObject(path ?? "white");
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = path == null ? White() : Art(path);
            sr.sortingOrder = order;
            return sr;
        }

        /// <summary>A sprite drawn in a design box: pivot on the box's bottom-left corner.</summary>
        static SpriteRenderer Box(Transform parent, string path, float left, float bottom, float scale, int order)
        {
            var sr = Spr(parent, path, order);
            sr.transform.localPosition = D(left, bottom);
            sr.transform.localScale = Vector3.one * scale;
            return sr;
        }

        /// <summary>Centres any sprite on (cx, cy) whatever its pivot; height in design units, or 0 for its own size.</summary>
        static SpriteRenderer Center(SpriteRenderer sr, float cx, float cy, float height = 0f)
        {
            if (sr.sprite == null) return sr;
            var b = sr.sprite.bounds;
            float k = height > 0f ? height * U / b.size.y : 1f;
            sr.transform.localScale = new Vector3(k, k, 1f);
            sr.transform.localPosition = D(cx, cy) - b.center * k;
            return sr;
        }

        /// <summary>
        /// Draws a sprite into an exact design box the way the web's object-fit: fill does, with the picture's
        /// middle on (cx, cy). The imported kitchen art carries its own pivots (the plate's is near its top right
        /// corner) and this project's sprites draw with the picture on the transform, not offset from it: the
        /// build's own log showed the plate's bounds centred on its transform, 58 design units right and 27 up of
        /// where the pivot arithmetic had asked for it. So the transform goes on the point, with no pivot term.
        /// </summary>
        static SpriteRenderer Stretch(SpriteRenderer sr, float cx, float cy, float w, float h)
        {
            if (sr.sprite == null) return sr;
            var b = sr.sprite.bounds;
            float kx = w * U / b.size.x, ky = h * U / b.size.y;
            sr.transform.localScale = new Vector3(kx, ky, 1f);
            sr.transform.localPosition = D(cx, cy);
            return sr;
        }

        static float WidthOf(SpriteRenderer sr) => sr.sprite == null ? 0f : sr.sprite.bounds.size.x / U * sr.transform.localScale.x;

        /// <summary>The scale that draws a sprite at a given height in design units.</summary>
        static float ScaleFor(string path, float designHeight)
        {
            var s = Art(path);
            return s == null || s.bounds.size.y <= 0f ? 1f : designHeight * U / s.bounds.size.y;
        }

        /// <summary>Puts a sprite at a design height, centred on cx, with its bottom edge on bottomY.</summary>
        static SpriteRenderer Place(Transform parent, string path, float cx, float bottomY, float designHeight, int order)
        {
            var sr = Spr(parent, path, order);
            Center(sr, cx, bottomY - designHeight / 2f, designHeight);
            return sr;
        }

        static SpriteRenderer Block(Transform parent, float left, float top, float w, float h, Color c, int order)
        {
            var sr = Spr(parent, null, order);
            sr.color = c;
            sr.transform.localPosition = D(left, top + h / 2f);
            sr.transform.localScale = new Vector3(w * U, h * U, 1f);
            return sr;
        }

        // The web's .exit is 42.89 square centred on (690.03, 52.8) for the widest sheet, and every sheet here is
        // within 8 units of that width, so one place serves them all. Ahmed's rule, after the notebook trapped him
        // on his phone with no way out: every screen that opens closes from the same spot, with the same hit area,
        // and never under the header.
        const float CloseX = 690.03f, CloseY = 52.8f, CloseSize = 42.89f, CloseHit = 58f;

        /// <summary>Draws the shared close X and its hit. The hit is 58 square against the page's 42.89 because a
        /// 43-unit target is a hard one on a phone.</summary>
        SpriteRenderer PanelClose(Transform p, Action close)
        {
            var art = Spr(p, "Web/sheet-close", OPanelItem + 3);
            Center(art, CloseX, CloseY, CloseSize);
            AddHit(Layer.Panel, CloseX - CloseHit / 2f, CloseY - CloseHit / 2f, CloseHit, CloseHit, () =>
            {
                Sound.Play("button", ClickVolume);
                Fx.Pop(art.transform, -0.08f, 0.12f);
                close();
            }, null, 9);
            return art;
        }

        /// <summary>
        /// The empty area around a sheet closes it, and the sheet itself swallows taps so nothing closes from inside.
        /// The swallow is priority 1 and the buttons on the sheet are 2 and up, so a real control still wins; the
        /// backdrop is priority 0. A reward or a confirmation passes dismiss:false - the page does not let those go
        /// by a stray tap.
        /// </summary>
        void PanelShell(Transform p, Action close, float left, float top, float w, float h, bool dismiss = true)
        {
            AddHit(Layer.Panel, left, top, w, h, () => { }, null, 1);
            if (dismiss && close != null) AddHit(Layer.Panel, -400f, -400f, W + 800f, H + 800f, close, null, 0);
            if (close != null) PanelClose(p, close);
        }

        /// <summary>
        /// The empty area around a panel closes it, for the screens that build their own frame instead of going
        /// through OpenPanel. The panel swallows taps at priority 1 so nothing closes from inside, and the backdrop
        /// sits at 0, under every control. Reward and confirmation screens do not get this: the page does not let
        /// those go by a stray tap, and a dismissed reward would take the stars with it.
        /// </summary>
        void PanelDismiss(Transform p, Action close, float left, float top, float w, float h)
        {
            if (close == null) return;
            AddHit(Layer.Panel, left, top, w, h, () => { }, null, 1);
            AddHit(Layer.Panel, -400f, -400f, W + 800f, H + 800f, close, null, 0);
        }

        /// <summary>The default close for a sheet opened from the map: back to the map, the page's `panel = ''`.</summary>
        void CloseToMap() { ClosePanel(); _layer = Layer.Map; }

        /// <summary>
        /// The page blurs whatever is behind a sheet (backdrop-filter: blur(0.65em), which is 2.535px at the
        /// overlay's 3.9px em) and lays rgba(41,12,40,.42) over it. Unity has no cheap blur for a live 2D scene,
        /// so the frame is rendered once at a quarter of its size and drawn back full screen: the bilinear upscale
        /// is the blur, and the wash is the same second layer the page composites. Without it the sharp street,
        /// the coin chip and the home's own زينة pill stay legible behind the sheet and read as part of it, which
        /// is exactly what Ahmed saw: two titles and a coin counter sitting on the panel.
        /// </summary>
        void Backdrop(Transform p)
        {
            var snap = FrameSnapshot();
            if (snap != null)
            {
                var sr = Spr(p, null, OOverlay + 5);
                sr.sprite = snap;
                sr.name = "blurred backdrop";
                sr.transform.localPosition = D(W / 2f, H / 2f);
                sr.transform.localScale = new Vector3(W * U / snap.bounds.size.x, H * U / snap.bounds.size.y, 1f);
            }
            var dim = Block(p, -400f, -400f, W + 800f, H + 800f, new Color(41 / 255f, 12 / 255f, 40 / 255f, .42f), OOverlay + 6);
            dim.name = "dim";
        }

        /// <summary>The current frame at a quarter size, for Backdrop. Null when the render produced nothing.</summary>
        Sprite FrameSnapshot()
        {
            if (_cam == null) return null;
            int w = Mathf.Max(8, Mathf.RoundToInt(W / 4f)), h = Mathf.Max(8, Mathf.RoundToInt(H / 4f));
            var prevActive = RenderTexture.active;
            RenderTexture rt = null;
            Texture2D tex = null;
            GameObject camGo = null;
            try
            {
                // A camera of its own, never the main one: a manual Render() on the main camera can leave the
                // pipeline's own camera in a state it does not recover from, and a black game is worse than a
                // sharp backdrop. This one copies the main camera's view and is thrown away.
                camGo = new GameObject("backdrop camera");
                var cam = camGo.AddComponent<Camera>();
                cam.CopyFrom(_cam);
                cam.transform.SetPositionAndRotation(_cam.transform.position, _cam.transform.rotation);
                cam.targetTexture = rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
                cam.depth = _cam.depth - 10;
                cam.enabled = false;
                cam.Render();
                RenderTexture.active = rt;
                tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Maeda] backdrop snapshot failed: " + e.Message);
                if (tex != null) { Kill(tex); tex = null; }
            }
            finally
            {
                RenderTexture.active = prevActive;
                if (camGo != null) Kill(camGo);
                if (rt != null) RenderTexture.ReleaseTemporary(rt);
            }
            if (tex == null) return null;
            // A snapshot that comes back black means the render did not happen: the wash alone beats a hole.
            var px = tex.GetPixels32();
            int lit = 0, seen = 0;
            for (int i = 0; i < px.Length; i += 7) { seen++; if (px[i].r + px[i].g + px[i].b > 24) lit++; }
            if (seen > 0 && lit * 50 < seen) { Kill(tex); return null; }
            var sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(.5f, .5f), 100f);
            sprite.name = "backdrop";
            return sprite;
        }

        static void Kill(Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
        }

        static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) Kill(t.GetChild(i).gameObject);
        }

        /// <summary>A number in Latin digits by default centred on (cx, cy). Digits run left to right.</summary>
        // The web's HUD prints Latin digits («0», «0/4», «1:30», «يوم 1») in Baloo Bhaijaan 2 at 22.62px, weight 900,
        // white over a hard rgb(75,18,10) shadow 1.58 down. Every digit sprite the port had was Arabic-Indic, so the bar
        // read «٠/٤» and the coin read a bare dot. latin = true draws the web's own glyphs, rendered from the game's font.
        static Transform Number(Transform parent, string text, float cx, float cy, int order, float height = 0f, bool white = false, bool latin = true)
        {
            var group = new GameObject("number").transform;
            group.SetParent(parent, false);
            var parts = new List<SpriteRenderer>();
            foreach (char ch in text)
            {
                string path = latin && ch != '+' && ch != 'x'
                    ? (ch == '/' ? "Text/latin_slash" : ch == ':' ? "Text/latin_colon" : ch == '.' ? "Text/latin_dot"
                        : (ch >= '0' && ch <= '9') ? "Text/latin_" + ch : null)
                    : ch == '/' ? "Text/sign_slash" : ch == ':' ? "Text/sign_colon" : ch == 'x' ? "Text/sign_times"
                    : ch == '+' ? "Text/signw_plus" : (ch >= '0' && ch <= '9') ? (white ? "Text/digitw_" : "Text/digit_") + ch : null;
                if (path == null) continue;
                parts.Add(Spr(group, path, order));
            }
            float k = 1f;
            if (height > 0f && parts.Count > 0 && parts[0].sprite != null) k = height * U / parts[0].sprite.bounds.size.y;
            // the Latin glyphs carry their own advance width, cropped to it, so they sit flush; the Arabic-Indic
            // sprites were drawn with side margins and need the 1.5 tuck
            float gap = latin ? 0f : 1.5f;
            float total = 0f;
            foreach (var p in parts) total += p.sprite.bounds.size.x / U * k - gap;
            float x = cx - total / 2f;
            foreach (var p in parts)
            {
                float w = p.sprite.bounds.size.x / U * k;
                Center(p, x + w / 2f, cy, p.sprite.bounds.size.y / U * k);
                x += w - gap;
            }
            return group;
        }

        // ---------------------------------------------------------------- taps

        enum Layer { Map, Play, Panel }

        class Hit
        {
            public Layer layer;
            public Func<UnityEngine.Rect> rect;
            public Func<bool> active;
            public Action tap;
            public int priority;
            public int plateIndex = -1;
            public bool startsShift = true;
        }

        readonly List<Hit> _hits = new List<Hit>();
        Layer _layer = Layer.Map;
        sealed class VolumeSlider
        {
            public Sound.Channel channel;
            public Transform panel;
            public SpriteRenderer fill, knob;
            public float left, y, width;
            public float knobSize = 20f;
            public bool reversed;
            public int value = -1;
        }
        VolumeSlider _dragVolume;
        bool _volumeTouch, _volumeChanged;

        void EndVolumeDrag()
        {
            if (_dragVolume != null && _volumeChanged) PlayerPrefs.Save();
            _dragVolume = null; _volumeChanged = false;
        }

        void BeginVolumeDrag(VolumeSlider slider)
        {
            EndVolumeDrag();
            _dragVolume = slider;
            _volumeTouch = Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed;
            TickVolumeDrag();
        }

        internal static int VolumeAt(float x, float left, float width)
            => width <= 0f ? 0 : Mathf.RoundToInt(Mathf.Clamp01((x - left) / width) * 100f);
        internal static int SliderValueAt(float x, float left, float width, bool reversed)
        {
            if (width <= 0f) return 0;
            int value = VolumeAt(x, left, width);
            return reversed ? 100 - value : value;
        }
        internal static float SliderFillStart(float left, float width, int value, bool reversed)
            => reversed ? left + width * (1f - Mathf.Clamp01(value / 100f)) : left;

        void TickVolumeDrag()
        {
            if (_dragVolume == null) return;
            if (_dragVolume.panel == null || _panel != _dragVolume.panel || _layer != Layer.Panel) { EndVolumeDrag(); return; }
            Vector2 screen;
            if (_volumeTouch)
            {
                var touch = Touchscreen.current;
                if (touch == null || !touch.primaryTouch.press.isPressed) { EndVolumeDrag(); return; }
                screen = touch.primaryTouch.position.ReadValue();
            }
            else
            {
                var mouse = Mouse.current;
                if (mouse == null || !mouse.leftButton.isPressed) { EndVolumeDrag(); return; }
                screen = mouse.position.ReadValue();
            }
            var world = _cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -_cam.transform.position.z));
            int value = SliderValueAt(world.x / U, _dragVolume.left, _dragVolume.width, _dragVolume.reversed);
            if (value == _dragVolume.value) return;
            _dragVolume.value = value;
            _volumeChanged = true;
            Sound.SetVolume(_dragVolume.channel, value, false);
            DrawVolume(_dragVolume);
        }

        static void DrawVolume(VolumeSlider slider)
        {
            float width = slider.width * slider.value / 100f;
            float start = SliderFillStart(slider.left, slider.width, slider.value, slider.reversed);
            slider.fill.transform.localScale = new Vector3(width * U, 6f * U, 1f);
            // The fill sprite is anchored at its left edge, not its centre.
            slider.fill.transform.localPosition = D(start, slider.y);
            Center(slider.knob, slider.reversed ? start : start + width, slider.y, slider.knobSize);
        }

        PrepPlate _heldPlate;
        Item _heldItem;
        Vector2 _holdStart;
        float _holdAt;
        bool _holdTouch;
        SpriteRenderer _discardHint;

        void CancelPlateHold()
        {
            _heldPlate = null;
            _heldItem = null;
            if (_discardHint != null) _discardHint.gameObject.SetActive(false);
        }

        void TickPlateHold()
        {
            if (_heldPlate == null) return;
            Vector2 pos;
            if (_holdTouch)
            {
                var touch = Touchscreen.current;
                if (touch == null || !touch.primaryTouch.press.isPressed) { CancelPlateHold(); return; }
                pos = touch.primaryTouch.position.ReadValue();
            }
            else
            {
                var mouse = Mouse.current;
                if (mouse == null || !mouse.leftButton.isPressed) { CancelPlateHold(); return; }
                pos = mouse.position.ReadValue();
            }
            if (_mode != Mode.Playing || _layer != Layer.Play || _fading || _heldPlate.content != _heldItem
                || Vector2.Distance(pos, _holdStart) > Mathf.Max(16f, Screen.height * .03f))
            { CancelPlateHold(); return; }
            float held = Time.unscaledTime - _holdAt;
            if (held >= .15f && _discardHint != null)
            {
                _discardHint.gameObject.SetActive(true);
                Center(_discardHint, _heldPlate.x, FoodCy, 25f);
                var color = _discardHint.color; color.a = Mathf.Clamp01((held - .15f) / .2f); _discardHint.color = color;
            }
            if (held < .52f) return;
            _heldPlate.content = null;
            _wasted++;
            CancelPlateHold();
            Sound.Play("trash");
            Haptics.Play(Haptics.Kind.Light);
            RefreshKitchen();
        }

        void AddHit(Layer layer, float left, float top, float w, float h, Action tap, Func<bool> active = null, int priority = 0)
        {
            var r = new UnityEngine.Rect(left * U, (H - top - h) * U, w * U, h * U);
            _hits.Add(new Hit { layer = layer, rect = () => r, active = active ?? (() => true), tap = tap, priority = priority });
        }

        /// <summary>A tap area given in the kitchen's own design coordinates (see K).</summary>
        void KitHit(float left, float top, float w, float h, Action tap, Func<bool> active = null, int priority = 0)
        {
            var tl = K(left, top);
            AddHit(Layer.Play, tl.x, tl.y, w * KitScale, h * KitScale, tap, active, priority);
        }

        void AddHit(Layer layer, SpriteRenderer sr, Action tap, Func<bool> active = null, int priority = 0, float grow = 4f)
        {
            _hits.Add(new Hit
            {
                layer = layer,
                rect = () =>
                {
                    var b = sr.bounds;
                    return new UnityEngine.Rect(b.min.x - grow * U, b.min.y - grow * U, b.size.x + 2 * grow * U, b.size.y + 2 * grow * U);
                },
                active = () => sr != null && sr.gameObject.activeInHierarchy && (active == null || active()),
                tap = tap,
                priority = priority,
            });
        }

        bool PointerDown(out Vector2 screen)
        {
            screen = default;
            var ts = Touchscreen.current;
            if (ts != null && ts.primaryTouch.press.wasPressedThisFrame)
            {
                screen = ts.primaryTouch.position.ReadValue();
                return true;
            }
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                screen = mouse.position.ReadValue();
                return true;
            }
            return false;
        }

        void HandleTaps()
        {
            if (!PointerDown(out var screen) || _fading) return;
            Vector3 w = _cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -_cam.transform.position.z));
            Hit best = null;
            foreach (var h in _hits)
            {
                if (h.layer != _layer || !h.active()) continue;
                if (!h.rect().Contains(new Vector2(w.x, w.y))) continue;
                if (best == null || h.priority > best.priority) best = h;
            }
            _hintIdle = 0f;
            if (best != null && best.layer == Layer.Play && _mode == Mode.Playing)
            {
                // Pause has priority 5. Kitchen and plate taps start the shift, just as in the original game.
                if (best.startsShift && best.priority < 5) _shiftStarted = true;
                var r = best.rect();
                CookLean(r.center.x / U, H - r.center.y / U);
            }
            var plate = best != null && best.plateIndex >= 0 && _mode == Mode.Playing ? _plates[best.plateIndex] : null;
            var before = plate?.content;
            best?.tap();
            if (plate != null && before != null && plate.content == before)
            {
                _heldPlate = plate; _heldItem = before; _holdStart = screen; _holdAt = Time.unscaledTime;
                _holdTouch = Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame;
            }
        }

        // ---------------------------------------------------------------- little motions

        static Wobble WobbleOf(Component c) => c.TryGetComponent<Wobble>(out var w) ? w : c.gameObject.AddComponent<Wobble>();
        static void Kick(Component c) { if (c == null) return; WobbleOf(c).Kick(); Sound.Play("wrong", 0.5f); }

        // ---------------------------------------------------------------- the kitchen

        class Bar
        {
            public SpriteRenderer track, fill;
            public float left, top, w, h;
            public void Set(float t, Color c)
            {
                t = Mathf.Clamp01(t);
                fill.color = c;
                fill.transform.localScale = new Vector3(Mathf.Max(0.0001f, w * t) * U, h * U, 1f);
            }
            public void Show(bool on) { track.gameObject.SetActive(on); fill.gameObject.SetActive(on); }
        }

        static readonly System.Collections.Generic.Dictionary<string, Sprite> _rounds =
            new System.Collections.Generic.Dictionary<string, Sprite>();

        /// <summary>
        /// A rounded bar with a vertical gradient and an optional border, for the parts the web draws with
        /// border-radius: the patience track and its three pills. Generated at 4 px per design unit with the pivot on
        /// the left edge, so shrinking a pill the way the stylesheet's transform-origin: left does keeps it anchored.
        /// </summary>
        static Sprite RoundedSprite(float w, float h, float r, Color top, Color bottom, Color? mid, float midAt,
                                    Color border, float borderW)
        {
            string key = $"{w:0.###}|{h:0.###}|{r:0.###}|{top}|{bottom}|{mid}|{midAt:0.###}|{border}|{borderW:0.###}";
            if (_rounds.TryGetValue(key, out var have)) return have;
            const float s = 4f;
            int px = Mathf.Max(2, Mathf.RoundToInt(w * s)), py = Mathf.Max(2, Mathf.RoundToInt(h * s));
            var tex = new Texture2D(px, py, TextureFormat.RGBA32, false);
            var buf = new Color32[px * py];
            for (int j = 0; j < py; j++)
            {
                float y = (py - j - 0.5f) / s;                       // rows run bottom-up, the design's y runs down
                for (int i = 0; i < px; i++)
                {
                    float x = (i + 0.5f) / s;
                    // distance to the rounded rect's edge, negative inside
                    float cx = Mathf.Clamp(x, r, w - r), cy = Mathf.Clamp(y, r, h - r);
                    float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r;
                    Color32 c = new Color32(0, 0, 0, 0);
                    if (d <= 0f)
                    {
                        if (borderW > 0f && -d <= borderW) c = border;
                        else
                        {
                            float t = Mathf.InverseLerp(h, 0f, y);       // 0 at the top, 1 at the bottom
                            c = mid.HasValue
                                ? (t <= midAt ? Color.Lerp(top, mid.Value, midAt <= 0f ? 0f : t / midAt)
                                              : Color.Lerp(mid.Value, bottom, (t - midAt) / Mathf.Max(0.0001f, 1f - midAt)))
                                : Color.Lerp(top, bottom, t);
                        }
                    }
                    buf[j * px + i] = c;
                }
            }
            tex.SetPixels32(buf);
            tex.filterMode = FilterMode.Bilinear;
            tex.Apply(false, false);
            // 4 px per design unit as the texture is built, so one sprite unit is one design unit and the caller
            // only has to scale by U
            var sp = Sprite.Create(tex, new Rect(0f, 0f, px, py), new Vector2(0f, 0.5f), s);
            _rounds[key] = sp;
            return sp;
        }

        /// <summary>
        /// The patience bar as the web game draws it: three cells side by side, red then amber then green, the green one
        /// twice as wide, each shrinking as the guest's patience runs out. It replaces the single colour-shifting fill,
        /// because a shape that empties reads without the player having to learn what a colour means.
        /// </summary>
        class WaitBar
        {
            public SpriteRenderer track, red, amber, green;
            public float w, h;

            public void Set(float t)
            {
                t = Mathf.Clamp01(t);
                Scale(red, Mathf.Clamp01(t / 0.25f));
                Scale(amber, Mathf.Clamp01((t - 0.25f) / 0.25f));
                Scale(green, Mathf.Clamp01((t - 0.5f) / 0.5f));
            }

            void Scale(SpriteRenderer sr, float f)
            {
                if (sr == null) return;
                // the pills are drawn at their real size with a left pivot, so a shrink is a scaleX, exactly what
                // the stylesheet's transform-origin: left does
                sr.transform.localScale = new Vector3(Mathf.Max(0.0001f, f) * U, U, 1f);
            }
        }

        /// <summary>
        /// The patience bar from `.wait` in the web's stylesheet: a dark #623017 track with a 0.42em #60280e border
        /// and 4em rounded ends, holding three rounded pills separated by 0.3em gaps, red, amber, and a green one
        /// twice as wide, each a top-to-bottom gradient. The port drew a flat rectangle split into four square cells.
        /// </summary>
        WaitBar MakeWaitBar(Transform parent, float left, float top, float w, float h, int order)
        {
            const float em = 3.9f;
            var b = new WaitBar { w = w, h = h };
            float bor = 0.42f * em, gap = 0.3f * em, rad = Mathf.Min(4f * em, h / 2f);
            b.track = Spr(parent, null, order);
            b.track.sprite = RoundedSprite(w, h, rad, Hex(0x623017), Hex(0x623017), null, 0f, Hex(0x60280e), bor);
            b.track.transform.localPosition = D(left, top + h / 2f);
            b.track.transform.localScale = new Vector3(U, U, 1f);
            float inner = w - 2f * bor, ih = h - 2f * bor;
            float unit = (inner - 2f * gap) / 4f;
            float pr = Mathf.Min(4f * em, ih / 2f);
            float x0 = left + bor;
            b.red = Spr(parent, null, order + 1);
            b.red.sprite = RoundedSprite(unit, ih, pr, Hex(0xff9a7a), Hex(0xff5037), null, 0f, Hex(0), 0f);
            b.red.transform.localPosition = D(x0, top + h / 2f);
            b.red.transform.localScale = new Vector3(U, U, 1f);
            b.amber = Spr(parent, null, order + 1);
            b.amber.sprite = RoundedSprite(unit, ih, pr, Hex(0xffd35e), Hex(0xffb513), null, 0f, Hex(0), 0f);
            b.amber.transform.localPosition = D(x0 + unit + gap, top + h / 2f);
            b.amber.transform.localScale = new Vector3(U, U, 1f);
            b.green = Spr(parent, null, order + 1);
            b.green.sprite = RoundedSprite(unit * 2f, ih, pr, Hex(0xc4ff61), Hex(0x32b405), Hex(0x6fe619), 0.48f, Hex(0), 0f);
            b.green.transform.localPosition = D(x0 + 2f * (unit + gap), top + h / 2f);
            b.green.transform.localScale = new Vector3(U, U, 1f);
            return b;
        }

        Bar MakeBar(Transform parent, float left, float top, float w, float h, int order)
        {
            var b = new Bar { left = left, top = top, w = w, h = h };
            b.track = Block(parent, left - 1f, top - 1f, w + 2f, h + 2f, Track, order);
            b.fill = Block(parent, left, top, w, h, Green, order + 1);
            return b;
        }

        enum CookState { Idle, Cooking, Ready, Burnt }

        /// <summary>The boil pot or a frying pan, with portions held in the pan.</summary>
        class Cooker
        {
            public string name;              // "boil", "taameya", "fries"
            public float potX;
            public SpriteRenderer pot, overlay, tag;
            public SpriteRenderer[] shells;
            public SpriteRenderer[] slots;
            public Bar bar;
            public CookState state;
            public float t, cookTime, burnTime;    // burnTime 0: never burns
            public int inPot, batch = 2;
            public int fill;                 // the filling it gives a sandwich
            public bool unlocked;
            public float fxT, pulse;

        }

        class PrepPlate
        {
            public float x;
            public SpriteRenderer plate, food, serve;
            public Item content;              // null = empty
            public bool open, matched, wasMatched;
        }

        class Station
        {
            public string sprite;
            public SpriteRenderer sr, glow;
            public Func<Item, Item> next;   // what the selected plate would become, or null
            public Action tap;
            public Func<bool> unlocked;
        }

        LevelDef _def;
        int _level = 1;
        readonly List<PrepPlate> _plates = new List<PrepPlate>();
        bool _expanded;
        int _selected;
        Cooker _boil, _taameya, _fries;
        readonly List<Station> _stations = new List<Station>();
        SpriteRenderer _bin, _basket, _cook, _ladleFront, _wall, _kettle, _burner, _cheese, _cartBand;
        SpriteRenderer _cartFringe, _cartLampLeft, _cartLampRight;
        SpriteRenderer _feature, _featureArt, _featureLabel;
        SpriteRenderer _coachSkip;
        SpriteRenderer _hintArrow;
        bool _coaching;
        SpriteRenderer _reserveBg, _reserveKettle, _reserveTag;
        Bar _reserveBar;
        ReserveKettle _reserve = new ReserveKettle();
        SpriteRenderer _tagFoul, _tagBread, _tagFries, _tagTea;
        int _zeitStation, _foulStation;

        // #plates is left 22% to right 22% of the 844 stage with space-evenly and 30%-wide plates, so the three boxes are
        // 197.5..339.3, 351.1..492.9 and 504.7..646.5 and their centres 268.4, 422 and 575.6. Ours sat at 268, 402 and
        // 536, which put the second plate 20 units and the third 39 units left of the web's.
        // button.plate in the browser: 134.2 by 58.11 at 205.28, 350.67 and 496.06 with the top on 196.94, so the
        // centres are 272.38, 417.77 and 563.16 and the row's middle line is 226. The port had 142.3 by 55.1 on
        // 268.4, 422 and 575.6, eight too wide, three short and up to 12 out along the row.
        static readonly float[] PlateX = { 272.38f, 417.77f, 563.16f };
        static readonly float[] ExpandedPlateX = { 225.2f, 340.3f, 455.5f, 570.7f };
        // The web's plate row sits at 51.2% to 69.1% of the play area, so 200 to 269 in our 390 tall space, and a
        // plate there is 63 design units tall (measured off the web's own play screen). Ours was at 292 to 330
        // and 40 tall, which put the whole row below the counter and made the ring impossible to place.
        // The row's own rect, from the live page: .plates is 194.11 to 641.45 at y 196.94, 58.11 tall, and each
        // .spot is 134.2 by 58.11 at that y. This file had 200 to 269, 63 tall, which was read off a screenshot.
        const float PlateTop = 196.94f, PlateBottom = 255.05f, PlateH = 58.11f;
        // the web plate's own centre, measured on its play screen, and the row it sits in
        const float PlateCy = 226f;
        // the web's plate box: .plate fills a .spot that is 30% of the plate row, and its image is
        // object-fit: fill, so the picture is stretched to the box rather than keeping its own aspect
        const float PlateBoxW = 134.2f, PlateBoxH = 58.11f;
        // div.food, the dish on a plate: 104.67 by 54.61 at 220.03, 191.14, centred on the plate and on 218.45
        const float FoodBoxW = 104.67f, FoodBoxH = 54.61f, FoodCy = 218.45f;
        // i.pin, the marker on the selected plate: a 26.83 by 16.27 box clipped to a downward triangle. The web
        // draws it cyan, #02dfff, pinned to the plate's top edge at centre 191.4 and still; see the departures
        // block above RingColour for what Ahmed changed about it.
        const float PinW = 26.83f, PinH = 16.27f;
        // AHMED'S DEPARTURE, not the web's placement: the arrow rests PinGap above the ring's top edge and its bob
        // must never bring it within reach of the ring. The web pins it with .selected .pin { top: -18% } inside the
        // plate's own button, which the live page measures at y 183.61 for the box and 191.75 for its centre, so the
        // browser's arrow tip is 5.4 units BELOW the ring's top edge, inside the ring. That is the behaviour he
        // changed, and the web differs on both the colour and this placement. Decided; do not reconcile it again.
        const float PinCy = PlateCy - RingAy - PinGap - PinH / 2f;
        // a prep station's picture box, from .prep .station in the web's stylesheet
        // The web's own pan box, measured in headless Chrome on its markup with road.css loaded: the fries
        // station is 103.16 wide and 71.59 tall and its picture, friesidle.webp, is square, so object-fit: contain
        // draws it 71.59 by 71.59. The old 111.4 by 91.3 came from a prep row the stylesheet no longer has.
        // The square pan is contained in its box, then CSS scales the horizontal axis by 1.08.
        const float StationArtH = 71.59f, StationArtW = StationArtH * 1.08f;
        // the foul pot's own station box in .kitchen, and its centre
        // The pot, put where the host's ladle actually reaches rather than where the flex arithmetic says.
        // The ladle's bowl in host.webp sits at 47% across and 57% down the picture, which on his box is
        // design (79, 178); the pot's rim was at 223 and the bowl dipped into nothing. The pot now stands on
        // the counter's bottom edge (361) and its rim reaches 183, just under the bowl, with the bowl over
        // its left side as the web draws it.
        // measured off the web's own frame: the pot is 95 wide, its rim at design y 237, standing on the counter's
        // bottom edge at 361, so 124 tall
        // measured in the same crop: the pot's mouth is 56.6 wide against our 45.6, and its rim is at 233.9
        // 118 by 127 is the size whose rim lands on the web's: measured across the pot's bright rim top, the web's
        // contour sits at 227.5 from x 104 to 140 and this box's sits at 227 from 96 to 128. A pass at 101 by 102.5,
        // taken from a mouth-width estimate, put the rim 14 units low and the body 25% narrow against the same
        // frame, so it is back to this.
        // From the live page, not from a crop of the rim: .station.foul's picture is 120.05 by 112.7 at
        // (55.7, 224.27), so its centre is 115.72, 280.62 and its bottom sits on 336.97 with every other station.
        // The 118 by 127 this replaces was fitted to the rim's pixels in a screenshot, which is why it stood 6.97
        // units high and 14.3 too tall against the element the browser actually lays out.
        const float FoulW = 120.05f, FoulH = 112.7f, FoulCx = 115.72f, FoulCy = 280.62f;

        // The web game's .kitchen band: bottom 7.5%, height 36% of 390, so it runs from y 221 to y 361.
        // the web's counter band: its flat top edge measured on the web's own play screen at design y 197
        // (50.5% of the 390 design height), with its dark lip 197 to 201.5 and the front lip at 361
        const float CounterTop = 197f, CounterBottom = 361f;
        // the rest of the stack, in design units on the 390 height, straight off the stylesheet:
        // .playing .table height 49.5% = 197..390, border-top 1.4em = 5.46, :after cart band 24% of the table
        // = 46.3 tall, .playing .table b motto height 20% of the table with font-size 6.05em = 23.6
        const float TableTop = 197f, TableH = 193f, TableBorder = 5.46f, CartBandH = 46.3f;
        // The customers' feet stand on the counter line. This used to read 302, a number from the layout before the
        // kitchen was moved into the web's own coordinates: at 302 every customer stood behind the counter band and
        // the whole figure was hidden, which is why the counter looked empty even when the compositor worked.
        // .guests is top 15% and 40% tall, so a guest's feet are at 214.5 and not on the counter's top edge
        // .guests, measured in the live page: 177.23, 54.59, 633.02 by 156, so the row runs 54.59 to 210.59 and a
        // guest's feet are on 210.59. The 214.5 was 15 per cent plus 40 per cent of the stage worked out by hand.
        const float CustomerFeet = 210.59f;
        // Stations stand on the counter with their feet on this line, as the web's flex row does.
        // Every .station in the live page ends at 336.97: foul 224.27 to 336.97, bread 266.7, fries 265.38, tea
        // 225.59. The 330 this replaces put all five of them, their bars and the pot 6.97 units high.
        const float StationBottom = 336.97f;

        // Everything on the cart's worktop lives under _kit, drawn a little smaller (KitScale) around the worktop's back
        // edge (y KitPivotY) so the right edge of the cart is free for عم إبراهيم, who stands there nearest the player.
        // Kitchen code keeps its own design coordinates; K() turns one into a screen design point.
        Transform _kit;
        // The kitchen now stands in the screen's own design coordinates (the web's composition), so the transform is
        // the identity and K() is the identity too.
        const float KitScale = 1f, KitPivotY = 300f;
        static Vector2 K(float x, float y) => new Vector2(x * KitScale, KitPivotY + (y - KitPivotY) * KitScale);

        // The tags' textures carry this much transparent margin around the pill so its rim and drop shadow are
        // inside the texture; the layout log insets by it, so what it prints is the pill's rect, which is what the
        // browser's getBoundingClientRect gives for the same element.
        const float TagMargin = 4f;

        void BuildKitchen()
        {
            // The web play screen, back to front: the street, the traffic, the customers, the counter band, the
            // stations standing on it, and the cart-front band along the bottom. Every number here comes from the
            // web's own CSS and DOM, recorded in Tools/art/web-play-layout.md.
            // The visible street is NOT street.webp, which is only #street's CSS fallback. It is the SVG from
            // src/cairo.ts, which loads /art/lane${zone}.webp into a 1500 by 450 viewBox that .playing #street fills
            // at 63% of the stage height, so the lane art lands 844 wide by 211.9 tall at the top, with a #724748
            // ground strip below it and an 8% #ffb126 wash over the whole thing. zone is the neighbourhood, as in
            // the web, where district = neighborhoods[(day-1)/8] and day 1 is zone 0.
            _street = Spr(_playRoot, "Web/lane0", OWall);
            // the SVG's road strip: rect y 387 height 63 in a 450 viewBox, which the browser measures at 196.15
            // by 32.3, and the 8 per cent wash over the whole 390 unit stage, measured at -2.26 by 199.95
            Block(_playRoot, StreetX, 196.15f, StreetW, 32.3f, Hex(0x724748), OWall + 1);
            Block(_playRoot, StreetX, -2.26f, StreetW, 199.95f, new Color(1f, 0.694f, 0.149f, 0.08f), OWall + 2);
            PlaceStreet();
            // The bunting over the street. #street's SVG draws a wire across the top with 17 flags on it (the groups
            // in src/cairo.ts, three stripes each: #dc3829, #fff, #24212c), and the port had none of them: the lane
            // art is only the SVG's <image>, and the flags are vector groups drawn over it. Baked from the web's own
            // SVG at 1 px per design unit (Web/street_bunting.png, 861 by 231) and drawn at that SVG's own box,
            // 860.88 by 230.71 at -8.44, -2.26, so the wire lands on the same pixels.
            Stretch(Spr(_playRoot, "Web/street_bunting", OWall + 3), 422.0f, 113.1f, 860.88f, 230.71f);
            // StreetActors owns the moving microbus. A second static copy used to sit behind it.
            // The rider is not a still: in the web the bread bike is the group traffic() draws inside the SVG,
            // 116.9 by 150.7 design units with its wheels on the road edge at 215 and its tray top at 64, moving
            // across on an 18 second cycle. A hand-placed still at 72 tall was less than half its size and sat
            // with its lower half behind the counter. See StreetTraffic.
            StreetTraffic.Build(_playRoot, OWall + 4);
            // the two carriers and the street cat, the rest of what traffic() and streetCat() put in #street
            StreetActors.Build(_playRoot, OWall + 4);
            StreetWeather.Build(_playRoot, OWall + 8);
            // The web's finish trim sits above the street and customers but below the HUD.
            _cartFringe = Spr(_playRoot, "Web/cart-fringe-1", OTicket + 5);
            _cartLampLeft = Stretch(Spr(_playRoot, "Web/cart-finish-lamp", OTicket + 5), 11.7f, 35.1f, 23.4f, 70.2f);
            _cartLampRight = Stretch(Spr(_playRoot, "Web/cart-finish-lamp", OTicket + 5), W - 11.7f, 35.1f, 23.4f, 70.2f);
            _cartFringe.gameObject.SetActive(false);
            _cartLampLeft.gameObject.SetActive(false);
            _cartLampRight.gameObject.SetActive(false);

            // the host, feet just above the band. There is no standing customer row: in the web every customer is a
            // live canvas that walks in, so a painted row here would stand in front of the real ones.
            // The host stands behind the counter with his feet below the counter line, as the web's .cookHost does:
            // left 1.5%, width 20%, bottom 27%, height 43% of the 844 x 390 play area. Placing him at the counter top
            // put his feet on it, and his sprite was coming back null anyway, so he was never on screen at all.
            // .playing .cookHost: left 0, width 20%, height 53%, bottom 30%, and its img is object-fit fill,
            // so he is stretched into x 0..168.8 and y 66.3..273 rather than drawn at his picture's own aspect
            // .playing .cookHost: left 0, width 20%, height 53%, bottom 30%, and its img is object-fit fill,
            // so he is stretched into x 0..168.8 and y 66.3..273
            // Measured in the tight crop against the web's own: the ladle's bowl is 38.9 design units wide here
            // against the web's 36.7, so his scale is right, but the bowl sits at y 180 where the web's is at 224.
            // Same box, moved down 44.
            // He stands in front of the counter surface, not behind it: in the web .cookHost is drawn after .table,
            // so his apron and his ladle sit over the counter and only his head is above the band. At OCustomer he
            // was painted under the surface, which is why his ladle and the bowl of foul never appeared at all.
            // His box is .playing .cookHost, width 20% of the 844 by 390 stage, but the picture inside it is not
            // fitted to that box: road.css says "#stage .cookHost img { position:absolute; bottom:0; height:auto;
            // max-width:49.7em }", so the image keeps its own 497 by 700 aspect at the box's width. Measured off the
            // web's frame with the art as the ruler, he is drawn 165.5 by 233 at x 6.4..171.9, y 86.8..319.8, so his
            // picture is bigger than the box and hangs below it. Filling 168.8 by 206.7 stretched him 1.36 by 1.18;
            // 146.8 by 206.7 kept the aspect but made him 13% small. 165.5 by 233 is uniform and the right size.
            // div.cookHost's getBoundingClientRect in the browser read 191.49 by 269.80 at 0, 67.61, and ours was
            // 165.5 by 233, about an eighth small, which he has called out twice. That rect is NOT the box the art
            // is drawn in; the correction below says what is.
            // THE PICTURE'S OWN BOX, measured in the browser with the host's transform frozen. 191.49 by 269.80 is
            // the DIV's getBoundingClientRect, and that rect is inflated by the breathing transform the page runs on
            // it (matrix 0.999976, 0.006816, -0.006911, 0.986297): a rotated box's bounding rect is bigger than the
            // box. With `.cookHost, .cookHost * { transform: none }` injected, the same page reports the div at
            // 189.047 by 273.0 and the img inside it at 189.047 by 266.25 at y 70.328, bottom-anchored in the div
            // (object-fit contain letterboxes the 497 by 700 art), so the picture's centre is 94.516, 203.453.
            // Stretching to 191.49 by 269.80 made him 1.3% too big and 2.7 units high, which is why his cap read
            // about seven units above the web's frame: the rest of that gap is the breathing phase of both.
            _cook = Stretch(Spr(_playRoot, "Web/host", OCook + 1), 94.516f, 203.453f, 189.047f, 266.25f);
            // .cookHost.ladleFront is the same picture again, clipped to polygon(21% 42%, ... 30.5% 49%) so only the
            // ladle and the hand holding it draw in front of the pot. Web/host_ladle is that art with the clip baked
            // in, drawn at the same box and above the station layer.
            _ladleFront = Stretch(Spr(_playRoot, "Web/host_ladle", OCookFront), 94.516f, 203.453f, 189.047f, 266.25f);
            // TickCook breathes him from _cookHome/_cookScale every frame, and CookPose is their only other
            // writer: it returns early while the cheer and upset poses are still missing, which left both at
            // zero and shrank him to nothing on the first frame after he was placed.
            _cookHome = _cook.transform.localPosition;
            _cookScale = _cook.transform.localScale;
            // Every quality setting is reported from the pipeline that consumes it, not from the field that was
            // set: 4x MSAA sat in QualitySettings.antiAliasing for a day while URP rendered with none of it,
            // because URP reads the sample count off its own asset and ignores QualitySettings.antiAliasing.
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            Debug.Log("[Maeda] render: urp msaa " + (urp == null ? "no urp asset" : urp.msaaSampleCount.ToString())
                + " qualitySettings.antiAliasing " + QualitySettings.antiAliasing
                + " renderScale " + (urp == null ? "-" : urp.renderScale.ToString("0.###"))
                + " screen " + Screen.width + "x" + Screen.height
                + " px per design unit " + (Screen.width / 844f).ToString("0.000")
                + " postProcessing " + (_cam != null && _cam.TryGetComponent<UniversalAdditionalCameraData>(out var cd) ? cd.renderPostProcessing.ToString() : "no camera data"));
            // he was invisible for a long time without a word in the log, so he says where he is now
            Debug.Log("[Maeda] host: sprite " + (_cook.sprite == null ? "NULL" : _cook.sprite.name + " rect " + _cook.sprite.rect)
                + " pos " + _cook.transform.localPosition + " scale " + _cook.transform.localScale
                + " order " + _cook.sortingOrder + " active " + _cook.gameObject.activeInHierarchy
                + " bounds " + _cook.bounds + " layer " + _cook.sortingLayerName + " enabled " + _cook.enabled
                + " colour " + _cook.color);

            // the counter the whole play area stands on
            // The counter surface, from `.playing .table` in the web's stylesheet: the bottom 49.5% of the stage,
            // so its top edge is at design y 197, with a 1.4em #115235 border along that edge, the #f5ad3d and
            // #962f12 lips its box-shadow puts above it, and the marbled 98deg gradient it paints instead of the
            // wood the non-playing screen uses. Its :after is the cart band, the bottom 24% of the table.
            var surface = Spr(_playRoot, null, OCook);
            surface.sprite = CounterSprite();
            Stretch(surface, W / 2f, TableTop + TableH / 2f, W, TableH);
            Block(_playRoot, 0f, TableTop, W, TableBorder, Hex(0x115235), OCook + 1);
            Block(_playRoot, 0f, TableTop - 2.34f, W, 2.34f, Hex(0xf5ad3d), OCook + 1);
            Block(_playRoot, 0f, TableTop - 3.9f, W, 1.56f, Hex(0x962f12), OCook + 1);

            _kit = new GameObject("kitchen").transform;
            _kit.SetParent(_playRoot, false);

            _boil = MakeCooker("boil", "Web/eggidle", Fill.Egg);
            _fries = MakeCooker("fries", "Web/friesidle", Fill.Fries);
            _taameya = MakeCooker("taameya", "Web/falafelidle", Fill.Taameya);

            // one-tap stations, on the counter's back edge behind the cook row
            Func<DishKind, Func<Item, Item>> dish = k => cur => cur == null && _def.dishes ? Item.MakeDish(k) : null;
            Func<Topping, Func<Item, Item>> top = t => cur => cur != null && cur.kind == Kind.Dish && cur.dish == DishKind.Foul && cur.top == Topping.None
                ? Item.MakeDish(DishKind.Foul, 0, t) : null;
            AddStation("Stations/station_eggplant", 300f, 236f, 0.5f, () => _def.eggplantPickle, () => PutDish(DishKind.Eggplant), dish(DishKind.Eggplant));
            AddStation("Stations/station_pickle", 352f, 236f, 0.52f, () => _def.eggplantPickle, () => PutDish(DishKind.Pickle), dish(DishKind.Pickle));
            AddStation("Stations/station_salad", 402f, 236f, 0.48f, () => _def.salad, () => PutDish(DishKind.Salad), dish(DishKind.Salad));
            AddStation("Web/tahini_art", 656f, 254f, 0.05f, () => _def != null && _def.tahini, () => PutTopping(Topping.Tahini), top(Topping.Tahini));
            AddStation("Web/chili_art", 702f, 254f, 0.05f, () => _def != null && _def.shatta, () => PutTopping(Topping.Shatta), top(Topping.Shatta));
            Center(_stations[3].sr, 656.2f, 224.25f, 67);
            Center(_stations[4].sr, 702.6f, 224.25f, 67);
            _tomato = BuildTray(Topping.Tomato, "tomatoes", "tomato_art");
            _lettuce = BuildTray(Topping.Lettuce, "greens", "lettuce_art");
            _foulStation = _stations.Count;
            AddStation("Web/pot", 34f, StationBottom, ScaleFor("Web/pot", 104f), () => true, TapFoul, cur =>
                cur == null ? (_def.dishes ? Item.MakeDish(DishKind.Foul) : null)
                : cur.kind == Kind.Half && (cur.fills & Fill.Foul) == 0 ? Item.Half(cur.fills | Fill.Foul) : null);

            // the bread basket, the three prep plates and the tea kettle, at the web's own positions
            // The web screen has one bread basket and no bin, so the bin is not drawn. Its action stays in the code
            // (TapBin) and is reported as a gap rather than being hidden inside another station's tap area.
            // .playing .kitchen > .bread is 15% of the row at 53% of its height, and road.css widens its picture to
            // 91% with object-fit: fill, so the basket is drawn 102.41 by 70.27 at 180.83, 266.7 in a headless
            // browser on the web's own markup. It was at 126..210 by 252..330.
            _bin = Stretch(Spr(_kit, "Web/basket", OStation), 232.03f, 301.83f, 102.41f, 70.27f);
            _bin.gameObject.SetActive(false);
            _basket = Stretch(Spr(_kit, "Web/basket", OStation), 232.03f, 301.83f, 102.41f, 70.27f);
            AddHit(Layer.Play, _basket, TapBasket);
            // Chromium, 844 x 390. The kettle image is contained in a 84.63 x 89.09 box.
            // The burner has 3.34 units of shadow above the measured 64.06 x 16.70 ring.
            _flames = new SpriteRenderer[5];
            for (int i = 0; i < _flames.Length; i++)
                _flames[i] = Spr(_kit, "Web/kettle_flame", OStation);
            _lid = Spr(_kit, "Web/kettle_lidOnly", OStation + 2);
            _burner = Spr(_kit, null, OStation - 1);
            _burner.sprite = BurnerSprite();
            Stretch(_burner, 753.5f, 316.93f, 64.06f, 20.04f);
            _kettle = Stretch(Spr(_kit, "Web/kettle", OStation), 753.5f, 266.82f, 84.63f, 84.63f);
            _kettle.sortingOrder = OStation + 1;
            AddHit(Layer.Play, _kettle, TapKettle, () => _def != null && _def.tea, 0, 10);
            _reserveBg = Spr(_kit, null, OStationTop);
            _reserveBg.sprite = RoundedSprite(66, 46, 16, Hex(0xf9dd90), Hex(0x92613a), null, 0, Hex(0xffdd73), 2);
            Center(_reserveBg, 775f, 214f, 46f);
            _reserveKettle = Fit(Spr(_kit, "Web/kettle", OStationTop + 1), 775f, 209f, 47f, 35f);
            _reserveTag = Spr(_kit, "Text/reserve_empty", OStationTop + 2);
            _reserveBar = MakeBar(_kit, 751f, 239f, 48f, 4f, OStationTop + 1);
            AddHit(Layer.Play, _reserveBg, TapReserve, () => _expanded && _def != null && _def.tea, 3, 4f);
            // The station tags are baked from the live page's own .tag elements rather than drawn from a formula:
            // the browser's rects are 40.89 wide for فول, 46.48 for عيش, 61.14 for بطاطس and 71.33 for اغلي الميّه,
            // all 17.89 tall, top 329.78, bottom 347.67. The old arithmetic (size * letters * 0.62) came out 1.6 to
            // 4.2 units narrow on each side, and brown where the web's pill is a dark green (the reference frame
            // samples #0f593d inside every one of them).
            // Each texture carries TagMargin design units of margin around the pill so its rim and drop shadow are
            // inside it, so the sprite is TagH tall and its bottom sits TagMargin below the pill's. The log prints
            // the pill's rect, not the texture's, so a box can be put straight beside the browser's.
            const float TagH = 26.0f, TagBottom = 347.67f + TagMargin;
            _tagFoul = Place(_kit, "Text/tag_foul", 115.72f, TagBottom, TagH, OStationTop);
            _tagBread = Place(_kit, "Text/tag_bread", 232.02f, TagBottom, TagH, OStationTop);
            _tagFries = Place(_kit, "Text/tag_fries", 494.63f, TagBottom, TagH, OStationTop);
            _tagTea = Place(_kit, "Text/tag_tea", 753.5f, TagBottom, TagH, OStationTop);
            _fries.tag = _tagFries;
            _boil.tag = Spr(_kit, "Text/tag_egg", OStationTop);
            _taameya.tag = Spr(_kit, "Text/tag_falafel", OStationTop);
            _steam = new SpriteRenderer[6];
            for (int i = 0; i < _steam.Length; i++)
            {
                _steam[i] = Spr(_kit, null, OStationTop - 1);
                _steam[i].sprite = SteamSprite();
                _steam[i].enabled = false;
            }
            _foulSlots = Slots(7);
            _teaSlots = Slots(4);
            _foulBar = MakeBar(_kit, FoulCx - 25f, 296f, 50f, 5f, OStationTop);
            _teaBar = MakeBar(_kit, 728.5f, 305f, 50f, 5f, OStationTop);
            Stretch(_stations[_foulStation].sr, FoulCx, FoulCy, FoulW, FoulH);
            _zeitStation = _stations.Count;
            AddStation("Stations/station_zeit_har", 96f, 236f, 0.5f, () => _def != null && _def.zeit, () => PutTopping(Topping.Zeit), top(Topping.Zeit));
            _cheese = Place(_kit, "Dishes/cheese", 700f, 236f, 44f, OStation);
            AddHit(Layer.Play, _cheese, TapCheese, () => _def != null && _def.cheese);

            // Featured dishes sit on the cart's lower rail, clear of the worktop and all ingredient hit targets.
            _feature = Stretch(Spr(_playRoot, "Text/price_btn", OStationTop), 706f, 367f, 206f, 35f);
            _featureArt = Spr(_playRoot, null, OStationTop + 1);
            _featureLabel = Spr(_playRoot, null, OStationTop + 1);
            AddHit(Layer.Play, _feature, TapFeature, () => _def != null && _def.featured != null, 3, 4f);
            _coachSkip = Fit(Spr(_playRoot, "Text/btn_skip_coach", OBubble + 3), 350f, 368f, 110f, 30f);
            _coachSkip.gameObject.SetActive(false);
            AddHit(Layer.Play, _coachSkip, EndCoach, () => _coaching, 4, 4f);
            _hits[_hits.Count - 1].startsShift = false;
            _hintArrow = Spr(_playRoot, "Fx/arrow", OBubble + 2);
            _hintArrow.gameObject.SetActive(false);

            for (int i = 0; i < ExpandedPlateX.Length; i++)
            {
                var p = new PrepPlate { x = i < PlateX.Length ? PlateX[i] : ExpandedPlateX[i] };
                p.plate = Stretch(Spr(_kit, "Web/plate", OPlate), p.x, PlateCy, PlateBoxW, PlateBoxH);
                p.food = new GameObject("food").AddComponent<SpriteRenderer>();
                p.food.transform.SetParent(_kit, false);
                p.food.sortingOrder = OFood;
                p.food.gameObject.SetActive(false);
                int index = i;
                // The whole plate is the target: a tap serves the customer it fits when it is ready, and selects
                // it otherwise. Ahmed asked for the green tick to go and the plate itself to do the sending.
                AddHit(Layer.Play, p.plate, () =>
                {
                    if (PlateTapServes(_plates[index].open, _plates[index].matched, _plates[index].content != null))
                        ServePlate(index);
                    else TapPlate(index);
                }, () => _plates[index].open, 2, 6f);
                _hits[_hits.Count - 1].plateIndex = index;
                _plates.Add(p);

            }
            _discardHint = Spr(_playRoot, "Text/hold_discard", OBubble + 3);
            _discardHint.gameObject.SetActive(false);
            _ring = Spr(_kit, null, OPlate - 1);
            _ring.sprite = RingSprite();
            _ring.gameObject.SetActive(false);
            _ringGreen = Spr(_kit, null, OPlate - 1);
            _ringGreen.sprite = GreenRingSprite();
            _ringGreen.gameObject.SetActive(false);
            _pin = Spr(_kit, null, OPlate - 1);
            _pin.sprite = PinSprite();
            _pin.gameObject.SetActive(false);
            // the clearance, computed over a whole loop rather than taken on trust: if the gap or the bob changes,
            // this line says so on the next launch
            float minGap = float.MaxValue;
            for (int i = 0; i < 240; i++)
            {
                float t = PinLoop * i / 240f;
                float b = PinBob * (0.5f + 0.5f * Mathf.Cos(2f * Mathf.PI * t / PinLoop));
                minGap = Mathf.Min(minGap, PinGap - b);
            }
            Debug.Log("[Maeda] pin: rest " + PinGap + " above the ring's top edge, bob " + PinBob + " over "
                + PinLoop + "s, lowest point " + minGap + " clear");

            // the cart-front band along the bottom of the screen
            _cartBand = Place(_playRoot, "Web/cart-front", W / 2f, H, CartBandH, OFront + 1);
            // the band's motto, «يا ولي النعم», as the web writes it across the middle panel
            Place(_playRoot, "Text/band_motto", W / 2f, H - 8f, 23.6f, OFront + 2);
            Block(_playRoot, 0f, CounterBottom - 2f, W, 4f, Hex(0x6b4a2a), OFront);   // the counter's front lip
            AspectAudit();
        }

        /// <summary>
        /// The web lays every picture out with object-fit: contain, so its art keeps its own aspect inside the CSS
        /// box. Stretch fills the box instead, which quietly widens or narrows any sprite whose art and box
        /// disagree. This names them with the factor, so the next one is found in the log rather than by eye.
        /// Flat white bands and the generated ring and bubble are meant to be stretched, so they are skipped.
        /// </summary>
        void AspectAudit()
        {
            var all = _playRoot.GetComponentsInChildren<SpriteRenderer>(true);
            var sb = new System.Text.StringBuilder();
            int n = 0;
            foreach (var sr in all)
            {
                if (sr == null || sr.sprite == null) continue;
                string name = sr.sprite.name;
                if (string.IsNullOrEmpty(name) || name == "white" || name == "ring" || name == "bubble") continue;
                var sc = sr.transform.localScale;
                if (Mathf.Abs(sc.y) < 0.0001f) continue;
                float f = Mathf.Abs(sc.x / sc.y);
                if (Mathf.Abs(f - 1f) <= 0.02f) continue;
                n++;
                if (sb.Length < 1200) sb.Append(name).Append(" x").Append(f.ToString("0.000")).Append("; ");
            }
            Debug.Log("[Maeda] aspect: " + n + " stretched sprites: " + sb);
            Probe("pill", 5f, 130f, 60f, 285f);
            Probe("street", 0f, 0f, 844f, 320f);
        }

        /// <summary>
        /// Names every sprite whose box overlaps a design-space region, with its order and colour, so a shape on
        /// screen that should not be there is identified from the log instead of by bisecting builds.
        /// </summary>
        void Probe(string label, float x0, float y0, float x1, float y1)
        {
            var all = _playRoot.GetComponentsInChildren<SpriteRenderer>(true);
            var sb = new System.Text.StringBuilder();
            int n = 0;
            foreach (var sr in all)
            {
                if (sr == null) continue;
                var b = sr.bounds;
                float bx0 = b.min.x / U, bx1 = b.max.x / U;
                float by0 = H - b.max.y / U, by1 = H - b.min.y / U;
                if (bx1 < x0 || bx0 > x1 || by1 < y0 || by0 > y1) continue;
                n++;
                sb.Append(sr.sprite == null ? "<no sprite>" : sr.sprite.name)
                  .Append(" order ").Append(sr.sortingOrder)
                  .Append(" box ").Append(bx0.ToString("0.#")).Append(',').Append(by0.ToString("0.#"))
                  .Append("..").Append(bx1.ToString("0.#")).Append(',').Append(by1.ToString("0.#"))
                  .Append(" colour ").Append(sr.color)
                  .Append(" on ").Append(sr.gameObject.activeInHierarchy).Append("; ");
            }
            Debug.Log("[Maeda] probe " + label + " " + x0 + "," + y0 + ".." + x1 + "," + y1 + " -> " + n + ": " + sb);
        }

        SpriteRenderer _street;

        // Measured in a headless browser on the web's own markup and CSS, not derived: with .playing #street at 63%
        // height, its scale(1.02) and the SVG's 1500 by 450 viewBox filling it, the lane image lands at
        // x -8.4, y -2.5, 860.9 wide by 216.1 tall, the #724748 ground strip at y 213.0..248.1 and the 8% #ffb126
        // wash over y -2.5..214.7. The lane's own import carries the web's saturate(0.86) and blur(0.21em).
        // The lane <image> inside #street svg, from the live page: 860.88 by 198.92 at -8.44, -2.26. This file had
        // 216.1 by -2.5, which is the same wrong ratio that stretched the bike: 216.1 is 388 times 0.556959 where
        // the browser's mapping is 0.512692, so the whole street was 8.6 per cent too tall and its ground line sat
        // at 213.6 instead of 196.6. Nothing on the street can line up with the browser until this is right.
        const float StreetX = -8.44f, StreetW = 860.88f, StreetH = 198.92f, StreetY = -2.26f;

        /// <summary>Draws the neighbourhood's lane art where the web draws it.</summary>
        void PlaceStreet()
        {
            if (_street == null) return;
            int zone = Mathf.Clamp(_def == null ? 0 : _def.hood, 0, 6);
            var art = Art("Web/lane" + zone) ?? Art("Web/lane0");
            if (art != null) _street.sprite = art;
            if (_street.sprite == null) return;
            Stretch(_street, StreetX + StreetW / 2f, StreetY + StreetH / 2f, StreetW, StreetH);
        }

        SpriteRenderer _ring, _ringGreen, _pin;

        /// <summary>
        /// Prints the box every fixed element actually occupies, in design units, so each one can be drawn beside the
        /// browser's own getBoundingClientRect instead of judged by eye. One line per element, once.
        /// </summary>
        bool _layoutLogged;
        void LogLayout()
        {
            if (_layoutLogged) return;
            _layoutLogged = true;
            void Say(string name, SpriteRenderer sr)
            {
                if (sr == null || sr.sprite == null) { Debug.Log("[Maeda] box " + name + " none"); return; }
                var b = sr.bounds;
                Debug.Log("[Maeda] box " + name + " "
                    + (b.min.x / U).ToString("0.00") + "," + (H - b.max.y / U).ToString("0.00") + ".."
                    + (b.max.x / U).ToString("0.00") + "," + (H - b.min.y / U).ToString("0.00"));
            }
            Say("host", _cook);
            for (int i = 0; i < _plates.Count; i++) Say("plate" + i, _plates[i].plate);
            Say("ring", _ring);
            SayInset("pin", _pin, 2f);
            for (int i = 0; i < _stations.Count; i++) Say("station" + i, _stations[i].sr);
            void SayInset(string name, SpriteRenderer sr, float m)
            {
                if (sr == null || sr.sprite == null) { Debug.Log("[Maeda] box " + name + " none"); return; }
                var b = sr.bounds;
                Debug.Log("[Maeda] box " + name + " "
                    + ((b.min.x + m * U) / U).ToString("0.00") + "," + (H - (b.max.y - m * U) / U).ToString("0.00") + ".."
                    + ((b.max.x - m * U) / U).ToString("0.00") + "," + (H - (b.min.y + m * U) / U).ToString("0.00"));
            }
            SayInset("tagFoul", _tagFoul, TagMargin); SayInset("tagBread", _tagBread, TagMargin);
            SayInset("tagFries", _tagFries, TagMargin); SayInset("tagTea", _tagTea, TagMargin);
            SayInset("coinPill", _coinChip, 6f); SayInset("clockPill", _clockChip, 6f);
            Say("kettleImage", _kettle);
            if (_boil.unlocked) SayInset("tagEgg", _boil.tag, TagMargin);
            if (_taameya.unlocked) SayInset("tagFalafel", _taameya.tag, TagMargin);
            // The customers are seated at their slots when a level starts, so their boxes are the row's geometry
            // whatever people the random pick puts in them. The browser's slots are the three canvases at 162.98,
            // 373.98 and 584.99, 153.2 wide, so their centres are 239.58, 450.58 and 661.59 and their feet are on
            // .guests' 210.59.
            for (int i = 0; i < _slots.Length; i++)
            {
                var c = _slots[i];
                if (c == null || c.body == null || c.body.sprite == null) { Debug.Log("[Maeda] box guest" + i + " none"); continue; }
                Say("guest" + i, c.body);
                Debug.Log("[Maeda] guest" + i + " slot " + c.x.ToString("0.00") + " scale " + c.scale.ToString("0.000")
                    + " feet " + CustomerFeet.ToString("0.00"));
            }
        }

        // MAEDA_PIN_TOP holds the arrow at the top of its travel, the way MAEDA_BIKE_GX holds the bike, so a frame
        // capture always catches it in the same place
        static readonly bool _pinTop = Environment.GetEnvironmentVariable("MAEDA_PIN_TOP") == "1";
        static Sprite _ringSprite;
        /// <summary>The ready-to-serve ring, in the green the serve tick used to be: 113,194,21 sampled from
        /// Web/serve-check.png. The same generator, a different palette.</summary>
        static Sprite _ringGreenSprite;
        static readonly Color32 ServeGreen = new Color32(0x71, 0xc2, 0x15, 255);
        static readonly Color32 ServeGreenDark = new Color32(0x3f, 0x7a, 0x0a, 255);
        static readonly Color32 ServeGreenGlow = new Color32(0xb6, 0xf0, 0x5a, 255);

        /// <summary>
        /// The web's selected-plate ring, taken exactly from .plate.selected:after in src/style.css:
        /// box-shadow: 0 0 0 0.75em #00e8ff, 0 0 0 1.17em #055092, 0 0 2em 1.2em #fff98a, on an element that is
        /// inset: 0 of the plate's own box with border-radius 50%. 1em is 3.9 design units (#stage font-size: 1vh),
        /// so the cyan band runs from the plate's edge out to 2.925, the dark blue from there to 4.563, and the
        /// pale yellow halo is that shape's own edge at 1.2em blurred by 2em, a Gaussian with one em of standard
        /// deviation. A box-shadow is clipped inside the border box, so every band sits OUTSIDE the plate:
        /// drawing it inside is what made the ring read as small and off centre.
        /// </summary>
        const float RingAx = PlateBoxW / 2f, RingAy = PlateBoxH / 2f;
        const float RingCyan = 2.925f, RingBlue = 4.563f;
        // The halo is the third shadow, "0 0 2em 1.2em #fff98a": its own edge sits at 1.2em from the plate, and a
        // 2em blur is a Gaussian whose standard deviation is half the blur, so one em. 1em is 3.9 design units.
        // Fitted to the web's own profile, sampled leftward from the ring's outer edge at y 226: the web adds +51 red
        // two units out, +39 at three, +29 at four, +22 at five, +16 at six and +11 at eight, where it stops being a
        // halo and becomes the plate's own drop shadow. A Gaussian edge of standard deviation 4.6 whose own edge sits
        // 3.8 out and whose strength is 1.6 lands on that curve; the earlier 2.6 / 3 / 1.5 peaked at +40 one unit out
        // and was gone by four and a half.
        const float RingGlowSpread = 3.8f, RingGlowSigma = 4.6f, RingGlowStrength = 1.6f;
        // ---------------------------------------------------------------------------------------------------
        // AHMED'S DELIBERATE DEPARTURES ON THE SELECTED PLATE. All four are his, asked for in his own words, and
        // none of them is a bug to be "fixed" back to the web. Each is one named value, so each is one line to
        // change or to revert:
        //   1. the ring is yellow here; the web draws it cyan, #00e8ff
        //   2. the arrow is yellow here; the web draws it cyan, #02dfff
        //   3. the arrow sits PinGap units above the ring's top edge; the web pins it to the plate's top edge
        //   4. the arrow bobs PinBob units on a PinLoop second ease-in-out loop, starting at the top of its travel;
        //      the web's arrow is still
        // ---------------------------------------------------------------------------------------------------
        static readonly Color32 RingColour = new Color32(0xff, 0xdb, 0x00, 255);
        static readonly Color32 PinColour = new Color32(0xff, 0xdb, 0x00, 255);
        // rest 8 above the ring's top edge, so with the 3 unit bob its lowest point is 5 clear of the ring at all
        // times; the clearance is printed at start-up rather than assumed
        const float PinGap = 8f, PinBob = 3f, PinLoop = 2f;
        // how far the generated texture reaches: the shadow's edge plus three sigma, where it has faded to nothing
        const float RingGlowEdge = 18.2f;

        static Sprite _bubbleSprite;

        /// <summary>
        /// The web's order bubble, generated from .bubble in src/style.css rather than from a picture:
        /// a 112.9 x 96.7 box, border-radius 5em, a 0.5em #823a14 edge, a #fff to #fff8e1 gradient, an inset
        /// warm shadow along the bottom (#f3cd93), a soft #733823 drop shadow, and a 4em square rotated 45
        /// degrees as the tail, set 2.4em out to the left at 40% of the height so it points at the guest.
        /// 1em is 3.9 design units. The port's own UI/bubble is a tall portrait box, the wrong shape entirely.
        /// </summary>
        static Sprite BubbleSprite()
        {
            if (_bubbleSprite != null) return _bubbleSprite;
            const float em = 3.9f, bw = BubbleW, bh = BubbleH, rad = 5f * em, bor = 0.5f * em;
            const float tsq = 4f * em, tleft = -2.4f * em, drop = 1.1f * em, spread = 0.4f * em;
            float tcx = tleft + tsq * 0.5f, tcy = 0.40f * bh + tsq * 0.5f, thalf = tsq * 0.5f * 1.41421356f;
            // the tail is a 4em square turned 45 degrees, so it reaches 11.03 left of its -9.36 anchor: the texture
            // has to start at -21 or the point is cut off, which is what made our tail read smaller than the web's
            const float x0 = -21f, y0 = -3f, x1 = BubbleW + 4f, y1 = BubbleH + 7f;
            const float s = 4f;
            int w = Mathf.RoundToInt((x1 - x0) * s), h = Mathf.RoundToInt((y1 - y0) * s);
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color32[w * h];
            for (int j = 0; j < h; j++)
            {
                // texture rows run bottom-up, the design's y runs down
                float y = y1 - (j + 0.5f) / s;
                for (int i = 0; i < w; i++)
                {
                    float x = x0 + (i + 0.5f) / s;
                    Color32 c = new Color32(0, 0, 0, 0);
                    float d = BodyDist(x, y, bw, bh, rad);
                    bool inBody = d <= 0f;
                    if (inBody)
                    {
                        if (-d <= bor) c = new Color32(0x82, 0x3a, 0x14, 255);
                        else
                        {
                            float t = Mathf.Clamp01(y / bh);
                            float rr = 255f, gg = Mathf.Lerp(255f, 248f, t), bb = Mathf.Lerp(255f, 225f, t);
                            if (y > bh - em)
                            {
                                float k = Mathf.Clamp01((y - (bh - em)) / em) * 0.85f;
                                rr = Mathf.Lerp(rr, 243f, k); gg = Mathf.Lerp(gg, 205f, k); bb = Mathf.Lerp(bb, 147f, k);
                            }
                            c = new Color32((byte)rr, (byte)gg, (byte)bb, 255);
                        }
                    }
                    else
                    {
                        float tail = Mathf.Abs(x - tcx) + Mathf.Abs(y - tcy);
                        if (tail <= thalf)
                        {
                            float e = (thalf - tail) * 0.70710678f;
                            c = e <= bor ? new Color32(0x82, 0x3a, 0x14, 255) : new Color32(0xff, 0xfd, 0xf0, 255);
                        }
                        else if (BodyDist(x, y - drop, bw, bh, rad) <= spread)
                            c = new Color32(0x73, 0x38, 0x23, 0x87);
                    }
                    px[j * w + i] = c;
                }
            }
            tex.SetPixels32(px);
            tex.filterMode = FilterMode.Bilinear;
            tex.Apply(false, false);
            _bubbleSprite = Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 100f);
            return _bubbleSprite;
        }

        /// <summary>Signed distance to a rounded rectangle, negative inside.</summary>
        static float BodyDist(float x, float y, float w, float h, float r)
        {
            float cx = Mathf.Clamp(x, r, w - r), cy = Mathf.Clamp(y, r, h - r);
            float dx = x - cx, dy = y - cy;
            return Mathf.Sqrt(dx * dx + dy * dy) - r;
        }

        static Sprite _roundBtnSprite;

        /// <summary>
        /// The web's round button, from `.round` in its stylesheet: a 46.8 circle with a 2.65 #ffda60 border, the
        /// cyan gradient #48eeff to #07bce4 to #0774bf, and a 2.03 #562015 shade ring outside the border. The port
        /// was drawing a beige disc with a white pause glyph on it, which is why the button read as an empty circle.
        /// </summary>
        static Sprite RoundButtonSprite()
        {
            if (_roundBtnSprite != null) return _roundBtnSprite;
            const float s = 4f, rad = RoundBtnSize / 2f, bor = RoundBtnBorder, shade = RoundBtnShade;
            int px = Mathf.RoundToInt((RoundBtnOut + 16f) * s);   // room under the disc for the offset shadow
            var tex = new Texture2D(px, px, TextureFormat.RGBA32, false);
            var buf = new Color32[px * px];
            float c = px / 2f;
            for (int j = 0; j < px; j++)
            {
                float y = (j + 0.5f - c) / s;                 // design units from the centre, up positive
                for (int i = 0; i < px; i++)
                {
                    float x = (i + 0.5f - c) / s;
                    float d = Mathf.Sqrt(x * x + y * y);
                    bool insideShown = d <= rad + bor + shade;
                    Color32 col = new Color32(0, 0, 0, 0);
                    if (d <= rad)
                    {
                        // linear-gradient(#48eeff, #07bce4 50%, #0774bf 51%, #07bce4 135%): the bottom of the disc is
                        // not #07bce4, it is the 51%-to-135% leg between #0774bf and #07bce4, so at the very bottom the
                        // colour is only 60% of the way back up. Lerping the lower half straight to the mid colour
                        // made the disc flat and light, which is why the web's reads deeper under the horizon.
                        float t = Mathf.InverseLerp(rad, -rad, y);
                        Color32 top = Hex(0x48eeff), mid = Hex(0x07bce4), bot = Hex(0x0774bf);
                        col = t <= 0.5f ? Color32.Lerp(top, mid, t / 0.5f) : Color32.Lerp(bot, mid, Mathf.Clamp01((t - 0.51f) / 0.84f));
                        // the two inset shadows the web stacks on the disc: "inset 0 0.52em 0.3em #fff8" lays a soft
                        // white glow along the top inside edge and "inset 0 -1em 0.35em var(--lip)" a #124497 lip
                        // along the bottom one. Without them the disc is a flat gradient and reads lighter than the
                        // web's at the same colours, which is what made ours look wrong beside it.
                        // both have a 0.3em and a 0.35em blur, so they sit on the edge and fade within about a unit
                        // and a half; spreading them further washed the whole upper half of the disc pale.
                        float hi = 1f - Mathf.Clamp01((rad - y) / (0.45f * HudEm));   // 1 at the top edge, 0 inside
                        float lo = 1f - Mathf.Clamp01((rad + y) / (0.40f * HudEm));   // 1 at the bottom edge
                        if (hi > 0f) col = Mix(col, new Color32(255, 255, 255, 255), 0.5f * hi * hi * hi);
                        if (lo > 0f) col = Mix(col, Hex(0x124497), 0.6f * lo * lo * lo);
                    }
                    else if (d <= rad + bor) col = Hex(0xffda60);
                    else if (d <= rad + bor + shade) col = Hex(0x562015);
                    else if (!insideShown)
                    {
                        // box-shadow 0 1.05em 0 0.44em #712414: the same disc pushed down, which only shows as a
                        // crescent under the button and is where the web's depth comes from
                        float dy = y + 1.05f * HudEm;
                        if (Mathf.Sqrt(x * x + dy * dy) <= rad + bor + 0.44f * HudEm) col = Hex(0x712414);
                    }
                    buf[j * px + i] = col;
                }
            }
            tex.SetPixels32(buf);
            tex.filterMode = FilterMode.Bilinear;
            tex.Apply(false, false);
            _roundBtnSprite = Sprite.Create(tex, new Rect(0f, 0f, px, px), new Vector2(0.5f, 0.5f), 100f);
            return _roundBtnSprite;
        }

        static Sprite _counterSprite;

        /// <summary>
        /// The counter surface's marbled gradient, exactly the stops `.playing .table` paints:
        /// linear-gradient(98deg, #52493f 0%, #ab9679 18%, #736e63 27%, #aaa292 45%, #77746d 62%,
        /// #afa794 80%, #514e48 100%). 98deg is close enough to horizontal that a one-row texture stretched
        /// across the band carries the same colours in the same places.
        /// </summary>
        static readonly System.Collections.Generic.Dictionary<string, Sprite> _pills =
            new System.Collections.Generic.Dictionary<string, Sprite>();

        /// <summary>
        /// The HUD pills, drawn from the web's own computed styles rather than from a picture. The coin, orders and
        /// clock pills are linear-gradient(#43211c, #825713) with a 2px #ffda60 border, a 1.638 #6e2a14 ring outside
        /// it, a rgba(82,25,0,.44) drop 3.04 down, an inset rgba(32,0,19,.51) along the top and an inset
        /// rgba(248,130,39,.29) along the bottom; the day pill is the same shape in linear-gradient(#1ca5ae, #01576b)
        /// with a rgba(68,17,17,.4) drop. The port drew all four from cream chip sprites, which is why the bar read
        /// pale next to the web's.
        /// </summary>
        static Sprite HudPillSprite(float w, float h, Color top, Color bottom, bool day)
        {
            string key = $"pill|{w:0.###}|{h:0.###}|{top}|{bottom}|{day}";
            if (_pills.TryGetValue(key, out var have)) return have;
            const float s = 8f, m = 6f;                     // room round the element for the ring and the drop
            float ring = day ? 1.61f : 1.638f, bor = 2f, r = h / 2f;
            float dropOff = day ? 3.23f : 3.04f, dropBlur = day ? 1.26f : 1.56f, dropSpread = day ? 0f : 0.975f;
            Color drop = day ? new Color(68 / 255f, 17 / 255f, 17 / 255f, 0.40f) : new Color(82 / 255f, 25 / 255f, 0f, 0.44f);
            int px = Mathf.RoundToInt((w + 2f * m) * s), py = Mathf.RoundToInt((h + 2f * m) * s);
            var tex = new Texture2D(px, py, TextureFormat.RGBA32, false);
            var buf = new Color32[px * py];
            for (int j = 0; j < py; j++)
            {
                float y = (py - j - 0.5f) / s - m;           // y down, 0 at the element's top edge
                for (int i = 0; i < px; i++)
                {
                    float x = (i + 0.5f) / s - m;
                    // rounded rect, negative inside
                    float cx = Mathf.Clamp(x, r, w - r), cy = Mathf.Clamp(y, r, h - r);
                    float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r;
                    Color32 c = new Color32(0, 0, 0, 0);
                    // the drop, painted first and behind everything
                    float dcx = Mathf.Clamp(x, r, w - r), dcy = Mathf.Clamp(y - dropOff, r, h - r);
                    float dd = Mathf.Sqrt((x - dcx) * (x - dcx) + (y - dropOff - dcy) * (y - dropOff - dcy)) - r;
                    // A box-shadow's blur softens the shadow OUTWARD from its shape. This read clamp01(-dd/blur), which
                    // is 1 inside the shape and 0 outside: a hard-edged shadow with a soft inner edge, so every pill
                    // carried a solid 40% dark band around its ring instead of a shadow. That is the heavy ring he
                    // called a black border on the day pill.
                    float spread = Mathf.Max(0f, dropSpread);
                    float cover = dd <= spread ? 1f : Mathf.Clamp01(1f - (dd - spread) / Mathf.Max(0.2f, dropBlur));
                    if (cover > 0f) c = drop;
                    // the ring's outer edge is a shadow's edge, so it fades over its last 0.6 units the way the web's
                    // 1.6px spread does at 1x; drawn solid it read as a band 0.4 units wider than the web's and made
                    // the whole pill measure 144.5 across against the web's 143.0
                    if (d <= ring)
                    {
                        var rc = Hex(0x6e2a14);
                        float ra = Mathf.Clamp01((ring - d) / 0.6f);
                        c = new Color32(
                            (byte)Mathf.RoundToInt(c.r + (rc.r - c.r) * ra),
                            (byte)Mathf.RoundToInt(c.g + (rc.g - c.g) * ra),
                            (byte)Mathf.RoundToInt(c.b + (rc.b - c.b) * ra),
                            (byte)Mathf.RoundToInt(c.a + (255 - c.a) * ra));
                    }
                    if (d <= 0f)
                    {
                        if (-d <= bor) c = Hex(0xffda60);
                        else
                        {
                            float t = Mathf.Clamp01(y / h);
                            c = Color.Lerp(top, bottom, t);
                            if (!day)
                            {
                                // inset 0 2.886 3.9 rgba(32,0,19,.51) from the top edge, and the warm one from the
                                // bottom edge, both fading inward the way their blur says
                                // The insets are offset shadows, so their darkest band sits a few units inside the
                                // edge they are cast from, not on it: the dark one peaks 2.9 below the top edge and the
                                // warm one 2.5 above the bottom. Measured against the web's pill at x 782, where the
                                // top reads 57,22,25 and the bottom 153,72,23.
                                float dTop = Mathf.Max(0f, y - bor), dBot = Mathf.Max(0f, h - bor - y);
                                float hi = Mathf.Clamp01(1f - Mathf.Abs(dTop - 2.9f) / 4.5f);
                                if (hi > 0f) c = Mix(c, new Color32(32, 0, 19, 255), 0.51f * hi);
                                float lo = Mathf.Clamp01(1f - Mathf.Abs(dBot - 2.5f) / 4f);
                                if (lo > 0f) c = Mix(c, new Color32(248, 130, 39, 255), 0.29f * lo);
                            }
                        }
                    }
                    if (cover > 0f && d > ring) c = new Color32(c.r, c.g, c.b, (byte)Mathf.RoundToInt(255 * cover * drop.a));
                    buf[j * px + i] = c;
                }
            }
            tex.SetPixels32(buf);
            tex.filterMode = FilterMode.Bilinear;
            tex.Apply(false, false);
            var sp = Sprite.Create(tex, new Rect(0f, 0f, px, py), new Vector2(0.5f, 0.5f), s);
            _pills[key] = sp;
            return sp;
        }

        static Sprite _burnerSprite;

        /// <summary>
        /// The tea station's burner, from `.burner` in the web's stylesheet: a 61% by 15% ellipse of the station at
        /// bottom 9% and left 19.5%, filled with linear-gradient(90deg, #202231, #626573 18%, #313447 32%, #242235
        /// 78%, #141525), edged in 0.5em #22192a, with a :before ellipse inset -20% 0 39% painting the dark hole and
        /// its grey rim (radial-gradient(ellipse, #16121c 44%, #7d828e 49%, #333445 63%, #1c1521 68%)). The port had
        /// no burner at all, which is why our kettle sat on bare counter where the web shows a stove ring.
        /// </summary>
        static Sprite BurnerSprite()
        {
            if (_burnerSprite != null) return _burnerSprite;
            const float w = 64.07f, h = 16.7f, above = 3.34f, bor = 2.4f, s = 4f;
            int px = Mathf.RoundToInt(w * s), py = Mathf.RoundToInt((h + above) * s);
            var tex = new Texture2D(px, py, TextureFormat.RGBA32, false);
            var buf = new Color32[px * py];
            var stops = new[] { Hex(0x202231), Hex(0x626573), Hex(0x313447), Hex(0x242235), Hex(0x141525) };
            var at = new[] { 0f, 0.18f, 0.32f, 0.78f, 1f };
            float rx = w / 2f, ry = h / 2f, cx = rx, cy = ry;   // y up from the burner box's bottom edge
            for (int j = 0; j < py; j++)
            {
                float y = (py - j - 0.5f) / s;                          // texture rows run bottom-up
                for (int i = 0; i < px; i++)
                {
                    float x = (i + 0.5f) / s;
                    Color32 c = new Color32(0, 0, 0, 0);
                    float e = Mathf.Sqrt(Mathf.Pow((x - cx) / rx, 2f) + Mathf.Pow((y - cy) / ry, 2f));
                    if (e <= 1f)
                    {
                        float t = Mathf.Clamp01(x / w);
                        int k = 0;
                        while (k < at.Length - 2 && t > at[k + 1]) k++;
                        c = Color.Lerp(stops[k], stops[k + 1], Mathf.InverseLerp(at[k], at[k + 1], t));
                        // the 0.5em edge, measured in from the ellipse's own edge
                        float inside = (1f - e) * Mathf.Min(rx, ry);
                        if (inside <= bor) c = Hex(0x22192a);
                    }
                    // :before, inset -20% 0 39%: an ellipse from 39% of the height above the box's bottom up to 20%
                    // of the height above its top
                    float by0 = 0.39f * h, by1 = 1.2f * h;
                    float bcy = (by0 + by1) / 2f, bry = (by1 - by0) / 2f, brx = rx;
                    float be = Mathf.Sqrt(Mathf.Pow((x - cx) / brx, 2f) + Mathf.Pow((y - bcy) / bry, 2f));
                    if (be <= 1f)
                    {
                        if (be <= 0.44f) c = Hex(0x16121c);
                        else if (be <= 0.49f) c = Hex(0x7d828e);
                        else if (be <= 0.63f) c = Hex(0x333445);
                        else if (be <= 0.68f) c = Hex(0x1c1521);
                        else c = Hex(0x16121c);
                    }
                    buf[j * px + i] = c;
                }
            }
            tex.SetPixels32(buf);
            tex.filterMode = FilterMode.Bilinear;
            tex.Apply(false, false);
            _burnerSprite = Sprite.Create(tex, new Rect(0f, 0f, px, py), new Vector2(0.5f, 0.5f), 100f);
            return _burnerSprite;
        }

        static Sprite CounterSprite()
        {
            if (_counterSprite != null) return _counterSprite;
            // `.playing .table` in the web's stylesheet paints, in order:
            //   repeating-linear-gradient(0deg, #ffeac507 0 1px, #36190c08 1px 2px, transparent 2px 5px)
            //   linear-gradient(98deg, #52493f 0%, #ab9679 18%, #736e63 27%, #aaa292 45%, #77746d 62%,
            //                   #afa794 80%, #514e48 100%)
            // then box-shadow: inset 0 2em 2em #39160666, inset 0 0 0 .9em #135338. 98deg is measured from "to top",
            // so the colour bands lean 8 degrees off vertical; a flat horizontal ramp misses that lean, the 1px
            // hairlines every 5, the dark wash under the top edge and the 0.9em inner border.
            var stops = new[] { Hex(0x52493f), Hex(0xab9679), Hex(0x736e63), Hex(0xaaa292), Hex(0x77746d), Hex(0xafa794), Hex(0x514e48) };
            var at = new[] { 0f, 0.18f, 0.27f, 0.45f, 0.62f, 0.80f, 1f };
            const float W = 844f, H = 193f;
            const int w = 422, h = 97;                     // 0.5 px per design unit, bilinear on the way up
            float ang = 98f * Mathf.Deg2Rad;
            float dx = Mathf.Sin(ang), dy = -Mathf.Cos(ang);      // y runs down the table
            float len = Mathf.Abs(W * dx) + Mathf.Abs(H * dy);
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color32[w * h];
            for (int j = 0; j < h; j++)
            {
                float y = (j + 0.5f) / h * H;
                for (int i = 0; i < w; i++)
                {
                    float x = (i + 0.5f) / w * W;
                    float t = 0.5f + ((x - W * 0.5f) * dx + (y - H * 0.5f) * dy) / len;
                    t = Mathf.Clamp01(t);
                    int k = 0;
                    while (k < at.Length - 2 && t > at[k + 1]) k++;
                    Color c = Color.Lerp(stops[k], stops[k + 1], Mathf.InverseLerp(at[k], at[k + 1], t));
                    // the 1px hairlines every 5, measured in design units
                    float m = y % 5f;
                    if (m < 1f) c = Color.Lerp(c, new Color(1f, 0.918f, 0.773f), 7f / 255f);
                    else if (m < 2f) c = Color.Lerp(c, new Color(0.212f, 0.098f, 0.047f), 8f / 255f);
                    // inset 0 2em 2em #39160666: darkest at the top edge, gone by about 2em
                    float top = Mathf.Clamp01(1f - y / 15.6f);
                    if (top > 0f) c = Color.Lerp(c, new Color(0.224f, 0.086f, 0.024f), 0.4f * top * top);
                    // inset 0 0 0 .9em #135338
                    float edge = Mathf.Min(Mathf.Min(x, W - x), Mathf.Min(y, H - y));
                    if (edge < 3.51f) c = Hex(0x135338);
                    px[j * w + i] = c;
                }
            }
            tex.SetPixels32(px);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.Apply(false, false);
            _counterSprite = Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 100f);
            return _counterSprite;
        }

        /// <summary>
        /// i.pin: the cyan marker the web puts on the selected plate, a 26.83 by 16.27 box clipped to
        /// polygon(0 0, 100% 0, 50% 100%), solid #02dfff, so a plain downward triangle.
        /// </summary>
        static Sprite PinSprite()
        {
            if (_pinSprite != null) return _pinSprite;
            const float s = 4f, m = 2f;
            int px = Mathf.RoundToInt((PinW + 2f * m) * s), py = Mathf.RoundToInt((PinH + 2f * m) * s);
            var tex = new Texture2D(px, py, TextureFormat.RGBA32, false);
            var buf = new Color32[px * py];
            Color32 cyan = PinColour;
            for (int j = 0; j < py; j++)
            {
                float y = (py - j - 0.5f) / s - m;          // 0 at the triangle's top edge, PinH at its point
                for (int i = 0; i < px; i++)
                {
                    float x = (i + 0.5f) / s - m;
                    float half = PinW * 0.5f * (1f - Mathf.Clamp01(y / PinH));
                    buf[j * px + i] = (y >= 0f && y <= PinH && Mathf.Abs(x - PinW * 0.5f) <= half) ? cyan : new Color32(0, 0, 0, 0);
                }
            }
            tex.SetPixels32(buf);
            tex.filterMode = FilterMode.Bilinear;
            tex.Apply(false, false);
            _pinSprite = Sprite.Create(tex, new Rect(0f, 0f, px, py), new Vector2(0.5f, 0.5f), s);
            return _pinSprite;
        }

        static Sprite _pinSprite;

        static Sprite RingSprite() => RingSpriteFor(RingColour, new Color32(0x05, 0x50, 0x92, 255),
            new Color32(0xff, 0xe1, 0x46, 255), ref _ringSprite);

        /// <summary>The same ring in the ready-to-serve green, so a matched plate reads as ready in the colour the
        /// tick used before Ahmed asked for it to go.</summary>
        static Sprite GreenRingSprite() => RingSpriteFor(ServeGreen, ServeGreenDark, ServeGreenGlow, ref _ringGreenSprite);

        static Sprite RingSpriteFor(Color32 band, Color32 shade, Color32 glowColour, ref Sprite cache)
        {
            if (cache != null) return cache;
            float ax = RingAx, ay = RingAy, cyan = RingCyan, blue = RingBlue, edge = RingGlowEdge;
            // 4 px per design unit, and every band edge covered rather than switched on. It used to be
            // generated at 2 px per unit with a hard on/off alpha and then drawn at 3.11 px per unit on the
            // phone, so its edge was a 1.55x upscale of a staircase. Band widths and colours are unchanged.
            int w = Mathf.RoundToInt((ax + edge) * 8f), h = Mathf.RoundToInt((ay + edge) * 8f);
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color32[w * h];
            float du = 2f * (ax + edge) / w;          // design units per texel
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float u = ((x + 0.5f) / w * 2f - 1f) * (ax + edge);
                    float v = ((y + 0.5f) / h * 2f - 1f) * (ay + edge);
                    // how far the ellipse has to grow to reach this pixel: a box-shadow's spread grows the whole
                    // shape by a constant, so the bands keep their width at the top and bottom. Normalising the
                    // radius instead (dividing by ax) thins them to half at the ends, which is what made our cyan
                    // band read as thinner than the web's and the dark blue band disappear.
                    float d = EllipseGrow(u, v, ax, ay);
                    // coverage of each edge: 1 well inside it, 0 well outside, 0.5 exactly on it
                    float inner = Mathf.Clamp01(0.5f + d / du);
                    float cCyan = Mathf.Clamp01(0.5f + (cyan - d) / du);
                    float cBlue = Mathf.Clamp01(0.5f + (blue - d) / du);
                    // The halo is a blurred shadow, not a linear fade. A linear ramp from the blue's edge was about
                    // twice as strong as the web's at five units out and still visible at ten, where the web's has
                    // already gone; the Gaussian is what the web actually draws.
                    // Sampled outward from the ring's outer edge on the web's own frame, at the selected plate's
                    // left edge: the halo adds +40 red, +30 green and takes 13 blue two units out, +18/+12/-8 at
                    // four, and is gone by eight. That is a tighter, warmer and dimmer glow than the #fff98a at
                    // a 3.9 sigma we carried, which peaked at +57/+60/+20 and was still visible at eleven.
                    float glowA = RingGlowStrength * 0.5f * (1f + Erf((RingGlowSpread - d) / (RingGlowSigma * 1.41421356f)));
                    Color c = new Color(0f, 0f, 0f, 0f);
                    // outermost first, the way the web's box-shadow layers them: the glow, the dark blue over it,
                    // then the cyan band on top. Only the edges are softened; the colours are the web's.
                    // times the plate's own edge coverage: the shadow is painted behind the element, so it must
                    // not flood the plate's inside, which is transparent in this sprite
                    Over(ref c, glowColour, glowA * inner);
                    Over(ref c, shade, Mathf.Min(cBlue, 1f - cCyan));
                    Over(ref c, band, Mathf.Min(cCyan, inner));
                    px[y * w + x] = c;
                }
            }
            tex.SetPixels32(px);
            tex.filterMode = FilterMode.Bilinear;
            tex.Apply(false, false);
            cache = Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 100f);
            return cache;
        }

        /// <summary>Error function, Abramowitz and Stegun 7.1.26: good to about 1e-7, which is plenty for a shadow.</summary>
        static float Erf(float x)
        {
            float sign = x < 0f ? -1f : 1f;
            x = Mathf.Abs(x);
            float t = 1f / (1f + 0.3275911f * x);
            float y = 1f - (((((1.061405429f * t - 1.453152027f) * t) + 1.421413741f) * t - 0.284496736f) * t
                + 0.254829592f) * t * Mathf.Exp(-x * x);
            return sign * y;
        }

        /// <summary>Source-over one colour onto another in floats, so a partly covered edge keeps its colour.</summary>
        static void Over(ref Color dst, Color src, float a)
        {
            if (a <= 0f) return;
            float da = dst.a;
            float outA = a + da * (1f - a);
            if (outA <= 0.0001f) { dst = new Color(0f, 0f, 0f, 0f); return; }
            dst = new Color(
                (src.r * a + dst.r * da * (1f - a)) / outA,
                (src.g * a + dst.g * da * (1f - a)) / outA,
                (src.b * a + dst.b * da * (1f - a)) / outA,
                outA);
        }

        /// <summary>How far the ellipse with semi-axes ax, ay must grow to pass through (u, v). 0 on the edge.</summary>
        static float EllipseGrow(float u, float v, float ax, float ay)
        {
            // the SMALLEST growth that reaches the pixel: inside(m) is true for every m above it, so the search
            // closes downward onto the boundary. Searching the other way returns the largest ellipse that contains
            // the point, which is unbounded, and the whole ring came out past the glow and vanished.
            float lo = -Mathf.Min(ax, ay) + 0.02f, hi = 120f;
            for (int i = 0; i < 30; i++)
            {
                float m = (lo + hi) * 0.5f;
                float a = ax + m, b = ay + m;
                if (a <= 0.02f || b <= 0.02f) { lo = m; continue; }
                if (u * u / (a * a) + v * v / (b * b) <= 1f) hi = m; else lo = m;
            }
            return hi;
        }


        float _cheerUntil = -1f;
        string _pose = "";

        /// <summary>Puts one of the hero's poses on the cart, feet on the same line (bottom centre at x 760, y 300+).</summary>
        // where the cap sits in each pose's picture (fractions of the picture: cap centre x, cap top y from the top, cap width).
        // The poses are drawn at different sizes, so every pose is scaled to the same cap width and its cap is put
        // where the pointing pose has it: the head stays put and only the arms and body change.
        static readonly Dictionary<string, Vector3> CapOf = new Dictionary<string, Vector3>
        {
            { "point", new Vector3(144.5f / 388f, 15f / 500f, 159f / 388f) },
            { "cheer", new Vector3(238.5f / 476f, 15f / 704f, 167f / 476f) },
            { "stand", new Vector3(216.5f / 438f, 18f / 952f, 227f / 438f) },
        };

        /// <summary>How tall the pointing pose stands, cap to the cut at the hips, in design units.</summary>
        const float CookTall = 262f;

        void CookPose(string pose)
        {
            // Batch 1b gap, named rather than faked: the web screen has one host picture (host.webp) and the port has
            // no cheer / upset poses in that art yet, so the pose swap stays off until they exist.
            if (true) return;
            if (_pose == pose) return;
            _pose = pose;
            // The old pose art was never in the repository (Git LFS pointers only), so every CookSprite load came back
            // null and the host was invisible. The web's own host picture is the fallback, which is also the right
            // picture: the web draws him from host.webp.
            _cook.sprite = Art(Extras.CookSprite(pose)) ?? Art("Characters/AmIbrahim/am_ibrahim_" + pose) ?? Art("Web/host");
            if (_cook.sprite == null) return;
            // the pointing pose stands on the player's side of the worktop at the cart's right edge, nearest the player:
            // nothing covers him, and the bottom of the screen cuts the picture at the hips
            var basePoint = Art("Characters/AmIbrahim/am_ibrahim_point");
            var pb = basePoint.bounds;
            float k0 = CookTall / (pb.size.y / U);
            var c0 = CapOf["point"];
            float bottomY = H + 3f;
            float cx = W + 24f - pb.size.x / U * k0 / 2f;
            Vector3 pos0 = D(cx, bottomY) - new Vector3(-pb.center.x * k0, (pb.center.y - pb.extents.y) * k0, 0f);
            // the cap of the pointing pose, in the play root's space (x is mirrored: he faces the customers)
            Vector3 cap = pos0 + new Vector3(-(pb.min.x + c0.x * pb.size.x) * k0, (pb.max.y - c0.y * pb.size.y) * k0, 0f);
            float capW = c0.z * pb.size.x * k0;

            var b = _cook.sprite.bounds;
            var cp = CapOf.TryGetValue(pose, out var v) ? v : c0;
            float k = capW / (cp.z * b.size.x);
            _cook.transform.localScale = new Vector3(-k, k, 1f);
            _cook.transform.localPosition = cap - new Vector3(-(b.min.x + cp.x * b.size.x) * k, (b.max.y - cp.y * b.size.y) * k, 0f);
            _cookHome = _cook.transform.localPosition;
            _cookScale = _cook.transform.localScale;
        }

        Vector3 _cookHome, _cookScale;
        float _upsetUntil = -1f;
        float _lean, _leanT = 99f, _leanHop;

        /// <summary>
        /// He follows the player's hands: a quick lean toward whatever was tapped (further for things far down the
        /// worktop, and forward-down for the plates in front of him), with a small hop, then he settles back.
        /// </summary>
        void CookLean(float x, float y)
        {
            if (_cook == null || _upsetUntil > Time.time) return;
            float reach = Mathf.Clamp01((720f - x) / 600f);            // 0 near him, 1 at the far end of the cart
            float low = y > 300f ? 1f : 0f;                              // the plates and board on the front ledge
            _lean = 3f + 6f * reach + 3f * low;                          // degrees, toward the customers' side
            _leanHop = 0.012f + 0.01f * reach;
            _leanT = 0f;
            if (_cheerUntil < 0f) CookPose("point");
        }

        /// <summary>Idle life for the hero: slow breathing, and a head shake while he is upset.</summary>
        void TickCook()
        {
            if (_cook == null) return;
            float t = Time.time;
            _cook.transform.localScale = new Vector3(_cookScale.x, _cookScale.y * (1f + 0.012f * Mathf.Sin(t * 2.3f)), 1f);
            float shake = _upsetUntil > t ? Mathf.Sin(t * 38f) * 0.025f * Mathf.Clamp01((_upsetUntil - t) / 0.5f) : 0f;
            // lean: snaps out in 0.08 s, eases back over 0.45 s
            _leanT += Time.deltaTime;
            float k = _leanT < 0.08f ? _leanT / 0.08f : Mathf.Clamp01(1f - (_leanT - 0.08f) / 0.45f);
            k = k * k * (3f - 2f * k);
            _cook.transform.localRotation = Quaternion.Euler(0f, 0f, _lean * k);
            _cook.transform.localPosition = _cookHome + new Vector3(shake - 0.02f * k * _lean / 9f, _leanHop * Mathf.Sin(Mathf.Clamp01(_leanT / 0.3f) * Mathf.PI), 0f);
            if (_upsetUntil > 0f && t > _upsetUntil) { _upsetUntil = -1f; if (_cheerUntil < 0f) CookPose("point"); }
        }

        /// <summary>A customer walked off or a pot burnt: he drops his pointing hand and shakes his head.</summary>
        void Upset()
        {
            _cheerUntil = -1f;
            CookPose("stand");
            _upsetUntil = Time.time + 1.1f;
        }

        void Cheer()
        {
            CookPose("cheer");
            _cheerUntil = Time.time + 0.9f;
            Fx.Pop(_cook.transform, 0.05f, 0.3f);
        }

        SpriteRenderer[] _steam, _foulSlots, _teaSlots, _flames;
        SpriteRenderer _lid;
        float TeaX => _def.n >= 19 ? 773.47f : 753.51f;
        float TeaY => _def.n >= 19 ? 270.15f : 266.82f;
        float TeaHeight => _def.n >= 19 ? 84.84f : 89.09f;

        static readonly AnimationCurve LidAngle = new AnimationCurve(new Keyframe(0, 0), new Keyframe(.19f, 7),
            new Keyframe(.32f, 1), new Keyframe(.5f, 0), new Keyframe(.72f, -8), new Keyframe(.88f, -2), new Keyframe(1, 0));
        void AnimateKettle()
        {
            if (_reserveKettle != null)
                _reserveKettle.transform.localRotation = Quaternion.Euler(0, 0,
                    _reserve.Remaining > 0f ? Mathf.Sin(_clock * 23f) * 5f : 0f);
            if (_heat > 0)
            {
                for (int i = 0; i < _flames.Length; i++)
                {
                    float flicker = Mathf.Sin(_clock * 22 + i * 3.1f);
                    Stretch(_flames[i], TeaX + (i - 2) * 10.7f, 309 + flicker, 22, 22 + 3 * flicker);
                }
            }
            if (_cups <= 0) return;
            float angle = LidAngle.Evaluate(Mathf.Repeat(_clock / .62f, 1));
            var rot = Quaternion.Euler(0, 0, angle);
            var pivot = new Vector3(.057f, -.01f, 0) * (TeaHeight * U);
            _lid.transform.localRotation = rot;
            _lid.transform.localPosition = D(TeaX - angle * .15f, TeaY - Mathf.Abs(angle) * .38f) + pivot - rot * pivot;
        }
        float _steamTime;
        static Sprite _wisp;

        static Sprite SteamSprite()
        {
            if (_wisp != null) return _wisp;
            const int w = 48, h = 128;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < h; y++)
            {
                float t = y / (h - 1f);
                float centre = 24 + 9 * Mathf.Sin(t * 7);
                for (int x = 0; x < w; x++)
                {
                    float d = (x - centre) / (4 + 6 * t);
                    tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Exp(-d * d) * Mathf.Sin(t * Mathf.PI)));
                }
            }
            tex.Apply(false, true);
            return _wisp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(.5f, 0), 4);
        }

        void Steam(float dt)
        {
            _steamTime = Mathf.Repeat(_steamTime + dt, 1.8f);
            for (int i = 0; i < _steam.Length; i++)
            {
                bool tea = i >= 3;
                var sr = _steam[i];
                sr.enabled = tea ? _cups > 0 : _beans > 0;
                if (!sr.enabled) continue;
                int k = i % 3;
                float t = Mathf.Repeat(_steamTime / 1.8f + k / 3f, 1);
                float x = tea ? TeaX + (k == 0 ? -36 : k == 1 ? -13 : 25) : FoulCx + (k - 1) * 13;
                float y = tea ? TeaY + (k == 0 ? 0 : -6) : 239;
                sr.transform.localPosition = D(x + Mathf.Sin(t * 6.283f) * 2, y - t * 12);
                sr.transform.localScale = new Vector3(k == 1 ? -U : U, U * (.65f + t * .55f), 1);
                sr.color = new Color(1, .98f, .94f, .85f * Mathf.Sin(t * Mathf.PI));
            }
        }

        Bar _foulBar, _teaBar;
        int _beans, _cups;
        float _refill, _heat;

        SpriteRenderer[] Slots(int capacity)
        {
            var slots = new SpriteRenderer[capacity];
            for (int i = 0; i < capacity; i++)
                slots[i] = Spr(_kit, null, OStationTop - 1);
            return slots;
        }

        static void ShowSlots(SpriteRenderer[] slots, float x, float y, int capacity, int left)
        {
            for (int i = 0; i < slots.Length; i++)
            {
                var sr = slots[i];
                sr.enabled = i < capacity;
                if (!sr.enabled) continue;
                sr.sprite = RoundedSprite(8, 8, 4, Hex(i < left ? 0xfffbb0 : 0x361806),
                    Hex(i < left ? 0xffae05 : 0x885b3b), null, 0, Hex(0x552410), 1);
                sr.transform.localPosition = D(x + (i - (capacity - 1) * .5f) * 10f - 4f, y);
                sr.transform.localScale = new Vector3(U, U, 1);
            }
        }

        Cooker MakeCooker(string name, string art, int fill)
        {
            var c = new Cooker { name = name, fill = fill, slots = Slots(4) };
            c.pot = Spr(_kit, art, OStation);
            c.overlay = Spr(_kit, null, OStation + 1);
            if (fill == Fill.Egg)
                c.shells = new[] { Spr(_kit, "Web/rawEgg", OStation + 1), Spr(_kit, "Web/rawEgg", OStation + 1) };
            c.bar = MakeBar(_kit, 0, 269f, 50f, 5f, OStationTop);
            AddHit(Layer.Play, c.pot, () => TapCooker(c), () => c.unlocked);
            return c;
        }

        void AddStation(string sprite, float x, float bottom, float scale, Func<bool> unlocked, Action tap, Func<Item, Item> next = null)
        {
            var s = new Station { sprite = sprite, unlocked = unlocked, tap = tap, next = next };
            s.sr = Box(_kit, sprite, x, bottom, scale, OStation);
            // the web shows a station only when the day can ask for it; an unlock rule that throws must not take the
            // whole build down, so it is asked safely and a station with no rule stays hidden
            bool open = false;
            try { open = s.unlocked != null && s.unlocked(); } catch (Exception e) { Debug.LogException(e); }
            s.sr.gameObject.SetActive(open);
            AddHit(Layer.Play, s.sr, () => s.tap(), () => s.unlocked(), 0, -8f * scale);
            _stations.Add(s);
        }

        sealed class Tray
        {
            public Topping topping;
            public SpriteRenderer art, tag;
            public SpriteRenderer[] slots;
            public Bar bar;
            public string label;
            public float x, timer;
            public int left;
            public bool open;
        }
        Tray _tomato, _lettuce;

        Tray BuildTray(Topping topping, string art, string label)
        {
            var tray = new Tray { topping = topping, label = "Web/" + label, slots = Slots(5),
                art = Spr(_kit, "Web/" + art, OStation), tag = Spr(_kit, "Web/" + label, OStationTop),
                bar = MakeBar(_kit, 0, 277, 46, 5, OStationTop) };
            AddHit(Layer.Play, tray.art, () => TapTray(tray), () => tray.open, 0, 2);
            return tray;
        }

        void ResetTray(Tray tray, bool open, float x)
        {
            tray.open = open;
            tray.x = x;
            tray.timer = 0;
            tray.left = Upgrades.GreensCapacity;
            tray.art.gameObject.SetActive(open);
            tray.tag.gameObject.SetActive(open);
            Fit(tray.art, x, 301.17f, 77.32f, 71.59f);
            tray.bar.track.transform.localPosition = D(x - 24, 279.5f);
            tray.bar.fill.transform.localPosition = D(x - 23, 279.5f);
            RefreshTray(tray);
        }

        void RefreshTray(Tray tray)
        {
            tray.bar.Show(tray.open && tray.timer > 0);
            ShowSlots(tray.slots, tray.x, 320, tray.open ? Upgrades.GreensCapacity : 0, tray.left);
            if (!tray.open) return;
            tray.art.color = tray.left == 0 ? new Color(.56f, .56f, .56f, .65f) : Color.white;
            tray.tag.sprite = Art(tray.timer > 0 ? "Text/tag_loading" : tray.left == 0 ? "Text/tag_refill" : tray.label);
            Center(tray.tag, tray.x, 338.72f, 25);
        }

        void TapTray(Tray tray)
        {
            if (!tray.open || tray.timer > 0) return;
            if (tray.left == 0)
            {
                tray.timer = Upgrades.GreensRefillTime;
                tray.bar.Set(0, Teal);
                RefreshTray(tray);
                Sound.Play("cut", .47f, 0f);
                return;
            }
            // A tap on the tray acts on the selected plate, and when that plate already carries this green, or
            // cannot take it, the selection moves on to the next plate that can and does not, as Ahmed asked.
            var p = PlateFor(q => q.content != null && WithTopping(q.content, tray.topping) != null,
                q => q.content != null && (q.content.top & tray.topping) != 0);
            if (p == null) { Refuse(tray.art); return; }
            p.content.Dress(tray.topping);
            tray.left--;
            RefreshTray(tray);
            Sound.Play(tray.topping == Topping.Lettuce ? "leaf" : "slice", .47f, 0f);
            Changed(p);
        }

        void TickTray(Tray tray, float dt)
        {
            if (tray.timer <= 0) return;
            tray.timer = Mathf.Max(0, tray.timer - dt);
            tray.bar.Set(1 - tray.timer / Upgrades.GreensRefillTime, Teal);
            if (tray.timer == 0) { tray.left = Upgrades.GreensCapacity; RefreshTray(tray); Sound.Play("place"); }
        }

        void ResetKitchen()
        {
            Upgrades.CompleteAll();
            if (_cartBand != null)
            {
                int finish = Weekly.Finish;
                _cartBand.sprite = Art(finish == 0 ? "Web/cart-front" : "Web/cart-finish-" + finish);
                Center(_cartBand, W / 2f, H - CartBandH / 2f, CartBandH);
                _cartFringe.gameObject.SetActive(finish > 0);
                if (finish > 0)
                {
                    _cartFringe.sprite = Art("Web/cart-fringe-" + finish);
                    Stretch(_cartFringe, W / 2f, 16f, W, 32f);
                }
                _cartLampLeft.gameObject.SetActive(finish >= 2);
                _cartLampRight.gameObject.SetActive(finish >= 2);
            }
            foreach (var c in new[] { _boil, _taameya, _fries })
            {
                c.state = CookState.Idle; c.t = 0f; c.inPot = 0;
            }
            _boil.batch = Upgrades.BoilBatch;
            _taameya.cookTime = Upgrades.TaameyaTime(4.2f); _taameya.batch = Upgrades.TaameyaHold;
            _fries.batch = Upgrades.FriesBatch;
            // The web's own cook and burn numbers (src/equipment.ts and src/game.ts): fries 3.5 s, egg and falafel
            // 4.2 s at rank 0, and cooked food waits 15 s before it burns, or 21 s from day 4 on.
            _fries.cookTime = Upgrades.FriesTime;
            _boil.cookTime = Upgrades.BoilTime;
            _boil.burnTime = 0f;
            _taameya.burnTime = Upgrades.BurnTime(_def.n, Upgrades.Level("up_falafel"));
            _fries.burnTime = Upgrades.BurnTime(_def.n, Upgrades.Level("up_fpan"));
            _boil.unlocked = _def.eggs;
            _taameya.unlocked = _def.taameya;
            _fries.unlocked = _def.fries;
            // a station is drawn only when the day can ask for it, as the web does: day 1 shows the pot, the bread,
            // the plates and the kettle, and the rest arrive with the menu
            foreach (var s in _stations) if (s.sr != null) s.sr.gameObject.SetActive(s.unlocked());
            // the web draws the tea kettle on every day (main.ts renders station('tea', 'kettle') unconditionally),
            // whether or not the day's menu asks for tea, so it is not gated here either
            if (_kettle != null) _kettle.gameObject.SetActive(true);
            // a tag is only there when its station is: the fries and the tea arrive with the menu
            if (_tagFoul != null) _tagFoul.gameObject.SetActive(true);
            if (_tagBread != null) _tagBread.gameObject.SetActive(true);
            if (_tagFries != null) _tagFries.gameObject.SetActive(_def.fries);
            if (_tagTea != null) _tagTea.gameObject.SetActive(true);
            if (_cheese != null) _cheese.gameObject.SetActive(_def.cheese);
            _beans = Upgrades.FoulCapacity; _cups = 0; _heat = _refill = 0;
            _reserve = new ReserveKettle();
            bool hasFeature = _def.featured != null;
            _feature.gameObject.SetActive(hasFeature);
            _featureArt.gameObject.SetActive(hasFeature);
            _featureLabel.gameObject.SetActive(hasFeature);
            if (hasFeature)
            {
                _featureArt.sprite = Art("Special/" + _def.featured);
                _featureLabel.sprite = Art("Text/special_" + _def.featured);
                Fit(_featureArt, 635f, 367f, 48f, 31f);
                Fit(_featureLabel, 722f, 367f, 135f, 22f);
            }
            Steam(0);
            RefreshSupplies();
            int count = (_def.fries ? 1 : 0) + (_def.eggs ? 1 : 0) + (_def.taameya ? 1 : 0);
            bool tomato = _def.n >= 3, lettuce = _def.n >= 19;
            count += (tomato ? 1 : 0) + (lettuce ? 1 : 0);
            float pitch = count == 5 ? 82.53f : 515.8f / (count + 1);
            float StationX(int slot) => 494.63f + (slot - (count - 1) * .5f) * pitch;
            ResetTray(_tomato, tomato, StationX(count - (lettuce ? 2 : 1)));
            ResetTray(_lettuce, lettuce, StationX(count - 1));
            int index = 0;
            foreach (var c in new[] { _fries, _boil, _taameya })
            {
                if (!c.unlocked) continue;
                c.potX = StationX(index++);
                c.bar.track.transform.localPosition = D(c.potX - 26f, 271.5f);
                c.bar.fill.transform.localPosition = D(c.potX - 25f, 271.5f);

            }
            foreach (var s in _stations) s.sr.gameObject.SetActive(s.unlocked());
            _bin.gameObject.SetActive(false);
            int plates = Mathf.Min(_plates.Count, _def.plates + (_expanded ? 1 : 0));
            bool expanded = plates > 3;
            for (int i = 0; i < _plates.Count; i++)
            {
                var plate = _plates[i];
                plate.x = expanded ? ExpandedPlateX[i] : i >= PlateX.Length ? ExpandedPlateX[i]
                    : _def.tahini ? 248.55f + 148.12f * i : PlateX[i];
                Stretch(plate.plate, plate.x, PlateCy, expanded ? 105.8f : _def.tahini ? 136.72f : PlateBoxW, PlateBoxH);
                _plates[i].open = i < plates;
                _plates[i].content = null;
                _plates[i].plate.gameObject.SetActive(i < plates);
            }
            _selected = 0;
            RefreshKitchen();
        }

        void RefreshKitchen()
        {
            foreach (var c in new[] { _boil, _taameya, _fries }) RefreshCooker(c);
            UpdateMatches();
            UpdateGlows();
            for (int i = 0; i < _plates.Count; i++)
            {
                var p = _plates[i];
                if (p.matched && !p.wasMatched) { Fx.Pop(p.plate.transform, 0.1f, 0.3f); Sound.Play("tap", 0.4f); }
                p.wasMatched = p.matched;

                // The web has one plate picture. Selection is the cyan ring drawn behind it (.plate.selected:after)
                // and a match is a glow on the same picture (.plate.matched > img), never a different plate. The
                // port swapped in four prep_plate_* pictures here, which also threw away the web's plate that
                // BuildKitchen had just sized and placed: every frame it was replaced by a picture with its own
                // bounds, which is why the plate sat 58 design units right of its ring however the placement was
                // fixed. The plate picture now stays put, and the locked and matched looks are reported as a gap.
                p.plate.sprite = Art("Web/plate");
                var it = p.content;
                p.food.gameObject.SetActive(it != null);
                if (it == null) continue;
                p.food.sprite = it.kind == Kind.Half ? Art(it.HalfSprite())
                    : it.kind == Kind.Special ? Art(it.OrderSprite()) : Art(it.DishSprite("food"));
                // A missing asset must not interrupt input, selection, or the rest of the kitchen update.
                // Art() already logs the missing resource once through its cache.
                if (p.food.sprite == null)
                {
                    p.food.gameObject.SetActive(false);
                    continue;
                }
                // the web's div.food is a fixed box over the plate and its picture is fitted inside it
                var fb = p.food.sprite.bounds.size;
                float fk = Mathf.Min((_expanded ? 83f : FoodBoxW) / (fb.x / U), FoodBoxH / (fb.y / U));
                p.food.transform.localScale = Vector3.one * fk;
                p.food.transform.localPosition = D(p.x, FoodCy);
            }
            // the web's cyan ring sits on the selected plate only
            if (_ring != null)
            {
                var ringOn = Selected;
                bool showRing = ringOn != null && ringOn.open;
                // A plate that is ready for a waiting customer is highlighted in the serve green instead of the
                // selection yellow; a plate that is merely selected keeps the yellow ring and the arrow.
                bool serveGreen = showRing && ringOn.matched;
                _ring.gameObject.SetActive(showRing && !serveGreen);
                if (_ringGreen != null) _ringGreen.gameObject.SetActive(serveGreen);
                var liveRing = serveGreen ? _ringGreen : _ring;
                if (_pin != null) _pin.gameObject.SetActive(showRing);
                if (showRing && liveRing != null)
                {
                    Center(liveRing, ringOn.x, PlateCy, 2f * (RingAy + RingGlowEdge));
                    if (_expanded)
                    {
                        var size = liveRing.transform.localScale;
                        size.x *= 105.8f / PlateBoxW;
                        liveRing.transform.localScale = size;
                    }
                    _pin.gameObject.SetActive(true);
                    // the arrow's own bob, on its own transform: the plate, the ring and the food never move
                    float bob = PinBob * (0.5f + 0.5f * Mathf.Cos(2f * Mathf.PI * Time.time / PinLoop));
                    if (_pinTop) bob = PinBob;
                    Center(_pin, ringOn.x, PinCy - bob, PinH + 4f);
                    if (Time.time < 1.5f)
                        Debug.Log("[Maeda] ring: plate " + ringOn.x + " bounds " + liveRing.bounds
                            + " plate bounds " + ringOn.plate.bounds + " ring scale " + liveRing.transform.localScale);
                }
            }
        }

        static bool IsPrefix(Item it, Item want)
        {
            if (it == null || want == null || it.kind != want.kind) return false;
            if (it.kind == Kind.Half) return (it.fills & ~want.fills) == 0 && (it.top & ~want.top) == 0
                && (it.fills == want.fills || it.top == Topping.None);
            if (it.kind == Kind.Dish) return it.dish == want.dish && (it.top == Topping.None || it.top == want.top) && it.eggs <= want.eggs;
            return false;
        }

        // Prefer the compatible plate that already has the most of the requested recipe, as the web coach does.
        internal static int HintProgress(Item item, Item want)
            => IsPrefix(item, want) ? Recipes.Steps(item).Count : -1;

        bool Wanted(Item after)
        {
            if (after == null) return false;
            foreach (var c in _slots)
            {
                if (c == null || c.leaving || c.x < c.targetX - 1f) continue;
                for (int i = 0; i < c.items.Count; i++)
                    if (!c.served[i] && IsPrefix(after, c.items[i])) return true;
            }
            return false;
        }

        // Validate the target before consuming stock. Null leaves both the pan and the plate intact.
        internal static bool CanAddFilling(Item cur, int fill)
        {
            if (cur == null || cur.kind != Kind.Half) return false;
            // Match the web's recipes: plain sandwiches, foul with fries, and foul with egg.
            // Egg goes on an empty plate or onto foul; it is not a standalone bread filling.
            if (cur.fills == 0) return fill == Fill.Foul || fill == Fill.Fries || fill == Fill.Taameya;
            // Mixed fillings must be assembled before toppings; the web only combines plain ful or plain fries.
            if (cur.top != Topping.None) return false;
            if (cur.fills == Fill.Foul && fill == Fill.Fries) return true;
            if (cur.fills == Fill.Fries && fill == Fill.Foul) return true;
            return cur.fills == Fill.Foul && fill == Fill.Egg;
        }

        internal static Item TakePortion(int fill, Item cur, bool eggDish, bool dishes, ref int left)
        {
            if (left <= 0) return null;
            Item next = null;
            if (cur == null)
            {
                if (fill == Fill.Egg && eggDish) next = Item.MakeDish(DishKind.Eggs, 1);
            }
            else if (CanAddFilling(cur, fill))
            {
                next = cur.Clone();
                next.fills |= fill;
            }
            if (next != null) left--;
            return next;
        }

        internal static bool CombinationRequested(Item current, int added, bool wantsMix, bool wantsFoulEgg)
        {
            if (current == null || current.kind != Kind.Half || current.fills == 0) return true;
            if ((current.fills == Fill.Foul && added == Fill.Fries) || (current.fills == Fill.Fries && added == Fill.Foul))
                return wantsMix;
            if (current.fills == Fill.Foul && added == Fill.Egg) return wantsFoulEgg;
            return true;
        }

        bool WaitingForFilling(int fills)
        {
            foreach (var customer in _slots)
            {
                if (customer == null || customer.leaving) continue;
                for (int i = 0; i < customer.items.Count; i++)
                    if (!customer.served[i] && customer.items[i].kind == Kind.Half && customer.items[i].fills == fills) return true;
            }
            return false;
        }

        void UpdateGlows()
        {
            // The web marks nothing: a station is either there for the day or not drawn at all. The old Unity glow,
            // which highlighted whatever could take the held item, had no web counterpart and is gone.
        }

        void RefreshCooker(Cooker c)
        {
            c.pot.gameObject.SetActive(c.unlocked);
            bool stocked = c.unlocked && (c.state == CookState.Ready || c.state == CookState.Cooking);
            ShowSlots(c.slots, c.potX, 321f, stocked ? c.batch : 0, c.inPot);
            c.tag.gameObject.SetActive(c.unlocked);
            c.overlay.enabled = false;
            if (c.shells != null)
            {
                for (int i = 0; i < c.shells.Length; i++)
                {
                    var shell = c.shells[i];
                    shell.enabled = c.unlocked && c.state == CookState.Idle && i < c.batch - 2;
                    if (shell.enabled)
                        Stretch(shell, c.potX + (94.5f - i * 44 - 120) * StationArtW / 240,
                            StationBottom - (34 + i * 13) * StationArtH / 240, 69 * StationArtW / 240, 78 * StationArtH / 240);
                }
            }
            if (!c.unlocked) { c.bar.Show(false); return; }
            string key = c == _boil ? "egg" : c == _fries ? "fries" : "falafel";
            string suffix = c.state == CookState.Idle ? "idle" : c.state == CookState.Cooking ? "cooking"
                : c == _boil ? "ready" : c == _fries && c.inPot >= 2 ? "two" : "one";
            string tag = c.state == CookState.Burnt ? "clean" : c.state == CookState.Cooking
                ? (c == _boil ? "boiling" : "frying") : key;
            c.tag.sprite = Art("Text/tag_" + tag);
            Center(c.tag, c.potX, 338.72f, 26);
            c.pot.sprite = Art("Web/" + key + suffix);
            // Original SVG batch artwork, rasterized at 320px against the pan's 240-unit viewBox.
            if (stocked && c.inPot > 0 && (c != _fries || (c.inPot >= 3 && c.state == CookState.Ready)))
            {
                c.overlay.sprite = Art("Web/batch_" + key + (c.state == CookState.Ready ? "r" : "c") + c.inPot);
                c.overlay.enabled = c.overlay.sprite != null;
                Stretch(c.overlay, c.potX, StationBottom - StationArtH / 2, StationArtW, StationArtH);
            }
            c.pot.color = c.state == CookState.Burnt ? Hex(0x684537) : Color.white;
            Stretch(c.pot, c.potX, StationBottom - StationArtH / 2f, StationArtW, StationArtH);
            bool bar = c.state == CookState.Cooking || (c.state == CookState.Ready && c.burnTime > 0f);
            c.bar.Show(bar);
            if (c.state == CookState.Cooking) c.bar.Set(c.t / c.cookTime, c.name == "boil" ? Teal : Orange);
            else if (c.state == CookState.Ready && c.burnTime > 0f) c.bar.Set(1f - c.t / c.burnTime, Red);
        }

        /// <summary>
        /// The web uses one quiet sizzle for either frying pan, ducked while somebody speaks.
        /// </summary>
        internal static float FryLoopLevel(bool playing, bool friesCooking, bool falafelCooking, bool voice)
            => playing && (friesCooking || falafelCooking) ? (voice ? .065f : .22f) : 0f;
        internal static bool CrossesBurnWarning(float before, float after, float limit)
            => limit > 4f && before < limit - 4f && after >= limit - 4f && after < limit;

        void CookingSounds()
        {
            if (_boil == null) return;
            float level = FryLoopLevel(_mode == Mode.Playing,
                _fries.unlocked && _fries.state == CookState.Cooking,
                _taameya.unlocked && _taameya.state == CookState.Cooking, Sound.VoiceActive);
            Sound.Loop("cook_frying", "fry_loop", level);
        }

        void RefreshReserve()
        {
            bool visible = _expanded && _def.tea;
            _reserveBg.gameObject.SetActive(visible);
            _reserveKettle.gameObject.SetActive(visible);
            _reserveTag.gameObject.SetActive(visible);
            _reserveBar.Show(visible && _reserve.Remaining > 0f);
            if (!visible) return;
            _reserveBg.color = _reserve.Full ? Hex(0x8cffb0) : Color.white;
            _reserveTag.sprite = Art("Text/reserve_" + (_reserve.Full ? "full" : _reserve.Remaining > 0f ? "boiling" : "empty"));
            Fit(_reserveTag, 775f, 230f, 53f, 13f);
        }

        void TapReserve()
        {
            if (!_expanded || !_def.tea || !_reserve.Start(Upgrades.TeaTime)) { Kick(_reserveBg); return; }
            Sound.Play("boil", .7f);
            Fx.Pop(_reserveKettle.transform, .06f);
            RefreshReserve();
        }

        void RefreshSupplies()
        {
            if (_expanded && _reserve.Transfer(ref _cups, _heat, Upgrades.TeaBatch)) Sound.Play("ready", .6f);
            _tagFoul.sprite = Art("Text/tag_" + (_refill > 0 ? "loading" : _beans == 0 ? "refill" : "foul"));
            _tagTea.sprite = Art("Text/tag_" + (_heat > 0 ? "heating" : _cups > 0 ? "pour" : "tea"));
            Center(_tagFoul, FoulCx, 338.72f, 26);
            Center(_tagTea, TeaX, 338.72f, 26);
            bool full = _cups > 0;
            _kettle.sprite = Art(full ? "Web/kettle_bodyOnly" : "Web/kettle");
            Stretch(_kettle, TeaX, TeaY, TeaHeight * .95f, full ? TeaHeight : TeaHeight * .95f);
            Stretch(_burner, TeaX, _def.n >= 19 ? 317.9f : 316.93f, 64.06f, _def.n >= 19 ? 19.1f : 20.04f);
            _lid.enabled = full;
            Stretch(_lid, TeaX, TeaY, TeaHeight * .95f, TeaHeight);
            foreach (var flame in _flames) flame.enabled = _heat > 0;
            _teaBar.track.transform.localPosition = D(TeaX - 26, 307.5f);
            _teaBar.fill.transform.localPosition = D(TeaX - 25, 307.5f);
            AnimateKettle();
            ShowSlots(_foulSlots, FoulCx, 315.47f, Upgrades.FoulCapacity, _beans);
            ShowSlots(_teaSlots, TeaX, 318f, _cups > 0 ? Upgrades.TeaBatch : 0, _cups);
            _teaBar.Show(_heat > 0);
            _foulBar.Show(_refill > 0);
            _burner.color = _heat > 0 ? Hex(0xff9944) : Color.white;
            RefreshReserve();
        }

        void TickKitchen(float dt)
        {
            Steam(dt);
            AnimateKettle();
            if (_coaching) NextHint();
            TickTray(_tomato, CoachTimerRuns(_coaching, _coachWaitKey, "tomato") ? dt : 0f);
            TickTray(_lettuce, CoachTimerRuns(_coaching, _coachWaitKey, "lettuce") ? dt : 0f);
            if (!_coaching && _expanded && _reserve.Remaining > 0f)
            {
                bool ready = _reserve.Tick(dt);
                _reserveBar.Set(1f - _reserve.Remaining / Upgrades.TeaTime, Teal);
                if (ready) { RefreshSupplies(); Sound.Play("tap", .7f); }
            }
            if (_heat > 0 && CoachTimerRuns(_coaching, _coachWaitKey, "tea"))
            {
                _heat = Mathf.Max(0, _heat - dt);
                _teaBar.Set(1 - _heat / Upgrades.TeaTime, Teal);
                if (_heat == 0) { _cups = Upgrades.TeaBatch; RefreshSupplies(); Sound.Play("tap"); }
            }
            if (_refill > 0 && CoachTimerRuns(_coaching, _coachWaitKey, "foul"))
            {
                _refill = Mathf.Max(0, _refill - dt);
                _foulBar.Set(1 - _refill / Upgrades.FoulRefillTime, Orange);
                if (_refill == 0) { _beans = Upgrades.FoulCapacity; RefreshSupplies(); Sound.Play("place"); }
            }
            foreach (var c in new[] { _boil, _taameya, _fries })
            {
                if (!c.unlocked) continue;
                if (c.state == CookState.Cooking)
                {
                    string station = c == _boil ? "egg" : c == _taameya ? "falafel" : "fries";
                    if (CoachTimerRuns(_coaching, _coachWaitKey, station)) c.t += dt;
                    if (c.t >= c.cookTime) { c.state = CookState.Ready; c.t = 0f; Sound.Play("ready", 0.7f); }
                    c.fxT -= dt;
                    if (c.fxT <= 0f)
                    {
                        c.fxT = c.name == "boil" ? 0.35f : 0.45f;
                        var top = c.pot.bounds;
                        Fx.Puffs(_playRoot, new Vector3(top.center.x, top.max.y - 0.12f, 0f), c.name == "boil" ? new Color(1f, 1f, 1f, 0.55f) : new Color(1f, 0.95f, 0.8f, 0.35f), 1, 0.16f, 0.35f, 1.1f, OStationTop - 1, 0.1f);
                    }
                    RefreshCooker(c);
                }
                else if (c.state == CookState.Ready && c.burnTime <= 0f)
                {
                    c.pulse -= dt;
                    if (c.pulse <= 0f) c.pulse = 0.8f;
                }
                else if (c.state == CookState.Burnt)
                {
                    c.fxT -= dt;
                    if (c.fxT <= 0f)
                    {
                        c.fxT = 0.6f;
                        var top = c.pot.bounds;
                        Fx.Puffs(_playRoot, new Vector3(top.center.x, top.max.y - 0.15f, 0f), new Color(0.3f, 0.27f, 0.25f, 0.5f), 1, 0.2f, 0.45f, 1.3f, OStationTop - 1, 0.12f);
                    }
                }
                else if (c.state == CookState.Ready && c.burnTime > 0f)
                {
                    float before = c.t;
                    if (!_coaching) c.t += dt;
                    if (CrossesBurnWarning(before, c.t, c.burnTime)) Sound.Play("tick", .3f, 0f);
                    if (c.t >= c.burnTime)
                    {
                        _wasted += c.inPot;
                        c.state = CookState.Burnt; c.inPot = 0;
                        Sound.Play("burnt");
                        Haptics.Play(Haptics.Kind.Fail);
                        _burnt++;
                        _lastBurnFill = c.fill;
                        _streak = 0;
                        var burnLevel = _def;
                        Later(0.3f, () =>
                        {
                            if (_mode != Mode.Playing || _def != burnLevel || !Sound.BurnWarning()) return;
                            // The interrupted customer's mouth stops with their line.
                            ClearCustomerSpeech();
                        });
                        Upset();
                        var top = c.pot.bounds;
                        Fx.Puffs(_playRoot, new Vector3(top.center.x, top.max.y - 0.15f, 0f), new Color(0.25f, 0.22f, 0.2f, 0.7f), 6, 0.22f, 0.5f, 1.4f, OStationTop - 1, 0.15f);
                    }
                    c.pulse -= dt;
                    if (c.pulse <= 0f) c.pulse = c.burnTime > 0f && c.t > c.burnTime * 0.5f ? 0.35f : 0.8f;
                    RefreshCooker(c);
                }
            }
        }

        PrepPlate Selected => _selected >= 0 && _selected < _plates.Count && _plates[_selected].open ? _plates[_selected] : null;

        void Changed(PrepPlate p)
        {
            Haptics.Play(Haptics.Kind.Light);
            RefreshKitchen();
            if (p != null && p.food.gameObject.activeInHierarchy) WobbleOf(p.food).Pop();
        }

        void TapFoul()
        {
            if (_refill > 0) return;
            if (_beans == 0)
            {
                _refill = Upgrades.FoulRefillTime; _foulBar.Set(0, Orange); RefreshSupplies();
                Sound.Play("scoop");
                return;
            }
            // Ful behaves like every other item: the selected plate first, then the next plate that can take it and
            // does not already carry it; a foul bowl only when one is wanted and a plate is free.
            bool wantsMix = WaitingForFilling(Fill.Foul | Fill.Fries);
            var p = PlateFor(
                q => q.content != null && CanAddFilling(q.content, Fill.Foul)
                     && CombinationRequested(q.content, Fill.Foul, wantsMix, false),
                q => q.content != null && (q.content.fills & Fill.Foul) != 0);
            if (p != null)
            {
                p.content.fills |= Fill.Foul; _beans--; RefreshSupplies(); Sound.Play("splat_ahmed", SplatGain, 0f); Fx.Pop(_stations[_foulStation].sr.transform, 0.06f); Changed(p); return;
            }
            bool bowlRequested = OldestWanting(item => item.kind == Kind.Dish && item.dish == DishKind.Foul, out _) != null
                || Specials.Base(_def.featured) == "bowl";
            if (_def.dishes && bowlRequested)
            {
                var bowl = PlateFor(q => q.content == null,
                    q => q.content != null && q.content.kind == Kind.Dish && q.content.dish == DishKind.Foul);
                if (bowl != null)
                {
                    bowl.content = Item.MakeDish(DishKind.Foul); _beans--; RefreshSupplies(); Sound.Play("scoop"); Fx.Pop(_stations[_foulStation].sr.transform, 0.06f); Changed(bowl); return;
                }
            }
            Refuse(_stations[_foulStation].sr);
        }

        void PutDish(DishKind kind)
        {
            var p = _def.dishes ? PlateFor(q => q.content == null,
                q => q.content != null && q.content.kind == Kind.Dish && q.content.dish == kind) : null;
            if (p == null) { Refuse(Selected?.plate); return; }
            p.content = Item.MakeDish(kind); Sound.Play("place"); Changed(p);
        }

        void PutTopping(Topping top)
        {
            // Same rule as the trays: the selected plate first, then the next plate that can take this topping and
            // does not already carry it. A foul bowl takes zeit as its topping.
            var p = PlateFor(
                q => q.content != null && (WithTopping(q.content, top) != null
                    || (top == Topping.Zeit && q.content.kind == Kind.Dish && q.content.dish == DishKind.Foul
                        && q.content.top == Topping.None)),
                q => q.content != null && (q.content.top & top) != 0);
            if (p == null) { Refuse(Selected?.plate); return; }
            if (p.content.Dress(top))
            {
                Sound.Play(top == Topping.Tahini || top == Topping.Shatta ? "squeeze" : "scoop", .47f, 0f);
                Changed(p);
                return;
            }
            p.content.top = top; Sound.Play("scoop", 0.8f); Changed(p);
        }

        internal static Item WithTopping(Item item, Topping topping)
        {
            if (item == null) return null;
            var candidate = item.Clone();
            return candidate.Dress(topping) ? candidate : null;
        }

        void TapCooker(Cooker c)
        {
            switch (c.state)
            {
                case CookState.Idle:
                    c.state = CookState.Cooking; c.t = 0f; c.inPot = c.batch; c.fxT = 0f;
                    Sound.Play(c.name == "boil" ? "boil" : "oil", c.name == "boil" ? .47f : .63f, 0f);
                    Fx.Pop(c.pot.transform, 0.08f);
                    break;
                case CookState.Ready:
                    // The same rule as the toppings and the trays: the selected plate first, then the next plate that
                    // can take this portion and does not already carry it. A combination nobody ordered stays refused.
                    int fill = c.fill;
                    bool eggDish = _def.eggDish, dishes = _def.dishes;
                    bool wantsMix = WaitingForFilling(Fill.Foul | Fill.Fries);
                    bool wantsFoulEgg = WaitingForFilling(Fill.Foul | Fill.Egg);
                    var plate = PlateFor(
                        q => (q.content != null ? CanAddFilling(q.content, fill) : (fill == Fill.Egg && eggDish))
                             && CombinationRequested(q.content, fill, wantsMix, wantsFoulEgg),
                        q => q.content != null && (q.content.fills & fill) != 0);
                    if (plate == null) { Refuse(c.pot); return; }
                    var next = TakePortion(fill, plate.content, eggDish, dishes, ref c.inPot);
                    if (next == null) { Refuse(c.pot); return; }
                    plate.content = next;
                    if (c.inPot == 0) { c.state = CookState.Idle; c.t = 0f; }
                    Sound.Play(fill == Fill.Egg ? "place" : "crisp", .47f, 0f);
                    Changed(plate);
                    Fx.Pop(c.pot.transform, 0.08f);
                    return;
                case CookState.Burnt:
                    c.state = CookState.Idle; c.t = 0f; c.inPot = 0;
                    Sound.Play("trash");
                    if (_bin.gameObject.activeInHierarchy) Fx.Pop(_bin.transform, 0.12f);
                    break;
                default:
                    Kick(c.pot);
                    return;
            }
            RefreshCooker(c);
        }

        internal static List<int> BreadTargets(bool[] free, bool waiting, int selected)
        {
            var targets = new List<int>();
            if (free == null || free.Length == 0) return targets;
            int start = (Mathf.Max(0, selected) % free.Length), want = waiting ? 1 : 2;
            for (int offset = 0; offset < free.Length && targets.Count < want; offset++)
            {
                int index = (start + offset) % free.Length;
                if (free[index]) targets.Add(index);
            }
            return targets;
        }

        internal static int NextBreadSelection(bool[] open, bool[] bread)
        {
            if (open == null || bread == null || open.Length != bread.Length) return -1;
            for (int i = 0; i < open.Length; i++) if (open[i] && bread[i]) return i;
            for (int i = 0; i < open.Length; i++) if (open[i]) return i;
            return -1;
        }

        /// <summary>
        /// Where a tap on one item lands. The selected plate first, when it can take the item and does not already
        /// hold it; otherwise the next plate in the plates' own order, wrapping once. -1 when no plate qualifies,
        /// and the caller then refuses with the fail haptic and the error buzz. Pure so the rule can be tested
        /// without a running game.
        /// </summary>
        /// <summary>
        /// A tap on a plate serves when the plate is open, ready and holding something; otherwise it selects.
        /// Pure so the rule is testable without a running game.
        /// </summary>
        internal static bool PlateTapServes(bool open, bool matched, bool hasContent) => open && matched && hasContent;

        internal static int ItemTarget(bool[] open, bool[] eligible, bool[] holds, int selected)
        {
            if (open == null || eligible == null || holds == null) return -1;
            int n = open.Length;
            if (n == 0 || eligible.Length != n || holds.Length != n) return -1;
            int start = selected < 0 ? 0 : selected % n;
            for (int offset = 0; offset < n; offset++)
            {
                int i = (start + offset) % n;
                if (open[i] && eligible[i] && !holds[i]) return i;
            }
            return -1;
        }

        /// <summary>
        /// The plate a tap on one item lands on, and the selection follows it when it is not the plate already
        /// selected, so the next tap starts from there. Null when no plate qualifies.
        /// </summary>
        PrepPlate PlateFor(Func<PrepPlate, bool> canTake, Func<PrepPlate, bool> holds)
        {
            int n = _plates.Count;
            if (n == 0) return null;
            var open = new bool[n];
            var eligible = new bool[n];
            var already = new bool[n];
            for (int i = 0; i < n; i++)
            {
                var p = _plates[i];
                open[i] = p.open;
                eligible[i] = canTake(p);
                already[i] = holds(p);
            }
            int index = ItemTarget(open, eligible, already, _selected);
            if (index < 0) return null;
            if (index != _selected)
            {
                // Named in the log so the first run on the phone shows which plate an item moved to.
                Debug.Log("[Maeda] item tap: the selected plate could not take it, so plate " + index + " takes it");
                _selected = index;
                Fx.Pop(_plates[index].plate.transform, 0.05f, 0.18f);
            }
            return _plates[index];
        }

        /// <summary>Refuses an item: the kitchen's own wobble and error sound, plus the phone's fail haptic.</summary>
        void Refuse(Component c)
        {
            Kick(c);
            Haptics.Play(Haptics.Kind.Fail);
        }

        void TapBasket()
        {
            // The web's bread station: a press puts a loaf on the first free plates, and only one if a loaf is already
            // waiting on a plate. There is no board and no knife - the web has neither.
            bool waiting = false;
            foreach (var p in _plates)
                if (p.open && p.content != null && p.content.kind == Kind.Half && p.content.fills == 0) waiting = true;
            var free = new bool[_plates.Count];
            for (int i = 0; i < _plates.Count; i++) free[i] = _plates[i].open && _plates[i].content == null;
            var targets = BreadTargets(free, waiting, _selected);
            if (targets.Count == 0) { Kick(_basket); return; }
            foreach (int index in targets) _plates[index].content = Item.Half(0);
            _selected = targets[0];
            Sound.Play("cut", .34f, 0f);
            LaterInShift(.055f, () => Sound.Play("breadSnap", .62f, 0f));
            Fx.Pop(_basket.transform, 0.06f);
            RefreshKitchen();
        }

        /// <summary>The selected plate when it is free, else the first free plate from the right.</summary>
        PrepPlate EmptyTarget()
        {
            var sel = Selected;
            if (sel != null && sel.content == null) return sel;
            foreach (var p in _plates) if (p.open && p.content == null) return p;
            return null;
        }

        void TapBin()
        {
            var p = Selected;
            if (p == null || p.content == null) { Kick(_bin); return; }
            p.content = null;
            _wasted++;
            Sound.Play("trash");
            Fx.Pop(_bin.transform, 0.12f);
            RefreshKitchen();
        }

        void TapPlate(int index)
        {
            var p = _plates[index];
            if (_guideFlash == "pick") _guideFlashUntil = 0f;
            if (_selected != index) Sound.Play("tap", 0.7f);
            _selected = index;
            RefreshKitchen();
            Fx.Pop(p.plate.transform, 0.05f, 0.18f);
        }

        void ServePlate(int index)
        {
            var plate = _plates[index];
            if (plate.open && plate.matched && plate.content != null) Serve(plate);
        }

        // ---------------------------------------------------------------- customers and their papers

        class Customer
        {
            public int slot, gaitId, paid, arrivalId;
            public Texture2D gaitTex;
            public float gaitClock, gaitStep, gaitNextPaint, speechStart, yaw, breath;
            public Item meal;
            public SpriteRenderer body, bubble;
            public Hit recipeHit, ticketHit;
            public Transform ticket;
            public float ticketTop = 66.3f;
            public WaitBar patienceBar;
            public List<Item> items;
            public bool[] served;
            public float patience, patienceMax, x, targetX, leaveT, waiting;
            public bool leaving, happy;
            public float arrivedAt;
            public string voice;
            public float phase, scale = CustomerScale;
            public int lastFoot = -1;
            public bool gift, driver;
            public bool spoke;
            public SpriteRenderer blink, talk;
            public float nextBlink, blinkUntil, talkUntil;
            public SpriteRenderer emote;
            public string emoteKind = "";
            public float emoteUntil, emoteBorn;
            public bool Done { get { foreach (bool s in served) if (!s) return false; return true; } }
        }

        // The software compositor is expensive: spend the higher redraw rate on walking, speech and meals,
        // while idle breathing continues with a smooth transform and a lower-cost face redraw.
        const float IdlePaintInterval = 2f;
        const float WalkPaintInterval = 1f / 20f;
        const float ActionPaintInterval = 1f / 30f;
        // The figure is 112 design units tall. Measured off the web's own play screen, a customer's head is
        // about 127 design units above the counter line, so the compositor's figure is drawn at 1.13 rather than
        // the 0.78 the old sprite wanted: the web's customers stand taller at the counter than ours did.
        const float CustomerScale = 1.13f;
        // The browser puts the three customers' canvases at 162.98, 373.98 and 584.99, each 153.2 wide, so their
        // centres are 239.58, 450.58 and 661.59: 211 apart, not the 180 the port carried. The order bubble hangs off
        // the customer's right edge, its centre 98.34 right of theirs, so the papers sit on 337.92, 548.92 and 759.93.
        static readonly float[] SlotX = { 239.58f, 450.58f, 661.59f };
        static readonly float[] TicketX = { 337.92f, 548.92f, 759.93f };
        static readonly int[] Faces = { 6, 7, 8, 0, 9, 1, 10, 2, 11, 3, 4, 5 };
        int _arrived, _burnt;
        readonly float[] _freeAt = new float[3];
        readonly Customer[] _slots = new Customer[3];
        readonly List<Customer> _leaving = new List<Customer>();
        float _nextSpawn;
        float _clock, _streetClock;

        void Spawn(int slot)
        {
            var c = new Customer { slot = slot, items = _def.RandomOrder(), arrivedAt = _clock };
            int id = _arrived++;
            c.arrivalId = id;
            var visitor = _def.VisitorAt(id);
            c.gift = visitor == Visitor.Gift;
            c.driver = visitor == Visitor.Driver;
            if (c.gift || c.driver) c.items = new List<Item> { Item.Half(c.gift ? Fill.Foul : Fill.Fries) };
            c.gaitId = c.gift ? 13 : c.driver ? 12 : Faces[(id + _def.n - 1) % Faces.Length];
            // Regulars and special occasions bring familiar orders without replacing a featured-dish ticket.
            if (_def.n >= 25 && id % 5 != 0 && visitor == Visitor.None)
            {
                if (c.gaitId == 6 || c.gaitId == 0) c.items = new List<Item> { Item.Half(Fill.Foul) };
                if (c.gaitId == 8) c.items = new List<Item> { Item.Half(Fill.Fries) };
                if (c.gaitId == 11 || (_def.occasion == Occasion.Workshop && id % 3 == 1))
                    c.items = new List<Item> { Item.Half(Fill.Foul), Item.Half(Fill.Fries) };
                if (_def.occasion == Occasion.Ramadan && id % 3 == 1)
                    c.items = new List<Item> { Item.Half(Fill.Foul | Fill.Egg), Item.Teas(1) };
            }
            c.voice = "v" + c.gaitId;
            c.phase = Random.Range(0f, 6f);
            c.served = new bool[c.items.Count];
            int toppings = (int)c.items[0].top, extras = 0;
            while (toppings > 0) { extras++; toppings &= toppings - 1; }
            float patience = _def.patience * (c.driver ? .78f : 1f) + 4 * (c.items.Count - 1)
                + extras * 1.5f + (_def.n == 1 ? 18 : 0);
            c.patienceMax = c.gift ? 0 : patience * (c.gaitId == 10 ? .92f : c.gaitId == 2 ? 1.16f : 1);
            if (!c.gift && _variant == PlayVariant.Endless) c.patienceMax = Mathf.Max(10f, c.patienceMax - id / 5);
            if (!c.gift && _variant == PlayVariant.Rush)
                c.patienceMax = Mathf.Max(10f, c.patienceMax - (GameModes.Wave(60f - _timeLeft) - 1) * 3f);
            c.patience = c.patienceMax;
            // The web has no customer pictures: a customer is composed from the web's own atlases by GaitFigure. The
            // old customer sprite and the painted face overlays it used are gone, and so are the asks for them: none
            // of that art was ever in this repository, so every one of those loads came back null.
            c.body = Spr(_playRoot, null, OCustomer + slot);
            c.yaw = 1;
            PaintCustomer(c, 1);
            c.gaitNextPaint = Time.time + WalkPaintInterval;
            PaintEveryGait();
            c.nextBlink = Time.time + Random.Range(0.8f, 3f);
            c.body.transform.localScale = Vector3.one * CustomerScale;
            c.targetX = SlotX[slot];
            c.x = -120f;
            c.body.transform.localPosition = D(c.x, CustomerFeet);
            c.ticket = new GameObject("ticket").transform;
            c.ticket.SetParent(_playRoot, false);
            BuildTicket(c);
            c.ticket.gameObject.SetActive(false);   // the paper drops in when they reach the counter
            _slots[slot] = c;
            RefreshKitchen();
        }

        /// <summary>
        /// Composes the customer's figure from the web's atlases and puts it on their body, the way the web draws it.
        /// The web redraws a 330 x 336 canvas every frame; here the figure is drawn once when the customer appears, and
        /// the clocks that would move it are the next piece of work.
        /// </summary>
        static bool _allGaitPainted;

        /// <summary>
        /// Screenshot harness only: compose all fourteen customers once and write each one out, so the port can be laid
        /// against the web's own canvas for the same character instead of whichever three happened to walk in.
        /// </summary>
        void PaintEveryGait()
        {
            if (!AutoPlay || _allGaitPainted) return;
            _allGaitPainted = true;
            void Capture(string label, Texture2D frame)
            {
                if (frame == null) return;
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.persistentDataPath,
                    "maeda-pose-" + label + ".png"), frame.EncodeToPNG());
                Destroy(frame);
            }
            Capture("turn", GaitFigure.Render(2, .4f, yaw: .55f, effort: .55f));
            Capture("speak", GaitFigure.Render(3, .5f, speech: .33f));
            Capture("bite", GaitFigure.Render(1, 1, eat: .62f, meal: Item.Half(Fill.Foul)));
            Capture("sip", GaitFigure.Render(4, 1, eat: 1.38f, meal: Item.Teas(1)));
            Capture("spoon", GaitFigure.Render(6, 1, eat: .62f, meal: Item.MakeDish(DishKind.Foul)));
            Capture("egg", GaitFigure.Render(7, 1, eat: .55f, meal: Item.MakeDish(DishKind.Eggs, 2)));
            Capture("happy", GaitFigure.Render(9, 1, reactionIn: .45f));
            Capture("angry", GaitFigure.Render(10, 1, reactionIn: .45f, angry: true));
            for (int i = 0; i < GaitData.Rects.Length; i++)
            {
                var tex = GaitFigure.Render(i, 1.2f);
                if (tex == null) continue;
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.persistentDataPath,
                    "maeda-gait-all-" + i + ".png"), tex.EncodeToPNG());
                Destroy(tex);
            }
        }

        void PaintCustomer(Customer c, float effort = 0f, float eat = 0f, float reaction = 0f, bool angry = false)
        {
            _perfPaints++;
            try
            {
                // The web redraws this canvas every frame off four clocks: stride 0.475, turn 0.54, eat 2.07, react
                // 0.93. Active movement and speech get more frequent redraws; each customer owns its texture.
                var watch = AutoPlay ? System.Diagnostics.Stopwatch.StartNew() : null;
                float speech = Time.time < c.talkUntil && eat == 0 ? Mathf.Repeat(c.gaitClock - c.speechStart, 1.1f) : -1f;
                // at the counter, not talking, not eating: the only motion is the breathing bob, which the transform
                // carries instead of the pixels
                c.breath = c.yaw < .01f && Time.time >= c.talkUntil && eat == 0f && speech < 0f
                    ? 0.45f * Mathf.Sin(c.gaitClock * 3f) : 0f;
                var tex = GaitFigure.Render(c.gaitId, c.gaitClock, 0f, c.yaw, 0f, c.gaitStep, effort, speech, eat, reaction,
                    angry, c.gaitTex, c.meal, c.breath);
                watch?.Stop();
                if (tex == null) { Debug.Log("[Maeda] gait: id " + c.gaitId + " texture null"); return; }
                c.gaitTex = tex;
                if (c.body.sprite == null || c.body.sprite.texture != tex)
                {
                    var old = c.body.sprite;
                    c.body.sprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height),
                        new Vector2(0.5f, 0f), tex.height / (GaitFigure.H * U), 0, SpriteMeshType.FullRect);
                    // the blank renderer starts on the shared white sprite, whose texture must not be destroyed
                    if (old != null && old != White() && old.texture != null && old.texture != tex) Destroy(old.texture);
                }
                if (!AutoPlay) return;
                if (!_gaitPngs.Contains(c.gaitId)) Debug.Log("[Maeda] gait: painted id " + c.gaitId + " in " + watch.Elapsed.TotalMilliseconds.ToString("0.0") + " ms");
                // the harness writes each character out once so it can be laid against the web's own canvas
                if (_gaitPngs.Add(c.gaitId))
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.persistentDataPath,
                        "maeda-gait-" + c.gaitId + ".png"), tex.EncodeToPNG());
            }
            catch (Exception e) { Debug.LogException(e); }
        }

        static readonly HashSet<int> _gaitPngs = new HashSet<int>();

        /// <summary>A mark over the head: dots while ordering, a heart after a dish, a drop when patience halves, anger near the end.</summary>
        void UpdateEmote(Customer c)
        {
            string want = "";
            if (Time.time < c.emoteUntil) want = c.emoteKind;
            else if (c.patienceMax > 0f)
            {
                float t = c.patience / c.patienceMax;
                want = t < 0.25f ? "angry" : t < 0.5f ? "sweat" : "";
            }
            if (want != c.emoteKind || (want != "" && c.emote == null))
            {
                if (c.emote != null) Kill(c.emote.gameObject);
                c.emote = null;
                c.emoteKind = want;
                if (want != "")
                {
                    c.emote = Spr(_playRoot, "Fx/emote_" + want, OBubble - 2);
                    c.emoteBorn = Time.time;
                }
            }
            if (c.emote == null) return;
            // pinned to the top corner of the customer's paper, where the eye already goes
            float bob = Mathf.Sin(Time.time * (c.emoteKind == "angry" ? 9f : 4f)) * 2f;
            float hgt = c.emoteKind == "dots" ? 16f : 24f;
            float pop = Mathf.LerpUnclamped(0.3f, 1f, Fx.EaseOutBack(Mathf.Clamp01((Time.time - c.emoteBorn) / 0.25f)));
            Center(c.emote, TicketX[c.slot] + 97.32f, c.ticketTop - 12f + bob, hgt * pop);
        }

        void Emote(Customer c, string kind, float seconds)
        {
            c.emoteKind = "";
            c.emoteUntil = Time.time + seconds;
            if (c.emote != null) Kill(c.emote.gameObject);
            c.emote = Spr(_playRoot, "Fx/emote_" + kind, OBubble - 2);
            c.emoteKind = kind;
            c.emoteBorn = Time.time;
            UpdateEmote(c);
        }

        void ClearCustomerSpeech()
        {
            foreach (var guest in _slots) if (guest != null) guest.talkUntil = 0f;
            foreach (var guest in _leaving) if (guest != null) guest.talkUntil = 0f;
        }

        void StopSpeech()
        {
            Sound.StopVoices();
            ClearCustomerSpeech();
        }

        void Talk(Customer c, float seconds) { c.speechStart = c.gaitClock; c.talkUntil = Time.time + seconds; }

        /// <summary>Blinks every few seconds; the mouth flaps while a voice line plays.</summary>
        void FaceTick(Customer c)
        {
            if (c.blink == null) return;
            float now = Time.time;
            if (now >= c.nextBlink) { c.blinkUntil = now + 0.12f; c.nextBlink = now + Random.Range(2f, 4.5f); }
            c.blink.gameObject.SetActive(now < c.blinkUntil);
            bool open = now < c.talkUntil && Mathf.Repeat(now * 9f, 1f) < 0.55f;
            c.talk.gameObject.SetActive(open);
            c.blink.color = c.body.color;
            c.talk.color = c.body.color;
        }

        void Arrived(Customer c)
        {
            c.body.transform.localPosition = D(c.x, CustomerFeet);
            c.ticket.gameObject.SetActive(true);
            // the paper drops from the rail
            var tr = c.ticket;
            Vector3 home = tr.localPosition;
            tr.localPosition = home + new Vector3(0f, 0.9f, 0f);
            float t = 0f;
            Fx.Run(dt =>
            {
                if (tr == null) return false;
                t += dt;
                float k = Mathf.Clamp01(t / 0.35f);
                tr.localPosition = home + new Vector3(0f, 0.9f * (1f - Fx.EaseOutBack(k)), 0f);
                return k < 1f;
            });
            Talk(c, Sound.Voice(c.voice, "order", c));
            Emote(c, "dots", 1.6f);
            if (Random.value < 0.5f) LaterInShift(0.75f, () =>
            {
                if (_slots[c.slot] == c && Array.Exists(c.served, served => !served)) Sound.Uncle("hader");
            });
            RefreshKitchen();
        }

        // The order bubble, measured off the web's own stylesheet rather than by eye.
        // .bubble is 47% of a guest wide and 62% of it tall, its top 5% below the guest's top, its right
        // edge 1% past the guest's; .ticket insets that box 4% top, 5% sides, 22% bottom and lays one
        // flex card per item side by side, never stacked; .wait sits inside the bubble at bottom 10%,
        // 80% wide and 3.1em tall, where 1em is 3.9 design units (#stage sets font-size to 1vh).
        // On the 844 x 390 design that is a 112.9 x 96.7 bubble whose bottom edge is at y 163, a card
        // row 101.6 wide and 71.5 tall, and a 90.3 x 12.1 patience bar at y 141.2.
        // The bubble was 112.9 wide because it was taken from .guests' first rule, left 5.7% right 4.5% of the
        // stage. road.css overrides that to left 21% right 4%, which is 633 wide on 844, so a .guest is 31.7% of
        // 633 = 200.66 and the 47% bubble inside it is 94.31. The cards and the patience bar are percentages of the
        // bubble, so they follow: 90% of it is 84.9 and 80% of it is 75.4.
        // Measured in headless Chrome on the web's own markup with both stylesheets loaded: .guests is 177.23 by
        // 54.59 at 633.02 by 156, a .guest is 200.66 wide, and inside it .bubble is 94.3 by 96.72 at 290.77, 62.39,
        // so its bottom edge is on 159.11, not the 163 the port carried. .ticket lands on 297.27, 68.09 at 81.3 by
        // 68.63 and .wait on 301.78, 135.77 at 72.23 by 12.08.
        const float BubbleW = 94.3f, BubbleH = 96.72f, BubbleBottom = 159.11f;
        const float CardBoxW = 81.3f, CardBoxTop = 68.09f, CardBoxH = 68.63f;
        const float WaitW = 72.23f, WaitH = 12.08f, WaitTop = 135.77f;
        // the generated bubble picture runs a little past its box on every side, for the tail and the shadows
        const float BubbleTexH = 106.7f, BubbleOffX = -8.5f, BubbleOffY = 2.0f;

        void BuildTicket(Customer c)
        {
            if (c.recipeHit != null) { _hits.Remove(c.recipeHit); c.recipeHit = null; }
            if (c.ticketHit != null) { _hits.Remove(c.ticketHit); c.ticketHit = null; }
            Clear(c.ticket);
            float x = TicketX[c.slot];
            int want = 0;
            for (int i = 0; i < c.items.Count; i++) if (!c.served[i]) want++;
            want = Mathf.Clamp(want, 1, 3);
            // .bubble is anchored to its guest and its centre sits 98.34 right of the customer's own centre, which
            // is where the browser puts the three papers
            float bx = TicketX[c.slot];
            c.ticketTop = BubbleBottom - BubbleH;
            // the web keeps one bubble box whatever the order holds, so the box does not grow with the cards
            var bubble = Spr(c.ticket, null, OTicket);
            bubble.sprite = BubbleSprite();
            Center(bubble, bx + BubbleOffX, BubbleBottom - BubbleH / 2f + BubbleOffY, BubbleTexH);
            AddHit(Layer.Play, bubble, () => TapCustomer(c), () => !c.leaving && c.x >= c.targetX - 1f, 2, 1f);
            c.ticketHit = _hits[_hits.Count - 1];
            c.ticketHit.startsShift = false;
            var recipeBadge = Fit(Spr(c.ticket, "Text/recipe_badge", OTicketItem + 2), bx - BubbleW / 2f - 5f,
                BubbleBottom - 17f, 20f, 20f);
            AddHit(Layer.Play, recipeBadge, () => ShowRecipe(c),
                () => !c.leaving && c.x >= c.targetX - 1f, 4, 5f);
            c.recipeHit = _hits[_hits.Count - 1];
            c.recipeHit.startsShift = false;
            float boxW = Mathf.Min(CardBoxW, WidthOf(bubble) * 0.90f);
            float colW = boxW / want, colLeft = bx - boxW / 2f;
            float boxMidY = CardBoxTop + CardBoxH / 2f - (c.driver || c.gift ? 9 : 0);
            if (c.driver || c.gift)
                Center(Spr(c.ticket, c.gift ? "Text/label_gift" : "Text/label_driver", OTicketItem + 1),
                    bx, c.gift ? 138 : 127, 21);
            int shown = 0;
            for (int i = 0; i < c.items.Count; i++)
            {
                if (c.served[i]) continue;
                var it = c.items[i];
                float cx = colLeft + colW * (shown + 0.5f);
                // A lone sandwich overhangs its ticket by 4.5% on each side. Keep shared columns separate.
                float zoom = want == 1 ? (it.kind == Kind.Half && it.fills != 0 ? 1.09f : 1f) : .94f;
                bool tahini = it.kind == Kind.Half && (it.top & Topping.Tahini) != 0;
                bool shatta = it.kind == Kind.Half && (it.top & Topping.Shatta) != 0;
                if ((tahini || shatta) && it.HalfSprite().StartsWith("Sandwich/plate_"))
                {
                    // Plate sprites contain the sandwich without the old baked-in bottle images.
                    // Reserve a strip beside the sandwich and stack both bottles when necessary.
                    float left = colLeft + colW * shown;
                    float strip = colW * .22f;
                    Fit(Spr(c.ticket, it.HalfSprite(), OTicketItem), left + strip + (colW - strip) / 2f,
                        boxMidY, (colW - strip) * zoom, CardBoxH * zoom);
                    bool both = tahini && shatta;
                    float height = Mathf.Min(CardBoxH * (both ? .36f : .68f), strip * (both ? 2.1f : 2.5f));
                    float bottleX = left + strip / 2f;
                    if (tahini) Fit(Spr(c.ticket, "Web/tahini_art", OTicketItem + 1), bottleX,
                        boxMidY - (both ? height * .55f : 0f), strip * .95f, height);
                    if (shatta) Fit(Spr(c.ticket, "Web/chili_art", OTicketItem + 1), bottleX,
                        boxMidY + (both ? height * .55f : 0f), strip * .95f, height);
                }
                else Fit(Spr(c.ticket, it.OrderSprite(), OTicketItem), cx, boxMidY, colW * zoom, CardBoxH * zoom);
                // the egg card already shows how many; the rest carry a count badge when more than one is wanted
                int many = it.kind == Kind.Cheese ? it.cheese : it.kind == Kind.Tea ? it.tea : it.kind == Kind.Bread ? it.bread : 0;
                if (many > 1) Badge(c.ticket, many, cx + colW * 0.33f, boxMidY - CardBoxH * 0.33f);
                shown++;
            }
            if (c.patienceMax > 0f)
            {
                c.patienceBar = MakeWaitBar(c.ticket, bx - WaitW / 2f, WaitTop, WaitW, WaitH, OTicketItem);
                c.patienceBar.Set(c.patience / c.patienceMax);
            }
            else c.patienceBar = null;
        }

        void ShowRecipe(Customer customer)
        {
            if (_mode != Mode.Playing || customer == null || customer.leaving || customer.x < customer.targetX - 1f) return;
            var items = new List<Item>();
            for (int i = 0; i < customer.items.Count; i++) if (!customer.served[i]) items.Add(customer.items[i]);
            if (items.Count == 0) return;
            _mode = Mode.Paused;
            StopSpeech();
            Sound.Street(false);
            ClosePanel();
            TakeDownPanel();
            _panel = new GameObject("web order help").transform;
            _panel.SetParent(_overlayRoot, false); _panelBody = _panel; _layer = Layer.Panel;
            var p = _panel;
            Backdrop(p);
            int rows = Mathf.Min(items.Count, 2);
            string frame = "Web/order-help-" + (customer.gift ? "gift-" : "") + rows;
            // The lesson capture is a 594 x 390 region at 2 px per unit, and it was taken when the card sat 16
            // units higher: measured against the page today its paper runs 92 to 297 and the page's 108 to 313.
            Stretch(Spr(p, frame, OPanel), 422f, 211f, 594f, 390f);
            PanelDismiss(p, () =>
            {
                Sound.Play("button", ClickVolume);
                ClosePanel(); _layer = Layer.Play; _mode = Mode.Playing; _hintIdle = 0f; Sound.Street(true);
            }, 125f, 0f, 594f, 390f);
            for (int row = 0; row < rows; row++)
            {
                var item = items[row];
                float labelY = rows == 1 ? 144f : 97f + row * 93.5f;
                float imageY = rows == 1 ? 176f : 129f + row * 93.5f;
                string code = item.BookCode(), name = code == null ? null : Recipes.BookName(code);
                string label;
                if (item.kind == Kind.Tea) label = "Web/order-note-" + (_heat > 0 ? "tea_wait" : _cups > 0 ? "tea_ready" : "tea_empty");
                else if (item.kind == Kind.Special) label = "Web/book-note-" + item.special;
                else if (item.kind == Kind.Dish && item.dish == DishKind.Eggs) label = "Web/order-note-egg";
                else if (item.kind == Kind.Dish && item.dish == DishKind.Foul) label = "Web/order-note-bowl";
                else if (name != null && Game.Load("Web/book-name-" + name) != null) label = "Web/book-name-" + name;
                else label = "Text/book_" + (name ?? Recipes.BaseKey(item) ?? "foul");
                Fit(Spr(p, label, OPanelItem + 1), 422f, labelY, 470f, 19f);
                var steps = Recipes.Steps(item);
                float gap = Mathf.Min(72f, 430f / Mathf.Max(1, steps.Count));
                for (int i = 0; i < steps.Count; i++)
                {
                    string step = steps[i];
                    float x = 422f + (steps.Count - 1 - 2f * i) * gap / 2f;
                    Fit(Spr(p, Recipes.Art(step), OPanelItem + 1), x, imageY, gap - 12f, 42f);
                    string stepLabel = step.StartsWith("special:") ? "book_" + step.Substring(8) : "recipe_" + step;
                    Fit(Spr(p, "Text/" + stepLabel, OPanelItem + 2), x, imageY + 29f, gap - 3f, 22f);
                    if (i + 1 < steps.Count) Fit(Spr(p, "Web/book-arrow", OPanelItem + 2), x - gap / 2f, imageY + 11f, 10f, 19f);
                }
            }
            void ResumeRecipe()
            {
                ClosePanel(); _layer = Layer.Play; _mode = Mode.Playing; _hintIdle = 0f; Sound.Street(true);
            }
            AddHit(Layer.Panel, 655f, rows == 1 ? 79f : 32f, 60f, 60f, ResumeRecipe, null, 3);
            AddHit(Layer.Panel, 368f, rows == 1 ? 220f : 267f, 108f, 58f, ResumeRecipe, null, 3);
        }

        /// <summary>Scales a sprite to sit inside a design box without distorting it, centred on (cx, cy).</summary>
        static SpriteRenderer Fit(SpriteRenderer sr, float cx, float cy, float maxW, float maxH)
        {
            if (sr.sprite == null) return sr;
            var size = sr.sprite.bounds.size;
            float k = Mathf.Min(maxW * U / size.x, maxH * U / size.y);
            sr.transform.localScale = new Vector3(k, k, 1f);
            sr.transform.localPosition = D(cx, cy) - sr.sprite.bounds.center * k;
            return sr;
        }

        void Badge(Transform parent, int n, float cx, float cy)
        {
            Center(Spr(parent, "UI/count_badge", OTicketItem + 2), cx, cy, 20f);
            Number(parent, n.ToString(), cx, cy + 0.5f, OTicketItem + 3, 22f);
        }

        void UpdateMatches()
        {
            foreach (var p in _plates)
            {
                p.matched = false;
                if (!p.open || p.content == null) continue;
                foreach (var c in _slots)
                {
                    if (c == null || c.leaving || c.x < c.targetX - 1f) continue;
                    for (int i = 0; i < c.items.Count; i++)
                        if (!c.served[i] && c.items[i].Same(p.content)) { p.matched = true; break; }
                    if (p.matched) break;
                }
            }
        }

        static int WantedIndex(Customer customer, Func<Item, bool> wants)
        {
            if (customer == null || customer.leaving || customer.x < customer.targetX - 1f) return -1;
            for (int i = 0; i < customer.items.Count; i++)
                if (!customer.served[i] && wants(customer.items[i])) return i;
            return -1;
        }

        Customer OldestWanting(Func<Item, bool> wants, out int index)
        {
            Customer best = null; index = -1;
            foreach (var c in _slots)
            {
                int candidate = WantedIndex(c, wants);
                if (candidate < 0) continue;
                // Charity orders take priority; otherwise serve the customer with least patience, as on the web.
                if (best == null || (c.gift && !best.gift) || (c.gift == best.gift && c.patience < best.patience))
                { best = c; index = candidate; }
            }
            return best;
        }

        void TapCustomer(Customer customer)
        {
            if (_mode != Mode.Playing || customer == null || customer.leaving || customer.x < customer.targetX - 1f) return;
            int remaining = 0, tea = -1;
            for (int i = 0; i < customer.items.Count; i++)
            {
                if (customer.served[i]) continue;
                remaining++;
                if (customer.items[i].kind == Kind.Tea) tea = i;
            }
            if (remaining == 1 && tea >= 0 && _heat <= 0f && _cups > 0 && ServeTea(customer))
            {
                _shiftStarted = true;
                _cups--;
                RefreshSupplies();
                return;
            }
            // Start with the selected plate, then cycle through the others like the web's plateOrder.
            for (int offset = 0; offset < _plates.Count; offset++)
            {
                int plateIndex = (_selected + offset) % _plates.Count;
                var plate = _plates[plateIndex];
                if (!plate.open || plate.content == null) continue;
                var content = plate.content;
                if (WantedIndex(customer, item => item.Same(content)) < 0) continue;
                if (Serve(plate, customer)) { _shiftStarted = true; return; }
            }
            ShowRecipe(customer);
        }

        bool Serve(PrepPlate p, Customer target = null)
        {
            var it = p.content;
            // A plain loaf on a plate is the web's 'loaf': it answers a bread order one loaf at a time.
            bool loaf = it.kind == Kind.Half && it.fills == 0;
            Func<Item, bool> wants = o => loaf ? o.kind == Kind.Bread : o.Same(it);
            int i = -1;
            var c = target == null ? OldestWanting(wants, out i) : target;
            if (target != null) i = WantedIndex(target, wants);
            if (c == null || i < 0) return false;
            int price = c.gift ? 0 : it.Price();
            if (loaf)
            {
                price = c.gift ? 0 : 1;
                c.items[i].bread--;
                if (c.items[i].bread <= 0) c.served[i] = true;
                Extras.Report("bread", 1);
            }
            else c.served[i] = true;
            c.paid += price;
            if (it.kind == Kind.Half)
            {
                if ((it.fills & Fill.Taameya) != 0) Extras.Report("taameya", 1);
                if ((it.fills & Fill.Egg) != 0) Extras.Report("eggs", 1);
            }
            // a copy of the food flies from the plate to the customer
            var fly = Spr(_playRoot, null, OBubble);
            fly.sprite = p.food.sprite;
            fly.transform.position = p.food.transform.position;
            fly.transform.localScale = p.food.transform.lossyScale;
            Fx.Fly(fly, _playRoot.TransformPoint(D(c.x - 20f, 200f)), 0.38f, 0.7f, 0.5f);
            Sound.Play("serve", 0.8f);
            Haptics.Play(Haptics.Kind.Light);
            p.content = null;
            var open = new bool[_plates.Count]; var bread = new bool[_plates.Count];
            for (int k = 0; k < _plates.Count; k++)
            {
                open[k] = _plates[k].open;
                var food = _plates[k].content;
                bread[k] = food != null && food.kind == Kind.Half && food.fills == 0;
            }
            _selected = NextBreadSelection(open, bread);
            AfterServe(c, c.items[i]);
            RefreshKitchen();
            return true;
        }

        static string WallOf(int hood) => hood == 2 ? "Backgrounds/play_wall_ataba" : hood == 1 ? "Backgrounds/play_wall_zeinab" : "Backgrounds/play_wall";

        static string HoodTitle(int hood)
        {
            switch (hood)
            {
                case 1: return "Text/map_note_zeinab";
                case 2: return "Text/map_note_ataba";
                case 3: return "Text/map_note_shubra";
                case 4: return "Text/map_note_downtown";
                case 5: return "Text/map_note_imbaba";
                case 6: return "Text/map_note_alexandria";
                default: return "Text/map_note";
            }
        }

        static Sprite _wash;
        SpriteRenderer _playTint;

        /// <summary>
        /// The light of the neighbourhood's hour over the people, the cart and the worktop, which are drawn in daylight:
        /// a warm dusk wash in السيدة زينب, a cool night blue in العتبة, nothing in الحسين. Order papers and the HUD sit
        /// above it and stay bright.
        /// </summary>
        void HoodLight(Transform root, ref SpriteRenderer tint, int hood, int order)
        {
            if (_wash == null)
                _wash = Sprite.Create(Texture2D.whiteTexture, new UnityEngine.Rect(0, 0, 4, 4), new Vector2(0f, 0f), 4f);
            if (tint == null)
            {
                tint = new GameObject("hoodLight").AddComponent<SpriteRenderer>();
                tint.transform.SetParent(root, false);
                tint.sprite = _wash;
                tint.transform.localPosition = new Vector3(-20f * U, -20f * U, 0f);
                tint.transform.localScale = new Vector3((W + 40f) * U, (H + 40f) * U, 1f);
            }
            tint.sortingOrder = order;
            tint.color = hood == 2 ? new Color(0.10f, 0.12f, 0.34f, 0.32f) : hood == 1 ? new Color(0.62f, 0.30f, 0.40f, 0.13f) : Color.clear;
            tint.gameObject.SetActive(hood != 0);
        }

        void TapCheese()
        {
            if (!_def.cheese) return;
            var c = OldestWanting(o => o.kind == Kind.Cheese, out int i);
            if (c == null) { Kick(_cheese); return; }
            c.items[i].cheese--;
            if (!c.gift) c.paid += 3;
            var fly = Spr(_playRoot, "Dishes/cheese", OBubble);
            var cp0 = K(190f, 340f);
            Center(fly, cp0.x, cp0.y, 34f);
            Fx.Fly(fly, _playRoot.TransformPoint(D(c.x - 20f, 200f)), 0.38f, 0.7f, 0.6f);
            Fx.Pop(_cheese.transform, 0.08f);
            Sound.Play("place", 0.7f);
            Sound.Play("serve", 0.6f);
            Haptics.Play(Haptics.Kind.Light);
            if (c.items[i].cheese <= 0) c.served[i] = true;
            Extras.Report("cheese", 1);
            AfterServe(c, c.items[i]);
        }

        void TapFeature()
        {
            string key = _def.featured;
            if (key == null) return;
            if (Specials.Base(key) == "tea")
            {
                if (_heat > 0) return;
                if (_cups == 0) { TapKettle(); return; }
                var customer = OldestWanting(o => o.kind == Kind.Special && o.special == key, out int index);
                if (customer == null) { Kick(_feature); return; }
                _cups--;
                RefreshSupplies();
                var fly = Spr(_playRoot, "Special/" + key, OBubble);
                Fit(fly, 635f, 367f, 48f, 31f);
                Fx.Fly(fly, _playRoot.TransformPoint(D(customer.x - 20f, 200f)), .38f, .7f, .6f);
                int price = customer.gift ? 0 : customer.items[index].Price();
                customer.paid += price;
                customer.served[index] = true;
                Extras.Report("tea", 1);
                Sound.Play("serve", .8f);
                Haptics.Play(Haptics.Kind.Light);
                AfterServe(customer, customer.items[index]);
                return;
            }
            var plate = Selected;
            if (plate == null || !Specials.Accepts(key, plate.content)) { Kick(_feature); return; }
            plate.content = Item.Featured(key);
            Sound.Play("place", .8f);
            Fx.Pop(_feature.transform, .06f);
            Changed(plate);
        }

        void TapKettle()
        {
            if (!_def.tea) return;
            if (_heat > 0) return;
            if (_cups == 0)
            {
                _heat = Upgrades.TeaTime; _teaBar.Set(0, Teal); RefreshSupplies();
                Sound.Play("kettle", .38f, 0f);
                return;
            }
            if (ServeTea()) { _cups--; RefreshSupplies(); return; }
            Kick(_kettle);
        }

        /// <summary>A glass of tea for the first customer waiting for one: it flies from the kettle.</summary>
        bool ServeTea(Customer target = null)
        {
            int i = -1;
            var c = target == null ? OldestWanting(o => o.kind == Kind.Tea, out i) : target;
            if (target != null) i = WantedIndex(target, o => o.kind == Kind.Tea);
            if (c == null || i < 0) return false;
            c.items[i].tea--;
            if (!c.gift) c.paid += 4;
            var fly = Spr(_playRoot, "Dishes/icon_tea", OBubble);
            var tp0 = K(TeaX, TeaY);
            Center(fly, tp0.x, tp0.y, 30f);
            Fx.Fly(fly, _playRoot.TransformPoint(D(c.x - 20f, 200f)), 0.38f, 0.7f, 0.6f);
            Sound.Play("pour", .47f, 0f);
            LaterInShift(.29f, () => Sound.Play("glass", .58f, 0f));
            Haptics.Play(Haptics.Kind.Light);
            if (c.items[i].tea <= 0) c.served[i] = true;
            Extras.Report("tea", 1);
            AfterServe(c, c.items[i]);
            return true;
        }

        static void Later(float seconds, Action a)
        {
            float t = 0f;
            Fx.Run(dt => { t += dt; if (t < seconds) return true; a(); return false; });
        }

        int _shiftVoiceEpoch;
        internal static bool VoiceStillRelevant(int scheduledEpoch, int currentEpoch, bool playing)
            => playing && scheduledEpoch == currentEpoch;

        // A delayed reaction belongs to the shift that scheduled it, not a newly restarted level or a result screen.
        void LaterInShift(float seconds, Action action)
        {
            int scheduledEpoch = _shiftVoiceEpoch;
            Later(seconds, () => { if (VoiceStillRelevant(scheduledEpoch, _shiftVoiceEpoch, _mode == Mode.Playing)) action(); });
        }

        /// <summary>"+n" with a coin rising from the counter; the HUD coin counter bumps when it lands.</summary>
        void FloatCoins(int n, float cx, float cy, bool tip = false)
        {
            if (n <= 0) return;
            var g = new GameObject("coins").transform;
            g.SetParent(_playRoot, false);
            Center(Spr(g, "UI/icon_coin", OBubble + 2), cx + 16f, cy, tip ? 15f : 18f);
            Number(g, "+" + n, cx - 10f, cy, OBubble + 2, tip ? 26f : 30f, true);
            Fx.SpringIn(g, 0.25f, 0.4f);
            Fx.FloatAway(g, 0.45f, 0.9f);
            Sound.Play("coin", 0.5f);
        }

        void AfterServe(Customer c, Item delivered)
        {
            Sound.FinishCustomerVoice(c);
            c.talkUntil = 0f;
            c.meal = delivered;
            Recipes.Record(delivered);
            if (!c.gift) RecordSale(delivered);
            if (c.Done)
            {
                _fed++;
                _serviceTime += c.waiting;
                Friends.RecordVisit(c.gaitId);
                if (_coaching && c.arrivalId == LessonTargetArrival(_level)) { EndCoach(); GuideFlash("done", 1.8f); }
                if (_level == 1 && _fed == 1 && Application.isPlaying) { GuideFlash("done", 1.8f); Sound.Uncle("ya_waly"); }
                Extras.Report("serve", 1);
                if (!c.gift)
                {
                    Combo(c);
                    float ratio = c.patienceMax > 0f ? c.patience / c.patienceMax : 0f;
                    bool fastEligible = _level > 1 || _variant != PlayVariant.Story;
                    if (fastEligible && ratio > .87f) _perfect++;
                    _tips += ShiftEconomy.Tip(ratio, c.gaitId == 11);
                    int earned = ShiftEconomy.Payout(c.paid, ratio, fastEligible, c.gaitId == 11, _streak);
                    _coins += earned;
                    FloatCoins(earned, c.x + 30f, 140f);
                }
                Leave(c, true);
            }
            else { c.patience = Mathf.Min(c.patienceMax, c.patience + 3f); BuildTicket(c); Emote(c, "heart", 0.9f); }
            RefreshHud();
        }

        void RecordSale(Item delivered)
        {
            if (delivered == null) return;
            foreach (var entry in _sales)
                if (entry.item.Same(delivered)) { entry.count++; return; }
            _sales.Add(new SaleEntry { item = delivered.Clone(), count = 1 });
        }

        // back-to-back serves: each happy customer within ComboGap of the last one grows the streak
        const float ComboGap = 5.5f;
        int _streak;
        float _lastServe = -99f;

        void Combo(Customer c)
        {
            _streak = _clock - _lastServe <= ComboGap ? Mathf.Min(5, _streak + 1) : 1;
            _lastServe = _clock;
            if (_streak >= 2) Extras.Report("combo", _streak);
            if (_streak < 2) return;
            int n = Mathf.Min(_streak, 5);
            var g = new GameObject("combo").transform;
            g.SetParent(_playRoot, false);
            var badge = Center(Spr(g, "Text/combo_" + n, OBubble + 6), 380f, 150f, 40f + n * 4f);
            badge.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-7f, 7f));
            Fx.SpringIn(g, 0.35f, 0.3f);
            Later(0.55f, () => { if (g != null) Fx.FloatAway(g, 0.35f, 0.7f); });
            Sound.Play("combo_" + n, 0.75f, 0.01f);
            Haptics.Play(n >= 4 ? Haptics.Kind.Success : Haptics.Kind.Light);
            if (n >= 4) Fx.Confetti(_playRoot, _playRoot.TransformPoint(D(380f, 150f)), 18 + n * 4, OBubble + 5);
            if (n >= 3) { Cheer(); _cheerUntil = Time.time + 1.4f; }
        }

        void Leave(Customer c, bool happy)
        {
            if (!happy && _cups == 0)
                for (int i = 0; i < c.items.Count; i++)
                    if (!c.served[i] && c.items[i].kind == Kind.Tea) { _missedTea++; break; }
            c.leaving = true;
            c.happy = happy;
            if (!happy) c.meal = null;
            if (c.emote != null) { Kill(c.emote.gameObject); c.emote = null; }
            c.leaveT = 0f;
            c.lastFoot = -1;
            _slots[c.slot] = null;
            if (c.recipeHit != null) { _hits.Remove(c.recipeHit); c.recipeHit = null; }
            if (c.ticketHit != null) { _hits.Remove(c.ticketHit); c.ticketHit = null; }
            Kill(c.ticket.gameObject);
            if (happy)
            {
                c.bubble = Spr(_playRoot, "Text/bubble", OBubble);
                Center(c.bubble, c.x, 70f);
                Fx.SpringIn(c.bubble.transform, 0.3f, 0.4f);
                // The reaction voice starts after the last bite.
                if (Random.value < 0.65f) { float r = Random.value; LaterInShift(0.45f, () => Sound.Uncle(r < 0.4f ? "ya_waly" : r < 0.7f ? "bilhana" : "kol_elneam")); }
                Haptics.Play(Haptics.Kind.Medium);
                Cheer();
                Fx.Puffs(_playRoot, _playRoot.TransformPoint(D(c.x, 120f)), new Color(1f, 0.85f, 0.3f, 0.9f), 5, 0.1f, 0.6f, 0.7f, OBubble - 1, 0.35f);
            }
            else
            {
                Sound.FinishCustomerVoice(c);
                c.talkUntil = 0f;
                c.body.color = new Color(1f, 0.82f, 0.78f, 1f);
                Talk(c, Sound.Voice(c.voice, "angry", c));
                Sound.Play("huff", 0.6f);
                Haptics.Play(Haptics.Kind.Fail);
                LaterInShift(0.5f, () => Sound.Uncle("maalesh"));
                _streak = 0;
                Upset();
                Fx.Puffs(_playRoot, _playRoot.TransformPoint(D(c.x, 90f)), new Color(0.35f, 0.3f, 0.28f, 0.6f), 4, 0.14f, 0.4f, 0.9f, OBubble - 1, 0.2f);
            }
            _leaving.Add(c);
            _freeAt[c.slot] = _clock + (_variant == PlayVariant.Rush ? GameModes.RushGap(60f - _timeLeft)
                : _variant == PlayVariant.Endless ? 2.3f : _def.ReturnGap(_fed));
            RefreshKitchen();
        }

        // One full software-composited portrait per tick keeps two or three simultaneous customers from
        // blocking the same frame. Overdue customers gain priority, so an idle customer cannot starve.
        internal static float PaintUrgency(float now, float deadline, bool active)
            => now - deadline + (active ? .04f : 0f);

        void TickCustomers(float dt)
        {
            float now = Time.time, best = float.NegativeInfinity;
            Customer paint = null;
            void Consider(Customer candidate, bool active, bool arriving = false)
            {
                if (candidate == null || (!arriving && now < candidate.gaitNextPaint)) return;
                float urgency = PaintUrgency(now, candidate.gaitNextPaint, active);
                if (paint == null || urgency > best) { paint = candidate; best = urgency; }
            }
            foreach (var guest in _slots)
                if (guest != null)
                    Consider(guest, guest.x < guest.targetX || now < guest.talkUntil,
                        guest.x < guest.targetX && guest.x + 520f * dt >= guest.targetX);
            foreach (var guest in _leaving)
                Consider(guest, (guest.happy && guest.meal != null && guest.leaveT < 2.07f) || now < guest.talkUntil);
            bool painted = false;
            for (int s = 0; s < _slots.Length; s++)
            {
                var c = _slots[s];
                if (c == null) continue;
                if (c.x < c.targetX)
                {
                    c.x = Mathf.Min(c.targetX, c.x + 520f * dt);
                    c.phase += dt * 14f;
                    // the web's walk: the stride clock and the effort of it, which the compositor turns into the bob
                    c.gaitClock += dt;
                    c.gaitStep = c.gaitClock / 0.475f;
                    c.yaw = Mathf.SmoothStep(0, 1, (c.targetX - c.x) / (520f * .54f));
                    int foot = Mathf.FloorToInt(c.gaitStep);
                    if (c.yaw > .8f && foot != c.lastFoot) { c.lastFoot = foot; Sound.Footstep(); }
                    if (!painted && c == paint)
                    {
                        c.gaitNextPaint = now + WalkPaintInterval;
                        PaintCustomer(c, c.yaw); painted = true;
                    }
                    else if (c.x >= c.targetX) c.gaitNextPaint = Mathf.Min(c.gaitNextPaint, now);
                    FaceTick(c);
                    c.body.transform.localPosition = D(c.x, CustomerFeet);
                    if (c.x >= c.targetX) Arrived(c);
                    continue;
                }
                // breathing, and a nervous shake when patience runs low
                c.phase += dt * 2.2f;
                c.gaitClock += dt;
                c.gaitStep = c.yaw = 0f;
                if (!painted && c == paint)
                {
                    // idle breathing is carried by the transform, so an idle customer is only repainted as a safety
                    // net; speech and meals keep the action rate because they change the pixels
                    c.gaitNextPaint = now + (now < c.talkUntil ? ActionPaintInterval : IdlePaintInterval);
                    PaintCustomer(c); painted = true;
                }
                float breathe = 1f + 0.012f * Mathf.Sin(c.phase);
                c.body.transform.localScale = new Vector3(c.scale, c.scale * breathe, 1f);
                float shake = 0f;
                if (c.patienceMax > 0f && c.patience / c.patienceMax < 0.25f) shake = Mathf.Sin(Time.time * 40f) * 1.2f;
                // the breathing bob the drawing no longer carries, applied to the sprite every frame
                float bobNow = c.yaw < .01f && Time.time >= c.talkUntil
                    ? 0.45f * Mathf.Sin(c.gaitClock * 3f) : c.breath;
                c.body.transform.localPosition = D(c.x + shake, CustomerFeet) + new Vector3(0f, -bobNow * U, 0f);
                UpdateEmote(c);
                FaceTick(c);
                if (_shiftStarted && !_coaching) c.waiting += dt;
                if (_shiftStarted && !_coaching && c.patienceMax > 0f)
                {
                    c.patience -= dt;
                    float t = c.patience / c.patienceMax;
                    c.patienceBar?.Set(t);
                    if (c.patience <= 0f) { _angry++; Leave(c, false); }

                }
            }
            for (int i = _leaving.Count - 1; i >= 0; i--)
            {
                var c = _leaving[i];
                c.leaveT += dt;
                FaceTick(c);
                c.gaitClock += dt;
                float mealTime = c.happy && c.meal != null ? 2.07f : 0f;
                if (c.happy && c.leaveT >= mealTime && !c.spoke)
                {
                    c.spoke = true;
                    Talk(c, Sound.Voice(c.voice, "happy", c));
                }
                float react = Mathf.Max(0, c.leaveT - mealTime);
                float walk = Mathf.Max(0, react - .93f);
                c.yaw = Mathf.SmoothStep(0, 1, walk / .54f);
                c.gaitStep = walk / .475f;
                int foot = Mathf.FloorToInt(c.gaitStep);
                if (c.yaw > .8f && foot != c.lastFoot) { c.lastFoot = foot; Sound.Footstep(); }
                if (!painted && c == paint)
                {
                    c.gaitNextPaint = now + (c.leaveT < mealTime || now < c.talkUntil ? ActionPaintInterval : WalkPaintInterval);
                    PaintCustomer(c, c.yaw, c.leaveT < mealTime ? c.leaveT : 0, react, !c.happy); painted = true;
                }
                if (c.leaveT > .7f && c.bubble != null) Kill(c.bubble.gameObject);
                c.x += 520f * dt * c.yaw;
                c.body.transform.localPosition = D(c.x, CustomerFeet);
                if (c.x > W + 120f)
                {
                    ReleaseFigure(c);
                    _leaving.RemoveAt(i);
                }
            }
            if ((_variant == PlayVariant.Story && _arrived >= _def.total) || _endAt >= 0) return;
            // Let menu-time atlas warmup finish before the first arrival; otherwise the first customer can force
            // several synchronous GPU readbacks into a single gameplay frame.
            if ((Application.isPlaying && GaitFigure.WarmupPending && !GaitFigure.Warmed) || _clock < _nextSpawn) return;
            for (int s = _slots.Length - 1; s >= _slots.Length - _def.slots; s--)   // the slot nearest the cook first
            {
                if (_slots[s] != null || _clock < _freeAt[s]) continue;
                bool occupied = false;
                foreach (var guest in _leaving)
                    if (guest.slot == s && guest.x < guest.targetX + 100f) { occupied = true; break; }
                if (occupied) continue;
                Spawn(s);
                _nextSpawn = _clock + (_variant == PlayVariant.Rush ? Mathf.Min(.85f, GameModes.RushGap(60f - _timeLeft)) : .85f);
                break;
            }
        }

        int Waiting() { int n = 0; foreach (var c in _slots) if (c != null) n++; return n; }

        static void ReleaseFigure(Customer c)
        {
            if (c.body != null)
            {
                if (c.gaitTex != null && c.body.sprite != null && c.body.sprite.texture == c.gaitTex)
                    Kill(c.body.sprite);
                Kill(c.body.gameObject);
            }
            Kill(c.gaitTex);
        }

        void ClearCustomers()
        {
            for (int s = 0; s < _slots.Length; s++)
            {
                if (_slots[s] == null) continue;
                if (_slots[s].recipeHit != null) _hits.Remove(_slots[s].recipeHit);
                if (_slots[s].ticketHit != null) _hits.Remove(_slots[s].ticketHit);
                ReleaseFigure(_slots[s]);
                Kill(_slots[s].ticket.gameObject);
                _slots[s] = null;
            }
            foreach (var c in _leaving)
            {
                ReleaseFigure(c);
                if (c.bubble != null) Kill(c.bubble.gameObject);
            }
            _leaving.Clear();
        }

        // ---------------------------------------------------------------- the shift

        enum Mode { Map, Intro, Playing, Paused, Won, Lost }
        Mode _mode = Mode.Map;
        PlayVariant _variant = PlayVariant.Story;
        int _hood;                  // the neighbourhood the map shows (and the one being played)
        Mode _seenMode = (Mode)(-1);

        /// <summary>Frame rate and crash-report context follow the screen: smooth in play, gentle in menus.</summary>
        void WatchMode()
        {
            FrameRate.Tick(Time.unscaledDeltaTime);
            if (_mode == _seenMode) return;
            _seenMode = _mode;
            FrameRate.Mode(_mode == Mode.Playing);
            Diagnostics.Set("screen", _mode.ToString());
            Diagnostics.Set("level", _level.ToString());
            Diagnostics.Breadcrumb(_mode + " " + _level);
        }
        float _timeLeft;
        bool _shiftStarted;
        sealed class SaleEntry { public Item item; public int count; }
        readonly List<SaleEntry> _sales = new List<SaleEntry>();
        int _fed, _angry, _coins, _bankedCoins, _perfect, _wasted, _tips, _audioWave, _lastBurnFill, _missedTea;
        float _serviceTime;
        int _weeklyCreditedWeek, _weeklyCredited;
        bool _dailyFastBonus, _weeklyPrizeEarned;
        bool _homeActive, _marketFromHome;
        bool _extraUsed;
        float _endAt = -1f;

        /// <summary>
        /// Measures what the screen actually uses: every sprite drawn on the play screen with its texture size
        /// beside the size it is drawn at, in device pixels. A texture stored larger than the biggest size it is
        /// ever drawn at is bytes that can go without changing a pixel on screen; this is how that list gets
        /// measured rather than guessed. Off unless MAEDA_SPRITEDUMP=1, so nothing ships with it on.
        /// </summary>
        static bool _spriteDumpDone;
        void DumpSpriteTable()
        {
            if (_spriteDumpDone) return;
            _spriteDumpDone = true;
            if (Environment.GetEnvironmentVariable("MAEDA_SPRITEDUMP") != "1") return;
            float scale = Screen.height / H;
            var textures = new HashSet<Texture>();
            long bytes = 0;
            int rows = 0;
            foreach (var sr in _root.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (sr.sprite == null) continue;
                var b = sr.bounds;
                float dw = b.size.x / U * scale, dh = b.size.y / U * scale;
                var t = sr.sprite.texture;
                if (textures.Add(t)) bytes += (long)t.width * t.height * 4;
                Debug.Log("[Maeda] sprite " + sr.name + " tex " + t.width + "x" + t.height
                    + " drawn " + dw.ToString("0") + "x" + dh.ToString("0") + " px ratio "
                    + (dw > 0f ? (t.width / dw).ToString("0.00") : "-"));
                rows++;
            }
            Debug.Log("[Maeda] sprite table: " + rows + " renderers, " + textures.Count + " textures, "
                + (bytes / 1048576) + " MB stored, screen " + Screen.width + "x" + Screen.height
                + " scale " + scale.ToString("0.000"));
        }

        void StartLevel(int n, PlayVariant variant = PlayVariant.Story)
        {
            _shiftVoiceEpoch++;
            _homeActive = false;
            _variant = variant;
            _level = Mathf.Clamp(n, 1, LevelDef.Total);
            _hood = LevelDef.HoodOf(_level);
            _def = LevelDef.ForVariant(_level, _variant);
            _expanded = Save.Expanded;
            _coaching = false;
            _coachSkip.gameObject.SetActive(false);
            _hintArrow.gameObject.SetActive(false);
            StopSpeech();
            ClearCustomers();
            _streak = 0; _lastServe = -99f; _upsetUntil = -1f;
            _fed = 0; _angry = 0; _coins = 0; _bankedCoins = 0; _perfect = 0; _wasted = 0; _tips = 0; _lastBurnFill = 0; _missedTea = 0; _serviceTime = 0f; _sales.Clear(); _dailyFastBonus = false; _weeklyPrizeEarned = false; _weeklyCreditedWeek = int.MinValue; _weeklyCredited = 0; _extraUsed = false; _endAt = -1f; _shownCoins = -1; _shownFed = -1;
            _timeLeft = _variant == PlayVariant.Rush ? 60f : _def.time;
            _audioWave = 1;
            _shiftStarted = false;
            _clock = 0f; _streetClock = 0f;
            _nextSpawn = .3f;
            _arrived = _burnt = 0;
            Array.Clear(_freeAt, 0, _freeAt.Length);
            CancelPlateHold();
            ResetKitchen();
            // The street is the play screen's backdrop now, as on the web; the old per-hood wall art is kept for the
            // map screens only, so this is guarded rather than drawn.
            if (_wall != null) _wall.sprite = Art(WallOf(_def.hood));
            PlaceStreet();
            StreetTraffic.Restart();
            StreetActors.Restart();
            StreetWeather.Set(_level, DateTime.Now.Month - 1);
            HoodLight(_playRoot, ref _playTint, _def.hood, OFood + 1);
            _kettle.gameObject.SetActive(true);      // the web draws the kettle on every day
            _cheese.gameObject.SetActive(_def.cheese);
            _mapRoot.gameObject.SetActive(false);
            _playRoot.gameObject.SetActive(true);
            _hudRoot.gameObject.SetActive(true);
            RefreshHud();
            _pose = "";                 // the outfit may have changed in the market
            CookPose("point");
            ApplyDecos();
            Sound.StartShift();
            Sound.Street(true);
            _hintIdle = 0f;
            _guideFlashUntil = 0f;
            Guide("");
            // The legacy neighborhood entrance used unrelated prototype artwork and flashed over the new kitchen.
            // Go directly to the level introduction, which retains the optional tutorial and start controls.
            ShowIntro();
            // What is on screen in the first second of a level, named, so a report of "a broken level picture"
            // can be matched to a screen instead of guessed at.
            Debug.Log("[Maeda] level " + _level + " start: mode " + _mode + ", panel "
                + (_panel != null ? _panel.name : "none") + ", play " + _playRoot.gameObject.activeSelf);
            Later(0.25f, () => Debug.Log("[Maeda] level " + _level + " at 0.25 s: mode " + _mode + ", panel "
                + (_panel != null ? _panel.name : "none") + ", coaching " + _coaching));
            Later(1f, () => Debug.Log("[Maeda] level " + _level + " at 1 s: mode " + _mode + ", panel "
                + (_panel != null ? _panel.name : "none") + ", coaching " + _coaching));
            Later(1.2f, DumpSpriteTable);
        }

        /// <summary>
        /// The first time in a neighbourhood: its street fills the screen, عم إبراهيم's cart rolls in from the right
        /// with dust at the wheels, the neighbourhood's name drops in, and he says «يلا بينا». A tap skips it.
        /// </summary>
        void Entrance(int hood, Action done, bool still = false)
        {
            _mode = Mode.Intro;
            _layer = Layer.Panel;
            var g = new GameObject("entrance").transform;
            g.SetParent(_overlayRoot, false);
            Box(g, WallOf(hood), 0f, H, 1f, OOverlay + 1);
            Box(g, "Backgrounds/map_ground", 0f, H, 1f, OOverlay + 1);
            SpriteRenderer tint = null;
            HoodLight(g, ref tint, hood, OOverlay + 3);
            var cartRoot = new GameObject("cart").transform;
            cartRoot.SetParent(g, false);
            Box(cartRoot, "Cart/foul_cart", 0f, 372f, 1f, OOverlay + 2);
            var title = Center(Spr(g, HoodTitle(hood), OOverlay + 5), W / 2f + 150f, 120f, 70f);
            title.gameObject.SetActive(still);
            if (still) { cartRoot.localPosition = new Vector3((230f - 24f) * U, 0f, 0f); return; }   // screenshot: the last frame

            bool finished = false;
            void Finish()
            {
                if (finished) return;
                finished = true;
                _hits.RemoveAll(h => h.layer == Layer.Panel && h.priority == 99);
                if (g != null) Kill(g.gameObject);
                done();
            }
            AddHit(Layer.Panel, -50f, -50f, W + 100f, H + 100f, Finish, null, 99);

            float t = 0f, startX = W + 40f, endX = 230f;
            float puff = 0f;
            Sound.Footstep();
            Fx.Run(dt =>
            {
                if (finished || cartRoot == null) return false;
                t += dt;
                float k = Mathf.Clamp01(t / 1.7f);
                float e = 1f - Mathf.Pow(1f - k, 3f);
                float x = Mathf.Lerp(startX, endX, e);
                float bob = k < 1f ? Mathf.Abs(Mathf.Sin(t * 14f)) * 3f * (1f - k) : 0f;
                cartRoot.localPosition = new Vector3((x - 24f) * U, bob * U, 0f);
                puff -= dt;
                if (k < 0.95f && puff <= 0f)
                {
                    puff = 0.12f;
                    var dust = new Color(0.82f, 0.72f, 0.58f, 0.7f);
                    Fx.Puffs(g, g.TransformPoint(D(x + 70f, 362f)), dust, 2, 0.22f, 0.25f, 0.6f, OOverlay + 4);
                    Fx.Puffs(g, g.TransformPoint(D(x + 270f, 362f)), dust, 2, 0.22f, 0.25f, 0.6f, OOverlay + 4);
                }
                if (t >= 1.5f && !title.gameObject.activeSelf)
                {
                    title.gameObject.SetActive(true);
                    Fx.SpringIn(title.transform, 0.45f, 0.4f);
                    Sound.Play("unlock", 0.8f);
                    Sound.Uncle("yalla", "ya_waly");
                }
                if (t >= 3.6f) { Finish(); return false; }
                return true;
            });
        }

        // The animation rate has to be a number in the log, not an impression: frames per second and compositor
        // paints per second, printed every five seconds. The web redraws each customer every frame.
        static float _perfT;
        static int _perfFrames, _perfPaints;

        void Update()
        {
            _perfFrames++;
            _perfT += Time.unscaledDeltaTime;
            if (_perfT >= 5f)
            {
                Debug.Log("[Maeda] perf " + (_perfFrames / _perfT).ToString("0.0") + " fps, "
                    + (_perfPaints / _perfT).ToString("0.0") + " customer paints/s, " + _mode + ", "
                    + (_slots[0] != null ? 1 : 0) + (_slots[1] != null ? 1 : 0) + (_slots[2] != null ? 1 : 0)
                    + " at counter, " + _leaving.Count + " leaving");
                _perfT = 0f; _perfFrames = 0; _perfPaints = 0;
            }
            FitCamera();
            // once, a few seconds in, when the play screen has been laid out and the ring and pin have been placed
            if (!_layoutLogged && Time.time > 3f && _playRoot != null && _playRoot.gameObject.activeInHierarchy) LogLayout();
            TickPlateHold();
            HandleTaps();
            TickVolumeDrag();
            CookingSounds();
            WatchMode();
            CloudSave.Tick();
            if (_mode != Mode.Playing) return;
            Step(Mathf.Min(Time.deltaTime, 0.1f));
        }

        void LateUpdate()
        {
            // The clipped foreground hand is the same illustration as the host. Copy the final animated transform
            // after breathing, leaning and any reaction effects so the two parts never separate over the pot.
            if (_cook == null || _ladleFront == null) return;
            _ladleFront.transform.localPosition = _cook.transform.localPosition;
            _ladleFront.transform.localRotation = _cook.transform.localRotation;
            _ladleFront.transform.localScale = _cook.transform.localScale;
        }

        void Step(float dt)
        {
            _clock += dt;
            if (!FrameRate.Battery)
            {
                _streetClock += dt;
                StreetTraffic.Advance(_streetClock);
                StreetActors.Advance(_streetClock);
                StreetWeather.Advance(_streetClock);
            }
            if (_endAt < 0)
            {
                if (_shiftStarted)
                {
                    if (!_coaching && _variant != PlayVariant.Endless) _timeLeft = Mathf.Max(0, _timeLeft - dt);
                    if (_variant == PlayVariant.Rush && !_coaching)
                    {
                        int wave = GameModes.Wave(60f - _timeLeft);
                        if (wave > _audioWave)
                        {
                            _audioWave = wave;
                            Sound.Play("combo_3", .47f, 0f);
                            if (wave == 3)
                            {
                                if (Sound.MusicOn) Sound.Music("play");
                                Sound.Uncle("kol_elneam");
                            }
                            else Sound.Uncle("yalla");
                        }
                    }
                    TickKitchen(dt);
                }
            }
            TickCustomers(dt);
            if (_cheerUntil > 0f && Time.time > _cheerUntil) { _cheerUntil = -1f; CookPose("point"); }
            TickCook();
            TickHint(dt);
            UpdateGlows();
            bool giftWaiting = false;
            foreach (var guest in _slots) if (guest != null && guest.gift) giftWaiting = true;
            if (_variant != PlayVariant.Story && _shiftStarted && GameModes.Finished(_variant, _angry, _timeLeft))
            { FinishVariant(); return; }
            if (_variant == PlayVariant.Story && _endAt < 0 && (_fed + _angry >= _def.total || _timeLeft <= 0 || _angry > _def.total - _def.goal))
            {
                if (giftWaiting || _fed < _def.goal) { Lose(); return; }
                _endAt = _clock + (_timeLeft <= 0 ? .1f : 2.85f);
            }
            if (_endAt >= 0f && _clock >= _endAt) { Win(); return; }

            RefreshClock();
        }

        // ---------------------------------------------------------------- balance bot

        /// <summary>
        /// Plays a level without drawing, faster than real time, to check it can be won: every <paramref name="reaction"/>
        /// seconds the bot taps where the in-game hint arrow would point (the next useful step). Returns
        /// "won stars timeLeft fed goal angry". Used by the editor's balance check, never in the game.
        /// </summary>
        public static Action<string> SimLog;

        public string Simulate(int level, float reaction, int seed)
        {
            Init();
            Random.InitState(seed);
            StartLevel(level);
            ClosePanel();
            _layer = Layer.Play;
            _mode = Mode.Playing;
            const float dt = 1f / 30f;
            float next = reaction, limit = _def.time + 5f;
            int stars = 0;
            while (_clock < limit)
            {
                Fx.Step(dt);
                Step(dt);
                if (_mode == Mode.Won) { stars = Save.StarsOf(level); break; }
                if (_mode != Mode.Playing) break;
                next -= dt;
                if (next > 0f) continue;
                next = reaction * Random.Range(0.8f, 1.25f);
                var t = NextHint();
                if (t == null) continue;
                // the arrow sits on an object's top edge; a finger lands on the object, so try a little lower too
                Hit best = null;
                foreach (float dy in new[] { 0f, 10f, 20f, 32f })
                {
                    var w = new Vector2(t.Value.x * U, (H - t.Value.y - dy) * U);
                    foreach (var h in _hits)
                    {
                        if (h.layer != Layer.Play || !h.active() || !h.rect().Contains(w)) continue;
                        if (best == null || h.priority > best.priority) best = h;
                    }
                    if (best != null) break;
                }
                if (SimLog != null)
                {
                    var cust = new System.Text.StringBuilder();
                    foreach (var c in _slots) if (c != null) cust.Append($"[x{c.x:0}->{c.targetX:0} p{c.patience:0} items{c.items?.Count}]");
                    SimLog($"t{_clock:0.0} target({t.Value.x:0},{t.Value.y:0}) hit={(best == null ? "none" : best.rect().ToString())} fed{_fed} plates[{string.Join(",", _plates.ConvertAll(pl => pl.open ? (pl.content == null ? "_" : pl.content.kind.ToString()) : "x"))}] {cust}");
                }
                if (best != null) { _shiftStarted = true; best.tap(); }
            }
            bool won = _mode == Mode.Won;
            return $"{(won ? 1 : 0)} {stars} {Mathf.Max(0f, _timeLeft):0} {_fed} {_def.goal} {_angry}";
        }

        void Win()
        {
            int stars = _fed == _def.total && _burnt == 0 ? 3 : _fed >= _def.total - 1 ? 2 : 1;
            AwardFastDaily();
            AwardWeekly(true, stars);
            Save.Stars(_level, stars);
            BankCoins();
            if (stars == 3) Extras.Report("stars3", 1);
            if (_angry == 0) Extras.Report("noangry", 1);
            Extras.CheckAchievements();
            if (_level < LevelDef.Total) Save.Unlock(_level + 1);
            _mode = Mode.Won;
            ShowWin(stars);
        }

        void FinishVariant()
        {
            int stars = GameModes.Stars(_variant, _fed);
            AwardFastDaily();
            AwardWeekly(stars > 0, stars);
            BankCoins();
            Save.RecordBest(_variant, _fed);
            Extras.CheckAchievements();
            _mode = stars > 0 ? Mode.Won : Mode.Lost;
            StopSpeech();
            Sound.Street(false);
            var p = OpenPanel(PanelSheet.None);
            FitCenter(Spr(p, _variant == PlayVariant.Rush ? "Text/title_rush" : "Text/title_endless", OPanelItem), W / 2f, PanelTitleY, 300f);
            AddReceiptButton(p);
            for (int i = 0; i < 3; i++)
            {
                Center(Spr(p, i < stars ? "UI/icon_star" : "UI/icon_star_empty", OPanelItem + 1),
                    W / 2f + (1 - i) * 47f, 140f, i == 1 ? 42f : 35f);
            }
            if (_weeklyPrizeEarned || _dailyFastBonus) FitCenter(Spr(p, _weeklyPrizeEarned ? "Text/weekly_prize_earned" : "Text/fast_daily_bonus", OPanelItem), W / 2f, 168f, 240f);
            FitCenter(Spr(p, "Text/mode_served", OPanelItem), W / 2f + 64f, 190f, 90f);
            Number(p, _fed.ToString(), W / 2f - 16f, 190f, OPanelItem + 1, 25f);
            FitCenter(Spr(p, "Text/mode_best", OPanelItem), W / 2f + 64f, 222f, 90f);
            Number(p, Save.Best(_variant).ToString(), W / 2f - 16f, 222f, OPanelItem + 1, 25f);
            Center(Spr(p, "UI/icon_coin", OPanelItem + 1), W / 2f - 98f, 222f, 21f);
            Number(p, "+" + _coins, W / 2f - 135f, 222f, OPanelItem + 1, 23f);
            PanelButton(p, "Text/btn_retry", W / 2f + 78f, 270f,
                () => { var mode = _variant; ClosePanel(); StartLevel(_level, mode); });
            PanelButton(p, "Text/btn_map", W / 2f - 78f, 270f, () => Go(ShowJourneyFromGame));
            Sound.Play(stars > 0 ? "win" : "lose", .9f, 0f);
            if (stars > 0) Later(1.1f, () => { if (_panel == p) Sound.Uncle("madad_win", "madad_long"); });
            Pop(p);
        }

        void AwardWeekly(bool won, int stars)
        {
            if (_weeklyCreditedWeek != Weekly.Week) { _weeklyCreditedWeek = Weekly.Week; _weeklyCredited = 0; }
            int total = Weekly.Metric(Weekly.Challenge, _fed, _perfect, won, _burnt, stars, _variant);
            int additional = Mathf.Max(0, total - _weeklyCredited);
            if (Weekly.Record(additional)) _weeklyPrizeEarned = true;
            _weeklyCredited = Mathf.Max(_weeklyCredited, total);
        }

        void AwardFastDaily()
        {
            if (!Extras.ClaimFastDaily(_perfect)) return;
            _dailyFastBonus = true;
            _coins += 30;
        }

        void BankCoins()
        {
            int additional = ShiftEconomy.Unbanked(_coins, _bankedCoins);
            if (additional == 0) return;
            Save.Coins += additional;
            _bankedCoins += additional;
            Extras.Report("coins", additional);
        }

        void Lose()
        {
            AwardFastDaily();
            AwardWeekly(false, 0);
            BankCoins();
            Extras.CheckAchievements();
            _mode = Mode.Lost;
            Sound.Street(false);
            ShowLose();
        }

        // ---------------------------------------------------------------- HUD

        Transform _clockNum, _fedNum, _coinNum;
        SpriteRenderer _clockChip, _coinChip, _clockIcon;
        int _shownCoins = -1, _shownFed = -1;

        // HUD pills: centre x of each pill; the icon sits at its left end, the value in the rest.
        // These are the web game's own positions, read off its bar in design units 844 wide: the round pause button
        // at 78, the coin pill at 152, the day pill in the middle at 422, orders served at 622, the clock at 738.
        // The old row had the clock at 330 and the day pill at 448, close enough that the two pills overlapped and the
        // clock read as a second day pill.
        // Measured in headless Chrome on the web's own markup with a shift running: the coin pill is 97.5 by 36.66
        // at 109.64, 13.64, the day pill 142.31 by 36.95 at 350.84, 13.48, the orders pill 114.48 by 36.66 at
        // 565.05 and the clock 101.63 by 36.66 at 695.13, so their centres are 158.39, 422, 622.29 and 745.95. The
        // coin and clock icons are 44.45 across and overhang the pill's left edge.
        const float PauseX = 70.25f, CoinX = 158.39f, DayX = 422f, OrdersX = 622.29f, ClockX = 745.95f, HudY = 31.97f;
        const float PillH = 36.66f, CoinPillW = 97.5f, DayPillW = 142.31f, OrdersPillW = 114.48f, ClockPillW = 101.63f;
        const float HudIcon = 44.45f;
        // .round in the web's stylesheet: 12em = 46.8 across, a 0.68em #ffda60 border, the cyan gradient
        // (#48eeff, #07bce4 at half, #0774bf just past it) and a 0.52em #562015 shade outside the border
// Measured on the web's own play screen at 2 px per design unit: the blue disc is 42 across, its gold border 3.3,
        // the #562015 shade ring 2.5, and the HUD's em is 4.8 (the 10.4em .round in .pauseRow is 50 across with the
        // border on). Ours was a 46.8 disc at 78, which drew the button a tenth too big and 7.75 right of the web's.
        const float RoundBtnSize = 43f, RoundBtnBorder = 2.2f, RoundBtnShade = 2.2f, HudEm = 4.8f;
        const float RoundBtnOut = RoundBtnSize + 2f * (RoundBtnBorder + RoundBtnShade);
        const float WideBody = 157f, ChipBody = 110f;    // body widths of chip_wide and chip drawn 42 high

        void BuildHud()
        {
            // left edge: the round pause button, then the coin pill
            var pauseBtn = Spr(_hudRoot, null, OHud);
            pauseBtn.sprite = RoundButtonSprite();
            Center(pauseBtn, PauseX, HudY, RoundBtnOut + 16f);
            // .round svg is 60% of the element, border included, not of the blue disc inside it
            Center(Spr(_hudRoot, "UI/icon_pause", OHud + 1), PauseX, HudY, (RoundBtnSize + 2f * RoundBtnBorder) * 0.6f);
            AddHit(Layer.Play, PauseX - 26f, HudY - 25f, 52f, 50f, Pause, () => _mode == Mode.Playing, 5);
            _coinChip = Spr(_hudRoot, null, OHud);
            _coinChip.sprite = HudPillSprite(CoinPillW, PillH, Hex(0x43211c), Hex(0x824113), false);
            Center(_coinChip, CoinX, HudY, PillH + 12f);
            Center(Spr(_hudRoot, "UI/icon_coin", OHud + 1), CoinX - CoinPillW / 2f + 17.77f, 31.25f, HudIcon);
            // middle: the day pill, «الحسين، يوم ١» - the neighbourhood and the day, as the web writes it
            var dayPill = Spr(_hudRoot, null, OHud);
            dayPill.sprite = HudPillSprite(DayPillW, 36.95f, Hex(0x1ca5ae), Hex(0x01576b), true);
            Center(dayPill, DayX, 31.955f, 36.95f + 12f);
            // then orders served against the goal, with the clock at the right end of the bar
            var ordersPill = Spr(_hudRoot, null, OHud);
            ordersPill.sprite = HudPillSprite(OrdersPillW, PillH, Hex(0x43211c), Hex(0x824113), false);
            Center(ordersPill, OrdersX, HudY, PillH + 12f);
            // طلب, baked from the browser at four times the design scale like the day line: white at the web's 0.85
            // over the pill's own shadow. The sprite it replaces was a solid rgb(43,26,16) word, which is why it drew
            // dark on the brown pill where the web's is white. Its ink box on the web is 645..681 by 26..38.
            var orderWord = Spr(_hudRoot, "Text/word_order", OHud + 1);
            if (orderWord.sprite != null)
            {
                // the web's word is not the day line's size: .counter's range rect puts it in a 24.63 by 11.31 box at
                // 641.22, 26.31, so the bake is scaled by width to that box rather than drawn at its own pixel size
                // the web's box is 24.63 wide but its INK is 20: 645..664, which leaves a four-unit gap to the count at
                // 641.22. Drawing the bake at the box width made the word touch the count, so it is drawn at the ink's
                // own 20 units with its right edge on the web's 664.5
                const float bw = 20f, bwRight = 664.5f, bwMidY = 31.5f;
                float k = bw / (orderWord.sprite.rect.width / 4f);
                Center(orderWord, bwRight - bw / 2f, bwMidY, orderWord.sprite.rect.height / 4f * k);
            }
            _clockChip = Spr(_hudRoot, null, OHud);
            _clockChip.sprite = HudPillSprite(ClockPillW, PillH, Hex(0x43211c), Hex(0x824113), false);
            Center(_clockChip, ClockX, HudY, PillH + 12f);
            _clockIcon = Center(Spr(_hudRoot, "UI/icon_clock", OHud + 1), ClockX - ClockPillW / 2f + 22.23f, 31.25f, HudIcon);
        }

        /// <summary>Width in design units of everything drawn under a group.</summary>
        static float GroupWidth(Transform g)
        {
            bool any = false;
            Bounds b = default;
            foreach (var r in g.GetComponentsInChildren<SpriteRenderer>())
            {
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            return any ? b.size.x / U : 0f;
        }

        /// <summary>A number centred in the free part of a pill (right of its icon, as the web game draws it).</summary>
        Transform PillNumber(string text, float pillX, float body, float icon)
        {
            float free = body - icon;
            float cx = pillX + body / 2f - free / 2f - 2f;
            return Number(_hudRoot, text, cx, HudY, OHud + 1, 32f);     // digits are 36% ink: 32 gives ~12 units of number
        }

        /// <summary>A number in the left part of a pill, leaving room for a word at its right end (the orders pill
        /// reads «٠/٤ طلب» in the web's bar, the count first and the word after it).</summary>
        Transform PillNumberLeft(string text, float pillX, float body, float wordReserve)
        {
            float free = body - wordReserve;
            float cx = pillX - body / 2f + free / 2f + 4f;
            return Number(_hudRoot, text, cx, HudY, OHud + 1, 32f);
        }

        Transform _levelNum, _waveNum;
        int _shownWave = -1;

        void RefreshRushWave()
        {
            if (_variant != PlayVariant.Rush || _levelNum == null) return;
            int wave = GameModes.Wave(60f - _timeLeft);
            if (wave == _shownWave) return;
            _shownWave = wave;
            if (_waveNum != null) Kill(_waveNum.gameObject);
            _waveNum = Number(_levelNum, $"{wave}/3", 401f, 32f, OHud + 1, 18f, false, true);
        }

        void RefreshHud()
        {
            // Keep the neighbourhood, «يوم» and the number together and fit long names inside the pill.
            if (_levelNum != null) Kill(_levelNum.gameObject);
            _levelNum = new GameObject("level").transform;
            _levelNum.SetParent(_hudRoot, false);
            _shownWave = -1;
            // The day line, «الحسين، يوم 1», is ONE run of the web's own text, not words placed with gaps. Measured in
            // the browser (button.day, Baloo Bhaijaan 2 17.94px weight 800, white over rgba(58,34,36,.69) 1.61 down)
            // and in the web's own frame: the name-and-يوم run inks 382..471, 90 wide and 18 tall with its centre at
            // y 32.5, and the digit inks 371..375, 5 wide and 11 tall with its centre at 30. The port drew three
            // separate sprites with a 9-unit gap between each, which lost the comma entirely and spread the words out.
            // Text/day_prefix_N is that run baked from the browser in the game's own font at 4 px per design unit and
            // cropped to its ink: 95 by 22 for الحسين, 130 by 23 for السيدة زينب, 81 by 24 for العتبة, so it is drawn
            // at its own pixel size, 22 design units tall, not scaled to a guess.
            if (_variant != PlayVariant.Story)
            {
                FitCenter(Spr(_levelNum, _variant == PlayVariant.Rush ? "Text/hud_rush" : "Text/hud_endless", OHud + 1),
                    _variant == PlayVariant.Rush ? 447f : DayX, 32f, _variant == PlayVariant.Rush ? 54f : 116f);
                RefreshRushWave();
            }
            else
            {
                int hoodN = Mathf.Clamp(_def.hood + 1, 1, LevelDef.Hoods);
                var prefix = Spr(_levelNum, "Text/day_prefix_" + hoodN, OHud + 1);
                var num = Number(_levelNum, LevelDef.Local(_level).ToString(), 0f, 31f, OHud + 1, 17f, false, true);
                float nw = GroupWidth(num), pw = 0f;
                if (prefix.sprite != null)
                {
                    float ph = prefix.sprite.rect.height / 4f;
                    pw = prefix.sprite.rect.width / 4f;
                    float maxPrefix = DayPillW - 20f - nw - 4f;
                    if (pw > maxPrefix) { ph *= maxPrefix / pw; pw = maxPrefix; }
                    float left = DayX - (nw + 4f + pw) / 2f;
                    Center(prefix, left + nw + 4f + pw / 2f, 35f, ph);
                    num.localPosition += new Vector3((left + nw / 2f) * U, 0f, 0f);
                }
                else num.localPosition += new Vector3(DayX * U, 0f, 0f);
            }

            if (_fedNum != null) Kill(_fedNum.gameObject);
            // The order count stays in the same part of the pill in each mode.
            string fedText = _variant == PlayVariant.Story ? $"{Math.Min(_fed, _def.goal)}/{_def.goal}"
                : _variant == PlayVariant.Rush ? $"{_fed}/12" : _fed.ToString();
            _fedNum = Number(_hudRoot, fedText, 623.64f, HudY, OHud + 1, 20f, false, true);
            if (_coinNum != null) Kill(_coinNum.gameObject);
            // b#gold sits at 165.19..178.89 on the web's bar, centre 172.04
            _coinNum = Number(_hudRoot, _coins.ToString(), 172.04f, HudY, OHud + 1, 20f, false, true);
            if (_shownCoins >= 0 && _coins > _shownCoins) Fx.Pop(_coinChip.transform, 0.12f, 0.3f);
            if (_shownFed >= 0 && _fed > _shownFed) Fx.Pop(_fedNum, 0.3f, 0.3f);
            _shownCoins = _coins; _shownFed = _fed;
            _clockIcon.sprite = Art(_variant == PlayVariant.Endless ? "UI/icon_heart" : "UI/icon_clock");
            _shownSeconds = -1;
            RefreshClock();
        }

        int _shownSeconds = -1;

        void RefreshClock()
        {
            RefreshRushWave();
            int s = _variant == PlayVariant.Endless ? Mathf.Max(0, 3 - _angry) : Mathf.CeilToInt(Mathf.Max(0f, _timeLeft));
            if (s == _shownSeconds) return;
            _shownSeconds = s;
            if (_clockNum != null) Kill(_clockNum.gameObject);
            // b#time sits at 736.13..783.07 on the web's bar, centre 759.6
            _clockNum = Number(_hudRoot, _variant == PlayVariant.Endless ? s.ToString() : $"{s / 60}:{s % 60:00}", 761.6f, HudY, OHud + 1, 20f, false, true);
            bool low = _variant != PlayVariant.Endless && _mode == Mode.Playing && s <= 10 && s > 0 && _endAt < 0f;
            _clockChip.color = low ? new Color(1f, 0.62f, 0.55f, 1f) : Color.white;
            if (low) { Sound.Play("tick", 0.6f, 0f); Fx.Pop(_clockChip.transform, 0.12f, 0.25f); }
        }

        // ---------------------------------------------------------------- panels

        Transform _panel, _panelBody;

        const string PrivacyUrl = "https://ahmedoneplusone.github.io/ma2edat-privacy/";
        const float PanelTitleY = 83f;     // centre of the panel's green header
        /// <summary>The friend sheet's title centre, from the live web page: .sheet h2 is one global rule and runs
        /// 43.36 to 93.20, so its centre is 68.28. Unverified until a frame exists.</summary>
        /// <summary>Draw each panel on its own web sheet instead of the old 380-wide Text/panel. Off while the
        /// shipped state is the 380 the player has been looking at: on 22 Dec this file drew one 546-wide sheet
        /// behind all thirteen panels, which is the notebook's own width and wrong for twelve of them.</summary>
        const bool WebSheet = false;
        /// <summary>The web's .sheet box is centred at (422, 210.6) on the 844 x 390 design screen.</summary>
        const float WebSheetCy = 210.6f;
        /// <summary>
        /// One row per sheet class, measured on the live page at 844 x 390 where the overlay's font-size is
        /// 3.9px/em. .sheet itself is width 110em, but four classes override it, so there is no single panel
        /// size; the px here are getBoundingClientRect on the open sheet, and the em is the CSS rule that set it.
        ///   class        em    px width x height        build screens
        ///   .book        140   546      x 269.36        ShowModes, ShowWeekly (295.66 with four customer cards)
        ///   .workshop    142   553.8    x 239.89        ShowFriends, and the receipt: .sheet.workshop measured
        ///                                                today at 553.8 x 260.44 on (421.99, 210.59), h2 241.86 at
        ///                                                cy 72.73, body 508.8 x 207.66, close 42.89 at (690.04, 89.23)
        ///   .result      110   429      x 265.2         ShowWinLegacy, ShowLoseLegacy. Measured again today on the
        ///                                                live page through the dev hook: .sheet.result.won is
        ///                                                429 x 265.2 at (466.84, 210.6) - 44.84 right of centre -
        ///                                                with its h2 207.94 at cy 70.36, its body 384 x 198.77 at
        ///                                                (466.84, 213.52), the receipt tab 72.63 x 27.95 at
        ///                                                (633.58, 110.52), home and retry 46.8 square at
        ///                                                (350.93, 288.96) and (417.23, 288.96), and اليوم التالي
        ///                                                146.02 x 47.89 at (533.13, 288.96).
        ///   .leave       110   429      x 166.56        RequestLeave. Measured today: .sheet.leave is 429 x 166.56
        ///                                                on (422, 210.59), h2 252.61 at cy 119.67, body 384 x 107.92
        ///                                                at (422, 217.41), close 42.89 at (627.65, 136.16), اخرج
        ///                                                98.36 x 47.89 at (337.63, 247.43), كمّل اللعب 149.22 x 47.89
        ///                                                at (480.92, 247.43).
        ///   .prefs       133   518.69   x 259.95        ShowAudioSettings, ShowVolumeSettings, ShowCloudSettings
        ///   .support     131   510.89   x 215.14        the coin packs sheet (.support.bundles)
        ///   .brief       150   585      x 215.94        the day card, not an OpenPanel screen
        ///   .journey     174   678.59   x 271.19        the route sheet, not an OpenPanel screen
        ///   .store       200   780      x 347.11        the upgrade shop, not an OpenPanel screen
        /// Heights follow each sheet's own content, so a row is only right for the state the build draws.
        /// </summary>
        enum PanelSheet { None, Book, Workshop, Result, Leave, Prefs, Support }
        static readonly string[] SheetArt =
            { null, "Web/panel-sheet", "Web/sheet-workshop", "Web/sheet-result", "Web/sheet-leave", "Web/sheet-prefs", "Web/sheet-support" };
        static readonly float[] SheetW = { 0f, 545.87f, 553.8f, 429f, 429f, 518.69f, 510.89f };
        static readonly float[] SheetH = { 0f, 295.66f, 239.89f, 265.2f, 166.56f, 259.95f, 259.02f };
        const float BookTitleY = 68.28f;
        /// <summary>One class at a time: the friend sheet is the first screen moved to its own web box, and the
        /// other twelve still draw the 380 Text/panel until a build can show the rest.</summary>
        static readonly bool[] SheetOn = { false, true, true, false, false, true, false };
        /// <summary>The friend sheet's own numbers, from the live page (main.ts:365). The name is the sheet's h2,
        /// centre (421.98, 83.02). The rank, 35.83 x 27, sits at cx 510.13 and the bio, 176.3 x 27, at cx 404.07,
        /// both on the line whose centre is 135.34. Three story paragraphs are 508.8 wide, centres 173.18, 218.4
        /// and 263.62, a 45.22 pitch. The only control is the close, 42.89 square on (690.04, 99.51): the web has
        /// no pager and no portrait on this sheet.</summary>
        const float FriendNameX = 421.98f, FriendNameY = 83.02f;
        const float FriendRankX = 510.13f, FriendBioX = 404.07f, FriendLineY = 135.34f;
        const float FriendStoryX = 421.99f, FriendStoryY = 173.18f, FriendStoryGap = 45.22f, FriendStoryW = 508.8f;
        const float FriendFootX = 421.98f, FriendFootY = 300.63f;
        const float FriendCloseX = 690.04f, FriendCloseY = 99.51f, FriendCloseSize = 42.89f;
        const float WordInk = 0.56f;       // «المرحلة»: its ink is 56% of its picture's width, centred

        readonly List<Texture2D> _cardTex = new List<Texture2D>();
        readonly List<Sprite> _cardSprites = new List<Sprite>();
        /// <summary>The notebook's cards each render a customer, so the textures are made per panel and killed with it.</summary>
        void ClearCardFaces()
        {
            foreach (var sprite in _cardSprites) if (sprite != null) Kill(sprite);
            foreach (var tex in _cardTex) if (tex != null) Kill(tex);
            _cardSprites.Clear();
            _cardTex.Clear();
        }

        Transform OpenPanel(PanelSheet sheet = PanelSheet.Book, Action close = null, bool ownClose = false, bool dismiss = true)
        {
            EndVolumeDrag();
            ClearCardFaces();
            TakeDownPanel();
            _panel = new GameObject("panel").transform;
            _panel.SetParent(_overlayRoot, false);
            var dim = Block(_panel, -400f, -400f, W + 800f, H + 800f, new Color(0.08f, 0.05f, 0.03f, 0.62f), OOverlay);
            dim.name = "dim";
            // The web's own sheet for this screen, from the table above: its own width, its own baked art, and a
            // height taken from the state the screen actually draws. Text/panel is 380 wide, which is wrong too,
            // but it is the state the player has been looking at, so it stays until a build can show the rest.
            if ((WebSheet || SheetOn[(int)sheet]) && SheetArt[(int)sheet] != null)
                Stretch(Spr(_panel, SheetArt[(int)sheet], OPanel), W / 2f, WebSheetCy, SheetW[(int)sheet], SheetH[(int)sheet]);
            else
                Center(Spr(_panel, "Text/panel", OPanel), W / 2f, H / 2f);
            _panelBody = _panel;
            if (!ownClose)
            {
                float sw = SheetW[(int)sheet], sh = SheetH[(int)sheet];
                if (!((WebSheet || SheetOn[(int)sheet]) && SheetArt[(int)sheet] != null)) { sw = 380f; sh = 380f; }
                PanelShell(_panel, close ?? CloseToMap, W / 2f - sw / 2f, WebSheetCy - sh / 2f, sw, sh, dismiss);
            }
            Sound.Play("whoosh", 0.5f);
            _layer = Layer.Panel;
            _hits.RemoveAll(h => h.layer == Layer.Panel);
            return _panel;
        }

        /// <summary>
        /// Takes down the panel that is up, before another one is built over it. Every panel builder used to assign
        /// _panel without clearing the one before it, so opening one screen from another left both alive: two
        /// titles, two button rows a few units apart, old text sitting on new art. The page stack Ahmed saw as
        /// "the menus are fucked" is this. One call, in every builder, so it cannot be forgotten again.
        /// </summary>
        void TakeDownPanel()
        {
            if (_panel == null) return;
            _panel.gameObject.SetActive(false);
            Kill(_panel.gameObject);
            _panel = null;
            _panelBody = null;
            _hits.RemoveAll(h => h.layer == Layer.Panel);
        }

        void ClosePanel()
        {
            EndVolumeDrag();
            ClearCardFaces();
            if (_panel != null) { _panel.gameObject.SetActive(false); Kill(_panel.gameObject); }
            _panel = null;
            _hits.RemoveAll(h => h.layer == Layer.Panel);
        }

        /// <summary>
        /// A button that plays a rewarded ad and then gives its reward: the button with a little video badge on its
        /// left end. Returns the button (its parent holds the badge too, so hiding the parent hides both).
        /// </summary>
        SpriteRenderer RewardButton(Transform panel, string sprite, float cx, float cy, string placement, Action reward, float height = 0f)
        {
            var g = new GameObject("reward").transform;
            g.SetParent(panel, false);
            var b = Spr(g, sprite, OPanelItem);
            Center(b, cx, cy, height);
            float w = WidthOf(b);
            bool used = false;
            AddHit(Layer.Panel, b, () =>
            {
                if (used) return;
                used = true;
                Sound.Play("button", ClickVolume);
                Fx.Pop(b.transform, -0.08f, 0.12f);
                Ads.ShowRewarded(placement, reward, () => used = false);
            }, null, 0, 2f);
            return b;
        }

        void PanelButton(Transform panel, string sprite, float cx, float cy, Action tap)
        {
            var b = Spr(panel, sprite, OPanelItem);
            Center(b, cx, cy);
            AddHit(Layer.Panel, b, () => { Sound.Play("button", ClickVolume); Fx.Pop(b.transform, -0.08f, 0.12f); tap(); }, null, 0, 2f);
        }

        void RememberLesson()
        {
            if (_variant != PlayVariant.Story) return;
            PlayerPrefs.SetInt("maeda.lesson." + _level, 1);
            PlayerPrefs.Save();
        }

        void StartAfterIntro(bool guided, bool remember)
        {
            if (remember) RememberLesson();
            ClosePanel(); _layer = Layer.Play; _mode = Mode.Playing;
            Sound.Street(true);
            if (guided) BeginCoach();
            else Sound.Uncle("yalla", "ya_waly");
        }

        void ShowIntro()
        {
            _mode = Mode.Intro;
            string frame = "Web/lesson-" + _level;
            bool lesson = _variant == PlayVariant.Story && PlayerPrefs.GetInt("maeda.lesson." + _level, 0) == 0
                && Load(frame) != null;
            if (!lesson) { StartAfterIntro(false, false); return; }

            ClosePanel();
            TakeDownPanel();
            _panel = new GameObject("web lesson").transform;
            _panel.SetParent(_overlayRoot, false); _panelBody = _panel; _layer = Layer.Panel;
            var p = _panel;
            Backdrop(p);
            Stretch(Spr(p, frame, OPanel), 422f, 195f, 594f, 390f);
            Sound.Street(false);
            int slot = _level == 8 || _level == 10 ? 1 : 0;
            var item = _def.PreviewOrder(slot);
            var steps = Recipes.Steps(item);
            float gap = Mathf.Min(72f, 430f / Mathf.Max(1, steps.Count));
            for (int i = 0; i < steps.Count; i++)
            {
                string step = steps[i];
                float x = 422f + (steps.Count - 1 - 2f * i) * gap / 2f;
                Fit(Spr(p, Recipes.Art(step), OPanelItem + 1), x, 183f, gap - 10f, 42f);
                string label = step.StartsWith("special:") ? "book_" + step.Substring(8) : "recipe_" + step;
                Fit(Spr(p, "Text/" + label, OPanelItem + 2), x, 213f, gap - 4f, 16f);
                if (i + 1 < steps.Count) Fit(Spr(p, "Web/book-arrow", OPanelItem + 2), x - gap / 2f, 194f, 10f, 19f);
            }
            AddHit(Layer.Panel, 275f, 230f, 170f, 60f, () =>
            {
                Sound.Play("button", ClickVolume); StartAfterIntro(true, false);
            }, null, 3);
            AddHit(Layer.Panel, 452f, 230f, 115f, 60f, () =>
            {
                Sound.Play("button", ClickVolume); StartAfterIntro(false, true);
            }, null, 3);
            // The simulator cannot tap; start it without marking the lesson as seen.
            if (AutoPlay) Later(1f, () => { if (_mode == Mode.Intro && _panel == p) StartAfterIntro(false, false); });
        }

        /// <summary>Springs everything on a panel in except the dim layer behind it.</summary>
        static void Pop(Transform panel)
        {
            for (int k = 0; k < panel.childCount; k++)
            {
                var ch = panel.GetChild(k);
                if (ch.name == "dim") continue;
                Vector3 centre = new Vector3(W * U / 2f, H * U / 2f, 0f);
                var tr = ch;
                Vector3 home = tr.localPosition, sc = tr.localScale;
                float t = 0f;
                Fx.Run(dt =>
                {
                    if (tr == null) return false;
                    t += dt;
                    float e = Fx.EaseOutBack(Mathf.Clamp01(t / 0.32f));
                    float f = Mathf.LerpUnclamped(0.75f, 1f, e);
                    tr.localScale = sc * f;
                    tr.localPosition = centre + (home - centre) * f;
                    return t < 0.32f;
                });
            }
        }

        void Pause()
        {
            _mode = Mode.Paused;
            StopSpeech();
            Sound.Play("button", ClickVolume);
            Sound.Street(false);
            ShowSettings(true);
        }

        void RequestLeave(bool retry)
        {
            void LeaveShift()
            {
                if (retry) { var mode = _variant; ClosePanel(); StartLevel(_level, mode); }
                else Go(ShowHome);
            }
            if (!_shiftStarted) { LeaveShift(); return; }
            var p = OpenPanel(PanelSheet.Leave);
            FitCenter(Spr(p, retry ? "Text/title_leave_retry" : "Text/title_leave_map", OPanelItem), W / 2f, PanelTitleY, 300f);
            FitCenter(Spr(p, retry ? "Text/leave_note_retry" : "Text/leave_note_map", OPanelItem), W / 2f, 164f, 350f);
            PanelButton(p, retry ? "Text/btn_leave_retry" : "Text/btn_leave_map", W / 2f + 78f, 255f, LeaveShift);
            PanelButton(p, "Text/btn_leave_continue", W / 2f - 78f, 255f,
                () => { ClosePanel(); _layer = Layer.Play; _mode = Mode.Playing; Sound.Street(true); });
            Pop(p);
        }

        void ShowWin(int stars)
        {
            if (Ads.RewardedReady) { ShowWinLegacy(stars); return; }
            ShowWebResult(true, stars);
        }

        void ShowWinLegacy(int stars)
        {
            StopSpeech();
            var p = OpenPanel(PanelSheet.Result);
            Center(Spr(p, "Text/title_win", OPanelItem), W / 2f, PanelTitleY, 42f);
            AddReceiptButton(p);
            Sound.Play("win", 0.9f, 0f);
            Haptics.Play(Haptics.Kind.Success);
            Later(1.1f, () => { if (_mode == Mode.Won && _panel == p) Sound.Uncle("madad_win", "madad_long"); });
            Sound.Street(false);
            CookPose("cheer");
            var full = new List<SpriteRenderer>();
            for (int i = 0; i < 3; i++)
            {
                Center(Spr(p, "UI/icon_star_empty", OPanelItem), W / 2f + (1 - i) * 56f, 150f, i == 1 ? 54f : 44f);
                if (i < stars)
                {
                    var st = Center(Spr(p, "UI/icon_star", OPanelItem + 1), W / 2f + (1 - i) * 56f, 150f, i == 1 ? 54f : 44f);
                    st.gameObject.SetActive(false);
                    full.Add(st);
                }
            }
            // the stars land one by one, right to left as Arabic reads
            float wait = 0.45f;
            int shown = 0;
            Fx.Run(dt =>
            {
                if (p == null) return false;
                wait -= dt;
                if (wait > 0f) return true;
                var st = full[shown];
                if (st == null) return false;
                st.gameObject.SetActive(true);
                Fx.SpringIn(st.transform, 0.3f, 0.2f);
                Sound.Play("star_" + shown, 0.8f, 0f);
                Fx.Puffs(p, st.transform.position, new Color(1f, 0.85f, 0.3f, 0.9f), 5, 0.08f, 0.3f, 0.5f, OPanelItem + 2, 0.25f);
                shown++;
                wait = 0.32f;
                if (shown == full.Count) Fx.Confetti(p, new Vector3(W * U / 2f, H * U / 2f + 0.4f, 0f), 46, OPanelItem + 3);
                return shown < full.Count;
            });
            if (_weeklyPrizeEarned || _dailyFastBonus) FitCenter(Spr(p, _weeklyPrizeEarned ? "Text/weekly_prize_earned" : "Text/fast_daily_bonus", OPanelItem), W / 2f, 175f, 240f);
            // coins earned: number and coin as one pair; beside it, double them for watching a short video
            Transform coinRow = null;
            int earned = _coins;
            void DrawCoins(float cx)
            {
                if (coinRow != null) Kill(coinRow.gameObject);
                coinRow = new GameObject("coins").transform;
                coinRow.SetParent(p, false);
                var num = Number(coinRow, earned.ToString(), 0f, 201f, OPanelItem, 36f);
                float cw = GroupWidth(num);
                num.localPosition += new Vector3((cx - 14f) * U, 0f, 0f);
                Center(Spr(coinRow, "UI/icon_coin", OPanelItem), cx - 14f + cw / 2f + 16f, 201f, 26f);
            }
            bool canDouble = earned > 0 && Ads.RewardedReady;
            DrawCoins(canDouble ? W / 2f + 82f : W / 2f);
            if (canDouble)
            {
                SpriteRenderer dbl = null;
                dbl = RewardButton(p, "Text/btn_double", W / 2f - 52f, 201f, Ads.DoubleCoins, () =>
                {
                    Save.Coins += earned;           // the first share was banked in Win()
                    earned *= 2;
                    if (dbl != null) dbl.transform.parent.gameObject.SetActive(false);
                    DrawCoins(W / 2f);
                    Fx.SpringIn(coinRow, 0.35f, 0.5f);
                    Sound.Play("combo_4", 0.8f, 0f);
                    Sound.Play("coin", 0.7f);
                    Fx.Confetti(p, p.TransformPoint(D(W / 2f, 201f)), 24, OPanelItem + 3);
                }, 40f);
            }
            bool opensHood = _level % LevelDef.Count == 0 && _level < LevelDef.Total;
            if (!opensHood && !canDouble)
                Fit(Spr(p, "Text/result_tip_" + SuccessTip(stars, _fed, _def.total, _burnt), OPanelItem), W / 2f, 235f, 340f, 20f);
            if (opensHood)     // the last level of a neighbourhood opens the next
            {
                var note = Fit(Spr(p, "Text/hood_unlocked_" + LevelDef.HoodOf(_level + 1), OPanelItem), W / 2f, 238f, 340f, 23f);
                Fx.Pop(note.transform, 0.2f, 0.6f);
            }
            if (_level < LevelDef.Total) PanelButton(p, "Text/btn_next", W / 2f + 78f, 280f, () => Go(() => { ClosePanel(); StartLevel(_level + 1); }));
            else PanelButton(p, "Text/btn_retry", W / 2f + 78f, 280f, () => { ClosePanel(); StartLevel(_level); });
            PanelButton(p, "Text/btn_map", W / 2f - 78f, 280f, () => Go(ShowJourneyFromGame));
            Pop(p);
        }

        internal static string SuccessTip(int stars, int served, int total, int burnt)
        {
            if (stars >= 3) return "perfect";
            if (served >= total) return "all_burn";
            return burnt > 0 ? "no_burn" : "serve_all";
        }

        internal static string FailureTip(bool giftWaiting, int lastBurnFill, int missedTea, int teaRank, bool timedOut)
        {
            if (giftWaiting) return "gift";
            if (lastBurnFill == Fill.Fries) return "burn_fries";
            if (lastBurnFill == Fill.Taameya) return "burn_falafel";
            if (missedTea > 0 && teaRank < 3) return "tea";
            return timedOut ? "timeout" : "lost";
        }

        void ShowLose()
        {
            if (Ads.RewardedReady) { ShowLoseLegacy(); return; }
            ShowWebResult(false, 0);
        }

        void ShowLoseLegacy()
        {
            StopSpeech();
            var p = OpenPanel(PanelSheet.Result);
            Center(Spr(p, "Text/title_lose", OPanelItem), W / 2f, PanelTitleY, 44f);
            AddReceiptButton(p);
            Sound.Play("lose", 0.9f, 0f);
            Later(0.9f, () => { if (_mode == Mode.Lost && _panel == p) Sound.Uncle("maalesh"); });
            bool giftWaiting = false;
            foreach (var customer in _slots) if (customer != null && customer.gift) { giftWaiting = true; break; }
            string tip = FailureTip(giftWaiting, _lastBurnFill, _missedTea, Upgrades.Level("up_plates"), _timeLeft <= 0f);
            bool canExtend = !_extraUsed && _angry <= _def.total - _def.goal && Ads.RewardedReady;
            Fit(Spr(p, "Text/result_tip_" + tip, OPanelItem), W / 2f, canExtend ? 149f : 187f,
                canExtend ? 240f : 340f, canExtend ? 28f : 44f);
            if (_weeklyPrizeEarned || _dailyFastBonus) FitCenter(Spr(p, _weeklyPrizeEarned ? "Text/weekly_prize_earned" : "Text/fast_daily_bonus", OPanelItem), W / 2f, 225f, 240f);
            if (canExtend)
            {
                // a minute more for watching a short video (rewarded ad), once per level
                RewardButton(p, "Text/btn_extra", W / 2f, 196f, Ads.ExtraMinute, () =>
                {
                    _extraUsed = true; _timeLeft = 60f; _endAt = -1f; ClosePanel(); _layer = Layer.Play; _mode = Mode.Playing; Sound.Street(true);
                    Sound.Uncle("yalla", "ya_waly");
                });
            }
            PanelButton(p, "Text/btn_retry", W / 2f + 78f, 270f, () => { ClosePanel(); StartLevel(_level); });
            PanelButton(p, "Text/btn_map", W / 2f - 78f, 270f, () => Go(ShowJourneyFromGame));
            Pop(p);
        }

        void ShowWebResult(bool won, int stars)
        {
            StopSpeech(); ClosePanel();
            TakeDownPanel();
            _panel = new GameObject("web result").transform;
            _panel.SetParent(_overlayRoot, false); _panelBody = _panel; _layer = Layer.Panel;
            var p = _panel;
            Backdrop(p);
            string frame = !won ? "lose" : _level == LevelDef.Total ? "final" : stars == 3 ? "perfect" : "good";
            Stretch(Spr(p, "Web/result-" + frame, OPanel), 425f, 195f, 650f, 390f);
            Sound.Play(won ? "win" : "lose", .9f, 0f);
            Sound.Street(false);
            if (won) { Haptics.Play(Haptics.Kind.Success); CookPose("cheer"); }
            Later(won ? 1.1f : .9f, () =>
            {
                if (_panel != p || _mode != (won ? Mode.Won : Mode.Lost)) return;
                if (won) Sound.Uncle("madad_win", "madad_long"); else Sound.Uncle("maalesh");
            });

            float centre = won ? 466.8f : 422f;
            var full = new List<SpriteRenderer>();
            for (int i = 0; i < 3; i++)
            {
                float x = centre + (1 - i) * 63.6f, size = i == 1 ? 82f : 70f;
                Fit(Spr(p, "Web/result-star-empty", OPanelItem), x, 132f, size, size);
                if (won && i < stars)
                {
                    var star = Fit(Spr(p, "Web/result-star-full", OPanelItem + 1), x, 132f, size, size);
                    star.gameObject.SetActive(false); full.Add(star);
                }
            }
            if (full.Count > 0)
            {
                float wait = .45f; int shown = 0;
                Fx.Run(dt =>
                {
                    if (p == null) return false;
                    wait -= dt; if (wait > 0f) return true;
                    var star = full[shown]; if (star == null) return false;
                    star.gameObject.SetActive(true); Fx.SpringIn(star.transform, .3f, .2f);
                    Sound.Play("star_" + shown, .8f, 0f);
                    Fx.Puffs(p, star.transform.position, new Color(1f, .85f, .3f, .9f), 5, .08f, .3f, .5f, OPanelItem + 2, .25f);
                    shown++; wait = .32f;
                    if (shown == full.Count) Fx.Confetti(p, new Vector3(W * U / 2f, H * U / 2f + .4f, 0f), 46, OPanelItem + 3);
                    return shown < full.Count;
                });
            }
            Fit(Spr(p, "Web/result-smile", OPanelItem), centre - 76f, 191f, 31f, 31f);
            var score = Number(p, _fed + "/" + (won ? _def.total : _def.goal), centre - 30f, 191f, OPanelItem, 23f);
            Fit(Spr(p, "Web/result-coin", OPanelItem), centre + 30f, 191f, 31f, 31f);
            var coins = Number(p, "+" + _coins, centre + 72f, 191f, OPanelItem, 23f);
            foreach (var digit in score.GetComponentsInChildren<SpriteRenderer>()) digit.color = Hex(0x7b350e);
            foreach (var digit in coins.GetComponentsInChildren<SpriteRenderer>()) digit.color = Hex(0x7b350e);

            bool giftWaiting = false;
            foreach (var customer in _slots) if (customer != null && customer.gift) { giftWaiting = true; break; }
            bool opensHood = won && _level % LevelDef.Count == 0 && _level < LevelDef.Total;
            string tip = _weeklyPrizeEarned ? "Text/weekly_prize_earned" : _dailyFastBonus ? "Text/fast_daily_bonus"
                : opensHood ? "Text/hood_unlocked_" + LevelDef.HoodOf(_level + 1)
                : "Text/result_tip_" + (won ? SuccessTip(stars, _fed, _def.total, _burnt)
                    : FailureTip(giftWaiting, _lastBurnFill, _missedTea, Upgrades.Level("up_plates"), _timeLeft <= 0f));
            Fit(Spr(p, tip, OPanelItem), centre, 223f, 330f, 19f);

            float receiptX = won ? 597f : 552f;
            AddHit(Layer.Panel, receiptX, 76f, 74f, 34f, ShowReceipt, null, 3);
            AddHit(Layer.Panel, won ? 320f : 314f, 247f, 62f, 58f,
                () => { Sound.Play("button", ClickVolume); Go(ShowHome); }, null, 3);
            if (won)
            {
                AddHit(Layer.Panel, 386f, 247f, 62f, 58f,
                    () => { Sound.Play("button", ClickVolume); ClosePanel(); StartLevel(_level); }, null, 3);
                AddHit(Layer.Panel, 454f, 247f, 158f, 58f, () =>
                {
                    Sound.Play("button", ClickVolume);
                    if (_level < LevelDef.Total) Go(() => { ClosePanel(); StartLevel(_level + 1); });
                    else Go(ShowJourneyFromGame);
                }, null, 3);
            }
            else AddHit(Layer.Panel, 382f, 247f, 150f, 58f,
                () => { Sound.Play("button", ClickVolume); ClosePanel(); StartLevel(_level); }, null, 3);
        }

        void AddReceiptButton(Transform panel)
        {
            var button = Center(Spr(panel, "Text/btn_receipt", OPanelItem + 2), W / 2f - 145f, 150f, 30f);
            AddHit(Layer.Panel, button, ShowReceipt, null, 2, 4f);
        }

        void ShowReceipt()
        {
            if (_panel == null || (_mode != Mode.Won && _mode != Mode.Lost)) return;
            var result = _panel;
            var resultBody = _panelBody;
            var resultHits = _hits.FindAll(hit => hit.layer == Layer.Panel);
            _hits.RemoveAll(hit => hit.layer == Layer.Panel);
            result.gameObject.SetActive(false);
            TakeDownPanel();
            _panel = new GameObject("web receipt").transform;
            _panel.SetParent(_overlayRoot, false); _panelBody = _panel; _layer = Layer.Panel;
            var p = _panel;
            Backdrop(p);
            Stretch(Spr(p, "Web/receipt-frame", OPanel), 422f, 195f, 594f, 390f);
            PanelDismiss(p, () => { Sound.Play("button", ClickVolume); Go(ShowHome); }, 125f, 0f, 594f, 390f);
            SaleEntry best = null;
            foreach (var entry in _sales) if (best == null || entry.count > best.count) best = entry;
            if (best == null) Fit(Spr(p, "Text/receipt_empty", OPanelItem), 422f, 128f, 320f, 21f);
            else
            {
                Fit(Spr(p, best.item.ReceiptSprite(), OPanelItem), 536f, 128f, 90f, 58f);
                Fit(Spr(p, "Text/receipt_top", OPanelItem), 430f, 127f, 105f, 18f);
                string code = best.item.BookCode();
                string name = code == null ? (best.item.kind == Kind.Bread ? "recipe_bread" : "recipe_cheese") : "book_" + Recipes.BookName(code);
                if (Game.Load("Text/" + name) == null) name = "book_" + Recipes.BaseKey(best.item);
                Fit(Spr(p, "Text/" + name, OPanelItem), 330f, 127f, 110f, 18f);
                Number(p, best.count.ToString(), 264f, 127f, OPanelItem, 17f);
                if ((best.item.top & Topping.Tahini) != 0) Fit(Spr(p, "Web/tahini_art", OPanelItem + 1), 584f, 116f, 15f, 22f);
                if ((best.item.top & Topping.Shatta) != 0) Fit(Spr(p, "Web/chili_art", OPanelItem + 1), 584f, 140f, 15f, 22f);
            }
            string average = _fed > 0 ? (_serviceTime / _fed).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) : null;
            string[] values = { _fed.ToString(), average, _wasted.ToString(), _tips.ToString(), _perfect.ToString(), _coins.ToString() };
            for (int i = 0; i < values.Length; i++)
            {
                float x = i % 2 == 0 ? 442f : 190f, y = 192f + (i / 2) * 40f;
                if (values[i] == null) Fit(Spr(p, "Text/receipt_none", OPanelItem), x, y, 24f, 16f);
                else
                {
                    var number = Number(p, values[i], x, y, OPanelItem, 16f);
                    foreach (var digit in number.GetComponentsInChildren<SpriteRenderer>()) digit.color = Hex(0x007864);
                    if (i == 1) Fit(Spr(p, "Text/receipt_seconds", OPanelItem), x - 18f, y, 10f, 15f);
                }
            }
            AddHit(Layer.Panel, 660f, 47f, 60f, 58f, () =>
            {
                Sound.Play("button", ClickVolume);
                ClosePanel();
                if (result == null) return;
                _panel = result; _panelBody = resultBody; _layer = Layer.Panel;
                result.gameObject.SetActive(true);
                _hits.AddRange(resultHits);
            }, null, 3);
        }

        // ---------------------------------------------------------------- map

        /// <summary>
        /// The web's notebook (main.ts:373), measured on the live page at 844 x 390 with four customer cards: the
        /// sheet is 546 x 295.66 centred on (422, 210.6), its three sections run from x 171.5 to 672.5, the h3
        /// centres are 107.91, 194.94 and 266.11, the card row's centres are at 160.95, the two goal cards sit at
        /// cy 229.82 and the two mode buttons at cy 314.65. Friends are reached from the cards and the weekly
        /// challenge from its own goal card, so this sheet carries no friends button and no upgrade button - the
        /// upgrade entry is the map's, as it is on the web.
        /// </summary>
        const float NoteRight = 672.5f, NoteMid = 422f, NoteWide = 501f;
        const float NoteTitleY = 55.13f;
        // Readability pass, 2026-12-23. The page's notebook sets 7-9 unit type into 40-unit cards and 45-unit goal
        // rows, which at phone size collides line on line - Ahmed sent it back as unreadable. Every line below is
        // now at least 10 units (about 10pt on the device), each fact has its own line, and the three sections get
        // 12-14 units of air between them. The sheet's body is 167.59..676.39 x 78.14..358.64, and this rhythm
        // ends at 352, so nothing runs under the sheet's bottom edge.
        const float NoteH1 = 90f, NoteHint1 = 108f, NoteH2 = 184f, NoteH3 = 280f, NoteHint3 = 298f;
        const float NoteCardW = 121.73f, NoteCardH = 54f, NoteCardPitch = 126.42f, NoteCardY = 143f;
        const float NoteGoalW = 248.16f, NoteGoalH = 70f, NoteGoalY = 231f;
        const float NoteModeH = 44f, NoteModeY = 330f;
        const float NoteBody = 12f, NoteLabel = 13f, NoteSmall = 10f, NoteTiny = 10f;

        void ShowModes()
        {
            var p = OpenPanel(PanelSheet.Book);
            FitCenter(Spr(p, "Text/note_title", OPanelItem), NoteMid, NoteTitleY, 320f);

            // زباينك: the cards are the only way into a customer's story
            RightEdge(FitCenter(Spr(p, "Text/note_customers", OPanelItem), NoteMid, NoteH1, 460f), NoteRight, NoteH1);
            RightEdge(FitCenter(Spr(p, "Text/note_hint_friends", OPanelItem), NoteMid, NoteHint1, NoteWide), NoteRight, NoteHint1);
            var regular = Regulars(4);
            if (regular.Count == 0)
                RightEdge(FitCenter(Spr(p, "Text/note_empty", OPanelItem), NoteMid, NoteCardY, NoteWide), NoteRight, NoteCardY);
            for (int i = 0; i < regular.Count; i++) FriendCard(p, 611.63f - i * NoteCardPitch, regular[i]);

            // التحديات: the weekly challenge keeps its own card, so its screen is still one tap from here
            RightEdge(FitCenter(Spr(p, "Text/note_challenges", OPanelItem), NoteMid, NoteH2, 460f), NoteRight, NoteH2);
            WeeklyGoal(p, 548.42f);
            DailyGoal(p, 295.59f);

            // ورديات زيادة
            RightEdge(FitCenter(Spr(p, "Text/note_modes", OPanelItem), NoteMid, NoteH3, 460f), NoteRight, NoteH3);
            RightEdge(FitCenter(Spr(p, "Text/note_hint_modes", OPanelItem), NoteMid, NoteHint3, NoteWide), NoteRight, NoteHint3);
            ModeButton(p, 548.42f, false);
            ModeButton(p, 295.59f, true);
            Pop(p);
        }

        /// <summary>Puts a sized sprite's right edge on <paramref name="right"/> without touching its scale.</summary>
        static SpriteRenderer RightEdge(SpriteRenderer sr, float right, float cy)
        {
            if (sr.sprite == null) return sr;
            var pos = sr.transform.localPosition;
            sr.transform.localPosition = new Vector3(D(right - WidthOf(sr) / 2f, cy).x, pos.y, pos.z);
            return sr;
        }

        /// <summary>The customers who have visited, most visits first, as the web's journal lists them (main.ts:371).</summary>
        static List<int> Regulars(int take)
        {
            var list = new List<int>();
            for (int i = 0; i < Friends.Count; i++) if (Friends.Visits(i) > 0) list.Add(i);
            list.Sort((a, b) => Friends.Visits(b).CompareTo(Friends.Visits(a)));
            if (list.Count > take) list.RemoveRange(take, list.Count - take);
            return list;
        }

        /// <summary>
        /// A customer card. The page packs the name, «جالك N مرات» and the rank into 40.64 units of height and they
        /// collide at phone size, so the card is 54 tall here and each fact gets its own line: name at +14, visits at
        /// +30, rank at +44, with the face on the right of them.
        /// </summary>
        void FriendCard(Transform p, float cx, int id)
        {
            Stretch(Spr(p, "Text/card", OPanelItem), cx, NoteCardY, NoteCardW, NoteCardH);
            float top = NoteCardY - NoteCardH / 2f;
            var tex = GaitFigure.Render(id, 0f);
            if (tex != null)
            {
                _cardTex.Add(tex);
                var sprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(.5f, .5f), 100f);
                _cardSprites.Add(sprite);
                var face = Spr(p, null, OPanelItem + 1);
                face.sprite = sprite;
                Stretch(face, cx + 33f, NoteCardY + 1f, 23f, 27f);
            }
            int visits = Friends.Visits(id);
            float right = cx + 46f;
            RightEdge(Center(Spr(p, "Text/friend_name_" + id, OPanelItem + 2), 0f, top + 14f, NoteLabel), right, top + 14f);
            var seen = Center(Spr(p, "Text/friend_card_seen", OPanelItem + 2), 0f, top + 30f, NoteSmall);
            RightEdge(seen, right, top + 30f);
            float x = right - WidthOf(seen) - 3f;
            var word = Center(Spr(p, "Text/" + (visits == 1 ? "friend_card_once" : "friend_card_times"), OPanelItem + 2), 0f, top + 30f, NoteSmall);
            RightEdge(word, x, top + 30f);
            x -= WidthOf(word) + 1f;
            SheetNumber(p, visits.ToString(), x - 4f, top + 30f, OPanelItem + 2, NoteSmall);
            RightEdge(Center(Spr(p, "Text/friend_rank_" + Friends.Rank(visits), OPanelItem + 2), 0f, top + 44f, NoteSmall), right, top + 44f);
            AddHit(Layer.Panel, cx - NoteCardW / 2f, NoteCardY - NoteCardH / 2f, NoteCardW, NoteCardH,
                () => { Sound.Play("button", ClickVolume); ShowFriends(id); }, null, 2);
        }

        /// <summary>
        /// The weekly goal. The page puts the label, the count and the bar in one 45-unit band, so the count sits on
        /// the bar; here the label and the count share the top line, the bar gets its own band under them, and the
        /// reward and its link sit on the two lines below that.
        /// </summary>
        void WeeklyGoal(Transform p, float cx)
        {
            int challenge = Weekly.Challenge, count = Weekly.Progress, goal = Weekly.Goals[challenge];
            Stretch(Spr(p, "Text/card", OPanelItem), cx, NoteGoalY, NoteGoalW, NoteGoalH);
            float top = NoteGoalY - NoteGoalH / 2f;
            float right = cx + 116f;
            RightEdge(Center(Spr(p, "Text/note_weekly_label", OPanelItem + 1), 0f, top + 10f, NoteLabel), right, top + 10f);
            SheetNumber(p, count + "/" + goal, cx - 100f, top + 10f, OPanelItem + 2, NoteBody);
            Block(p, cx - 116f, top + 20f, 232f, 7f, Track, OPanelItem + 1);
            Block(p, cx - 116f, top + 20f, 232f * Mathf.Clamp01((float)count / Mathf.Max(1, goal)), 7f, Green, OPanelItem + 2);
            var rewardLabel = Center(Spr(p, "Text/note_reward_weekly", OPanelItem + 1), 0f, top + 38f, NoteBody);
            RightEdge(rewardLabel, right, top + 38f);
            var reward = Center(Spr(p, "Text/weekly_reward_" + challenge, OPanelItem + 1), 0f, top + 38f, NoteBody);
            RightEdge(reward, right - WidthOf(rewardLabel) - 4f, top + 38f);
            var see = Center(Spr(p, "Text/note_see", OPanelItem + 2), 0f, top + 56f, NoteBody);
            RightEdge(see, right, top + 56f);
            AddHit(Layer.Panel, see, () => { Sound.Play("button", ClickVolume); ShowWeekly(); }, null, 3, 2f);
        }

        void DailyGoal(Transform p, float cx)
        {
            int goal = 2 + (int)System.DateTime.Now.DayOfWeek % 4;
            Stretch(Spr(p, "Text/card", OPanelItem), cx, NoteGoalY, NoteGoalW, NoteGoalH);
            float top = NoteGoalY - NoteGoalH / 2f;
            float right = cx + 116f;
            RightEdge(Center(Spr(p, "Text/note_daily_label", OPanelItem + 1), 0f, top + 10f, NoteLabel), right, top + 10f);
            RightEdge(Center(Spr(p, "Text/note_daily_goal_" + goal, OPanelItem + 1), 0f, top + 30f, NoteBody), right, top + 30f);
            RightEdge(Center(Spr(p, "Text/note_reward_daily", OPanelItem + 1), 0f, top + 50f, NoteBody), right, top + 50f);
            var prize = Center(Spr(p, "Text/note_prize", OPanelItem + 1), 0f, top + 50f, NoteBody);
            RightEdge(prize, cx - 10f, top + 50f);
        }

        /// <summary>A shift card: its name on one line, what it is on the next, the player's best on the right.</summary>
        void ModeButton(Transform p, float cx, bool rush)
        {
            string key = rush ? "rush" : "endless";
            Stretch(Spr(p, "Text/card", OPanelItem), cx, NoteModeY, NoteGoalW, NoteModeH);
            float top = NoteModeY - NoteModeH / 2f;
            float right = cx + 116f;
            RightEdge(Center(Spr(p, "Text/note_mode_" + key, OPanelItem + 1), 0f, top + 13f, NoteLabel), right, top + 13f);
            RightEdge(Center(Spr(p, "Text/note_mode_" + key + "_sub", OPanelItem + 1), 0f, top + 31f, NoteSmall), right, top + 31f);
            int best = Save.Best(rush ? PlayVariant.Rush : PlayVariant.Endless);
            Center(Spr(p, "Text/note_best", OPanelItem + 1), cx - 96f, top + 31f, NoteTiny);
            if (best > 0) SheetNumber(p, best.ToString(), cx - 96f, top + 13f, OPanelItem + 2, NoteLabel);
            AddHit(Layer.Panel, cx - NoteGoalW / 2f, NoteModeY - NoteModeH / 2f, NoteGoalW, NoteModeH,
                () => { ClosePanel(); StartLevel(Save.Unlocked, rush ? PlayVariant.Rush : PlayVariant.Endless); }, null, 2);
        }

        void ShowWeekly()
        {
            int challenge = Weekly.Challenge, count = Weekly.Progress, goal = Weekly.Goals[challenge];
            var p = OpenPanel(PanelSheet.Book);
            FitCenter(Spr(p, "Text/title_weekly", OPanelItem), W / 2f, PanelTitleY, 300f);
            FitCenter(Spr(p, "Text/weekly_name_" + challenge, OPanelItem), W / 2f, 126f, 330f);
            Number(p, count + "/" + goal, W / 2f, 153f, OPanelItem + 1, 22f);
            Block(p, W / 2f - 125f, 169f, 250f, 8f, Hex(0x876b47), OPanelItem);
            Block(p, W / 2f - 125f, 169f, 250f * Mathf.Clamp01((float)count / goal), 8f, Hex(0xf4c653), OPanelItem + 1);
            FitCenter(Spr(p, "Text/weekly_reward_" + challenge, OPanelItem), W / 2f, 200f, 300f);
            PanelButton(p, "Text/btn_finish_preview", W / 2f, 245f, () => ShowFinish(5 + challenge));
            PanelButton(p, "Text/btn_book_close", W / 2f, 310f, ShowModes);
            Pop(p);
        }

        void ShowFinish(int index, bool fromHome = false)
        {
            index = (index % 9 + 9) % 9;
            ClosePanel();
            var p = new GameObject("cart finishes").transform;
            TakeDownPanel();
            p.SetParent(_overlayRoot, false); _panel = _panelBody = p; _layer = Layer.Panel;
            Backdrop(p);
            // Everything below is the live page's own rect for the same element, in design units:
            // .sheet 553.8 x 333.28 centred on (421.99, 210.59); h2 210.23 x 49.84 centred on (421.99, 36.31);
            // .exit 42.89 square centred on (690.03, 52.8); .cartSample 508.8 x 91.64 at (167.59, 78.14);
            // .choices 3 columns at x 193.86 / 349.2 / 504.55, 3 rows at y 181.47 / 223.27 / 265.06, each
            // 145.59 x 34; .row 508.8 x 47.89 at (167.59, 310.75) with the green اختيار 104.45 x 47.89 at
            // (417.58, 310.75).
            Stretch(Spr(p, "Web/decorate-sheet", OPanel), 421.99f, 210.59f, 553.8f, 333.28f);
            Fit(Spr(p, "Web/decorate-sample-" + index, OPanel + 1), 421.99f, 123.96f, 508.8f, 91.64f);
            Fit(Spr(p, "Web/decorate-title", OPanel + 2), 421.99f, 36.31f, 210.23f, 49.84f);
            Fit(Spr(p, "Web/decorate-close", OPanel + 2), 690.03f, 52.8f, 42.89f, 42.89f);
            float[] xs = { 504.55f, 349.2f, 193.86f };
            float[] ys = { 181.47f, 223.27f, 265.06f };
            for (int i = 0; i < 9; i++)
            {
                int choice = i;
                bool allowed = Weekly.CanWear(i), selected = i == index;
                string state = selected ? (allowed ? "selected" : "selected-locked") : (allowed ? "open" : "locked");
                Fit(Spr(p, "Web/decorate-button-" + i + "-" + state, OPanelItem),
                    xs[i % 3] + 72.8f, ys[i / 3] + 17f, 145.59f, 34f);
                AddHit(Layer.Panel, xs[i % 3], ys[i / 3], 145.59f, 34f, () => ShowFinish(choice, fromHome), null, 2);
            }
            // «معاك ٦ نجمة»: the words are the page's own bakes, the count is the player's, and the page sets all
            // three as one line of brown Baloo centred on 361.95. Drawing the count with the HUD's white digits
            // (what this screen did) made it a heavier, brighter glyph wedged between two thin brown words.
            DecorateRow(p, Save.TotalStars);
            if (Weekly.CanWear(index))
            {
                Fit(Spr(p, "Web/decorate-apply-new", OPanelItem), 469.8f, 334.7f, 104.45f, 47.89f);
                AddHit(Layer.Panel, 417.58f, 310.75f, 104.45f, 47.89f, () =>
                {
                    Sound.Play("button", ClickVolume);
                    if (Weekly.Wear(index)) { if (fromHome) ShowHome(); else ShowFinish(index); }
                }, null, 3);
            }
            else
            {
                string note = index >= 5 ? "finish_locked_prize" : "finish_need_" + (index == 2 ? 6 : index == 3 ? 18 : 40);
                Fit(Spr(p, "Text/" + note, OPanelItem), 469.8f, 334.7f, 190f, 20f);
            }
            AddHit(Layer.Panel, 668.59f, 31.36f, 42.89f, 42.89f, () =>
            {
                Sound.Play("button", ClickVolume);
                if (fromHome) { ClosePanel(); _layer = Layer.Map; } else ShowWeekly();
            }, null, 3);
        }

        /// <summary>
        /// A run of digits in the sheet's own brown face, centred on (cx, cy) and scaled to <paramref name="height"/>.
        /// The HUD's white digits belong over the street, not inside a sheet: set beside the page's brown words they
        /// read as a heavier, brighter line, which is what the decorate row and the customer cards both did.
        /// </summary>
        float SheetNumber(Transform parent, string text, float cx, float cy, int order, float height)
        {
            var parts = new List<SpriteRenderer>();
            foreach (char ch in text)
            {
                string path = ch == '/' ? "Text/sheetdigit_slash" : (ch >= '0' && ch <= '9') ? "Text/sheetdigit_" + ch : null;
                if (path == null) continue;
                var sr = Spr(parent, path, order);
                if (sr.sprite != null) parts.Add(sr);
            }
            if (parts.Count == 0) return 0f;
            float k = height * U / parts[0].sprite.bounds.size.y;
            float total = 0f;
            foreach (var q in parts) total += q.sprite.bounds.size.x / U * k;
            float x = cx - total / 2f;
            foreach (var q in parts)
            {
                float w = q.sprite.bounds.size.x / U * k;
                Center(q, x + w / 2f, cy, q.sprite.bounds.size.y / U * k);
                x += w;
            }
            return total;
        }

        /// <summary>The «معاك … نجمة» line: page bakes for the two words, the sheet's own digits for the count.</summary>
        void DecorateRow(Transform p, int stars)
        {
            const float cx = 361.95f, cy = 334.7f, gap = 4f;
            var najma = Spr(p, "Web/decorate-najma", OPanelItem);
            var maak = Spr(p, "Web/decorate-maak", OPanelItem);
            float najW = najma.sprite != null ? najma.sprite.bounds.size.x / U : 33.9f;
            float maakW = maak.sprite != null ? maak.sprite.bounds.size.x / U : 35.9f;
            var digits = new List<SpriteRenderer>();
            foreach (char ch in stars.ToString())
                if (ch >= '0' && ch <= '9') digits.Add(Spr(p, "Text/sheetdigit_" + ch, OPanelItem + 1));
            float digW = 0f;
            foreach (var d in digits) if (d.sprite != null) digW += d.sprite.bounds.size.x / U;
            float x = cx - (najW + gap + digW + gap + maakW) / 2f;
            Fit(najma, x + najW / 2f, cy, najW, 19.1f);
            x += najW + gap;
            foreach (var d in digits)
            {
                if (d.sprite == null) continue;
                float w = d.sprite.bounds.size.x / U, h = d.sprite.bounds.size.y / U;
                Center(d, x + w / 2f, cy, h);
                x += w;
            }
            x += gap;
            Fit(maak, x + maakW / 2f, cy, maakW, 19.1f);
        }

        void ShowFriends(int id)
        {
            id = (id % Friends.Count + Friends.Count) % Friends.Count;
            var p = OpenPanel(PanelSheet.Workshop, () => ShowModes());
            int visits = Friends.Visits(id);
            FitCenter(Spr(p, "Text/friend_name_" + id, OPanelItem), FriendNameX, FriendNameY, 300f);
            FitCenter(Spr(p, "Text/friend_rank_" + Friends.Rank(visits), OPanelItem), FriendRankX, FriendLineY, 130f);
            FitCenter(Spr(p, "Text/friend_bio_" + id, OPanelItem), FriendBioX, FriendLineY, 330f);
            for (int story = 0; story < 3; story++)
            {
                string label = Friends.StoryOpen(visits, story) ? "friend_story_" + id + "_" + story : "friend_locked_" + story;
                FitCenter(Spr(p, "Text/" + label, OPanelItem), FriendStoryX, FriendStoryY + story * FriendStoryGap, FriendStoryW);
            }
            // the closing line: the heart once every story is open, else how many visits until the next one
            int left = Friends.Left(visits);
            FitCenter(Spr(p, left > 0 ? "Text/friend_left_" + Mathf.Min(left, 4) : "Text/friend_family", OPanelItem),
                FriendFootX, FriendFootY, 300f);
            // The close is the shared one now, in the same place on every sheet: the friend sheet used to put its own
            // 47 units lower because its sheet is shorter, which is exactly the inconsistency he asked to end.
            Pop(p);
        }

        void ShowBook(int index, bool fromPause = false, bool fromSettings = false)
        {
            var entries = Recipes.Book(Save.Unlocked);
            if (fromPause)
            {
                foreach (var customer in _slots)
                {
                    if (customer == null || customer.leaving) continue;
                    for (int i = 0; i < customer.items.Count; i++)
                    {
                        if (customer.served[i]) continue;
                        string currentCode = customer.items[i].BookCode();
                        if (currentCode != null && !entries.Contains(currentCode)) entries.Insert(0, currentCode);
                    }
                }
            }
            index = (index % entries.Count + entries.Count) % entries.Count;
            string code = entries[index];
            Item item = Recipes.BookItem(code);
            ClosePanel();
            TakeDownPanel();
            _panel = new GameObject("web book").transform;
            _panel.SetParent(_overlayRoot, false); _panelBody = _panel; _layer = Layer.Panel;
            var p = _panel;
            Backdrop(p);
            // The recipe book capture is a 594 x 390 region at 1.5 px per unit; its card starts at 82 where the page's
            // starts at 87, so the frame moves down 5. The card inside the capture is 240 tall against the page's 261
            // today, which is content height: a longer recipe will look shorter than the page's until it is re-baked.
            void ScreenArt(string art, int order) => Stretch(Spr(p, "Web/book-" + art, order), 422f, 200f, 594f, 390f);
            ScreenArt("frame", OPanel);
            PanelDismiss(p, () =>
            {
                if (fromSettings) ShowSettings(fromPause);
                else if (fromPause) Pause();
                else { ClosePanel(); _layer = Layer.Map; }
            }, 125f, 0f, 594f, 390f);
            string name = Recipes.BookName(code), webName = "Web/book-name-" + name;
            if (Load(webName) != null) Fit(Spr(p, webName, OPanelItem), 422f, 145f, 480f, 18f);
            else
            {
                if (Game.Load("Text/book_" + name) == null) name = Recipes.BaseKey(item);
                Fit(Spr(p, "Text/book_" + name, OPanelItem), 422f, 146f, 470f, 18f);
            }
            Fit(Spr(p, "Web/book-note-" + Recipes.BookNote(item), OPanelItem), 422f, 234f, 480f, 19f);
            var steps = Recipes.Steps(item);
            float gap = Mathf.Min(72f, 430f / Mathf.Max(1, steps.Count));
            for (int i = 0; i < steps.Count; i++)
            {
                string step = steps[i];
                float x = 422f + (steps.Count - 1 - 2f * i) * gap / 2f;
                Fit(Spr(p, Recipes.Art(step), OPanelItem + 1), x, 184f, gap - 12f, 42f);
                string label = step.StartsWith("special:") ? "book_" + step.Substring(8) : "recipe_" + step;
                Fit(Spr(p, "Text/" + label, OPanelItem + 2), x, 214f, gap - 3f, 22f);
                if (i + 1 < steps.Count) Fit(Spr(p, "Web/book-arrow", OPanelItem + 2), x - gap / 2f, 195f, 10f, 19f);
            }
            string key = Recipes.BaseKey(item);
            int count = Recipes.Count(key), rank = Recipes.Rank(count);
            Center(Spr(p, "Web/book-rank-" + rank, OPanelItem), 530f, 113f, rank == 3 ? 36f : 23f);
            Block(p, 315f, 109f, 172f, 7f, Hex(0xd4d9df), OPanelItem);
            Block(p, 316f, 110f, 170f * Mathf.Clamp01((float)count / Recipes.Target(count)), 5f, Hex(0xf4c653), OPanelItem + 1);
            Number(p, Recipes.Progress(count), 295f, 112f, OPanelItem + 1, 16f);
            Number(p, (index + 1) + "/" + entries.Count, 430f, 282f, OPanelItem + 1, 18f);
            int current = index;
            AddHit(Layer.Panel, 282f, 252f, 124f, 59f, () => ShowBook(current - 1, fromPause, fromSettings), null, 3);
            AddHit(Layer.Panel, 454f, 252f, 108f, 59f, () => ShowBook(current + 1, fromPause, fromSettings), null, 3);
            AddHit(Layer.Panel, 665f, 48f, 60f, 60f, () =>
            {
                if (fromSettings) ShowSettings(fromPause);
                else if (fromPause) Pause();
                else { ClosePanel(); _layer = Layer.Map; }
            }, null, 3);
        }

        SpriteRenderer HomeImage(string name, float x, float y, float w, float h, int order)
            => Stretch(Spr(_mapRoot, "Web/home-" + name, order), x + w / 2f, y + h / 2f, w, h);

        void ShowHome()
        {
            _homeActive = true;
            _shopRevision++;
            ClosePanel();
            ClearCustomers();
            _mode = Mode.Map; _layer = Layer.Map;
            StopSpeech(); Sound.Street(false); Sound.Music("menu");
            _playRoot.gameObject.SetActive(false); _hudRoot.gameObject.SetActive(false);
            _mapRoot.gameObject.SetActive(true);
            Clear(_mapRoot); _hits.RemoveAll(hit => hit.layer == Layer.Map);
            SetBleed("Web/street", "Web/wood");
            Stretch(Spr(_mapRoot, "Web/street", OWall), W / 2f, H / 2f, W, H);
            HomeImage("rays", 0f, 0f, 844f, 390f, OWall + 1);
            HomeImage("table", 0f, 276f, 844f, 114f, OWall + 2);

            // Source home art is captured from the web with its own shadows, preserving the original character.
            var heroRoot = new GameObject("home hero").transform;
            heroRoot.SetParent(_mapRoot, false);
            heroRoot.localPosition = D(206.5f, 390f);
            var hero = Spr(heroRoot, "Web/home-hero", OWall + 4);
            if (hero.sprite != null)
            {
                var bounds = hero.sprite.bounds;
                hero.transform.localScale = new Vector3(413f * U / bounds.size.x, 387f * U / bounds.size.y, 1f);
                hero.transform.localPosition = new Vector3(0f, 193.5f * U, 0f) - Vector3.Scale(bounds.center, hero.transform.localScale);
            }
            HomeImage("pot", 0f, 182f, 190f, 208f, OWall + 5);
            HomeImage("basket", 102f, 241f, 193f, 149f, OWall + 6);
            HomeImage("tea", 726f, 256f, 118f, 134f, OWall + 6);
            var brand = HomeImage("brand", 358f, 32f, 438f, 240f, OWall + 7);
            Fx.SpringIn(brand.transform, .55f, .35f);
            var play = HomeImage("play", 466f, 249f, 225f, 123f, OStation + 4);
            HomeImage("levels", 380f, 255f, 94f, 102f, OStation + 4);
            HomeImage("shop", 682f, 255f, 94f, 102f, OStation + 4);
            HomeImage("journal", 346f, 0f, 152f, 71f, OStation + 4);
            HomeImage("decorate", 678f, 0f, 149f, 71f, OStation + 4);
            var dayLabel = Fit(Spr(_mapRoot, "Text/home_day", OStation + 5), 610f, 324f, 48f, 17f);
            var dayNumber = Number(_mapRoot, Save.Unlocked.ToString(), 580f, 324f, OStation + 5, 20f);

            var gear = Center(Spr(_mapRoot, "Text/round_btn_dark", OStation + 5), 70.6f, 37.4f, 46.8f);
            Center(Spr(_mapRoot, "Fx/gear", OStation + 6), 70.6f, 37.4f, 26f);
            AddHit(Layer.Map, gear, ShowSettingsFromHome, null, 2, 3f);
            // The web overlaps the coin counter and decoration button; the counter sits in the open space here.
            Center(Spr(_mapRoot, "Text/chip_dark", OStation + 4), 584f, 31f, 30f);
            Center(Spr(_mapRoot, "UI/icon_coin", OStation + 5), 620f, 31f, 19f);
            _homeCoins = Number(_mapRoot, Save.Coins.ToString(), 570f, 32f, OStation + 5, 25f);
            AddHit(Layer.Map, 481f, 264f, 195f, 83f, () => HomeAction(() => Go(() => StartLevel(Save.Unlocked))), null, 2);
            AddHit(Layer.Map, 396f, 271f, 62f, 72f, () => HomeAction(() => { _journeyHood = LevelDef.HoodOf(Save.Unlocked); ShowJourney(false); }), null, 2);
            AddHit(Layer.Map, 698f, 271f, 62f, 72f, () => HomeAction(() => { _marketFromHome = true; Go(ShowShop); }), null, 2);
            AddHit(Layer.Map, 362f, 11f, 120f, 36f, () => HomeAction(ShowModes), null, 2);
            AddHit(Layer.Map, 694f, 11f, 116f, 36f, () => HomeAction(() => ShowFinish(Weekly.Finish, true)), null, 2);
            AnimateHome(heroRoot, play, dayLabel, dayNumber);
        }

        void HomeAction(Action action) { Sound.Play("button", ClickVolume); action(); }

        /// <summary>
        /// Redraws the coin counter behind a sheet. The sheet's own balance was live and the counter behind it was a
        /// sprite drawn once when the home was built, so buying an upgrade changed one and not the other.
        /// </summary>
        void RefreshHomeCoins()
        {
            if (_homeCoins == null) return;
            Clear(_homeCoins);
            Number(_homeCoins, Save.Coins.ToString(), 570f, 32f, OStation + 5, 25f);
        }
        void ShowSettingsFromHome() => HomeAction(() => ShowSettings());

        void AnimateHome(Transform heroRoot, SpriteRenderer play, SpriteRenderer dayLabel, Transform dayNumber)
        {
            var sparks = new List<SpriteRenderer>();
            var sparkScales = new List<Vector3>();
            float[] fx = { .07f, .88f, .34f, .93f, .12f }, fy = { .30f, .23f, .85f, .57f, .48f };
            float[] delay = { 0f, 1.45f, .8f, 2f, .55f };
            for (int group = 0; group < 2; group++)
            {
                float x = group == 0 ? 8.44f : 374.75f, y = group == 0 ? 19.5f : 48.75f;
                float w = group == 0 ? 388.2f : 405.1f, h = group == 0 ? 354.9f : 198.9f;
                for (int i = 0; i < 5; i++)
                {
                    float sw = i == 4 ? 11.7f : 23.4f, sh = i == 4 ? 15.6f : 27.3f;
                    var spark = Stretch(Spr(_mapRoot, "Web/home-spark", OStation + 2), x + fx[i] * w + sw / 2f, y + fy[i] * h + sh / 2f, sw, sh);
                    sparks.Add(spark); sparkScales.Add(spark.transform.localScale);
                }
            }
            var steam = new List<SpriteRenderer>();
            var steamRects = new List<Vector4>();
            for (int group = 0; group < 2; group++)
            {
                float x = group == 0 ? -21.1f : 742.7f, y = group == 0 ? 198.1f : 272.2f;
                float w = group == 0 ? 194.1f : 109.7f, h = group == 0 ? 179.4f : 105.3f;
                float boxX = x + .26f * w, boxY = y - .12f * h, boxW = .44f * w, boxH = .4f * h;
                float[] positions = { .15f, .4f, .72f };
                for (int i = 0; i < 3; i++)
                {
                    float sw = .13f * boxW, sh = .88f * boxH;
                    steam.Add(Spr(_mapRoot, "Web/home-steam", OWall + 7));
                    steamRects.Add(new Vector4(boxX + positions[i] * boxW + sw / 2f, boxY + boxH - sh / 2f, sw, sh));
                }
            }
            Vector3 playScale = play.transform.localScale;
            Vector3 labelScale = dayLabel.transform.localScale, labelPosition = dayLabel.transform.localPosition;
            Vector3 dayPivot = D(578.5f, 310.5f);
            float time = 0f;
            Fx.Run(dt =>
            {
                if (!_homeActive || heroRoot == null || play == null) return false;
                time += dt;
                float breathe = .5f - .5f * Mathf.Cos(2f * Mathf.PI * time / 3.2f);
                heroRoot.localScale = new Vector3(1f, 1f - .019f * breathe, 1f);
                heroRoot.localRotation = Quaternion.Euler(0f, 0f, -.55f * breathe);
                float invite = .5f - .5f * Mathf.Cos(2f * Mathf.PI * time / 2.5f);
                float pulse = 1f + .035f * invite;
                play.transform.localScale = playScale * pulse;
                if (dayLabel != null)
                {
                    dayLabel.transform.localScale = labelScale * pulse;
                    dayLabel.transform.localPosition = dayPivot + (labelPosition - dayPivot) * pulse;
                }
                if (dayNumber != null)
                {
                    dayNumber.localScale = Vector3.one * pulse;
                    dayNumber.localPosition = dayPivot * (1f - pulse);
                }
                for (int i = 0; i < sparks.Count; i++)
                {
                    if (sparks[i] == null) continue;
                    float phase = Mathf.Repeat(time + delay[i % 5], 2.4f) / 2.4f;
                    float shine = phase < .22f ? phase / .22f : phase < .45f ? 1f - (phase - .22f) / .23f : 0f;
                    sparks[i].transform.localScale = sparkScales[i] * Mathf.Max(.001f, shine);
                    sparks[i].transform.localRotation = Quaternion.Euler(0f, 0f, -90f * shine);
                }
                for (int i = 0; i < steam.Count; i++)
                {
                    if (steam[i] == null) continue;
                    var rect = steamRects[i];
                    float offset = i % 3 == 0 ? .7f : i % 3 == 2 ? 1.4f : 0f;
                    float phase = Mathf.Repeat(time + offset, 2.1f) / 2.1f;
                    float scale = 1f + .7f * phase;
                    Stretch(steam[i], rect.x + rect.z * .6f * phase, rect.y + rect.w * Mathf.Lerp(.55f, -.55f, phase), rect.z * scale, rect.w * scale);
                    var c = steam[i].color; c.a = .8f * (phase < .3f ? phase / .3f : (1f - phase) / .7f); steam[i].color = c;
                }
                return true;
            });
        }

        int _journeyHood;
        bool _journeyZoom;
        Transform _journeyLockNote;
        internal static int JourneyDay(int hood, int slot) => hood * LevelDef.Count + slot + 1;
        internal static string JourneyState(int hood, int unlocked)
        {
            int first = JourneyDay(hood, 0);
            return first > unlocked ? "future" : unlocked < first + LevelDef.Count ? "current" : "past";
        }
        internal static bool JourneyDayOpen(int hood, int slot, int unlocked) => JourneyDay(hood, slot) <= unlocked;

        void ShowJourneyFromGame()
        {
            ShowHome();
            _journeyHood = LevelDef.HoodOf(Save.Unlocked);
            ShowJourney(false);
        }

        // The web journey has an overview of seven districts and an eight-day route per district.
        // Images are captured from the original web CSS and artwork; progress remains live Unity state.
        void ShowJourney(bool zoom)
        {
            _journeyZoom = zoom;
            _journeyHood = Mathf.Clamp(_journeyHood, 0, 6);
            ClosePanel();
            TakeDownPanel();
            _panel = new GameObject("journey").transform;
            _panel.SetParent(_overlayRoot, false);
            _panelBody = _panel;
            _layer = Layer.Panel;
            Block(_panel, -400f, -400f, W + 800f, H + 800f, new Color(.16f, .05f, .16f, .42f), OOverlay);
            // The capture is a 714 x 330 region at 1.5 px per unit; the page puts the sheet's paper at y 75 and ours
            // landed at 67, so the whole panel sits 8 units lower than it used to.
            Stretch(Spr(_panel, "Web/journey-frame", OPanel), 422f, 195f, 714f, 330f);
            PanelDismiss(_panel, () =>
            {
                Sound.Play("button", ClickVolume);
                _journeyHood = LevelDef.HoodOf(Save.Unlocked);
                ClosePanel(); _layer = Layer.Map;
            }, 65f, 30f, 714f, 330f);
            // The overview always shows the district the player is actually in; only the zoomed view shows the one
            // being previewed. Tapping a stop set _journeyHood, and coming back to the list kept that district's
            // background - Alexandria stayed behind the districts list. The page's `page` does the same thing, so
            // this is deliberately better than the page rather than a copy of it.
            int routeHood = zoom ? _journeyHood : LevelDef.HoodOf(Save.Unlocked);
            Stretch(Spr(_panel, "Web/journey-route-" + routeHood, OPanel + 1), 422f, 210.5f, 658f, 235f);
            Stretch(Spr(_panel, zoom ? "Web/journey-path-days" : "Web/journey-path-overview", OPanel + 2), 422f, 210.5f, 658f, 235f);
            Stretch(Spr(_panel, "Web/journey-title-" + (zoom ? _journeyHood + 1 : 0), OPanel + 5), 422f, 195f, 714f, 330f);
            Stretch(Spr(_panel, "Web/journey-close", OPanel + 6), 422f, 195f, 714f, 330f);
            AddHit(Layer.Panel, 728f, 61f, 49f, 51f, () =>
            {
                Sound.Play("button", ClickVolume);
                _journeyHood = LevelDef.HoodOf(Save.Unlocked);
                ClosePanel(); _layer = Layer.Map;
            }, null, 5);
            if (!zoom)
            {
                float[] xs = { 107f, 186f, 284f, 376f, 468f, 560f, 646f };
                float[] ys = { 195f, 118f, 203f, 118f, 203f, 118f, 195f };
                float[] widths = { 91f, 103f, 91f, 91f, 91f, 91f, 91f };
                for (int i = 0; i < 7; i++)
                {
                    int hood = i;
                    string state = JourneyState(i, Save.Unlocked);
                    Stretch(Spr(_panel, "Web/journey-stop-" + i + "-" + state, OPanel + 3), xs[i] + widths[i] / 2f, ys[i] + 55.5f, widths[i], 111f);
                    AddHit(Layer.Panel, xs[i], ys[i], widths[i], 100f, () => { _journeyHood = hood; Sound.Play("button", ClickVolume); ShowJourney(true); }, null, 2);
                }
                // The port's extra tools remain available from the established map screen.
                var tools = Center(Spr(_panel, "Text/btn_map", OPanelItem), 58f, 350f, 32f);
                AddHit(Layer.Panel, tools, () => { ClosePanel(); _layer = Layer.Map; Go(ShowMap); }, null, 3, 4f);
            }
            else
            {
                float[] xs = { 159.2f, 238f, 323.4f, 402.3f, 481.1f, 553.4f, 625.7f, 697.9f };
                float[] ys = { 255f, 184.8f, 255f, 166.1f, 250.4f, 163.8f, 248f, 166.1f };
                for (int i = 0; i < LevelDef.Count; i++)
                {
                    int day = JourneyDay(_journeyHood, i);
                    bool open = JourneyDayOpen(_journeyHood, i, Save.Unlocked);
                    string art = !open ? "Web/journey-day-locked" : day == Save.Unlocked ? "Web/journey-day-green" : "Web/journey-day-blue";
                    var pin = Stretch(Spr(_panel, art, OPanel + 3), xs[i], ys[i] + 2f, 79f, 83f);
                    if (open)
                    {
                        Number(_panel, day.ToString(), xs[i], ys[i] - 9f, OPanel + 4, 21f);
                        int stars = Save.StarsOf(day);
                        for (int j = 0; j < 3; j++)
                            Center(Spr(_panel, j < stars ? "UI/icon_star" : "UI/icon_star_empty", OPanel + 4), xs[i] + (j - 1) * 12f, ys[i] + 12f, 13f);
                        AddHit(Layer.Panel, xs[i] - 32f, ys[i] - 32f, 64f, 64f,
                            () => { Sound.Play("button", ClickVolume); ClosePanel(); Go(() => StartLevel(day)); }, null, 2);
                    }
                    else
                        AddHit(Layer.Panel, xs[i] - 32f, ys[i] - 32f, 64f, 64f, () => JourneyLocked(pin), null, 2);
                }
                var back = Stretch(Spr(_panel, "Web/journey-back", OPanel + 5), 159f, 132f, 72f, 42f);
                AddHit(Layer.Panel, back, () => { Sound.Play("button", ClickVolume); ShowJourney(false); }, null, 4, 4f);
            }
        }

        void JourneyLocked(SpriteRenderer pin)
        {
            Kick(pin);
            if (_journeyLockNote != null) Kill(_journeyLockNote.gameObject);
            var note = new GameObject("locked day hint").transform;
            note.SetParent(_panel, false);
            _journeyLockNote = note;
            var background = Stretch(Spr(note, "Text/chip", OPanelItem + 1), 422f, 315f, 210f, 27f);
            background.color = Hex(0x26745a);
            Fit(Spr(note, "Text/journey_locked_note", OPanelItem + 2), 422f, 315f, 185f, 21f);
            Later(1.8f, () => { if (note != null) Kill(note.gameObject); });
        }

        void ShowMap()
        {
            _homeActive = false;
            _shopRevision++;
            ClosePanel();
            ClearCustomers();
            _mode = Mode.Map;
            _layer = Layer.Map;
            StopSpeech();
            _playRoot.gameObject.SetActive(false);
            _hudRoot.gameObject.SetActive(false);
            _mapRoot.gameObject.SetActive(true);
            Clear(_mapRoot);
            _hits.RemoveAll(h => h.layer == Layer.Map);

            Sound.Music("menu");
            Sound.Street(false);
            // the street of the neighbourhood the board shows, in its own light (the board itself stays bright)
            SetBleed(WallOf(_hood), "Backgrounds/map_ground");
            Box(_mapRoot, WallOf(_hood), 0f, H, 1f, OWall);
            Box(_mapRoot, "Backgrounds/map_ground", 0f, H, 1f, OWall);
            SpriteRenderer mapTint = null;
            HoodLight(_mapRoot, ref mapTint, _hood, OStation + 1);
            var cart = Box(_mapRoot, "Cart/foul_cart", 24f, 372f, 1f, OStation);
            // the cart rocks gently, the pot steams
            float rock = 0f, steam = 0f;
            var cartT = cart.transform;
            Vector3 cartHome = cartT.localPosition;
            Fx.Run(dt =>
            {
                if (cartT == null || _mode != Mode.Map) return false;
                rock += dt;
                cartT.localPosition = cartHome + new Vector3(0f, Mathf.Abs(Mathf.Sin(rock * 1.6f)) * 0.012f, 0f);
                steam -= dt;
                if (steam <= 0f)
                {
                    steam = 0.5f;
                    Fx.Puffs(_mapRoot, _mapRoot.TransformPoint(D(176f, 168f)), new Color(1f, 1f, 1f, 0.5f), 1, 0.16f, 0.4f, 1.3f, OStation + 1, 0.06f);
                }
                return true;
            });
            var hoodTitle = Center(Spr(_mapRoot, HoodTitle(_hood), OStation + 7), 650f, 72f, 44f);
            if (WidthOf(hoodTitle) > 235f) Center(hoodTitle, 650f, 72f, 44f * 235f / WidthOf(hoodTitle));
            // arrows between the neighbourhoods that are open (in Arabic reading, «next» points left)
            int openHoods = LevelDef.HoodOf(Save.Unlocked) + 1;
            if (_hood + 1 < openHoods)
            {
                var nx = Center(Spr(_mapRoot, "Text/hood_prev", OStation + 7), 516f, 72f, 34f);
                AddHit(Layer.Map, nx, () => { Sound.Play("whoosh", 0.6f); _hood++; ShowMap(); }, null, 1, 6f);
                Fx.Pop(nx.transform, 0.15f, 0.5f);
            }
            if (_hood > 0)
            {
                var pv = Center(Spr(_mapRoot, "Text/hood_next", OStation + 7), 784f, 72f, 34f);
                AddHit(Layer.Map, pv, () => { Sound.Play("whoosh", 0.6f); _hood--; ShowMap(); }, null, 1, 6f);
            }
            var homeBg = Center(Spr(_mapRoot, "Text/round_btn_dark", OStation + 4), 36f, 82f, 40f);
            Center(Spr(_mapRoot, "Web/home-icon", OStation + 5), 36f, 82f, 23f);
            AddHit(Layer.Map, homeBg, () => Go(ShowHome), null, 1, 4f);
            // settings
            var gearBg = Center(Spr(_mapRoot, "Text/round_btn_dark", OStation + 4), 806f, 30f, 40f);
            Center(Spr(_mapRoot, "Fx/gear", OStation + 5), 806f, 30f, 24f);
            AddHit(Layer.Map, gearBg, () => { Sound.Play("button", ClickVolume); ShowSettings(); }, null, 1, 4f);
            if (Save.Unlocked >= 3)
            {
                var shopBtn = Center(Spr(_mapRoot, "Text/btn_shop", OStation + 4), 720f, 30f);
                AddHit(Layer.Map, shopBtn, () => { _marketFromHome = false; Sound.Play("button", ClickVolume); Go(ShowShop); }, null, 1, 4f);
                // coins in the same cream pill as the market's, left of the market button
                Center(Spr(_mapRoot, "Text/chip_dark", OStation + 3), 566f, 32f, 30f);
                Center(Spr(_mapRoot, "UI/icon_coin", OStation + 4), 604f, 32f, 18f);
                Number(_mapRoot, Save.Coins.ToString(), 552f, 33f, OStation + 4, 30f);
            }
            // today's tasks, with a red dot while a finished one waits to be collected
            var achBg = Center(Spr(_mapRoot, "Text/round_btn_dark", OStation + 4), 36f, 30f, 40f);
            AddHit(Layer.Map, achBg, () => { Sound.Play("button", ClickVolume); ShowAchievements(); }, null, 1, 4f);
            if (Extras.AnyAchClaimable)
            {
                var adot = Center(Spr(_mapRoot, "UI/count_badge", OStation + 6), 52f, 14f, 14f);
                adot.color = new Color(1f, 0.35f, 0.3f, 1f);
            }
            var tasksBtn = Center(Spr(_mapRoot, "Text/btn_tasks", OStation + 4), 172f, 32f, 40f);
            AddHit(Layer.Map, tasksBtn, () => { Sound.Play("button", ClickVolume); ShowTasks(); }, null, 1, 4f);
            var recipeBook = Center(Spr(_mapRoot, "Text/btn_book", OStation + 4), 262f, 32f, 38f);
            AddHit(Layer.Map, recipeBook, () => ShowBook(0), null, 1, 3f);
            var modes = Center(Spr(_mapRoot, "Text/btn_modes", OStation + 4), 350f, 32f, 38f);
            AddHit(Layer.Map, modes, ShowModes, null, 1, 3f);
            if (Extras.AnyClaimable)
            {
                var dot = Center(Spr(_mapRoot, "UI/count_badge", OStation + 5), 172f + WidthOf(tasksBtn) / 2f - 6f, 16f, 16f);
                dot.color = new Color(1f, 0.35f, 0.3f, 1f);
                Fx.Pop(dot.transform, 0.3f, 0.5f);
            }
            if (Extras.GiftWaiting && !_giftShown)
            {
                _giftShown = true;
                Later(0.5f, () => { if (_mode == Mode.Map && _panel == null) ShowGift(); });
            }

            int unlocked = Save.Unlocked;
            for (int i = 0; i < LevelDef.Count; i++)
            {
                int n = _hood * LevelDef.Count + i + 1;
                int col = i % 6, row = i / 6;
                float cx = 785f - col * 54f, cy = 132f + row * 63f;
                bool open = n <= unlocked;
                string bg = !open ? "Text/lvl_locked" : n == unlocked ? "Text/lvl_next" : "Text/lvl_open";
                var b = Center(Spr(_mapRoot, bg, OStation + 4), cx, cy, 56f);
                if (open)
                {
                    Number(_mapRoot, (i + 1).ToString(), cx, cy - 1f, OStation + 6, 30f);
                    int stars = Save.StarsOf(n);
                    // three stars sitting on the tile's bottom lip in a small arc, the middle one bigger and higher
                    for (int s = 0; s < 3; s++)
                    {
                        var st = Center(Spr(_mapRoot, s < stars ? "UI/icon_star" : "UI/icon_star_empty", OStation + 6),
                                        cx + (1 - s) * 14f, cy + (s == 1 ? 23f : 26f), s == 1 ? 18f : 15f);
                        if (s >= stars) st.color = new Color(1f, 1f, 1f, 0.75f);
                    }
                    AddHit(Layer.Map, b, () => { Sound.Play("button", ClickVolume); Go(() => StartLevel(n)); });
                    if (n == unlocked)
                    {
                        // the next level to play breathes
                        var bt = b.transform;
                        Vector3 bs = bt.localScale;
                        float ph = 0f;
                        Fx.Run(dt =>
                        {
                            if (bt == null || _mode != Mode.Map) { if (bt != null) bt.localScale = bs; return false; }
                            ph += dt * 3f;
                            bt.localScale = bs * (1f + 0.06f * Mathf.Sin(ph));
                            return true;
                        });
                    }
                }
            }
        }

        // ---------------------------------------------------------------- the market

        /// <summary>The market's top row: back to the map, the two tabs (upgrades / looks), and the coins.</summary>
        void MarketHeader(bool looks)
        {
            var back = Center(Spr(_mapRoot, "Text/btn_map", OStation + 4), 92f, 34f, 38f);
            AddHit(Layer.Map, back, () => { Sound.Play("button", ClickVolume); if (_marketFromHome) Go(ShowHome); else Go(ShowMap); }, null, 1, 4f);
            if (!looks)
            {
                var expansion = Center(Spr(_mapRoot, "Text/btn_expand_menu", OStation + 4), 225f, 34f, 38f);
                AddHit(Layer.Map, expansion, ShowExpansion, null, 1, 3f);
            }
            var up = Center(Spr(_mapRoot, looks ? "Text/tab_upgrades_off" : "Text/tab_upgrades_on", OStation + 4), W / 2f + 72f, 34f, 42f);
            var lk = Center(Spr(_mapRoot, looks ? "Text/tab_looks_on" : "Text/tab_looks_off", OStation + 4), W / 2f - 72f, 34f, 42f);
            if (looks) AddHit(Layer.Map, up, () => { Sound.Play("button", ClickVolume); ShowShop(); }, null, 1, 3f);
            else AddHit(Layer.Map, lk, () => { Sound.Play("button", ClickVolume); ShowLooks(); }, null, 1, 3f);
            Center(Spr(_mapRoot, "Text/chip_dark", OStation + 3), 744f, 34f, 30f);
            Center(Spr(_mapRoot, "UI/icon_coin", OStation + 4), 782f, 34f, 18f);
            Number(_mapRoot, Save.Coins.ToString(), 730f, 35f, OStation + 4, 30f);
        }

        /// <summary>«الشكل»: outfits for عم إبراهيم on the top row, decorations for the cart below.</summary>
        void ShowLooks()
        {
            _shopRevision++;
            ClosePanel();
            _mode = Mode.Map;
            _layer = Layer.Map;
            StopSpeech();
            _playRoot.gameObject.SetActive(false);
            _hudRoot.gameObject.SetActive(false);
            _mapRoot.gameObject.SetActive(true);
            Clear(_mapRoot);
            _hits.RemoveAll(h => h.layer == Layer.Map);
            SetBleed("Backgrounds/play_wall", "Backgrounds/map_ground");
            Box(_mapRoot, "Backgrounds/play_wall", 0f, H, 1f, OWall);
            Box(_mapRoot, "Backgrounds/map_ground", 0f, H, 1f, OWall);
            MarketHeader(true);

            void Card(Extras.Look l, float cx, float cy)
            {
                var card = Center(Spr(_mapRoot, "Text/card", OStation + 3), cx, cy, 120f);
                bool owned = Extras.Owns(l);
                if (!l.deco)
                {
                    var prev = Spr(_mapRoot, l.id == "orig" ? "Characters/AmIbrahim/am_ibrahim_stand" : $"Characters/AmIbrahim/Outfits/{l.id}/am_ibrahim_stand", OStation + 4);
                    Center(prev, cx, cy - 20f, 64f);
                }
                else
                {
                    bool strip = l.id == "lights" || l.id == "flowers";
                    var icon = Spr(_mapRoot, (strip ? "Looks/icon_" : "Looks/deco_") + l.id, OStation + 4);
                    if (icon.sprite != null)
                    {
                        Center(icon, cx, cy - 20f, strip ? 40f : 60f);
                        if (WidthOf(icon) > 116f) FitCenter(icon, cx, cy - 20f, 116f);
                    }
                }
                FitCenter(Spr(_mapRoot, "Text/look_" + l.id, OStation + 4), cx, cy + 20f, 120f);
                SpriteRenderer btn;
                if (!owned)
                {
                    bool afford = Save.Coins >= l.price;
                    btn = Center(Spr(_mapRoot, afford ? "Text/price_btn" : "Text/price_btn_off", OStation + 4), cx, cy + 44f, 26f);
                    Center(Spr(_mapRoot, "UI/icon_coin", OStation + 5), cx + 20f, cy + 44f, 14f);
                    Number(_mapRoot, l.price.ToString(), cx - 8f, cy + 45f, OStation + 5, 24f, afford);
                    if (!afford) { card.color = new Color(0.9f, 0.88f, 0.85f, 1f); }
                }
                else if (!l.deco)
                    btn = Extras.Outfit == l.id ? Center(Spr(_mapRoot, "Text/look_wearing", OStation + 4), cx, cy + 44f)
                                                : Center(Spr(_mapRoot, "Text/btn_wear", OStation + 4), cx, cy + 44f, 26f);
                else btn = Center(Spr(_mapRoot, Extras.DecoOn(l) ? "Text/btn_remove" : "Text/btn_put", OStation + 4), cx, cy + 44f, 26f);
                AddHit(Layer.Map, card, () =>
                {
                    if (!Extras.Owns(l))
                    {
                        if (!Extras.Buy(l)) { Kick(btn); Sound.Play("wrong", 0.6f); return; }
                        Sound.Play("unlock", 0.9f); Sound.Play("coin", 0.6f);
                        Haptics.Play(Haptics.Kind.Success);
                        Fx.Confetti(_mapRoot, _mapRoot.TransformPoint(D(cx, cy)), 20, OStation + 6);
                        if (!l.deco) Sound.Uncle("ya_waly", "kol_elneam");
                    }
                    else if (!l.deco) { if (Extras.Outfit == l.id) return; Extras.Wear(l); Sound.Play("place", 0.8f); }
                    else { Extras.ToggleDeco(l); Sound.Play("place", 0.8f); }
                    Later(0.25f, () => { if (_mode == Mode.Map) ShowLooks(); });
                });
            }
            for (int i = 0; i < Extras.Outfits.Length; i++) Card(Extras.Outfits[i], W / 2f + 2f * 150f - i * 150f, 142f);
            for (int i = 0; i < Extras.Decos.Length; i++) Card(Extras.Decos[i], W / 2f + 1.5f * 170f - i * 170f, 290f);
        }

        // ---------------------------------------------------------------- the cart's decorations in play

        Transform _decoRoot;

        /// <summary>Hangs the decorations that are switched on: lantern, Ramadan lights, jasmine garland, flag.</summary>
        void ApplyDecos()
        {
            if (_decoRoot != null) Kill(_decoRoot.gameObject);
            _decoRoot = new GameObject("decos").transform;
            _decoRoot.SetParent(_playRoot, false);
            foreach (var d in Extras.Decos)
            {
                if (!Extras.DecoOn(d)) continue;
                switch (d.id)
                {
                    case "lights":
                    {
                        var sr = Center(Spr(_decoRoot, "Looks/deco_lights", OFront + 1), W / 2f, 60f, 38f);
                        // the bulbs breathe a little
                        float ph = 0f;
                        Fx.Run(dt => { if (sr == null) return false; ph += dt * 2f; sr.color = new Color(1f, 1f, 1f, 0.85f + 0.15f * Mathf.Sin(ph)); return true; });
                        break;
                    }
                    case "flowers":
                        Center(Spr(_decoRoot, "Looks/deco_flowers", OFront + 1), W / 2f, 322f, 30f);
                        break;
                    case "lantern":
                    {
                        // hangs from the canopy between the last customer and the cook, swinging gently
                        var hook = new GameObject("lanternHook").transform;
                        hook.SetParent(_decoRoot, false);
                        hook.localPosition = D(640f, 44f);
                        var sr = Spr(hook, "Looks/deco_lantern", OFront + 1);
                        if (sr.sprite != null)
                        {
                            float k = 92f * U / sr.sprite.bounds.size.y;
                            sr.transform.localScale = new Vector3(k, k, 1f);
                            sr.transform.localPosition = new Vector3(-sr.sprite.bounds.center.x * k, -46f * U - sr.sprite.bounds.center.y * k, 0f);
                        }
                        float ph = Random.value * 6f;
                        Fx.Run(dt => { if (hook == null) return false; ph += dt * 1.6f; hook.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(ph) * 5f); return true; });
                        break;
                    }
                    case "flag":
                    {
                        // planted at the left end of the rail, clear of the street lamp and the first order
                        var sr = Center(Spr(_decoRoot, "Looks/deco_flag", OFront + 1), 22f, 200f, 60f);
                        var t = sr.transform;
                        Vector3 s0 = t.localScale;
                        float ph = 0f;
                        Fx.Run(dt => { if (t == null) return false; ph += dt * 3f; t.localScale = new Vector3(s0.x * (1f + 0.04f * Mathf.Sin(ph)), s0.y, 1f); return true; });
                        break;
                    }
                }
            }
        }

        int _shopPage;
        int _shopRevision;
        float _lastShopPurchase = -10f;

        void ShowExpansion()
        {
            ClosePanel();
            TakeDownPanel();
            _panel = new GameObject("web cart expansion").transform;
            _panel.SetParent(_overlayRoot, false); _panelBody = _panel; _layer = Layer.Panel;
            var panel = _panel;
            Block(panel, -400f, -400f, W + 800f, H + 800f, new Color(.16f, .05f, .16f, .42f), OOverlay);
            bool open = Save.CanExpand;
            void ArtAtScreen(string name, int order) => Stretch(Spr(panel, "Web/expansion-" + name, order), 422f, 195f, 584f, 390f);
            ArtAtScreen(open ? "open-base" : "locked-base", OPanel);
            AddHit(Layer.Panel, 664f, 50f, 50f, 70f, () => { Sound.Play("button", ClickVolume); ShowShop(); }, null, 3);
            if (open)
            {
                ArtAtScreen(Save.Expanded ? "button-shrink" : "button-open", OPanel + 2);
                AddHit(Layer.Panel, 315f, 252f, 214f, 58f, () =>
                {
                    if (Save.SetExpanded(!Save.Expanded)) { Sound.Play("unlock", .8f); Haptics.Play(Haptics.Kind.Success); }
                    ShowExpansion();
                }, null, 2);
            }
            else ArtAtScreen("left-" + Mathf.Clamp(24 - Save.TotalStars, 1, 24), OPanel + 2);
        }

        Transform _shopHint;
        static readonly string[] ShopKeys = { "up_fpan", "up_plates", "up_foul", "up_egg", "up_falafel", "up_greens" };
        static readonly string[] ShopArtKeys = { "fries", "tea", "foul", "egg", "falafel", "greens" };

        void ShopNotice(SpriteRenderer button)
        {
            if (button != null) Kick(button);
            if (_shopHint != null) Kill(_shopHint.gameObject);
            var hint = new GameObject("shop insufficient coins").transform;
            hint.SetParent(_panel, false); _shopHint = hint;
            var background = Stretch(Spr(hint, "Text/chip", OPanelItem + 4), 422f, 362f, 265f, 26f);
            background.color = Hex(0x26745a);
            Fit(Spr(hint, "Text/shop_need_coins", OPanelItem + 5), 422f, 362f, 240f, 19f);
            Later(1.8f, () => { if (hint != null) Kill(hint.gameObject); });
        }

        void ShowShop()
        {
            Upgrades.CompleteAll();
            // Keep the existing home behind the sheet when refreshing after a purchase or a tab change.
            if (!_homeActive || _mode != Mode.Map || !_mapRoot.gameObject.activeSelf) ShowHome();
            else ClosePanel();
            _shopPage = Mathf.Clamp(_shopPage, 0, 1);
            int revision = ++_shopRevision;
            TakeDownPanel();
            _panel = new GameObject("web upgrade shop").transform;
            _panel.SetParent(_overlayRoot, false); _panelBody = _panel; _layer = Layer.Panel;
            var panel = _panel;
            Backdrop(panel);
            // The page's own store sheet, re-baked at 3.09 px per design unit from the page at 844x390: 780 x 347.1
            // centred on (422, 210.55), with its title pill 212.1 x 51.1 at (422, 36.9) and its exit 44 square at
            // (785.2, 63.9). The chip sits at 362.45 instead of the page's 371.8 so it clears the sheet's bottom edge by 11.2
            // units, and everything else inside is placed from the page's measured rects - tabs 249 x 33 at y 127.3 on
            // x 172.4 / 422 / 671.6, the balance 79.9 x 33 at (95.95, 85.5), cards 239 x 245 at x 166.35 / 422.05 /
            // 678.25 - and the card is drawn 232 tall instead of 245 so the chip stays inside the sheet, because the
            // page scrolls its body and ours cannot.
            Stretch(Spr(panel, "Web/store-sheet", OPanel), 422f, 210.55f, 780f, 347.1f);
            Fit(Spr(panel, "Web/store-title", OPanel + 5), 422f, 36.9f, 212.1f, 51.1f);
            var close = Spr(panel, "Web/store-close", OPanelItem + 3);
            Center(close, 785.2f, 63.9f, 44f);
            AddHit(Layer.Panel, 785.2f - 29f, 63.9f - 29f, 58f, 58f, () =>
            {
                Sound.Play("button", ClickVolume);
                Fx.Pop(close.transform, -0.08f, 0.12f);
                ClosePanel(); _layer = Layer.Map;
                if (_marketFromHome) ShowHome(); else Go(ShowMap);
            }, null, 9);
            float[] tabX = { 172.4f, 422f, 671.6f };
            for (int i = 0; i < 3; i++)
                Fit(Spr(panel, "Web/store-tab-" + i + "-" + (i == _shopPage ? "on" : "off"), OPanel + 4), tabX[i], 127.3f, 249f, 33f);
            AddHit(Layer.Panel, 298.1f, 111.3f, 247.8f, 32f, () => { if (_shopPage != 1) { _shopPage = 1; Sound.Play("button", ClickVolume); ShowShop(); } }, null, 3);
            AddHit(Layer.Panel, 547.7f, 111.3f, 247.8f, 32f, () => { if (_shopPage != 0) { _shopPage = 0; Sound.Play("button", ClickVolume); ShowShop(); } }, null, 3);
            // the balance, live: the page's own button art carries a coin and a number that would go stale
            Center(Spr(panel, "UI/icon_coin", OPanel + 4), 74f, 85.5f, 17f);
            Number(panel, Save.Coins.ToString(), 104f, 85.5f, OPanel + 4, 17f);

            // The expansion sits in this row as two small icons and its price, the page's extensionCost (Ahmed,
            // 2026-12-23): no separate screen, no prose. The star gate still opens the old sheet, which is the only
            // thing that can say how many stars are missing.
            var plateIcon = Center(Spr(panel, "Web/plate", OPanelItem), 168f, 85.5f, 20f);
            Center(Spr(panel, "Web/kettle", OPanelItem), 202f, 85.5f, 20f);
            Center(Spr(panel, "UI/icon_coin", OPanelItem), 226f, 85.5f, 15f);
            Number(panel, "400", 250f, 85.5f, OPanelItem, 15f);
            AddHit(Layer.Panel, 140f, 68f, 140f, 36f, () => BuyExpansion(plateIcon), null, 3);
            AddHit(Layer.Panel, 547.7f, 111.3f, 247.8f, 32f, () => BuyExpansion(plateIcon), null, 4);

            float[] cardX = { 678.25f, 422.05f, 166.35f };
            for (int slot = 0; slot < 3; slot++)
            {
                int index = _shopPage * 3 + slot;
                var def = Array.Find(Upgrades.All, item => item.key == ShopKeys[index]);
                if (def == null) continue;
                string key = ShopArtKeys[index];
                float cx = cardX[slot];
                int rank = Upgrades.Level(def.key);
                bool pending = Upgrades.Pending(def);
                Stretch(Spr(panel, "Web/store-base-" + key, OPanel + 2), cx, 267.2f, 239f, 232f);
                Fit(Spr(panel, "Web/store-line-" + key + "-" + rank, OPanel + 3), cx, 271.7f, 150f, 18.1f);
                Fit(Spr(panel, "Web/store-stars-" + rank, OPanel + 3), cx, 295f, 80.3f, 26f);
                if (rank >= def.prices.Length)
                {
                    Fit(Spr(panel, "Web/store-button-locked-plain", OPanel + 4), cx, 329f, 226.9f, 34f);
                    Fit(Spr(panel, "Web/store-chip-max", OPanel + 4), cx, 362.45f, 71.7f, 20.9f);
                    continue;
                }
                if (pending)
                {
                    Fit(Spr(panel, "Web/store-button-orange-plain", OPanel + 4), cx, 329f, 226.9f, 34f);
                    var timer = new GameObject("shop timer").transform; timer.SetParent(panel, false);
                    int shown = -1;
                    Fx.Run(dt =>
                    {
                        if (revision != _shopRevision || panel == null || _panel != panel) return false;
                        int left = Upgrades.Remaining(def);
                        if (!Upgrades.Pending(def) || left == 0)
                        {
                            if (Upgrades.Complete(def)) Sound.Play("unlock", .9f);
                            ShowShop(); return false;
                        }
                        if (left != shown) { shown = left; Clear(timer); Number(timer, $"{left / 60}:{left % 60:00}", cx, 329f, OPanelItem, 18f); }
                        return true;
                    });
                    Fit(Spr(panel, "Web/store-chip-rush", OPanel + 4), cx, 362.45f, 71.7f, 20.9f);
                    AddHit(Layer.Panel, cx - 113.45f, 312f, 226.9f, 34f, () => ShowUpgradeSkip(def), null, 2);
                }
                else
                {
                    Fit(Spr(panel, "Web/store-button-green-plain", OPanel + 4), cx, 329f, 226.9f, 34f);
                    Center(Spr(panel, "UI/icon_coin", OPanel + 5), cx - 16f, 329f, 18f);
                    Number(panel, def.prices[rank].ToString(), cx + 16f, 329f, OPanel + 5, 18f);
                    // The build time is not shown before the upgrade is bought (Ahmed): only the instant step gets
                    // its فوري chip, and the clock appears once a timer is actually running.
                    if (rank == 0) Fit(Spr(panel, "Web/store-chip-instant", OPanel + 4), cx, 362.45f, 71.7f, 20.9f);
                    AddHit(Layer.Panel, cx - 113.45f, 312f, 226.9f, 34f, () =>
                    {
                        if (Time.unscaledTime - _lastShopPurchase < .5f) return;
                        if (!Upgrades.Buy(def)) { ShopNotice(null); return; }
                        _lastShopPurchase = Time.unscaledTime;
                        Sound.Play(Upgrades.Pending(def) ? "button" : "unlock", .9f);
                        Sound.Play("coin", .6f); Haptics.Play(Haptics.Kind.Success);
                        RefreshHomeCoins();
                        ShowShop();
                    }, null, 2);
                }
            }
        }

        /// <summary>Buys the cart expansion from the store row, at the page's own extensionCost.</summary>
        void BuyExpansion(SpriteRenderer target)
        {
            if (Save.Expanded) return;
            if (!Save.CanExpand) { Sound.Play("button", ClickVolume); ShowExpansion(); return; }
            if (Save.Coins < 400) { ShopNotice(target); return; }
            PlayerPrefs.SetInt("maeda.coins", Save.Coins - 400);
            if (!Save.SetExpanded(true)) { ShopNotice(target); return; }
            Sound.Play("unlock", .8f); Haptics.Play(Haptics.Kind.Success);
            RefreshHomeCoins();
            CloudSave.Touch(); PlayerPrefs.Save();
            ShowShop();
        }


        static readonly float[] SkipTimerX = { 377.66f, 374.66f, 371.45f, 373.34f, 382.04f, 360.84f };
        // The web buttons shift as the price text changes; keep the touch boundary in their visible gap.
        internal static float SkipButtonSplit(int cost) => cost <= 0 ? 401f : cost < 10 ? 389f : cost <= 29 ? 385f : 406f;
        internal static bool SkipQuoteValid(int shown, int actual) => actual <= shown;

        void ShowUpgradeSkip(Upgrades.Def def)
        {
            if (!Upgrades.Pending(def) || Upgrades.Remaining(def) == 0)
            { Upgrades.Complete(def); ShowShop(); return; }
            int index = Array.IndexOf(ShopKeys, def.key);
            if (index < 0) { ShowShop(); return; }
            ClosePanel();
            TakeDownPanel();
            _panel = new GameObject("web upgrade time skip").transform;
            _panel.SetParent(_overlayRoot, false); _panelBody = _panel; _layer = Layer.Panel;
            var panel = _panel;
            Block(panel, -400f, -400f, W + 800f, H + 800f, new Color(.16f, .05f, .16f, .42f), OOverlay);
            void ScreenArt(string name, int order) => Stretch(Spr(panel, "Web/skip-" + name, order), 422f, 195f, 584f, 390f);
            ScreenArt("base", OPanel); ScreenArt("label-" + ShopArtKeys[index], OPanel + 1);
            var row = Stretch(Spr(panel, "Web/skip-row-0", OPanel + 2), 422f, 195f, 584f, 390f);
            var highCost = new GameObject("large skip cost").transform; highCost.SetParent(panel, false);
            Center(Spr(highCost, "Text/btn_upgrade_wait", OPanel + 2), 338f, 248f, 40f);
            Center(Spr(highCost, "Text/btn_upgrade_skip", OPanel + 2), 475f, 248f, 40f);
            Center(Spr(highCost, "UI/icon_coin", OPanel + 3), 430f, 281f, 17f);
            var costDigits = new GameObject("large skip price").transform; costDigits.SetParent(highCost, false);
            highCost.gameObject.SetActive(false);
            var timer = new GameObject("skip timer").transform; timer.SetParent(panel, false);
            AddHit(Layer.Panel, 642f, 83f, 52f, 52f, () => { Sound.Play("button", ClickVolume); ShowShop(); }, null, 4);
            int quotedCost = Upgrades.SkipCost(def), shown = -1;
            float split = SkipButtonSplit(quotedCost);
            _hits.Add(new Hit { layer = Layer.Panel, priority = 3, active = () => _panel == panel,
                rect = () => new UnityEngine.Rect(270f * U, (H - 276f) * U, (split - 270f) * U, 54f * U),
                tap = () => { Sound.Play("button", ClickVolume); ShowShop(); } });
            _hits.Add(new Hit { layer = Layer.Panel, priority = 3, active = () => _panel == panel,
                rect = () => new UnityEngine.Rect(split * U, (H - 276f) * U, (573f - split) * U, 54f * U),
                tap = () =>
                {
                    if (!SkipQuoteValid(quotedCost, Upgrades.SkipCost(def)))
                    { Sound.Play("wrong", .5f); Paint(Upgrades.Remaining(def)); return; }
                    if (Upgrades.Buy(def)) { Sound.Play("unlock", .9f); Haptics.Play(Haptics.Kind.Success); ShowShop(); }
                    else { Sound.Play("wrong", .5f); ShopNotice(null); }
                } });
            void Paint(int left)
            {
                shown = left; Clear(timer);
                var digits = Number(timer, $"{left / 60}:{left % 60:00}", SkipTimerX[index], 165f, OPanel + 2, 21f);
                foreach (var glyph in digits.GetComponentsInChildren<SpriteRenderer>()) glyph.color = new Color(.42f, .19f, .08f, 1f);
                int cost = Upgrades.SkipCost(def);
                quotedCost = cost; split = SkipButtonSplit(cost);
                row.enabled = cost <= 29; highCost.gameObject.SetActive(cost > 29);
                if (cost <= 29) row.sprite = Art("Web/skip-row-" + cost);
                else
                {
                    Clear(costDigits);
                    float size = cost >= 100000 ? 12f : cost >= 10000 ? 15f : 19f;
                    var amount = Number(costDigits, cost.ToString(), 490f, 281f, OPanel + 3, size);
                    foreach (var glyph in amount.GetComponentsInChildren<SpriteRenderer>()) glyph.color = new Color(.42f, .19f, .08f, 1f);
                }
            }
            Paint(Upgrades.Remaining(def));
            Fx.Run(dt =>
            {
                if (panel == null || _panel != panel) return false;
                int left = Upgrades.Remaining(def);
                if (!Upgrades.Pending(def) || left == 0)
                {
                    if (Upgrades.Complete(def)) Sound.Play("unlock", .9f);
                    ShowShop(); return false;
                }
                if (left != shown) Paint(left);
                return true;
            });
        }

        static SpriteRenderer FitCenter(SpriteRenderer sr, float cx, float cy, float maxW)
        {
            Center(sr, cx, cy);
            if (sr.sprite == null) return sr;
            float w = sr.sprite.bounds.size.x / U;
            if (w > maxW) Center(sr, cx, cy, sr.sprite.bounds.size.y / U * maxW / w);
            return sr;
        }

        // ---------------------------------------------------------------- screen changes

        bool _fading;
        SpriteRenderer _fader;

        /// <summary>Fades to dark, swaps the screen, fades back.</summary>
        void Go(Action change)
        {
            if (_fading) return;
            if (!Application.isPlaying) { change(); return; }
            _fading = true;
            if (_fader == null)
            {
                _fader = Block(_root, -400f, -400f, W + 800f, H + 800f, Hex(0x165030), 300);
                _fader.name = "fader";
            }
            _fader.gameObject.SetActive(true);
            float t = 0f;
            bool swapped = false;
            Fx.Run(dt =>
            {
                t += dt;
                if (!swapped)
                {
                    _fader.color = new Color(_fader.color.r, _fader.color.g, _fader.color.b, Mathf.Clamp01(t / 0.16f));
                    if (t >= 0.16f) { swapped = true; t = 0f; change(); }
                    return true;
                }
                _fader.color = new Color(_fader.color.r, _fader.color.g, _fader.color.b, 1f - Mathf.Clamp01(t / 0.22f));
                if (t >= 0.22f) { _fader.gameObject.SetActive(false); _fading = false; return false; }
                return true;
            });
        }

        bool _giftShown;

        /// <summary>The daily gift: seven days in a row (day 1 on the right), today's lit, taken days ticked.</summary>
        void ShowGift()
        {
            var p = OpenPanel(PanelSheet.None);
            Center(Spr(p, "Text/title_daily", OPanelItem), W / 2f, PanelTitleY, 42f);
            int cur = Extras.GiftDay;
            bool waiting = Extras.GiftWaiting;
            SpriteRenderer todayTile = null;
            for (int i = 0; i < 7; i++)
            {
                float cx = W / 2f + 3f * 48f - i * 48f, cy = 148f;
                bool taken = i < cur || (i == cur && !waiting);
                bool today = i == cur && waiting;
                var tile = Center(Spr(p, today ? "Text/lvl_next" : "Text/lvl_open", OPanelItem), cx, cy, i == 6 ? 58f : 52f);
                if (!taken && !today) tile.color = new Color(1f, 1f, 1f, 0.55f);
                if (today) todayTile = tile;
                Number(p, (i + 1).ToString(), cx, cy - 4f, OPanelItem + 1, 28f);
                Center(Spr(p, "UI/icon_coin", OPanelItem + 1), cx + 13f, cy + 34f, 13f);
                Number(p, Extras.DayCoins[i].ToString(), cx - 6f, cy + 35f, OPanelItem + 1, 22f);
            }
            if (todayTile != null)
            {
                var tt = todayTile.transform;
                Vector3 s0 = tt.localScale;
                float ph = 0f;
                Fx.Run(dt => { if (tt == null) return false; ph += dt * 4f; tt.localScale = s0 * (1f + 0.05f * Mathf.Sin(ph)); return true; });
            }
            Center(Spr(p, "Text/daily_note", OPanelItem), W / 2f, 214f);
            if (waiting)
                PanelButton(p, "Text/btn_take", W / 2f, 270f, () =>
                {
                    int coins = Extras.ClaimGift();
                    Sound.Play("coin", 0.8f);
                    Sound.Play("combo_4", 0.7f, 0f);
                    Haptics.Play(Haptics.Kind.Success);
                    Fx.Confetti(p, p.TransformPoint(D(W / 2f, 150f)), 30, OPanelItem + 3);
                    if (Random.value < 0.7f) Sound.Uncle("ya_waly", "bilhana");
                    Later(0.7f, () => { if (_panel == p) ShowGift(); });
                });
            else PanelButton(p, "Text/btn_ok", W / 2f, 270f, () => { ClosePanel(); _layer = Layer.Map; if (_homeActive) ShowHome(); else ShowMap(); });
            Pop(p);
        }

        /// <summary>Today's three tasks: what to do, how far along, the coins, and a button to collect.</summary>
        void ShowTasks()
        {
            var p = OpenPanel(PanelSheet.None);
            Center(Spr(p, "Text/title_tasks", OPanelItem), W / 2f, PanelTitleY, 42f);
            var tasks = Extras.TodayTasks;
            for (int i = 0; i < Extras.TaskCount; i++)
            {
                var t = tasks[i];
                int idx = i;
                float cy = 142f + i * 46f;
                // the task in words, right-aligned
                var tx = Spr(p, "Text/task_" + t.id, OPanelItem);
                if (tx.sprite != null)
                {
                    FitCenter(tx, 0f, cy, 168f);
                    Center(tx, W / 2f + 172f - WidthOf(tx) / 2f, cy, tx.sprite.bounds.size.y / U * tx.transform.localScale.y);
                }
                Number(p, $"{Mathf.Min(Extras.Progress(i), t.goal)}/{t.goal}", W / 2f - 22f, cy + 1f, OPanelItem, 26f);
                Center(Spr(p, "UI/icon_coin", OPanelItem), W / 2f - 66f, cy, 15f);
                Number(p, t.coins.ToString(), W / 2f - 88f, cy + 1f, OPanelItem, 24f);
                if (Extras.Claimed(i)) Center(Spr(p, "Text/done_stamp", OPanelItem), W / 2f - 145f, cy);
                else if (Extras.Claimable(i))
                {
                    var b = Center(Spr(p, "Text/btn_claim", OPanelItem), W / 2f - 145f, cy, 32f);
                    var bt = b.transform;
                    Vector3 s0 = bt.localScale;
                    float ph = 0f;
                    Fx.Run(dt => { if (bt == null) return false; ph += dt * 5f; bt.localScale = s0 * (1f + 0.06f * Mathf.Sin(ph)); return true; });
                    AddHit(Layer.Panel, b, () =>
                    {
                        if (Extras.ClaimTask(idx) <= 0) return;
                        Sound.Play("coin", 0.8f);
                        Sound.Play("unlock", 0.6f);
                        Haptics.Play(Haptics.Kind.Success);
                        Fx.Confetti(p, p.TransformPoint(D(W / 2f - 145f, cy)), 16, OPanelItem + 3);
                        Later(0.5f, () => { if (_panel == p) ShowTasks(); });
                    }, null, 0, 3f);
                }
                else Center(Spr(p, "Text/btn_claim_off", OPanelItem), W / 2f - 145f, cy, 32f);
            }
            Center(Spr(p, "Text/tasks_note", OPanelItem), W / 2f, 260f);
            PanelButton(p, "Text/btn_ok", W / 2f, 294f, () => { ClosePanel(); _layer = Layer.Map; ShowMap(); });
            Pop(p);
        }

        /// <summary>«الإنجازات»: every long-term goal as a card (medal, words, progress, coins, collect).</summary>
        void ShowAchievements()
        {
            ClosePanel();
            _mode = Mode.Map;
            _layer = Layer.Map;
            StopSpeech();
            _playRoot.gameObject.SetActive(false);
            _hudRoot.gameObject.SetActive(false);
            _mapRoot.gameObject.SetActive(true);
            Clear(_mapRoot);
            _hits.RemoveAll(h => h.layer == Layer.Map);
            SetBleed(WallOf(_hood), "Backgrounds/map_ground");
            Box(_mapRoot, WallOf(_hood), 0f, H, 1f, OWall);
            Box(_mapRoot, "Backgrounds/map_ground", 0f, H, 1f, OWall);
            SpriteRenderer tint = null;
            HoodLight(_mapRoot, ref tint, _hood, OStation + 1);
            var back = Center(Spr(_mapRoot, "Text/btn_map", OStation + 4), 92f, 34f, 38f);
            AddHit(Layer.Map, back, () => { Sound.Play("button", ClickVolume); Go(ShowMap); }, null, 1, 4f);
            Center(Spr(_mapRoot, "Text/title_achievements", OStation + 4), W / 2f, 34f, 44f);
            Center(Spr(_mapRoot, "Text/chip_dark", OStation + 3), 744f, 34f, 30f);
            Center(Spr(_mapRoot, "UI/icon_coin", OStation + 4), 782f, 34f, 18f);
            Number(_mapRoot, Save.Coins.ToString(), 730f, 35f, OStation + 4, 30f);

            var list = Extras.Achievements;
            for (int i = 0; i < list.Length; i++)
            {
                var a = list[i];
                int col = i % 2, row = i / 2;
                float cx = W / 2f + 200f - col * 400f, cy = 92f + row * 42f;
                var card = Center(Spr(_mapRoot, "Text/chip_wide", OStation + 3), cx, cy, 38f);
                card.transform.localScale = new Vector3(380f * U / card.sprite.bounds.size.x, card.transform.localScale.y, 1f);
                bool claimed = Extras.AchClaimed(a), done = Extras.AchDone(a);
                var tx = Spr(_mapRoot, "Text/ach_" + a.id, OStation + 4);
                if (tx.sprite != null)
                {
                    FitCenter(tx, 0f, cy, 150f);
                    Center(tx, cx + 148f - WidthOf(tx) / 2f, cy, tx.sprite.bounds.size.y / U * tx.transform.localScale.y);
                }
                int prog = Mathf.Min(Extras.AchProgress(a), a.goal);
                if (a.goal > 1) Number(_mapRoot, $"{prog}/{a.goal}", cx - 52f, cy + 1f, OStation + 4, 24f);
                Center(Spr(_mapRoot, "UI/icon_coin", OStation + 4), cx - 104f, cy, 13f);
                Number(_mapRoot, a.coins.ToString(), cx - 126f, cy + 1f, OStation + 4, 22f);
                float bx = cx - 162f;
                if (claimed) Center(Spr(_mapRoot, "Text/done_stamp", OStation + 4), bx, cy);
                else if (done)
                {
                    var b = Center(Spr(_mapRoot, "Text/btn_claim", OStation + 4), bx, cy, 28f);
                    var bt = b.transform;
                    Vector3 s0 = bt.localScale;
                    float ph = 0f;
                    Fx.Run(dt => { if (bt == null) return false; ph += dt * 5f; bt.localScale = s0 * (1f + 0.06f * Mathf.Sin(ph)); return true; });
                    float fx = bx, fy = cy;
                    AddHit(Layer.Map, b, () =>
                    {
                        if (Extras.ClaimAch(a) <= 0) return;
                        Sound.Play("coin", 0.8f);
                        Sound.Play("combo_4", 0.7f, 0f);
                        Haptics.Play(Haptics.Kind.Success);
                        Fx.Confetti(_mapRoot, _mapRoot.TransformPoint(D(fx, fy)), 20, OStation + 6);
                        Later(0.5f, () => { if (_mode == Mode.Map) ShowAchievements(); });
                    }, null, 2, 3f);
                }
                else Center(Spr(_mapRoot, "Text/btn_claim_off", OStation + 4), bx, cy, 28f);
            }
        }

        /// <summary>An achievement reached during play: the medal and its words drop in at the top.</summary>
        void AchToast(Extras.Achievement a)
        {
            var g = new GameObject("achToast").transform;
            g.SetParent(_overlayRoot, false);
            var chip = Center(Spr(g, "Text/chip_wide", OOverlay + 5), W / 2f, 116f, 40f);
            chip.transform.localScale = new Vector3(chip.transform.localScale.x * 1.6f, chip.transform.localScale.y, 1f);
            var tx = Spr(g, "Text/ach_" + a.id, OOverlay + 6);
            if (tx.sprite != null) FitCenter(tx, W / 2f - 6f, 116f, 220f);
            Fx.SpringIn(g, 0.35f, 0.4f);
            Sound.Play("combo_4", 0.6f, 0f);
            Later(2.2f, () => { if (g != null) Fx.FloatAway(g, 0.3f, 0.6f); });
        }

        /// <summary>A task finished during play: its words slide in at the top for a moment.</summary>
        void TaskToast(int i)
        {
            if (_mode != Mode.Playing && _mode != Mode.Won) return;
            var g = new GameObject("taskToast").transform;
            g.SetParent(_overlayRoot, false);
            var chip = Center(Spr(g, "Text/chip_wide", OOverlay + 5), W / 2f, 72f, 40f);
            chip.transform.localScale = new Vector3(chip.transform.localScale.x * 1.6f, chip.transform.localScale.y, 1f);
            var tx = Spr(g, "Text/task_" + Extras.TodayTasks[i].id, OOverlay + 6);
            if (tx.sprite != null) FitCenter(tx, W / 2f + 10f, 72f, 230f);
            Fx.SpringIn(g, 0.35f, 0.4f);
            Sound.Play("unlock", 0.7f);
            Later(1.9f, () => { if (g != null) Fx.FloatAway(g, 0.3f, 0.6f); });
        }

        void ShowSettings(bool fromPause = false)
        {
            // The home settings screen is the page's own sheet, laid out on the page's own rects: .prefs is
            // 518.69 x 259.95 at (422, 210.6), its title 188.23 x 49.84 at (422, 72.98), five toggles 203.41 x 35.88
            // on two columns at cx 310.55 and 533.45 with rows at cy 134.7, 191.56 and 253.88, and the foot row at
            // 296.89 with الوصفات at 349.89 and طريقة اللعب at 479.29. The port's extra haptics and cloud toggles stay
            // as the two small corner icons; the four volume sliders live in the volume panel (Ahmed, 2026-12-24).
            if (fromPause) { ShowSettingsFromPause(); return; }
            ClosePanel(); TakeDownPanel();
            _panel = new GameObject("web settings").transform;
            _panel.SetParent(_overlayRoot, false); _panelBody = _panel; _layer = Layer.Panel;
            var panel = _panel;
            Block(panel, -400f, -400f, W + 800f, H + 800f, new Color(.16f, .05f, .16f, .42f), OOverlay);
            Stretch(Spr(panel, "Web/sheet-prefs", OPanel), 422f, 210.6f, 518.69f, 259.95f);
            Fit(Spr(panel, "Web/prefs-title", OPanel + 5), 421.85f, 73.89f, 190.15f, 52.39f);
            Toggle(panel, "voice", 533.45f, 134.7f, () => Sound.VoiceOn, v => Sound.VoiceOn = v);
            Toggle(panel, "street", 310.55f, 134.7f, () => Sound.StreetOn, v => Sound.StreetOn = v);
            Toggle(panel, "music", 533.45f, 191.56f, () => Sound.MusicOn, v => Sound.MusicOn = v);
            Toggle(panel, "sfx", 310.55f, 191.56f, () => Sound.SoundOn, v => Sound.SoundOn = v);
            Toggle(panel, "battery", 533.45f, 253.88f, () => FrameRate.Battery, v => FrameRate.Battery = v);
            // The page's settings sheet does carry the four volume sliders: 187.13 x 19.5 inputs under the first four
            // toggles, at cx 310.55 and 533.45 with cy 162.39 and 219.25. Moving them to the volume panel was wrong -
            // they belong on this sheet, in the gaps the page leaves for them.
            var channels = new[] { Sound.Channel.Voice, Sound.Channel.Street, Sound.Channel.Music, Sound.Channel.Effects };
            for (int i = 0; i < channels.Length; i++)
            {
                float scx = i % 2 == 0 ? 533.45f : 310.55f;
                float scy = i < 2 ? 162.39f : 219.25f;
                float left = scx - 187.13f / 2f, width = 187.13f;
                var channel = channels[i];
                Block(panel, left, scy - 3f, width, 6f, Hex(0xc2ad94), OPanel + 2);
                var slider = new VolumeSlider { channel = channel, panel = panel, left = left, y = scy, width = width,
                    value = Sound.Volume(channel), reversed = true, knobSize = 14f };
                slider.fill = Block(panel, left, scy - 3f, 1f, 6f, Hex(0x097867), OPanel + 3);
                slider.knob = Spr(panel, null, OPanel + 4);
                slider.knob.sprite = RoundedSprite(14f, 14f, 7f, Hex(0x097867), Hex(0x097867), null, 0f, Hex(0x097867), 0f);
                DrawVolume(slider);
                AddHit(Layer.Panel, left - 9f, scy - 10f, width + 18f, 20f, () => BeginVolumeDrag(slider), null, 3);
            }
            var book = Center(Spr(panel, "Web/prefs-book", OPanelItem), 349.89f, 296.89f, 44f);
            AddHit(Layer.Panel, book, () => { Sound.Play("button", ClickVolume); ShowBook(0, false, true); }, null, 3, 4f);
            var help = Center(Spr(panel, "Web/prefs-help", OPanelItem), 479.29f, 296.89f, 44f);
            AddHit(Layer.Panel, help, () => { Sound.Play("button", ClickVolume); ShowHelp(false, true); }, null, 3, 4f);
            var close = Center(Spr(panel, "Web/prefs-close", OPanelItem + 1), 672.49f, 89.48f, 43f);
            AddHit(Layer.Panel, 672.49f - 29f, 89.48f - 29f, 58f, 58f, () =>
            {
                Sound.Play("button", ClickVolume); Fx.Pop(close.transform, -0.08f, 0.12f);
                ClosePanel(); _layer = Layer.Map; if (_homeActive) ShowHome(); else ShowMap();
            }, null, 9);
            PanelDismiss(panel, () =>
            {
                Sound.Play("button", ClickVolume); ClosePanel(); _layer = Layer.Map;
                if (_homeActive) ShowHome(); else ShowMap();
            }, 162.66f, 80.63f, 518.69f, 259.95f);
            // the port's two extra switches, kept as small corner icons as before
            Action Tap(Action act) => () => { Sound.Play("button", ClickVolume); act(); };
            var haptics = Center(Spr(panel, Haptics.On ? "Text/tog_haptics_on" : "Text/tog_haptics_off", OPanelItem), 196f, 331f, 26f);
            AddHit(Layer.Panel, haptics, Tap(() => { Haptics.On = !Haptics.On; haptics.sprite = Art(Haptics.On ? "Text/tog_haptics_on" : "Text/tog_haptics_off"); Haptics.Play(Haptics.Kind.Light); }), null, 2, 4f);
            var cloudInfo = Center(Spr(panel, CloudSave.Enabled ? "Text/tog_cloud_on" : "Text/tog_cloud_off", OPanelItem), 648f, 331f, 26f);
            AddHit(Layer.Panel, cloudInfo, Tap(() => { CloudSave.Enabled = !CloudSave.Enabled; cloudInfo.sprite = Art(CloudSave.Enabled ? "Text/tog_cloud_on" : "Text/tog_cloud_off"); }), null, 2, 4f);
            var privacy = Center(Spr(panel, "Text/btn_privacy", OPanelItem), 78f, 352f, 28f);
            AddHit(Layer.Panel, privacy, Tap(() => Application.OpenURL(PrivacyUrl)), null, 2, 4f);
            var volume = Center(Spr(panel, "Text/btn_volume", OPanelItem), 767f, 352f, 28f);
            AddHit(Layer.Panel, volume, Tap(() => ShowVolumeSettings(false)), null, 2, 4f);
            Pop(panel);
        }

        /// <summary>The pause row keeps its capture until it is re-laid the same way; it is a .prefs sheet 5.63 units
        /// taller, carrying كمّل and the leave/retry row, and that layout is measured but not yet rebuilt.</summary>
        void ShowSettingsFromPause()
        {
            // The pause row is .sheet.prefs.paused: 518.69 x 265.58 at (422, 210.6), 5.63 taller than settings because
            // it carries the foot row. Its five toggles sit at cy 131.89, 188.75 and 251.06, its four sliders at cy
            // 159.58 and 216.44, كمّل is 274.06 x 48 at (322.19, 296.89) and the four round buttons 40.55 square at
            // (488.85, 538.76, 588.66, 638.57) on cy 296.88, with the corner X at (672.49, 86.66).
            ClosePanel();
            TakeDownPanel();
            _panel = new GameObject("web pause row").transform;
            _panel.SetParent(_overlayRoot, false); _panelBody = _panel; _layer = Layer.Panel;
            var panel = _panel;
            Block(panel, -400f, -400f, W + 800f, H + 800f, new Color(.16f, .05f, .16f, .42f), OOverlay);
            Stretch(Spr(panel, "Web/pause-sheet", OPanel), 422f, 210.6f, 518.69f, 265.58f);
            Fit(Spr(panel, "Web/pause-title", OPanel + 5), 422.18f, 70.98f, 170.1f, 52.39f);
            Toggle(panel, "voice", 533.45f, 131.89f, () => Sound.VoiceOn, v => Sound.VoiceOn = v);
            Toggle(panel, "street", 310.55f, 131.89f, () => Sound.StreetOn, v => Sound.StreetOn = v);
            Toggle(panel, "music", 533.45f, 188.75f, () => Sound.MusicOn, v => Sound.MusicOn = v);
            Toggle(panel, "sfx", 310.55f, 188.75f, () => Sound.SoundOn, v => Sound.SoundOn = v);
            Toggle(panel, "battery", 533.45f, 251.06f, () => FrameRate.Battery, v => FrameRate.Battery = v);
            var channels = new[] { Sound.Channel.Voice, Sound.Channel.Street, Sound.Channel.Music, Sound.Channel.Effects };
            for (int i = 0; i < channels.Length; i++)
            {
                float scx = i % 2 == 0 ? 533.45f : 310.55f;
                float scy = i < 2 ? 159.58f : 216.44f;
                float left = scx - 187.13f / 2f, width = 187.13f;
                var channel = channels[i];
                Block(panel, left, scy - 3f, width, 6f, Hex(0xc2ad94), OPanel + 2);
                var slider = new VolumeSlider { channel = channel, panel = panel, left = left, y = scy, width = width,
                    value = Sound.Volume(channel), reversed = true, knobSize = 14f };
                slider.fill = Block(panel, left, scy - 3f, 1f, 6f, Hex(0x097867), OPanel + 3);
                slider.knob = Spr(panel, null, OPanel + 4);
                slider.knob.sprite = RoundedSprite(14f, 14f, 7f, Hex(0x097867), Hex(0x097867), null, 0f, Hex(0x097867), 0f);
                DrawVolume(slider);
                AddHit(Layer.Panel, left - 9f, scy - 10f, width + 18f, 20f, () => BeginVolumeDrag(slider), null, 3);
            }
            Action Tap(Action act) => () => { Sound.Play("button", ClickVolume); act(); };
            var resume = Center(Spr(panel, "Web/pause-resume", OPanelItem), 322.19f, 296.89f, 47.9f);
            AddHit(Layer.Panel, resume, Tap(ResumeFromPause), null, 3, 4f);
            var help = Center(Spr(panel, "Web/pause-help", OPanelItem), 488.85f, 296.88f, 40.4f);
            AddHit(Layer.Panel, help, Tap(() => ShowHelp(true, true)), null, 3, 4f);
            var book = Center(Spr(panel, "Web/pause-book", OPanelItem), 538.76f, 296.88f, 40.4f);
            AddHit(Layer.Panel, book, Tap(() => ShowBook(0, true, true)), null, 3, 4f);
            var home = Center(Spr(panel, "Web/pause-home", OPanelItem), 588.66f, 296.88f, 40.4f);
            AddHit(Layer.Panel, home, Tap(() => RequestLeave(false)), null, 3, 4f);
            var retry = Center(Spr(panel, "Web/pause-retry", OPanelItem), 638.57f, 296.88f, 40.4f);
            AddHit(Layer.Panel, retry, Tap(() => RequestLeave(true)), null, 3, 4f);
            var close = Center(Spr(panel, "Web/pause-close", OPanelItem + 1), 672.49f, 86.66f, 43f);
            AddHit(Layer.Panel, close, Tap(ResumeFromPause), null, 9);
            PanelDismiss(panel, ResumeFromPause, 162.66f, 77.81f, 518.69f, 265.58f);
        }

        void ResumeFromPause()
        {
            ClosePanel(); _layer = Layer.Play; _mode = Mode.Playing; _hintIdle = 0f; Sound.Street(true);
        }

        void ShowAudioSettings(bool fromPause)
        {
            var p = OpenPanel(PanelSheet.Prefs);
            FitCenter(Spr(p, "Text/title_audio", OPanelItem), 422f, 72.98f, 300f);
            var close = Center(Spr(p, "Web/prefs-close", OPanelItem + 1), 672.49f, 89.48f, 43f);
            AddHit(Layer.Panel, 672.49f - 29f, 89.48f - 29f, 58f, 58f, () =>
            {
                Sound.Play("button", ClickVolume); Fx.Pop(close.transform, -0.08f, 0.12f); ShowSettings(fromPause);
            }, null, 9);
            // The page's own five toggles, each drawn from its own button bake at the rect the page gives it:
            // 203.41 x 35.88 on two columns at cx 310.55 and 533.45, rows at cy 134.7, 191.56 and 253.88. The
            // music toggle is new here: the port had no way to mute the menu track from the settings sheet.
            Toggle(p, "voice", 533.45f, 134.7f, () => Sound.VoiceOn, v => Sound.VoiceOn = v);
            Toggle(p, "street", 310.55f, 134.7f, () => Sound.StreetOn, v => Sound.StreetOn = v);
            Toggle(p, "music", 533.45f, 191.56f, () => Sound.MusicOn, v => Sound.MusicOn = v);
            Toggle(p, "sfx", 310.55f, 191.56f, () => Sound.SoundOn, v => Sound.SoundOn = v);
            Toggle(p, "battery", 533.45f, 253.88f, () => FrameRate.Battery, v => FrameRate.Battery = v);
            // the page's foot row: الوصفات 105.22 x 42.38 on (349.89, 296.89), طريقة اللعب 134.86 x 42.38 on (479.29, 296.89)
            var book = Center(Spr(p, "Web/prefs-book", OPanelItem), 349.89f, 296.89f, 44f);
            AddHit(Layer.Panel, book, () => { Sound.Play("button", ClickVolume); ShowBook(0, fromPause, true); }, null, 3, 4f);
            var help = Center(Spr(p, "Web/prefs-help", OPanelItem), 479.29f, 296.89f, 44f);
            AddHit(Layer.Panel, help, () => { Sound.Play("button", ClickVolume); ShowHelp(fromPause, true); }, null, 3, 4f);
            Pop(p);
        }

        /// <summary>One of the page's own toggle buttons: its bake for the state, and a tap that flips it.</summary>
        void Toggle(Transform p, string key, float cx, float cy, Func<bool> get, Action<bool> set)
        {
            var sprite = Center(Spr(p, "Web/prefs-" + key + (get() ? "-on" : "-off"), OPanelItem), cx, cy, 36.9f);
            AddHit(Layer.Panel, sprite, () =>
            {
                set(!get());
                sprite.sprite = Art("Web/prefs-" + key + (get() ? "-on" : "-off"));
                Sound.Play("button", ClickVolume); Fx.Pop(sprite.transform, .08f);
            }, null, 2);
        }

        void ShowVolumeSettings(bool fromPause)
        {
            var p = OpenPanel(PanelSheet.Prefs);
            FitCenter(Spr(p, "Text/title_volume", OPanelItem), W / 2f, PanelTitleY, 300f);
            var channels = new[] { Sound.Channel.Music, Sound.Channel.Voice, Sound.Channel.Effects, Sound.Channel.Street };
            for (int row = 0; row < channels.Length; row++)
            {
                float y = 128f + row * 42f, left = W / 2f - 160f, width = 220f;
                var channel = channels[row];
                FitCenter(Spr(p, "Text/volume_" + channel.ToString().ToLowerInvariant(), OPanelItem), W / 2f + 126f, y, 105f);
                Block(p, left, y - 3f, width, 6f, Hex(0x876b47), OPanelItem);
                var slider = new VolumeSlider { channel = channel, panel = p, left = left, y = y, width = width, value = Sound.Volume(channel) };
                slider.fill = Block(p, left, y - 3f, 1f, 6f, Hex(0xf4c653), OPanelItem + 1);
                slider.knob = Spr(p, "Text/pip_on", OPanelItem + 2);
                DrawVolume(slider);
                AddHit(Layer.Panel, left - 10f, y - 19f, width + 20f, 38f, () => BeginVolumeDrag(slider), null, 1);
            }
            PanelButton(p, "Text/btn_book_close", W / 2f, 310f, () => ShowAudioSettings(fromPause));
            Pop(p);
        }

        void ShowCloudSettings(bool fromPause)
        {
            var p = OpenPanel(PanelSheet.Prefs);
            FitCenter(Spr(p, "Text/title_cloud", OPanelItem), W / 2f, PanelTitleY, 300f);
            FitCenter(Spr(p, "Text/cloud_note", OPanelItem), W / 2f, 140f, 320f);
            var cloud = Center(Spr(p, CloudSave.Enabled ? "Text/tog_cloud_on" : "Text/tog_cloud_off", OPanelItem), W / 2f, 200f, 42f);
            AddHit(Layer.Panel, cloud, () =>
            {
                CloudSave.Enabled = !CloudSave.Enabled;
                cloud.sprite = Art(CloudSave.Enabled ? "Text/tog_cloud_on" : "Text/tog_cloud_off");
                Sound.Play("button", ClickVolume); Fx.Pop(cloud.transform, .08f);
            });
            PanelButton(p, "Text/btn_book_close", W / 2f, 310f, () => ShowAudioSettings(fromPause));
            Pop(p);
        }

        void ShowHelp(bool fromPause, bool fromSettings = false)
        {
            ClosePanel();
            TakeDownPanel();
            _panel = new GameObject("web help").transform;
            _panel.SetParent(_overlayRoot, false); _panelBody = _panel; _layer = Layer.Panel;
            var p = _panel;
            Backdrop(p);
            // The help capture is a 594 x 390 region at 1.5 px per unit; its paper read 62 to 342 where the page's
            // help sheet (.sheet.how, 542.09 x 290.77) reads 81 to 355, so the frame moves down 19.
            Stretch(Spr(p, "Web/help-sheet", OPanel), 422f, 214f, 594f, 390f);
            AddHit(Layer.Panel, 655f, 27f, 60f, 60f, () =>
            {
                if (fromSettings) ShowSettings(fromPause);
                else if (fromPause) Pause();
                else ShowSettings();
            }, null, 3);
        }

        // ---------------------------------------------------------------- the helping arrow

        float _hintIdle, _arrowT;
        string _coachWaitKey = "";
        internal static bool CoachTimerRuns(bool coaching, string waitKey, string station)
            => !coaching || (!string.IsNullOrEmpty(waitKey) && waitKey == station);

        void BeginCoach()
        {
            _coaching = true;
            _hintIdle = 0f;
            _coachSkip.gameObject.SetActive(true);
            Guide("");
        }

        void EndCoach()
        {
            if (_coaching) RememberLesson();
            _coaching = false;
            _hintIdle = 0f;
            if (_coachSkip != null) _coachSkip.gameObject.SetActive(false);
            if (_hintArrow != null) _hintArrow.gameObject.SetActive(false);
            Guide("");
        }

        /// <summary>
        /// In the first levels, and whenever the player has not tapped for a while, an arrow bobs over the next useful
        /// thing to tap for the oldest waiting order.
        /// </summary>
        void TickHint(float dt)
        {
            _hintIdle += dt;
            var guided = GuideKeys(_level);
            float wait = _level <= 2 ? 0.6f : guided != null || _level <= 6 ? 4f : 9f;
            _hintKey = "";
            Vector2? target = _coaching || _hintIdle > wait ? NextHint() : null;
            string say = Time.time < _guideFlashUntil ? _guideFlash
                : _hintKey == "discard" && target.HasValue ? "discard"
                : _coaching && (target.HasValue || _hintKey == "wait" || _hintKey == "wait_fill") ? _hintKey
                : _hintIdle > wait && guided != null && (guided.Length == 0 || Array.IndexOf(guided, _hintKey) >= 0 || _hintKey == "refill" || _hintKey == "wait_fill")
                  && (target.HasValue || _hintKey == "wait" || _hintKey == "wait_fill") ? _hintKey : "";
            Guide(say);
            if (_hintArrow == null) return;
            _hintArrow.gameObject.SetActive(target.HasValue);
            if (!target.HasValue) return;
            _arrowT += dt * 6f;
            float bob = (1f + Mathf.Sin(_arrowT)) * 2.5f;
            Center(_hintArrow, target.Value.x, target.Value.y - 18f - bob, 30f);
        }

        // ---------------------------------------------------------------- عم إبراهيم talks the player through it

        /// <summary>What the last NextHint pointed at: "bread", "cut", "foul", "serve" ... ("" for nothing).</summary>
        string _hintKey = "";
        SpriteRenderer _guide;
        string _guideShown = "", _guideFlash = "";
        float _guideFlashUntil;

        /// <summary>
        /// Which steps عم إبراهيم says out loud on a level: every step in the first two levels (empty array), then only the
        /// steps for whatever a level brings in for the first time. Null: he stays quiet and the arrow alone helps.
        /// </summary>
        internal static string[] GuideKeys(int level)
        {
            switch (level)
            {
                case 1: case 2: return new string[0];
                case 3: return new[] { "tomato" };
                case 4: case 6: return new[] { "egg", "take", "wait" };
                case 5: return new[] { "fries", "foul", "take", "wait" };
                case 9: return new[] { "taameya", "take", "wait" };
                case 11: return new[] { "tahini" };
                case 14: return new[] { "shatta" };
                case 16: return new[] { "tahini", "shatta" };
                case 19: case 20: case 21: case 22: case 23: case 24:
                    return new[] { "lettuce", "tomato", "tahini", "shatta" };
                case 25: case 28: case 31: case 34: case 37:
                case 40: case 43: case 46: case 49: case 53:
                    return new[] { "feature", "bread", "foul", "egg", "taameya", "tea", "boil_tea", "take", "wait", "pick", "plate" };
                default: return null;
            }
        }

        /// <summary>Shows one line in a speech bubble beside عم إبراهيم (or hides it for ""), springing in when it changes.</summary>
        void Guide(string key)
        {
            if (_guide == null)
            {
                _guide = Spr(_playRoot, "Text/guide_bread", OBubble + 4);
                _guide.gameObject.SetActive(false);
            }
            if (key == _guideShown) return;
            _guideShown = key;
            var art = key == "" ? null : Art("Text/guide_" + key);
            _guide.gameObject.SetActive(art != null);
            if (art == null) return;
            _guide.sprite = art;
            float w = art.bounds.size.x / U;
            Center(_guide, 744f - w / 2f, 168f);
            Fx.Pop(_guide.transform, 0.1f, 0.2f);
        }

        /// <summary>A line that stays up for a moment whatever the hint says (praise after the first plate).</summary>
        void GuideFlash(string key, float seconds)
        {
            _guideFlash = key;
            _guideFlashUntil = Time.time + seconds;
        }

        // Charity and driver lessons demonstrate the second arrival; all other first-visit lessons use the first.
        internal static int LessonTargetArrival(int level) => level == 8 || level == 10 ? 1 : 0;

        /// <summary>Design point (centre x, top y) of the next thing to tap, or null.</summary>
        Vector2? NextHint()
        {
            Vector2 Top(SpriteRenderer sr, float down = 6f)
            {
                var b = sr.bounds;
                return new Vector2(b.center.x / U, H - b.max.y / U + down);
            }
            Vector2 PlateTopPt(PrepPlate pl) => K(pl.x + 48f, PlateTop + 2f);

            _hintKey = ""; _coachWaitKey = "";
            Customer c = null; int i = -1;
            if (_coaching)
            {
                foreach (var guest in _slots)
                {
                    if (guest == null || guest.arrivalId != LessonTargetArrival(_level)) continue;
                    int wanted = WantedIndex(guest, _ => true);
                    if (wanted >= 0) { c = guest; i = wanted; }
                    break;
                }
                if (c == null) return null;
                foreach (var pl in _plates)
                    if (pl.open && pl.matched && pl.content != null && WantedIndex(c, item => item.Same(pl.content)) >= 0)
                    { _hintKey = "serve"; return PlateTopPt(pl); }
            }
            else
            {
                foreach (var pl in _plates) if (pl.open && pl.matched) { _hintKey = "serve"; return PlateTopPt(pl); }
                c = OldestWanting(_ => true, out i);
                if (c == null) return null;
            }
            var want = c.items[i];
            if (want.kind == Kind.Special)
            {
                string recipe = Specials.Base(want.special);
                if (recipe == "tea")
                {
                    if (_heat > 0) { _hintKey = "wait"; _coachWaitKey = "tea"; return null; }
                    _hintKey = _cups > 0 ? "feature" : "boil_tea";
                    return Top(_cups > 0 ? _feature : _kettle, 8f);
                }
                foreach (var pl in _plates)
                {
                    if (!pl.open || !Specials.Accepts(want.special, pl.content)) continue;
                    if (pl != Selected) { _hintKey = "pick"; return PlateTopPt(pl); }
                    _hintKey = "feature"; return Top(_feature, 8f);
                }
                if (recipe == "loaf") { _hintKey = "bread"; return Top(_basket, 10f); }
                if (recipe == "")
                {
                    if (Selected == null) return null;
                    _hintKey = "discard"; return PlateTopPt(Selected);
                }
                // Reuse the existing coach for the base ingredient, then point at the featured dish button.
                want = LevelDef.Code(recipe);
            }
            if (want.kind == Kind.Tea)
            {
                if (_heat > 0) { _hintKey = "wait"; _coachWaitKey = "tea"; return null; }
                _hintKey = _cups > 0 ? "tea" : "boil_tea"; return Top(_kettle, 10f);
            }
            if (want.kind == Kind.Cheese) { _hintKey = "cheese"; return Top(_cheese, 8f); }
            if (want.kind == Kind.Bread) { _hintKey = "bread"; return Top(_basket, 10f); }
            // a plate already on its way to this item
            PrepPlate best = null; int bestProgress = -1;
            for (int offset = 0; offset < _plates.Count; offset++)
            {
                var pl = _plates[(_selected + offset + _plates.Count) % _plates.Count];
                if (!pl.open || pl.content == null) continue;
                int progress = HintProgress(pl.content, want);
                if (progress > bestProgress) { best = pl; bestProgress = progress; }
            }
            if (best == null)
            {
                if (want.kind == Kind.Half)
                {
                    if (EmptyTarget() == null)
                    {
                        if (Selected == null) return null;
                        _hintKey = "discard";
                        return PlateTopPt(Selected);
                    }
                    _hintKey = "bread";
                    return Top(_basket, 10f);
                }
                var sel = Selected;
                if (sel == null || sel.content != null)
                {
                    foreach (var pl in _plates) if (pl.open && pl.content == null) { _hintKey = "plate"; return PlateTopPt(pl); }
                    if (sel == null) return null;
                    _hintKey = "discard";
                    return PlateTopPt(sel);
                }
                return DishSource(want.dish);
            }
            if (best != Selected) { _hintKey = "pick"; return PlateTopPt(best); }
            if (want.kind == Kind.Half)
            {
                int missing = want.fills & ~best.content.fills;
                if ((missing & Fill.Foul) != 0) return SupplyHint(_stations[_foulStation].sr, _beans, _refill, "foul");
                foreach (var ck in new[] { _boil, _taameya, _fries })
                    if ((missing & ck.fill) != 0) return CookerHint(ck);
                var needed = want.top & ~best.content.top;
                if ((needed & Topping.Tomato) != 0) return SupplyHint(_tomato.art, _tomato.left, _tomato.timer, "tomato");
                if ((needed & Topping.Lettuce) != 0) return SupplyHint(_lettuce.art, _lettuce.left, _lettuce.timer, "lettuce");
                if ((needed & Topping.Tahini) != 0) { _hintKey = "tahini"; return Top(_stations[3].sr); }
                if ((needed & Topping.Shatta) != 0) { _hintKey = "shatta"; return Top(_stations[4].sr); }
                return null;
            }
            if (want.dish == DishKind.Foul && want.top != best.content.top)
            {
                _hintKey = want.top == Topping.Tahini ? "tahini" : want.top == Topping.Shatta ? "shatta" : "zeit";
                return Top(_stations[want.top == Topping.Tahini ? 3 : want.top == Topping.Shatta ? 4 : _zeitStation].sr);
            }
            if (want.dish == DishKind.Eggs) return CookerHint(_boil);
            return null;
        }

        internal static string SupplyGuide(int left, float timer, string ingredient)
            => timer > 0f ? "wait_fill" : left <= 0 ? "refill" : ingredient;

        Vector2? SupplyHint(SpriteRenderer station, int left, float timer, string ingredient)
        {
            _hintKey = SupplyGuide(left, timer, ingredient);
            if (_hintKey == "wait_fill") { _coachWaitKey = ingredient; return null; }
            var bounds = station.bounds;
            return new Vector2(bounds.center.x / U, H - bounds.max.y / U + 6f);
        }

        Vector2? CookerHint(Cooker ck)
        {
            Vector2 Top(SpriteRenderer sr) { var b = sr.bounds; return new Vector2(b.center.x / U, H - b.max.y / U + 6f); }
            if (ck.state == CookState.Ready) { _hintKey = "take"; return Top(ck.pot); }
            if (ck.state == CookState.Cooking)
            {
                _hintKey = "wait"; _coachWaitKey = ck == _boil ? "egg" : ck == _taameya ? "falafel" : "fries";
                return null;
            }
            _hintKey = ck == _boil ? "egg" : ck == _taameya ? "taameya" : "fries";
            return Top(ck.pot);
        }

        Vector2? DishSource(DishKind d)
        {
            Vector2 Top(SpriteRenderer sr) { var b = sr.bounds; return new Vector2(b.center.x / U, H - b.max.y / U + 6f); }
            switch (d)
            {
                case DishKind.Foul: return SupplyHint(_stations[_foulStation].sr, _beans, _refill, "foul");
                case DishKind.Taameya: return CookerHint(_taameya);
                case DishKind.Eggs: return CookerHint(_boil);
                case DishKind.Eggplant: _hintKey = "eggplant"; return Top(_stations[0].sr);
                case DishKind.Pickle: _hintKey = "pickle"; return Top(_stations[1].sr);
                case DishKind.Salad: _hintKey = "salad"; return Top(_stations[2].sr);
                default: return null;
            }
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) { EndVolumeDrag(); CloudSave.Push(); }
            if (paused && _mode == Mode.Playing) Pause();
        }

        // ---------------------------------------------------------------- camera and setup

        int _sw, _sh;
        Rect _safe;

        // The design frame is 844x390. On a phone whose screen is a different shape, or whose safe area pushes the
        // frame in, there is room left over around it. These two copies of the street and the ground, blown up to
        // cover the whole screen and dimmed, fill that room, so the picture runs to every edge.
        SpriteRenderer _bleedWall, _bleedGround;
        string _bleedWallArt = "", _bleedGroundArt = "";

        void SetBleed(string wall, string ground)
        {
            if (_bleedWall == null)
            {
                _bleedWall = Spr(_root, wall, OWall - 4);
                _bleedGround = Spr(_root, ground, OWall - 3);
                _bleedWallArt = _bleedGroundArt = "";
            }
            if (_bleedWallArt != wall) { _bleedWall.sprite = Art(wall); _bleedWallArt = wall; }
            if (_bleedGroundArt != ground) { _bleedGround.sprite = Art(ground); _bleedGroundArt = ground; }
            var dim = new Color(0.62f, 0.62f, 0.66f, 1f);
            _bleedWall.color = dim;
            _bleedGround.color = dim;
            LayoutBleed();
        }

        void LayoutBleed()
        {
            if (_bleedWall == null || _cam == null) return;
            float visH = _cam.orthographicSize * 2f;
            float visW = visH * _cam.aspect;
            // blown up just past the point where it covers the screen, around the middle of what the camera sees
            float k = Mathf.Max(visW / (W * U), visH / (H * U)) * 1.06f;
            var mid = _cam.transform.position;
            foreach (var sr in new[] { _bleedWall, _bleedGround })
            {
                if (sr == null || sr.sprite == null) continue;
                sr.transform.localScale = Vector3.one * k;
                var b = sr.sprite.bounds;                       // the pivot is the bottom-left of the design frame
                sr.transform.position = new Vector3(mid.x - b.center.x * k, mid.y - b.center.y * k, 0f);
            }
        }

        void FitCamera()
        {
            if (_cam == null) return;
            if (Screen.width == _sw && Screen.height == _sh && Screen.safeArea == _safe) return;
            _sw = Screen.width; _sh = Screen.height; _safe = Screen.safeArea;
            // The web draws to the whole viewport and lets the phone's camera island and rounded corners sit over
            // the art. Fitting the design into Screen.safeArea instead shrank it and left the black bars down the
            // sides and the black island pill: fit the full screen, centre the design on it, and let the island
            // overlap the picture the way a real game does.
            float aspect = (float)_sw / _sh;
            float size = Mathf.Max(H * U / 2f, W * U / 2f / aspect);
            _cam.orthographicSize = size;
            _cam.transform.position = new Vector3(W * U / 2f, H * U / 2f, -10f);
            LayoutBleed();
        }

        bool _ready;

        void Awake() => Init();

        void Init()
        {
            if (_ready) return;
            _ready = true;
            Diagnostics.Start();
            CloudSave.Changed += () => { if (_mode == Mode.Map && _panel == null && _mapRoot != null && _mapRoot.gameObject.activeSelf) { if (_homeActive) ShowHome(); else ShowMap(); } };
            CloudSave.Start();
            _hood = LevelDef.HoodOf(Save.Unlocked);        // the map opens on the neighbourhood being played
            Extras.TaskCompleted += TaskToast;
            Extras.AchievementReached += AchToast;
            Application.targetFrameRate = 60;
            _cam = Camera.main;
            if (_cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                _cam = go.AddComponent<Camera>();
            }
            _cam.orthographic = true;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            // The gap between the iOS launch screen and the first home frame used to be this near-black, which read
            // as a black splash before the menu. It is the home art's own wood now, so the app opens on a warm screen.
            _cam.backgroundColor = Hex(0xF5AD3D);
            if (Object.FindAnyObjectByType<Light2D>() == null)
            {
                var l = new GameObject("Global Light 2D").AddComponent<Light2D>();
                l.lightType = Light2D.LightType.Global;
                l.intensity = 1f;
                l.color = Color.white;
            }

            _root = new GameObject("Maeda").transform;
            _playRoot = new GameObject("Play").transform; _playRoot.SetParent(_root, false);
            _hudRoot = new GameObject("Hud").transform; _hudRoot.SetParent(_root, false);
            _overlayRoot = new GameObject("Overlay").transform; _overlayRoot.SetParent(_root, false);
            _mapRoot = new GameObject("Map").transform; _mapRoot.SetParent(_root, false);
            // The day has to exist before the kitchen is built: AddStation asks each station's unlock rule, and those
            // rules read _def. That order was wrong, the NullReferenceException came from it, and it aborted Init, which
            // is why the app sat on the boot state with no HUD.
            _def = LevelDef.Get(1);
            BuildKitchen();
            BuildHud();
            ResetKitchen();
            FitCamera();
            ShowHome();
            Debug.Log("[Maeda] boot: home drawn at " + (Time.realtimeSinceStartup - _bootAt).ToString("0.00")
                + " s after runtime init, " + _artLoads + " sprite loads took " + _artLoadMs.ToString("0") + " ms");
            if (Application.isPlaying) StartCoroutine(GaitFigure.WarmUp());
            // screenshot harness: open a day so the frame is the play screen. Wrapped, because if the day fails the
            // frame has to show why rather than silently sitting on the boot state.
            if (AutoPlay)
            {
                int.TryParse(Environment.GetEnvironmentVariable("MAEDA_LEVEL"), out int testLevel);
                try { StartScreenshotLevel(testLevel > 0 ? testLevel : 1); }
                catch (Exception e) { Debug.LogException(e); }
            }
        }

        void StartScreenshotLevel(int level)
        {
            string requested = Environment.GetEnvironmentVariable("MAEDA_VARIANT");
            var variant = requested == "rush" ? PlayVariant.Rush : requested == "endless" ? PlayVariant.Endless : PlayVariant.Story;
            if (Environment.GetEnvironmentVariable("MAEDA_EXPANDED") != "1")
            {
                StartLevel(level, variant);
                if (variant != PlayVariant.Story) Debug.Log("[Maeda] challenge screenshot ready: " + variant);
                StartScreenshotFlow();
                if (Environment.GetEnvironmentVariable("MAEDA_RECIPE") == "1")
                {
                    Fx.Run(dt =>
                    {
                        if (_mode != Mode.Playing) return true;
                        foreach (var customer in _slots)
                        {
                            if (customer == null || customer.leaving || customer.x < customer.targetX - 1f) continue;
                            ShowRecipe(customer);
                            if (_mode == Mode.Paused && !_shiftStarted) Debug.Log("[Maeda] recipe screenshot ready");
                            return false;
                        }
                        return true;
                    });
                }
                return;
            }
            var keys = new List<string> { "maeda.expanded" };
            for (int day = 1; day <= 8; day++) keys.Add("maeda.stars." + day);
            var saved = new Dictionary<string, (bool exists, int value)>();
            foreach (string key in keys) saved[key] = (PlayerPrefs.HasKey(key), PlayerPrefs.GetInt(key, 0));
            try
            {
                PlayerPrefs.SetInt("maeda.expanded", 1);
                for (int day = 1; day <= 8; day++) PlayerPrefs.SetInt("maeda.stars." + day, 3);
                StartLevel(level, variant);
                if (!_expanded || !_reserveBg.gameObject.activeSelf || _plates.FindAll(plate => plate.open).Count != 4)
                    throw new InvalidOperationException("Expanded screenshot did not initialize four plates and the reserve kettle.");
                Debug.Log("[Maeda] expanded screenshot ready: four plates and reserve kettle");
                StartScreenshotFlow();
            }
            finally
            {
                foreach (var pair in saved)
                    if (pair.Value.exists) PlayerPrefs.SetInt(pair.Key, pair.Value.value); else PlayerPrefs.DeleteKey(pair.Key);
                PlayerPrefs.Save();
            }
        }

        void StartScreenshotFlow()
        {
            string flow = Environment.GetEnvironmentVariable("MAEDA_FLOW");
            if (flow != "feature" && flow != "reserve" && flow != "coach" && flow != "book" && flow != "friends" && flow != "help" && flow != "priority" && flow != "weekly" && flow != "weather" && flow != "receipt" && flow != "home" && flow != "journey" && flow != "shop" && flow != "settings" && flow != "lesson" && flow != "finish") return;
            int homePhase = 0, journeyPhase = 0, oldHomeSeen = 0, oldJourneyUnlocked = 0;
            bool hadHomeSeen = false, hadJourneyUnlocked = false;
            string homeSeenKey = null;
            Fx.Run(dt =>
            {
                if (flow == "home" && homePhase == 1)
                {
                    if (_homeActive || (_mode != Mode.Intro && _mode != Mode.Playing)) return true;
                    if (hadHomeSeen) PlayerPrefs.SetInt(homeSeenKey, oldHomeSeen); else PlayerPrefs.DeleteKey(homeSeenKey);
                    ShowHome();
                    Debug.Log("[Maeda] home flow passed");
                    return false;
                }
                if (flow == "journey" && journeyPhase == 1)
                {
                    if (_homeActive || (_mode != Mode.Intro && _mode != Mode.Playing) || _fading) return true;
                    if (hadHomeSeen) PlayerPrefs.SetInt(homeSeenKey, oldHomeSeen); else PlayerPrefs.DeleteKey(homeSeenKey);
                    if (hadJourneyUnlocked) PlayerPrefs.SetInt("maeda.unlocked", oldJourneyUnlocked); else PlayerPrefs.DeleteKey("maeda.unlocked");
                    _mode = Mode.Won;
                    ShowWin(1);
                    var resultPoint = new Vector2(350f * U, (H - 276f) * U);
                    Hit resultMap = null;
                    foreach (var hit in _hits) if (hit.layer == Layer.Panel && hit.active() && hit.rect().Contains(resultPoint)) { resultMap = hit; break; }
                    if (resultMap == null) return false;
                    journeyPhase = 2;
                    resultMap.tap();
                    return true;
                }
                if (flow == "journey" && journeyPhase == 2)
                {
                    if (!_homeActive || _fading) return true;
                    if (_panel != null || _layer != Layer.Map) return false;
                    ShowJourney(false);
                    if (_journeyZoom || _layer != Layer.Panel) return false;
                    Debug.Log("[Maeda] journey flow passed");
                    return false;
                }
                if (flow == "finish")
                {
                    // the cart-design sheet he calls the table popup: open it from home and leave it on screen.
                    // The harness opens a day by itself, so the sheet's own screen has to be reached first.
                    if (_fading) return true;
                    if (_panel != null) { ClosePanel(); return true; }
                    if (!_homeActive)
                    {
                        if (_mode == Mode.Intro || _mode == Mode.Playing) ShowHome();
                        return true;
                    }
                    ShowFinish(Weekly.Finish, true);
                    if (_panel == null || _panel.name != "cart finishes") return false;
                    Debug.Log("[Maeda] finish flow passed");
                    return false;
                }
                if (_mode != Mode.Playing) return true;
                if (flow == "lesson")
                {
                    const string key = "maeda.lesson.1";
                    bool existed = PlayerPrefs.HasKey(key); int old = PlayerPrefs.GetInt(key, 0);
                    try
                    {
                        Hit At(float x, float y)
                        {
                            var point = new Vector2(x * U, (H - y) * U);
                            foreach (var hit in _hits)
                                if (hit.layer == Layer.Panel && hit.active() && hit.rect().Contains(point)) return hit;
                            return null;
                        }
                        PlayerPrefs.DeleteKey(key); StartLevel(1);
                        bool first = _mode == Mode.Intro && _panel != null && _panel.name == "web lesson";
                        var learn = At(350f, 260f); if (learn == null) return false;
                        learn.tap();
                        bool guided = _mode == Mode.Playing && _coaching && _coachSkip.gameObject.activeSelf;
                        EndCoach();
                        bool guidedRemembered = PlayerPrefs.GetInt(key, 0) == 1;
                        PlayerPrefs.DeleteKey(key); StartLevel(1);
                        var skip = At(510f, 260f); if (skip == null) return false;
                        skip.tap();
                        bool remembered = _mode == Mode.Playing && PlayerPrefs.GetInt(key, 0) == 1;
                        StartLevel(1);
                        bool notRepeated = _mode == Mode.Playing && _panel == null;
                        StartLevel(12);
                        bool ordinaryDay = _mode == Mode.Playing && _panel == null;
                        if (first && guided && guidedRemembered && remembered && notRepeated && ordinaryDay)
                            Debug.Log("[Maeda] lesson flow passed");
                    }
                    finally { if (existed) PlayerPrefs.SetInt(key, old); else PlayerPrefs.DeleteKey(key); PlayerPrefs.Save(); }
                    return false;
                }
                if (flow == "settings")
                {
                    var keys = new[] { "maeda.music", "maeda.sound", "maeda.voice", "maeda.street", "maeda.battery", "maeda.vibration" };
                    var saved = new Dictionary<string, (bool exists, int value)>();
                    foreach (string key in keys) saved[key] = (PlayerPrefs.HasKey(key), PlayerPrefs.GetInt(key, 0));
                    bool passed = false;
                    try
                    {
                        bool voiceBefore = Sound.VoiceOn, streetBefore = Sound.StreetOn;
                        Pause();
                        if (_mode != Mode.Paused || _panel == null || _panel.name != "web settings" || Sound.InStreet
                            || (Sound.CurrentMusic != "bayati1" && Sound.CurrentMusic != "bayati2")) return false;
                        Hit At(float x, float y)
                        {
                            var point = new Vector2(x * U, (H - y) * U); Hit best = null;
                            foreach (var hit in _hits)
                                if (hit.layer == Layer.Panel && hit.active() && hit.rect().Contains(point) && (best == null || hit.priority > best.priority)) best = hit;
                            return best;
                        }
                        var voice = At(530f, 95f);
                        if (voice == null) return false;
                        voice.tap(); if (Sound.VoiceOn == voiceBefore) return false;
                        voice.tap(); if (Sound.VoiceOn != voiceBefore) return false;
                        var street = At(320f, 95f);
                        if (street == null) return false;
                        street.tap(); if (Sound.StreetOn == streetBefore) return false;
                        street.tap(); if (Sound.StreetOn != streetBefore) return false;
                        var sliderHit = At(500f, 123f);
                        if (sliderHit == null || sliderHit.priority != 3) return false;
                        var settingsPanel = _panel; var book = At(360f, 315f);
                        if (book == null) return false;
                        book.tap(); if (_panel == settingsPanel) return false;
                        var back = At(695f, 76f);
                        if (back == null) return false;
                        back.tap(); if (_panel == null || _panel.name != "web settings") return false;
                        settingsPanel = _panel; var help = At(525f, 315f);
                        if (help == null) return false;
                        help.tap(); if (_panel == settingsPanel) return false;
                        back = At(684f, 55f);
                        if (back == null) return false;
                        back.tap(); if (_panel == null || _panel.name != "web settings") return false;
                        var resume = At(640f, 315f);
                        if (resume == null) return false;
                        resume.tap();
                        if (_mode != Mode.Playing || _layer != Layer.Play || !Sound.InStreet) return false;
                        ShowHome(); ShowSettings();
                        var close = At(672f, 57f);
                        if (close == null) return false;
                        close.tap();
                        passed = _panel == null && _mode == Mode.Map && _homeActive;
                    }
                    finally
                    {
                        foreach (var pair in saved)
                            if (pair.Value.exists) PlayerPrefs.SetInt(pair.Key, pair.Value.value); else PlayerPrefs.DeleteKey(pair.Key);
                        PlayerPrefs.Save();
                    }
                    if (passed) { ShowHome(); ShowSettings(); Debug.Log("[Maeda] settings flow passed"); }
                    return false;
                }
                if (flow == "shop")
                {
                    var keys = new List<string> { "maeda.coins", "maeda.unlocked",
                        "maeda.up_boil", "maeda.up_boil.target", "maeda.up_eggplate", "maeda.up_eggplate.target" };
                    keys.Add("maeda.expanded");
                    for (int day = 1; day <= LevelDef.Total; day++) keys.Add("maeda.stars." + day);
                    foreach (var upgrade in Upgrades.All)
                    {
                        keys.Add("maeda." + upgrade.key); keys.Add("maeda." + upgrade.key + ".target");
                        keys.Add("maeda." + upgrade.key + ".until");
                    }
                    var saved = new Dictionary<string, (bool exists, int value)>();
                    foreach (string key in keys) saved[key] = (PlayerPrefs.HasKey(key), PlayerPrefs.GetInt(key, 0));
                    bool hadStamp = PlayerPrefs.HasKey("maeda.cloud.stamp");
                    string oldStamp = PlayerPrefs.GetString("maeda.cloud.stamp", "");
                    int oldPage = _shopPage; float oldPurchase = _lastShopPurchase; bool oldFromHome = _marketFromHome;
                    bool passed = false;
                    try
                    {
                        PlayerPrefs.SetInt("maeda.unlocked", 1); PlayerPrefs.SetInt("maeda.coins", 1000);
                        PlayerPrefs.SetInt("maeda.expanded", 0);
                        for (int day = 1; day <= LevelDef.Total; day++) PlayerPrefs.SetInt("maeda.stars." + day, 0);
                        PlayerPrefs.SetInt("maeda.up_egg", 0); PlayerPrefs.SetInt("maeda.up_egg.target", 0); PlayerPrefs.SetInt("maeda.up_egg.until", 0);
                        PlayerPrefs.SetInt("maeda.up_fpan", 0); PlayerPrefs.SetInt("maeda.up_fpan.target", 0); PlayerPrefs.SetInt("maeda.up_fpan.until", 0);
                        PlayerPrefs.SetInt("maeda.up_boil", 0); PlayerPrefs.SetInt("maeda.up_boil.target", 0);
                        PlayerPrefs.SetInt("maeda.up_eggplate", 0); PlayerPrefs.SetInt("maeda.up_eggplate.target", 0);
                        _marketFromHome = true; _shopPage = 0; _lastShopPurchase = -10f; ShowShop();
                        Hit At(float x, float y)
                        {
                            var point = new Vector2(x * U, (H - y) * U); Hit best = null;
                            foreach (var hit in _hits)
                                if (hit.layer == Layer.Panel && hit.active() && hit.rect().Contains(point) && (best == null || hit.priority > best.priority)) best = hit;
                            return best;
                        }
                        var otherTab = At(420f, 132f);
                        if (otherTab == null) return false;
                        otherTab.tap();
                        if (_shopPage != 1) return false;
                        var egg = Array.Find(Upgrades.All, item => item.key == "up_egg");
                        var buy = At(587f, 299f);
                        if (buy == null || egg == null) return false;
                        buy.tap();
                        if (Upgrades.Level("up_egg") != 1 || Save.Coins != 935) return false;
                        _lastShopPurchase = -10f; buy = At(587f, 299f);
                        if (buy == null) return false;
                        buy.tap();
                        if (!Upgrades.Pending(egg) || Save.Coins != 775) return false;
                        var shopPanel = _panel; var rush = At(587f, 299f);
                        if (rush == null) return false;
                        rush.tap();
                        if (_panel == shopPanel) return false;
                        var wait = At(338f, 248f);
                        if (wait == null) return false;
                        wait.tap();
                        if (_panel == null || !Upgrades.Pending(egg)) return false;
                        rush = At(587f, 299f);
                        if (rush == null) return false;
                        rush.tap();
                        var confirmSkip = At(475f, 248f);
                        if (confirmSkip == null) return false;
                        confirmSkip.tap();
                        if (Upgrades.Pending(egg) || Upgrades.Level("up_egg") != 2 || Save.Coins != 767) return false;
                        var firstTab = At(560f, 132f);
                        if (firstTab == null) return false;
                        firstTab.tap();
                        if (_shopPage != 0) return false;
                        PlayerPrefs.SetInt("maeda.coins", 0); _lastShopPurchase = -10f;
                        var fries = At(587f, 299f);
                        if (fries == null) return false;
                        fries.tap();
                        if (_shopHint == null || Save.Coins != 0) return false;
                        var expansion = At(278f, 132f); shopPanel = _panel;
                        if (expansion == null) return false;
                        expansion.tap();
                        if (_panel == shopPanel || Save.CanExpand) return false;
                        var expansionClose = At(690f, 85f);
                        if (expansionClose == null) return false;
                        expansionClose.tap();
                        for (int day = 1; day <= 8; day++) PlayerPrefs.SetInt("maeda.stars." + day, 3);
                        expansion = At(278f, 132f);
                        if (expansion == null) return false;
                        expansion.tap();
                        var toggle = At(422f, 280f);
                        if (toggle == null || !Save.CanExpand) return false;
                        toggle.tap();
                        if (!Save.Expanded) return false;
                        toggle = At(422f, 280f);
                        if (toggle == null) return false;
                        toggle.tap();
                        if (Save.Expanded) return false;
                        expansionClose = At(690f, 85f);
                        if (expansionClose == null) return false;
                        expansionClose.tap();
                        var close = At(685f, 45f);
                        if (close == null) return false;
                        close.tap();
                        passed = _panel == null && _layer == Layer.Map && _homeActive;
                    }
                    finally
                    {
                        foreach (var pair in saved)
                            if (pair.Value.exists) PlayerPrefs.SetInt(pair.Key, pair.Value.value); else PlayerPrefs.DeleteKey(pair.Key);
                        if (hadStamp) PlayerPrefs.SetString("maeda.cloud.stamp", oldStamp); else PlayerPrefs.DeleteKey("maeda.cloud.stamp");
                        PlayerPrefs.Save(); _shopPage = oldPage; _lastShopPurchase = oldPurchase; _marketFromHome = oldFromHome;
                    }
                    if (passed)
                    {
                        _marketFromHome = true; _shopPage = 0; ShowShop();
                        Debug.Log("[Maeda] shop flow passed");
                    }
                    return false;
                }
                if (flow == "journey")
                {
                    hadJourneyUnlocked = PlayerPrefs.HasKey("maeda.unlocked");
                    oldJourneyUnlocked = PlayerPrefs.GetInt("maeda.unlocked", 1);
                    PlayerPrefs.SetInt("maeda.unlocked", 1);
                    ShowHome();
                    var homePoint = new Vector2(427f * U, (H - 300f) * U);
                    Hit levels = null;
                    foreach (var hit in _hits) if (hit.layer == Layer.Map && hit.active() && hit.rect().Contains(homePoint)) { levels = hit; break; }
                    if (levels == null) return false;
                    levels.tap();
                    if (_panel == null || _journeyZoom) return false;
                    var hoodPoint = new Vector2(153f * U, (H - 232f) * U);
                    Hit hood = null;
                    foreach (var hit in _hits) if (hit.layer == Layer.Panel && hit.active() && hit.rect().Contains(hoodPoint)) { hood = hit; break; }
                    if (hood == null) return false;
                    hood.tap();
                    if (!_journeyZoom || _journeyHood != 0) return false;
                    var lockedPoint = new Vector2(238f * U, (H - 185f) * U);
                    Hit locked = null;
                    foreach (var hit in _hits) if (hit.layer == Layer.Panel && hit.active() && hit.rect().Contains(lockedPoint)) { locked = hit; break; }
                    if (locked == null) return false;
                    locked.tap();
                    if (_journeyLockNote == null || !_journeyZoom) return false;
                    var backPoint = new Vector2(156f * U, (H - 122f) * U);
                    Hit back = null;
                    foreach (var hit in _hits) if (hit.layer == Layer.Panel && hit.active() && hit.rect().Contains(backPoint) && (back == null || hit.priority > back.priority)) back = hit;
                    if (back == null) return false;
                    back.tap();
                    if (_journeyZoom) return false;
                    ShowJourney(true);
                    var dayPoint = new Vector2(159.2f * U, (H - 255f) * U);
                    Hit day = null;
                    foreach (var hit in _hits) if (hit.layer == Layer.Panel && hit.active() && hit.rect().Contains(dayPoint)) { day = hit; break; }
                    if (day == null) return false;
                    homeSeenKey = "maeda.hood.seen.0";
                    hadHomeSeen = PlayerPrefs.HasKey(homeSeenKey); oldHomeSeen = PlayerPrefs.GetInt(homeSeenKey, 0);
                    PlayerPrefs.SetInt(homeSeenKey, 1);
                    journeyPhase = 1;
                    day.tap();
                    return true;
                }
                if (flow == "home")
                {
                    ShowHome();
                    var points = new[] { new Vector2(580f, 300f), new Vector2(427f, 300f), new Vector2(730f, 300f),
                        new Vector2(422f, 28f), new Vector2(750f, 28f), new Vector2(71f, 37f) };
                    Hit playHit = null;
                    foreach (var point in points)
                    {
                        var world = new Vector2(point.x * U, (H - point.y) * U);
                        Hit match = null;
                        foreach (var hit in _hits) if (hit.layer == Layer.Map && hit.active() && hit.rect().Contains(world)) { match = hit; break; }
                        if (match == null) return false;
                        if (playHit == null) playHit = match;
                    }
                    homeSeenKey = "maeda.hood.seen." + LevelDef.HoodOf(Save.Unlocked);
                    hadHomeSeen = PlayerPrefs.HasKey(homeSeenKey); oldHomeSeen = PlayerPrefs.GetInt(homeSeenKey, 0);
                    PlayerPrefs.SetInt(homeSeenKey, 1);
                    homePhase = 1;
                    playHit.tap();
                    return true;
                }
                if (flow == "receipt")
                {
                    _mode = Mode.Lost; _lastBurnFill = Fill.Fries;
                    bool giftWaiting = Array.Exists(_slots, customer => customer != null && customer.gift);
                    ShowLose();
                    string expectedTip = "Text/result_tip_" + (giftWaiting ? "gift" : "burn_fries");
                    bool adviceShown = _panel != null && Array.Exists(_panel.GetComponentsInChildren<SpriteRenderer>(),
                        sprite => sprite.sprite == Art(expectedTip));
                    ClosePanel(); _lastBurnFill = 0;
                    int savedLevel = _level; _level = 24; _mode = Mode.Won;
                    ShowWin(2);
                    bool correctHood = _panel != null && Array.Exists(_panel.GetComponentsInChildren<SpriteRenderer>(),
                        sprite => sprite.sprite == Art("Text/hood_unlocked_3"));
                    ClosePanel(); _level = savedLevel;
                    _mode = Mode.Won;
                    _fed = 2; _coins = 23; _tips = 5; _serviceTime = 17f; _wasted = 1; _perfect = 1;
                    _sales.Clear(); RecordSale(LevelDef.Code("falafelAH"));
                    ShowWin(2);
                    var result = _panel;
                    bool successAdvice = result != null && result.name == "web result"
                        && Array.Exists(result.GetComponentsInChildren<SpriteRenderer>(), sprite => sprite.sprite == Art("Text/result_tip_serve_all"))
                        && Array.Exists(result.GetComponentsInChildren<SpriteRenderer>(), sprite => sprite.sprite == Art("Web/result-good"));
                    ShowReceipt();
                    bool opened = result != null && !result.gameObject.activeSelf && _panel != result && _panel.name == "web receipt";
                    bool layered = false;
                    foreach (var sprite in _panel.GetComponentsInChildren<SpriteRenderer>())
                        if (sprite.sprite == Art("Sandwich/plate_falafelAH")) layered = true;
                    Hit back = null;
                    var point = new Vector2(690f * U, (H - 76f) * U);
                    foreach (var hit in _hits) if (hit.layer == Layer.Panel && hit.active() && hit.rect().Contains(point)) back = hit;
                    back?.tap();
                    bool restored = _panel == result && result != null && result.gameObject.activeSelf;
                    ShowReceipt();
                    if (adviceShown && correctHood && successAdvice && opened && restored && layered && _panel != result)
                        Debug.Log("[Maeda] receipt flow passed");
                    return false;
                }
                if (flow == "weather")
                {
                    StreetWeather.Set(8, 0);
                    var rainStart = StreetWeather.Probe;
                    StreetWeather.Advance(.5f);
                    bool rain = StreetWeather.CurrentKind == "rain" && StreetWeather.Visible && StreetWeather.Probe != rainStart;
                    StreetWeather.Set(4, 2);
                    var leafStart = StreetWeather.Probe;
                    StreetWeather.Advance(1f);
                    bool spring = StreetWeather.CurrentKind == "spring" && StreetWeather.Visible && StreetWeather.Probe != leafStart;
                    StreetWeather.Set(8, 0);
                    if (rain && spring && StreetWeather.CurrentKind == "rain") Debug.Log("[Maeda] weather flow passed");
                    return false;
                }
                if (flow == "weekly")
                {
                    // the customer atlases warm up over several frames after boot; this flow needs them ready
                    if (!GaitFigure.Warmed) return true;
                    int previous = Weekly.Finish;
                    bool applied = Weekly.Wear(1);
                    ResetKitchen();
                    bool artwork = _cartBand != null && _cartBand.sprite == Art("Web/cart-finish-1")
                        && _cartFringe != null && _cartFringe.gameObject.activeSelf && _cartFringe.sprite == Art("Web/cart-fringe-1")
                        && !_cartLampLeft.gameObject.activeSelf && !_cartLampRight.gameObject.activeSelf;
                    bool hadFirst = PlayerPrefs.HasKey("maeda.stars.1"), hadSecond = PlayerPrefs.HasKey("maeda.stars.2");
                    int first = PlayerPrefs.GetInt("maeda.stars.1", 0), second = PlayerPrefs.GetInt("maeda.stars.2", 0);
                    PlayerPrefs.SetInt("maeda.stars.1", 3); PlayerPrefs.SetInt("maeda.stars.2", 3);
                    bool upgraded = Weekly.Wear(2);
                    ResetKitchen();
                    bool lamps = upgraded && _cartFringe.sprite == Art("Web/cart-fringe-2")
                        && _cartLampLeft.gameObject.activeSelf && _cartLampRight.gameObject.activeSelf;
                    if (hadFirst) PlayerPrefs.SetInt("maeda.stars.1", first); else PlayerPrefs.DeleteKey("maeda.stars.1");
                    if (hadSecond) PlayerPrefs.SetInt("maeda.stars.2", second); else PlayerPrefs.DeleteKey("maeda.stars.2");
                    Weekly.Wear(previous);
                    ResetKitchen();
                    ShowMap();
                    ShowWeekly();
                    bool weeklyOpen = _panel != null && _layer == Layer.Panel;
                    ShowFinish(1);
                    var finishPoint = new Vector2((349.2f + 72.8f) * U, (H - (223.27f + 17f)) * U);
                    Hit finishChoice = null;
                    foreach (var hit in _hits)
                        if (hit.layer == Layer.Panel && hit.active() && hit.rect().Contains(finishPoint)) { finishChoice = hit; break; }
                    bool designGrid = finishChoice != null && _panel != null && _layer == Layer.Panel;
                    if (designGrid)
                    {
                        finishChoice.tap();
                        bool selectedArt = false;
                        foreach (Transform child in _panel)
                            if (child.name == "Web/decorate-button-4-selected-locked" || child.name == "Web/decorate-button-4-selected") selectedArt = true;
                        designGrid = selectedArt;
                    }
                    Debug.Log("[Maeda] weekly flow: applied=" + applied + " artwork=" + artwork + " lamps=" + lamps
                        + " weeklyOpen=" + weeklyOpen + " designGrid=" + designGrid + " gaitWarm=" + GaitFigure.Warmed);
                    if (applied && artwork && lamps && weeklyOpen && designGrid && GaitFigure.Warmed)
                        Debug.Log("[Maeda] weekly flow passed");
                    return false;
                }
                if (flow == "priority")
                {
                    if (_slots[0] == null || _slots[1] == null || _slots[2] == null) return true;
                    var first = _slots[0]; var other = _slots[1]; var gift = _slots[2];
                    foreach (var guest in new[] { first, other, gift })
                    {
                        guest.x = guest.targetX;
                        guest.items = new List<Item> { Item.Half(Fill.Foul) };
                        guest.served = new bool[1];
                        guest.gift = false;
                        guest.patienceMax = 20f;
                    }
                    first.patience = 10f; other.patience = 1f;
                    gift.gift = true; gift.patience = gift.patienceMax = 0f;
                    bool voicePreference = Sound.VoiceOn, voiceOwnership;
                    try
                    {
                        Sound.VoiceOn = true; StopSpeech();
                        bool startedVoice = Sound.Voice(first.voice, "order", first) > 0f && Sound.CustomerVoiceActive(first);
                        Sound.FinishCustomerVoice(other);
                        bool otherPreserved = Sound.CustomerVoiceActive(first);
                        Sound.FinishCustomerVoice(first);
                        bool ownStopped = !Sound.CustomerVoiceActive(first) && !Sound.VoiceActive;
                        Sound.Uncle("hader");
                        bool uncleStarted = Sound.VoiceActive;
                        Sound.FinishCustomerVoice(first);
                        voiceOwnership = startedVoice && otherPreserved && ownStopped && uncleStarted && Sound.VoiceActive;
                    }
                    finally { StopSpeech(); Sound.VoiceOn = voicePreference; }
                    first.talkUntil = Time.time + 10f;
                    Pause();
                    bool pauseSilencedSpeech = first.talkUntil == 0f;
                    Hit resumePause = null; var pausePoint = new Vector2(640f * U, (H - 315f) * U);
                    foreach (var hit in _hits)
                        if (hit.layer == Layer.Panel && hit.active() && hit.rect().Contains(pausePoint)) resumePause = hit;
                    resumePause?.tap();
                    bool pauseResumed = _mode == Mode.Playing && _panel == null;
                    first.talkUntil = Time.time + 10f;
                    ShowRecipe(first);
                    bool recipeOpened = first.talkUntil == 0f && _mode == Mode.Paused && _panel != null && _panel.name == "web order help";
                    Hit resumeRecipe = null; var resumePoint = new Vector2(422f * U, (H - 249f) * U);
                    foreach (var hit in _hits)
                        if (hit.layer == Layer.Panel && hit.active() && hit.rect().Contains(resumePoint)) resumeRecipe = hit;
                    resumeRecipe?.tap();
                    bool recipeClosed = _mode == Mode.Playing && _panel == null;
                    first.items = new List<Item> { Item.Half(Fill.Foul), Item.Teas(1) }; first.served = new bool[2];
                    ShowRecipe(first);
                    bool twoItems = _panel != null && Array.Exists(_panel.GetComponentsInChildren<SpriteRenderer>(),
                        sprite => sprite.sprite == Art("Web/order-help-2"));
                    resumeRecipe = null; resumePoint = new Vector2(682f * U, (H - 60f) * U);
                    foreach (var hit in _hits)
                        if (hit.layer == Layer.Panel && hit.active() && hit.rect().Contains(resumePoint)) resumeRecipe = hit;
                    resumeRecipe?.tap();
                    bool twoClosed = _mode == Mode.Playing && _panel == null;
                    first.items = new List<Item> { Item.Half(Fill.Foul) }; first.served = new bool[1];
                    ShowRecipe(gift);
                    bool giftGuide = _panel != null && Array.Exists(_panel.GetComponentsInChildren<SpriteRenderer>(),
                        sprite => sprite.sprite == Art("Web/order-help-gift-1"));
                    resumeRecipe = null; resumePoint = new Vector2(422f * U, (H - 249f) * U);
                    foreach (var hit in _hits)
                        if (hit.layer == Layer.Panel && hit.active() && hit.rect().Contains(resumePoint)) resumeRecipe = hit;
                    resumeRecipe?.tap();
                    bool giftClosed = _mode == Mode.Playing && _panel == null;
                    _selected = 0;
                    Selected.content = Item.Half(Fill.Foul);
                    RefreshKitchen();
                    TapPlate(0);
                    bool selectedOnly = Selected.content != null && !first.leaving && !other.leaving && !gift.leaving;
                    TapCustomer(first);
                    bool specific = first.leaving && !other.leaving && !gift.leaving;
                    Selected.content = Item.Half(Fill.Foul);
                    RefreshKitchen();
                    ServePlate(_selected);
                    bool autoServed = gift.leaving;
                    if (voiceOwnership && pauseSilencedSpeech && pauseResumed && recipeOpened && recipeClosed && twoItems && twoClosed && giftGuide && giftClosed
                        && selectedOnly && specific && autoServed && !other.leaving)
                        Debug.Log("[Maeda] priority flow passed");
                    return false;
                }
                if (flow == "help")
                {
                    var oldPosition = _cook.transform.localPosition;
                    var oldRotation = _cook.transform.localRotation;
                    var oldScale = _cook.transform.localScale;
                    _cook.transform.localPosition += new Vector3(.03f, .02f, 0f);
                    _cook.transform.localRotation = Quaternion.Euler(0f, 0f, 4f);
                    _cook.transform.localScale *= 1.02f;
                    LateUpdate();
                    bool ladleAligned = _ladleFront != null && _ladleFront.transform.localPosition == _cook.transform.localPosition
                        && _ladleFront.transform.localRotation == _cook.transform.localRotation
                        && _ladleFront.transform.localScale == _cook.transform.localScale;
                    _cook.transform.localPosition = oldPosition; _cook.transform.localRotation = oldRotation; _cook.transform.localScale = oldScale;
                    LateUpdate();
                    Pause();
                    ShowBook(0, true);
                    bool bookPaused = _mode == Mode.Paused && _panel != null && _layer == Layer.Panel;
                    ShowSettings(true);
                    ShowAudioSettings(true);
                    ShowVolumeSettings(true);
                    bool volumePaused = _mode == Mode.Paused && _panel != null;
                    ShowCloudSettings(true);
                    bool settingsPaused = _mode == Mode.Paused && _panel != null;
                    _shiftStarted = true;
                    float beforeLeave = _timeLeft;
                    RequestLeave(true);
                    bool confirmation = _mode == Mode.Paused && _panel != null && Mathf.Approximately(beforeLeave, _timeLeft);
                    ShowHelp(true);
                    if (ladleAligned && bookPaused && volumePaused && settingsPaused && confirmation && _mode == Mode.Paused && _panel != null && _layer == Layer.Panel)
                        Debug.Log("[Maeda] help flow passed");
                    return false;
                }
                if (flow == "friends")
                {
                    ShowMap();
                    ShowFriends(0);
                    bool first = _panel != null && _layer == Layer.Panel && _hits.FindIndex(h => h.layer == Layer.Panel) >= 0;
                    ShowFriends(1);
                    if (first && _panel != null && _layer == Layer.Panel && _hits.FindIndex(h => h.layer == Layer.Panel) >= 0) Debug.Log("[Maeda] friends flow passed");
                    return false;
                }
                if (flow == "book")
                {
                    ShowMap();
                    ShowBook(0);
                    bool first = _panel != null && _panel.name == "web book" && _layer == Layer.Panel;
                    Hit BookHit(float x, float y)
                    {
                        var point = new Vector2(x * U, (H - y) * U); Hit best = null;
                        foreach (var hit in _hits)
                            if (hit.layer == Layer.Panel && hit.active() && hit.rect().Contains(point) && (best == null || hit.priority > best.priority)) best = hit;
                        return best;
                    }
                    var panel = _panel; var next = BookHit(505f, 280f);
                    if (next == null) return false;
                    next.tap(); bool paged = _panel != panel && _panel.name == "web book";
                    var close = BookHit(695f, 76f);
                    if (close == null) return false;
                    close.tap();
                    if (first && paged && _panel == null && _layer == Layer.Map)
                    {
                        ShowBook(0); // Leave the validated book open for the simulator screenshot.
                        Debug.Log("[Maeda] book flow passed");
                    }
                    return false;
                }
                if (flow == "coach")
                {
                    if (_slots[0] == null) return true;
                    foreach (var guest in _slots)
                        if (guest != null) for (int i = 0; i < guest.served.Length; i++) guest.served[i] = true;
                    var student = _slots[0]; student.x = student.targetX; student.gift = false; student.patience = .1f;
                    foreach (var guest in _slots) if (guest != null) guest.arrivalId = guest == student ? 0 : 2;
                    student.items = new List<Item> { Item.Teas(1) }; student.served = new bool[1];
                    _cups = 0; _heat = 3f; _fries.state = CookState.Cooking; _fries.t = 0f;
                    BeginCoach();
                    _shiftStarted = true;
                    float timeBefore = _timeLeft;
                    Step(.25f);
                    bool frozen = Mathf.Approximately(timeBefore, _timeLeft);
                    bool isolatedTimer = _heat < 3f && Mathf.Approximately(_fries.t, 0f);
                    var refillPoint = SupplyHint(_stations[_foulStation].sr, 0, 0f, "foul");
                    bool refillHint = refillPoint.HasValue && _hintKey == "refill";
                    var waitingPoint = SupplyHint(_stations[_foulStation].sr, 0, 1f, "foul");
                    bool waitingHint = !waitingPoint.HasValue && _hintKey == "wait_fill";
                    for (int i = 0; i < _plates.Count; i++) _plates[i].content = null;
                    _selected = 0; _plates[0].content = Item.Half(Fill.Foul);
                    TapBasket();
                    bool breadSelection = _selected == 1 && _plates[1].content != null && _plates[1].content.fills == 0
                        && _plates[2].content != null && _plates[2].content.fills == 0;
                    _selected = 0; _fries.state = CookState.Ready; _fries.inPot = 2;
                    TapCooker(_fries);
                    bool rejectedMix = _plates[0].content.fills == Fill.Foul && _fries.inPot == 2;
                    student.items = new List<Item> { Item.Half(Fill.Foul | Fill.Fries) }; student.served = new bool[1];
                    TapCooker(_fries);
                    bool acceptedMix = _plates[0].content.fills == (Fill.Foul | Fill.Fries) && _fries.inPot == 1;
                    _plates[0].content = Item.Half(Fill.Foul); _boil.state = CookState.Ready; _boil.inPot = 2;
                    TapCooker(_boil);
                    bool rejectedEgg = _plates[0].content.fills == Fill.Foul && _boil.inPot == 2;
                    student.items = new List<Item> { Item.Half(Fill.Foul | Fill.Egg) }; student.served = new bool[1];
                    TapCooker(_boil);
                    bool acceptedEgg = _plates[0].content.fills == (Fill.Foul | Fill.Egg) && _boil.inPot == 1;
                    _plates[0].content = Item.MakeDish(DishKind.Foul);
                    PutTopping(Topping.Tahini); PutTopping(Topping.Shatta);
                    bool bowlUnchanged = _plates[0].content.kind == Kind.Dish && _plates[0].content.top == Topping.None;
                    student.items = new List<Item> { LevelDef.Code("foulL") }; student.served = new bool[1];
                    _plates[1].content = Item.Half(Fill.Foul); RefreshKitchen();
                    // Ahmed's rule, not the web's suggestion: a tap on the greens puts them on the selected plate
                    // when it can take them, and otherwise moves the selection to the next plate that can and does
                    // not already carry them, and puts them there. Plate 0 holds a foul bowl and cannot be dressed,
                    // plate 1 holds a foul sandwich with no greens, so the tap lands on plate 1 and selects it.
                    int lettuceBefore = _lettuce.left;
                    TapTray(_lettuce);
                    bool movedToNextPlate = _selected == 1 && _lettuce.left == lettuceBefore - 1
                        && (_plates[1].content.top & Topping.Lettuce) != 0;
                    EndCoach();
                    Step(.25f);
                    if (frozen && isolatedTimer && refillHint && waitingHint && breadSelection && rejectedMix && acceptedMix
                        && rejectedEgg && acceptedEgg && bowlUnchanged && movedToNextPlate && _timeLeft < timeBefore && !_coaching)
                        Debug.Log("[Maeda] coach flow passed");
                    return false;
                }
                if (flow == "reserve")
                {
                    if (!_expanded || !_reserve.Start(Upgrades.TeaTime)) return false;
                    _cups = 1;
                    _reserve.Tick(Upgrades.TeaTime);
                    RefreshSupplies();
                    if (!_reserve.Full || _cups != 1) return false;
                    _cups = 0;
                    RefreshSupplies();
                    if (_cups == Upgrades.TeaBatch && !_reserve.Full) Debug.Log("[Maeda] reserve flow passed");
                    return false;
                }
                Customer featured = null;
                foreach (var customer in _slots)
                    if (customer != null && !customer.leaving && customer.x >= customer.targetX - 1f
                        && customer.items.Count > 0 && customer.items[0].kind == Kind.Special) { featured = customer; break; }
                if (featured == null) return true;
                _shiftStarted = true;
                _selected = 0;
                TapBasket();
                if (Selected?.content == null || Selected.content.fills != 0) return false;
                TapFeature();
                if (Selected?.content == null || Selected.content.kind != Kind.Special) return false;
                int before = _fed, coinsBefore = _coins;
                featured.patience = featured.patienceMax;
                _streak = 0; _lastServe = -99f;
                int expected = ShiftEconomy.Payout(featured.items[0].Price(), 1f, true, featured.gaitId == 11, 1);
                TapCustomer(featured);
                bool correctPayout = _fed == before + 1 && _coins - coinsBefore == expected;
                int walletBefore = Save.Coins, shiftEarned = _coins - _bankedCoins;
                BankCoins();
                int walletAfter = Save.Coins;
                BankCoins();
                bool creditedOnce = walletAfter == walletBefore + shiftEarned && Save.Coins == walletAfter;
                Save.Coins = walletBefore;
                _bankedCoins = 0;
                if (correctPayout && creditedOnce) Debug.Log("[Maeda] feature flow passed");
                return false;
            });
        }

        /// <summary>
        /// For the editor's screenshot check (Maeda.EditorTools.Shots): builds one screen without entering play
        /// mode. 0 = map, 1 = a busy moment of play, 2 = the level's start card, 3 = the win card.
        /// </summary>
        public void DebugSetup(int level, int screen)
        {
            Init();
            _cam.orthographicSize = H * U / 2f;
            _cam.transform.position = new Vector3(W * U / 2f, H * U / 2f, -10f);
            _giftShown = true;          // screenshots stay clean; screens 9 and 10 show the panels on purpose
            if (screen == 0) return;
            Action restore = null;
            if (screen == 11 || screen == 12)
            {
                // looks: some bought, the Eid outfit worn and every decoration on (11 the market tab, 12 in play)
                var keys = new List<string> { "maeda.look.outfit", "maeda.coins" };
                foreach (var l in Extras.Outfits) keys.Add("maeda.look.own." + l.id);
                foreach (var d in Extras.Decos) { keys.Add("maeda.look.own." + d.id); keys.Add("maeda.look.on." + d.id); }
                var old = new Dictionary<string, int>();
                foreach (var k in keys) old[k] = PlayerPrefs.GetInt(k, 0);
                Save.Coins = 260;
                PlayerPrefs.SetInt("maeda.look.own.red", 1); PlayerPrefs.SetInt("maeda.look.own.eid", 1); PlayerPrefs.SetInt("maeda.look.outfit", 4);
                foreach (var d in Extras.Decos) { bool on = screen == 12 || d.id != "flag"; PlayerPrefs.SetInt("maeda.look.own." + d.id, on ? 1 : 0); PlayerPrefs.SetInt("maeda.look.on." + d.id, on && d.id != "flowers" || screen == 12 ? 1 : 0); }
                if (screen == 11)
                {
                    ShowLooks();
                    foreach (var kv in old) PlayerPrefs.SetInt(kv.Key, kv.Value);
                    return;
                }
                restore = () => { foreach (var kv in old) PlayerPrefs.SetInt(kv.Key, kv.Value); };
                screen = 1;             // the normal play shot, dressed up
            }
            if (screen == 13)
            {
                // the map on السيدة زينب, a few levels in
                int u = PlayerPrefs.GetInt("maeda.unlocked", 1);
                PlayerPrefs.SetInt("maeda.unlocked", 29);
                _hood = 1;
                ShowMap();
                PlayerPrefs.SetInt("maeda.unlocked", u);
                return;
            }
            if (screen == 9) { ShowGift(); return; }
            if (screen == 10) { ShowTasks(); return; }
            if (screen == 15) { Entrance(LevelDef.HoodOf(level), () => { }, true); return; }
            if (screen == 14)
            {
                int sv = PlayerPrefs.GetInt("maeda.life.serve", 0), cb = PlayerPrefs.GetInt("maeda.life.combo", 0);
                PlayerPrefs.SetInt("maeda.life.serve", 64); PlayerPrefs.SetInt("maeda.life.combo", 4);
                ShowAchievements();
                PlayerPrefs.SetInt("maeda.life.serve", sv); PlayerPrefs.SetInt("maeda.life.combo", cb);
                return;
            }
            if (screen == 4) { ShowSettings(); return; }
            if (screen == 6 || screen == 7)
            {
                // early-game look: market with closed cards (6), or the map with a few levels starred (7)
                int u = PlayerPrefs.GetInt("maeda.unlocked", 1), coins = Save.Coins;
                var old = new int[6];
                for (int k = 1; k <= 5; k++) old[k] = PlayerPrefs.GetInt("maeda.stars." + k, 0);
                PlayerPrefs.SetInt("maeda.unlocked", screen == 6 ? 4 : 6); Save.Coins = 140;
                for (int k = 1; k <= 5; k++) PlayerPrefs.SetInt("maeda.stars." + k, k == 2 ? 2 : k == 4 ? 1 : 3);
                if (screen == 6) ShowShop(); else ShowMap();
                PlayerPrefs.SetInt("maeda.unlocked", u); Save.Coins = coins;
                for (int k = 1; k <= 5; k++) PlayerPrefs.SetInt("maeda.stars." + k, old[k]);
                return;
            }
            if (screen == 5)
            {
                int u = PlayerPrefs.GetInt("maeda.unlocked", 1), coins = Save.Coins, pl = Upgrades.Level("up_plates");
                PlayerPrefs.SetInt("maeda.unlocked", 13); Save.Coins = 230; PlayerPrefs.SetInt("maeda.up_plates", 1);
                ShowShop();
                PlayerPrefs.SetInt("maeda.unlocked", u); Save.Coins = coins; PlayerPrefs.SetInt("maeda.up_plates", pl);
                return;
            }
            StartLevel(level);
            if (screen == 2) return;
            ClosePanel();
            _layer = Layer.Play;
            _mode = Mode.Playing;
            if (screen == 3) { _coins = 37; ShowWin(2); return; }
            if (screen == 8) { _mode = Mode.Lost; ShowLose(); return; }
            if (screen == 16)
            {
                // the first level as a new player meets it: one customer, an empty cart, عم إبراهيم saying what to do
                Spawn(1);
                var c1 = _slots[1];
                c1.x = c1.targetX; c1.yaw = 0; PaintCustomer(c1);
                c1.body.transform.localPosition = D(c1.x, CustomerFeet);
                c1.ticket.gameObject.SetActive(true);
                _hintIdle = 5f;
                TickHint(0.02f);
                RefreshHud();
                return;
            }
            for (int s = 3 - _def.slots; s < 3; s++)
            {
                Spawn(s);
                var c = _slots[s];
                if (_def.tea && s == 3 - _def.slots)
                {
                    // show the later neighbourhoods' orders in their shots
                    c.items = _def.cheese
                        ? new List<Item> { Item.MakeDish(DishKind.Foul, 0, Topping.Zeit), Item.Cheeses(2), Item.Teas(1) }
                        : new List<Item> { Item.Half(Fill.Foul | Fill.Taameya), Item.Teas(2) };
                    c.served = new bool[c.items.Count];
                    BuildTicket(c);
                }
                c.x = c.targetX; c.yaw = 0; PaintCustomer(c);
                c.body.transform.localPosition = D(c.x, CustomerFeet);
                c.ticket.gameObject.SetActive(true);
                if (c.patienceMax > 0f) { c.patience = c.patienceMax * (0.2f + 0.25f * s); float t = c.patience / c.patienceMax; c.patienceBar.Set(t); }
                c.emoteBorn = -9f;
                UpdateEmote(c);
                c.emoteBorn = -9f;
                UpdateEmote(c);
            }
            _plates[0].content = Item.Half(Fill.Foul | (_def.eggs ? Fill.Egg : 0));
            if (_def.dishes) _plates[1].content = Item.MakeDish(DishKind.Foul, 0, _def.tahini ? Topping.Tahini : Topping.None);
            else _plates[1].content = Item.Half(0);
            if (_def.eggs) { _boil.state = CookState.Ready; _boil.inPot = 2; }
            if (_def.taameya) { _taameya.state = CookState.Cooking; _taameya.t = 2f; _taameya.inPot = _taameya.batch; }
            if (_def.fries) { _fries.state = CookState.Ready; _fries.t = 3f; _fries.inPot = 2; }
            _fed = 2; _coins = 23; _timeLeft = 74f;
            RefreshKitchen();
            RefreshHud();
            restore?.Invoke();
        }
    }

    /// <summary>Progress on this phone: highest open level, stars per level, coins.</summary>
    static class Save
    {
        public static int Unlocked => Mathf.Clamp(PlayerPrefs.GetInt("maeda.unlocked", 1), 1, LevelDef.Total);
        public static void Unlock(int n) { if (n > Unlocked) { PlayerPrefs.SetInt("maeda.unlocked", n); CloudSave.Touch(); PlayerPrefs.Save(); } }
        public static int StarsOf(int n) => PlayerPrefs.GetInt("maeda.stars." + n, 0);
        static string BestKey(PlayVariant variant) => variant == PlayVariant.Rush ? "maeda.best.rush" : "maeda.best.endless";
        public static int Best(PlayVariant variant) => PlayerPrefs.GetInt(BestKey(variant), 0);
        public static void RecordBest(PlayVariant variant, int score)
        {
            if (variant == PlayVariant.Story || score <= Best(variant)) return;
            PlayerPrefs.SetInt(BestKey(variant), score); CloudSave.Touch(); PlayerPrefs.Save();
        }
        public static int TotalStars
        {
            get { int total = 0; for (int n = 1; n <= LevelDef.Total; n++) total += Mathf.Clamp(StarsOf(n), 0, 3); return total; }
        }
        public static bool CanExpand => TotalStars >= 24;
        public static bool Expanded => CanExpand && PlayerPrefs.GetInt("maeda.expanded", 0) == 1;
        public static bool SetExpanded(bool value)
        {
            if (value && !CanExpand) return false;
            PlayerPrefs.SetInt("maeda.expanded", value ? 1 : 0);
            CloudSave.Touch(); PlayerPrefs.Save();
            return true;
        }
        public static void Stars(int n, int s) { if (s > StarsOf(n)) { PlayerPrefs.SetInt("maeda.stars." + n, s); CloudSave.Touch(); } PlayerPrefs.Save(); }
        public static int Coins
        {
            get => PlayerPrefs.GetInt("maeda.coins", 0);
            set { PlayerPrefs.SetInt("maeda.coins", value); CloudSave.Touch(); PlayerPrefs.Save(); }
        }
    }
}
