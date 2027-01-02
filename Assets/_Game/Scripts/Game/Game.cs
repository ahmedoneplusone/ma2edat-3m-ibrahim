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
    public sealed partial class Game : MonoBehaviour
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

        /// <summary>Set by a check that plays with Unity's pretend store; otherwise a batch run has no store.</summary>
        internal static bool StoreCheck;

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
        const float SplatGain = 1f;
        static Vector3 D(float x, float y) => new Vector3(x * U, (H - y) * U, 0f);

        static readonly Color InkC = Hex(0x2b1a10), Cream = Hex(0xfff4dc), Green = Hex(0x2e9e5b), Orange = Hex(0xf08a2e),
            Red = Hex(0xe5321f), Teal = Hex(0x0f8f8a), Cooked = Hex(0x55bf12), Track = new Color(0.17f, 0.10f, 0.06f, 0.55f);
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
            { "Food/dish_foul", "Web/bowl" },
            { "Food/dish_foul_shatta", "Web/bowl" },
            { "Food/dish_foul_tahini", "Web/bowl" },
            { "Food/dish_foul_zeit", "Web/bowl" },
            { "Food/dish_pickle", "Stations/station_pickle" },
            { "Food/dish_salad", "Web/greens" },
            { "Food/food_eggplant", "Food/half_egg" },
            { "Food/food_eggs_1", "Food/plate_egg" },
            { "Food/food_eggs_2", "Food/plate_egg" },
            { "Food/food_eggs_3", "Food/plate_egg" },
            { "Food/food_eggs_4", "Food/plate_egg" },
            { "Food/food_foul", "Web/bowl" },
            { "Food/food_foul_shatta", "Web/bowl" },
            { "Food/food_foul_tahini", "Web/bowl" },
            { "Food/food_foul_zeit", "Web/bowl" },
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
            { "Food/order_foul", "Web/bowl" },
            { "Food/order_foul_shatta", "Web/bowl" },
            { "Food/order_foul_tahini", "Web/bowl" },
            { "Food/order_foul_zeit", "Web/bowl" },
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

        /// <summary>
        /// The page blurs whatever is behind a sheet (backdrop-filter: blur(0.65em), which is 2.535px at the
        /// overlay's 3.9px em) and lays rgba(41,12,40,.42) over it. Unity has no cheap blur for a live 2D scene,
        /// so the frame is photographed once, blurred by that same amount and drawn back full screen, and the wash is
        /// the same second layer the page composites. Without it the sharp street,
        /// the coin chip and the home's own زينة pill stay legible behind the sheet and read as part of it, which
        /// is exactly what Ahmed saw: two titles and a coin counter sitting on the panel.
        /// </summary>
        /// <param name="p">The popup that stands over it.</param>
        /// <param name="had">The picture of the popup this one takes the place of (LiftBackdrop), so that the blur stays one level
        /// and the same picture from the first popup to the last, whatever is pressed in between. Null for the first.</param>
        void Backdrop(Transform p, Sprite had = null)
        {
            var snap = had != null ? had : FrameSnapshot();
            if (snap != null)
            {
                var sr = Spr(p, null, OOverlay + 5);
                sr.sprite = snap;
                sr.name = "blurred backdrop";
                sr.transform.localPosition = D(W / 2f, H / 2f);
                // all that the camera sees, which on most phones is a little more than the design
                float tall = _cam.orthographicSize * 2f;
                sr.transform.localScale = new Vector3(tall * _cam.aspect / snap.bounds.size.x, tall / snap.bounds.size.y, 1f);
            }
            if (snap != null) { var mine = p.gameObject.AddComponent<KillWith>(); mine.first = snap; mine.second = snap.texture; }
            var dim = Block(p, -400f, -400f, W + 800f, H + 800f, new Color(41 / 255f, 12 / 255f, 40 / 255f, .42f), OOverlay + 6);
            dim.name = "dim";
        }

        /// <summary>Takes the picture behind the popup that is up off it, for the popup that is about to replace it. Call it first.</summary>
        Sprite LiftBackdrop()
        {
            if (_panel == null || !_panel.TryGetComponent<KillWith>(out var mine)) return null;
            var picture = mine.first as Sprite;
            mine.first = mine.second = null;        // the old popup goes without it
            return picture;
        }

        /// <summary>
        /// The current frame, blurred, for Backdrop. Null when the render produced nothing. Only the screen itself
        /// is in it: a popup still fading away would put its own blur and wash in, and the dark between two screens a flat brown.
        /// </summary>
        Sprite FrameSnapshot()
        {
            if (_cam == null) return null;
            bool dark = _fader != null && _fader.gameObject.activeSelf;
            int w = Mathf.RoundToInt(W), h = Mathf.RoundToInt(H);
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
                cam.aspect = _cam.aspect;
                cam.depth = _cam.depth - 10;
                cam.enabled = false;
                _overlayRoot.gameObject.SetActive(false);
                if (dark) _fader.gameObject.SetActive(false);
                cam.Render();
                RenderTexture.active = rt;
                tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Maeda] backdrop snapshot failed: " + e.Message);
                if (tex != null) { Kill(tex); tex = null; }
            }
            finally
            {
                _overlayRoot.gameObject.SetActive(true);
                if (dark) _fader.gameObject.SetActive(true);
                RenderTexture.active = prevActive;
                if (camGo != null) Kill(camGo);
                if (rt != null) RenderTexture.ReleaseTemporary(rt);
            }
            if (tex == null) return null;
            // A snapshot that comes back black means the render did not happen: the wash alone beats a hole.
            var px = tex.GetPixels32();
            Kill(tex);
            int lit = 0, seen = 0;
            for (int i = 0; i < px.Length; i += 7) { seen++; if (px[i].r + px[i].g + px[i].b > 24) lit++; }
            if (seen > 0 && lit * 50 < seen) return null;
            tex = Soften(px, w, h, 2.535f);
            var sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(.5f, .5f), 100f);
            sprite.name = "backdrop";
            return sprite;
        }

        /// <summary>
        /// A true blur (Gaussian, sigma in the picture's own pixels), at half the picture's size, which a blur of this width does
        /// not show. The photo used to be taken at a quarter of the design and only stretched, and a phone drew its pixels as
        /// squares a dozen pixels wide.
        /// </summary>
        static Texture2D Soften(Color32[] px, int w, int h, float sigma)
        {
            int hw = w / 2, hh = h / 2; const int R = 4; sigma /= 2f;
            var k = new float[R + 1]; float sum = 0f;
            for (int i = 0; i <= R; i++) { k[i] = Mathf.Exp(-(i * i) / (2f * sigma * sigma)); sum += i == 0 ? k[i] : 2f * k[i]; }
            for (int i = 0; i <= R; i++) k[i] /= sum;
            var half = new Vector3[hw * hh]; var across = new Vector3[hw * hh]; var soft = new Color32[hw * hh];
            for (int y = 0; y < hh; y++)
                for (int x = 0; x < hw; x++)
                {
                    int o = (y * w + x) * 2; Color32 a = px[o], b = px[o + 1], c = px[o + w], d = px[o + w + 1];
                    half[y * hw + x] = new Vector3((a.r + b.r + c.r + d.r) * .25f, (a.g + b.g + c.g + d.g) * .25f, (a.b + b.b + c.b + d.b) * .25f);
                }
            for (int y = 0; y < hh; y++)
                for (int x = 0; x < hw; x++)
                {
                    int row = y * hw; var v = half[row + x] * k[0];
                    for (int i = 1; i <= R; i++) v += (half[row + Mathf.Max(0, x - i)] + half[row + Mathf.Min(hw - 1, x + i)]) * k[i];
                    across[row + x] = v;
                }
            for (int y = 0; y < hh; y++)
                for (int x = 0; x < hw; x++)
                {
                    var v = across[y * hw + x] * k[0];
                    for (int i = 1; i <= R; i++) v += (across[Mathf.Max(0, y - i) * hw + x] + across[Mathf.Min(hh - 1, y + i) * hw + x]) * k[i];
                    soft[y * hw + x] = new Color32((byte)(v.x + .5f), (byte)(v.y + .5f), (byte)(v.z + .5f), 255);
                }
            var tex = new Texture2D(hw, hh, TextureFormat.RGB24, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            tex.SetPixels32(soft); tex.Apply();
            return tex;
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
            var first = parts.Count > 1 && text[0] == '+' ? parts[1] : parts.Count > 0 ? parts[0] : null;
            if (height > 0f && first != null && first.sprite != null) k = height * U / first.sprite.bounds.size.y;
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
        bool _volumeChanged;
        UnityEngine.InputSystem.Controls.TouchControl _volumeFinger;

        void EndVolumeDrag()
        {
            if (_dragVolume != null && _volumeChanged) PlayerPrefs.Save();
            _dragVolume = null; _volumeChanged = false;
        }

        void BeginVolumeDrag(VolumeSlider slider)
        {
            EndVolumeDrag();
            _dragVolume = slider;
            _volumeFinger = _finger;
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
            if (!FingerAt(_volumeFinger, out var screen)) { EndVolumeDrag(); return; }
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
        UnityEngine.InputSystem.Controls.TouchControl _holdFinger;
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
            if (!FingerAt(_holdFinger, out var pos)) { CancelPlateHold(); return; }
            if (_mode != Mode.Playing || _layer != Layer.Play || _fading || _heldPlate.content != _heldItem
                || Vector2.Distance(pos, _holdStart) > Mathf.Max(16f, Screen.height * .03f))
            { CancelPlateHold(); return; }
            float held = Time.unscaledTime - _holdAt;
            if (held >= .15f && _discardHint != null)
            {
                _discardHint.gameObject.SetActive(true);
                Center(_discardHint, _heldPlate.x, _heldPlate.FoodY, 25f);
                var color = _discardHint.color; color.a = Mathf.Clamp01((held - .15f) / .2f); _discardHint.color = color;
            }
            if (held < .52f) return;
            _heldPlate.content = null;
            _wasted++;
            Break(Rule.NoBin);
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

        static bool FingerAt(UnityEngine.InputSystem.Controls.TouchControl finger, out Vector2 screen)
        {
            screen = default;
            if (finger != null)
            {
                if (!finger.press.isPressed) return false;
                screen = finger.position.ReadValue(); return true;
            }
            var mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.isPressed) return false;
            screen = mouse.position.ReadValue(); return true;
        }

        UnityEngine.InputSystem.Controls.TouchControl _finger;      // the finger of the tap being handled; null for a mouse

        /// <summary>
        /// Every finger that lands is a tap. Only the first one used to count, so a tap made before the other thumb was
        /// lifted disappeared, and in a busy shift that is most of them.
        /// </summary>
        void HandleTaps()
        {
            if (_fading) return;
            bool touched = false; var layer = _layer; var mode = _mode;
            var ts = Touchscreen.current;
            if (ts != null)
                foreach (var finger in ts.touches)
                {
                    if (!finger.press.wasPressedThisFrame) continue;
                    touched = true; _finger = finger;
                    TapAt(finger.position.ReadValue());
                    if (_layer != layer || _mode != mode || _fading) return;       // the screen changed under the other fingers
                }
            var mouse = Mouse.current;
            if (touched || mouse == null || !mouse.leftButton.wasPressedThisFrame) return;
            _finger = null;
            TapAt(mouse.position.ReadValue());
        }

        /// <summary>The tap area under a point; a tap that just misses goes to the nearest one, a fingertip's edge away at most.</summary>
        Hit HitAt(Vector2 w, float slop)
        {
            Hit best = null, near = null; float nearest = slop * U;
            foreach (var h in _hits)
            {
                if (h.layer != _layer || !h.active()) continue;
                var box = h.rect();
                if (box.Contains(w)) { if (best == null || h.priority > best.priority) best = h; continue; }
                float dx = Mathf.Max(box.xMin - w.x, 0f, w.x - box.xMax), dy = Mathf.Max(box.yMin - w.y, 0f, w.y - box.yMax);
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d < nearest) { nearest = d; near = h; }
            }
            return best ?? near;
        }

        void TapAt(Vector2 screen)
        {
            Vector3 w = _cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -_cam.transform.position.z));
            if (_resumeAt > 0f) { FinishCountdown(); return; }
            var best = HitAt(new Vector2(w.x, w.y), _layer == Layer.Play ? 11f : 6f);
            if (_layer == Layer.Play && _coaching && !CoachAllows(ref best, new Vector2(w.x, w.y))) return;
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
                _holdFinger = _finger;
            }
        }

        // ---------------------------------------------------------------- little motions

        static Wobble WobbleOf(Component c) => c.TryGetComponent<Wobble>(out var w) ? w : c.gameObject.AddComponent<Wobble>();
        static void Kick(Component c) { if (c == null) return; WobbleOf(c).Kick(); Sound.Play("wrong", 0.5f); }

        // ---------------------------------------------------------------- the kitchen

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

        enum CookState { Idle, Cooking, Ready, Burnt }

        /// <summary>The boil pot or a frying pan, with portions held in the pan.</summary>
        class Cooker
        {
            public string name;              // "boil", "taameya", "fries"
            public float potX;
            public SpriteRenderer pot, overlay, tag;
            public SpriteRenderer[] shells;
            public SpriteRenderer[] slots;
            public Dial bar;
            public CookState state;
            public float t, cookTime, burnTime;    // burnTime 0: never burns
            public int inPot, batch = 2;
            public int fill;                 // the filling it gives a sandwich
            public bool unlocked;
            public float fxT, pulse;
            public float y, k = 1f;          // the middle of its burner, and how large it stands there
            public float PanY => y + 10.5f * k;

        }

        class PrepPlate
        {
            public float x, y, k;              // k: the back pair stands a little farther away
            public float FoodY => y - FoodUp * k;
            public SpriteRenderer plate, food, serve;
            public Item content;              // null = empty
            public bool open, matched, wasMatched;
            public Sprite hold;               // what it shows while a new ingredient is still in the air
            public bool empty;                // same, for a plate that had nothing on it
            public int toss;
            public readonly List<SpriteRenderer> lines = new List<SpriteRenderer>();      // sauce being drawn on it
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
        SpriteRenderer _bin, _basket, _cook, _robe, _ladleFront, _wall, _kettle, _cheese, _cartBand, _plateGhost, _plateLock;
        readonly SpriteRenderer[] _cartBands = new SpriteRenderer[6];
        SpriteRenderer _cartFringe, _cartLampLeft, _cartLampRight;
        SpriteRenderer _feature, _featureArt, _featureLabel;
        SpriteRenderer _coachSkip;
        SpriteRenderer _hintArrow;
        bool _coaching;
        ReserveKettle _reserve = new ReserveKettle();
        SpriteRenderer _tagFoul, _tagTea;
        int _zeitStation, _foulStation;

        // #plates is left 22% to right 22% of the 844 stage with space-evenly and 30%-wide plates, so the three boxes are
        // 197.5..339.3, 351.1..492.9 and 504.7..646.5 and their centres 268.4, 422 and 575.6. Ours sat at 268, 402 and
        // 536, which put the second plate 20 units and the third 39 units left of the web's.
        // button.plate in the browser: 134.2 by 58.11 at 205.28, 350.67 and 496.06 with the top on 196.94, so the
        // centres are 272.38, 417.77 and 563.16 and the row's middle line is 226. The port had 142.3 by 55.1 on
        // 268.4, 422 and 575.6, eight too wide, three short and up to 12 out along the row.
        // Ahmed's layout (his pick of 26 Dec 2026): one level table seen a little from above. From the left the ful pot on its
        // stool, bread and the tea glasses, the greens and the two bottles behind them; the plates two by two on the wooden
        // board; the steel tray in front of it with the three big dishes; the gas hob with its four burners at the right.
        static readonly Vector3[] PlateSpot = { new Vector3(467f, 217f, .9f), new Vector3(563f, 217f, .9f), new Vector3(466f, 261f, .95f), new Vector3(572f, 261f, .95f) };
        // The web's plate row sits at 51.2% to 69.1% of the play area, so 200 to 269 in our 390 tall space, and a
        // plate there is 63 design units tall (measured off the web's own play screen). Ours was at 292 to 330
        // and 40 tall, which put the whole row below the counter and made the ring impossible to place.
        // The row's own rect, from the live page: .plates is 194.11 to 641.45 at y 196.94, 58.11 tall, and each
        // .spot is 134.2 by 58.11 at that y. This file had 200 to 269, 63 tall, which was read off a screenshot.
        const float PlateH = 46f;
        // the web plate's own centre, measured on its play screen, and the row it sits in
        
        // the web's plate box: .plate fills a .spot that is 30% of the plate row, and its image is
        // object-fit: fill, so the picture is stretched to the box rather than keeping its own aspect
        const float PlateBoxW = 116f, PlateBoxH = 46f;
        // div.food, the dish on a plate: 104.67 by 54.61 at 220.03, 191.14, centred on the plate and on 218.45
        const float FoodBoxW = 96f, FoodBoxH = 47f, FoodUp = 5f;
        // i.pin, the marker on the selected plate: a 26.83 by 16.27 box clipped to a downward triangle. The web
        // draws it cyan, #02dfff, pinned to the plate's top edge at centre 191.4 and still; see the departures
        // block above RingColour for what Ahmed changed about it.
        const float PinW = 20f, PinH = 12f;
        // AHMED'S DEPARTURE, not the web's placement: the arrow rests PinGap above the ring's top edge and its bob
        // must never bring it within reach of the ring. The web pins it with .selected .pin { top: -18% } inside the
        // plate's own button, which the live page measures at y 183.61 for the box and 191.75 for its centre, so the
        // browser's arrow tip is 5.4 units BELOW the ring's top edge, inside the ring. That is the behaviour he
        // changed, and the web differs on both the colour and this placement. Decided; do not reconcile it again.
        const float PinUp = RingAy + PinGap + PinH / 2f;
        // a prep station's picture box, from .prep .station in the web's stylesheet
        // The web's own pan box, measured in headless Chrome on its markup with road.css loaded: the fries
        // station is 103.16 wide and 71.59 tall and its picture, friesidle.webp, is square, so object-fit: contain
        // draws it 71.59 by 71.59. The old 111.4 by 91.3 came from a prep row the stylesheet no longer has.
        // The square pan is contained in its box, then CSS scales the horizontal axis by 1.08.
        const float StationArtH = 74f, StationArtW = StationArtH * 1.08f;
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
        const float FoulW = 106f, FoulH = 102f, FoulCx = 127f, FoulCy = 303f;   // its foot on the stool

        // The web game's .kitchen band: bottom 7.5%, height 36% of 390, so it runs from y 221 to y 361.
        // the web's counter band: its flat top edge measured on the web's own play screen at design y 197
        // (50.5% of the 390 design height), with its dark lip 197 to 201.5 and the front lip at 361
        const float CounterTop = 178f, CounterBottom = 366f;
        // the rest of the stack, in design units on the 390 height, straight off the stylesheet:
        // .playing .table height 49.5% = 197..390, border-top 1.4em = 5.46, :after cart band 24% of the table
        // = 46.3 tall, .playing .table b motto height 20% of the table with font-size 6.05em = 23.6
        const float TableTop = 178f, TableH = 212f, CartBandH = 24f;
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
        const float StationBottom = 363f;
        const float TagY = 352f;                                  // the middle of a station's note (empty, filling, clean me)
        // The four burners of the hob, its lines running away from the player: frying at the back, boiling in front.
        const float HobBack = 243f, HobFront = 320f, HobBackK = .88f, HobFrontK = .97f;
        const float FriesX = 667.5f, FalafelX = 753.7f, EggX = 700.4f;
        const float FeatureK = .64f, BreadX = 244f, BreadY = 311f, FeatureX = 345f, FeatureY = 282f;
        const float TrayY = 226f;                                 // the trays and the sauces between them: GameSauce.cs
        // the steel tray: falafel, fries, boiled eggs
        const float DishY = 328f, FalafelDishX = 425f, FriesDishX = 514f, EggDishX = 603f, DishK = .76f;
        const int Front = 13;                                     // what stands on the stove is drawn over the plates behind it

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
            Block(_playRoot, StreetX - 200f, 196.15f, StreetW + 400f, 32.3f, Hex(0x724748), OWall + 1);
            Block(_playRoot, StreetX - 200f, -402.26f, StreetW + 400f, 599.95f, new Color(1f, 0.694f, 0.149f, 0.08f), OWall + 2);
            PlaceStreet();
            // The bunting over the street. #street's SVG draws a wire across the top with 17 flags on it (the groups
            // in src/cairo.ts, three stripes each: #dc3829, #fff, #24212c), and the port had none of them: the lane
            // art is only the SVG's <image>, and the flags are vector groups drawn over it. Baked from the web's own
            // SVG at 1 px per design unit (Web/street_bunting.png, 861 by 231) and drawn at that SVG's own box,
            // 860.88 by 230.71 at -8.44, -2.26, so the wire lands on the same pixels.
            Stretch(Spr(_playRoot, "Web/street_bunting", OWall + 3), 422.0f, 110f, 860.88f, 230.71f);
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
            _cook = Stretch(Spr(_playRoot, "Web/host", OCook + 1), CookX, CookY, 189.047f, CookH);
            // his robe and apron go on down past the cart's front board and out of the screen, on a tablet too
            _robe = Spr(_playRoot, "Kit/host_robe", OFront + 4);
            Stretch(_robe, CookX, CookY - CookH / 2f + (668f + 230f) * CookH / 700f, 617f * CookH / 700f, 460f * CookH / 700f);
            _robe.transform.SetParent(_cook.transform, true);
            // .cookHost.ladleFront is the same picture again, clipped to polygon(21% 42%, ... 30.5% 49%) so only the
            // ladle and the hand holding it draw in front of the pot. Web/host_ladle is that art with the clip baked
            // in, drawn at the same box and above the station layer.
            _ladleFront = Stretch(Spr(_playRoot, "Web/host_ladle", OCookFront), CookX, CookY, 189.047f, CookH);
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
            surface.sprite = Art("Kit/counter");
            Stretch(surface, W / 2f, TableTop + TableH / 2f, W + 320f, TableH);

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
            AddStation("Web/tahini_art", 656f, 254f, 0.05f, () => _def != null && _def.tahini, () => PutTopping(Topping.Tahini), top(Topping.Tahini)); TapArea(SauceTap(Topping.Tahini));
            AddStation("Web/chili_art", 702f, 254f, 0.05f, () => _def != null && _def.shatta, () => PutTopping(Topping.Shatta), top(Topping.Shatta)); TapArea(SauceTap(Topping.Shatta));
            _tahiniBottle = MakeBottle(Topping.Tahini, 3, TahiniX); _shattaBottle = MakeBottle(Topping.Shatta, 4, ShattaX);
            _friesDish = BuildDish(_fries, "fries", FriesDishX);
            _falafelDish = BuildDish(_taameya, "falafel", FalafelDishX);
            _eggDish = BuildDish(_boil, "egg", EggDishX);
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
            _basket = Stretch(Spr(_kit, "Web/basket", OStation + Front), BreadX, BreadY, 102f, 68.6f);
            AddHit(Layer.Play, _basket, TapBasket);
            BuildTea();
            // The station tags are baked from the live page's own .tag elements rather than drawn from a formula:
            // the browser's rects are 40.89 wide for فول, 46.48 for عيش, 61.14 for بطاطس and 71.33 for اغلي الميّه,
            // all 17.89 tall, top 329.78, bottom 347.67. The old arithmetic (size * letters * 0.62) came out 1.6 to
            // 4.2 units narrow on each side, and brown where the web's pill is a dark green (the reference frame
            // samples #0f593d inside every one of them).
            // Each texture carries TagMargin design units of margin around the pill so its rim and drop shadow are
            // inside it, so the sprite is TagH tall and its bottom sits TagMargin below the pill's. The log prints
            // the pill's rect, not the texture's, so a box can be put straight beside the browser's.
            // Nothing on the worktop needs its name written under it. A station speaks only when it wants something: it is
            // empty, it is filling, or it must be cleaned.
            _tagFoul = Spr(_kit, "Text/tag_foul", OStationTop + Front);
            _tagTea = Spr(_kit, "Text/tag_tea", OStationTop + Front);
            _fries.tag = Spr(_kit, "Text/tag_clean", OStationTop + Front);
            _boil.tag = Spr(_kit, "Text/tag_clean", OStationTop + Front);
            _taameya.tag = Spr(_kit, "Text/tag_clean", OStationTop + Front);
            _steam = new SpriteRenderer[10];      // three over the ful, three over the kettle, two over each glass
            for (int i = 0; i < _steam.Length; i++)
            {
                _steam[i] = Spr(_kit, null, i < 3 || i > 5 ? OStationTop - 1 : OStationTop + Front);
                _steam[i].sprite = SteamSprite();
                _steam[i].enabled = false;
            }
            _foulSlots = Slots(7);
            foreach (var dot in _foulSlots) dot.sortingOrder += 1;
            _foulBar = MakeDial(_kit, FoulCx, 318f, 27f, OStationTop);
            _teaBar = MakeDial(_kit, 0f, 0f, 23f, OStationTop + Front);
            Stretch(_stations[_foulStation].sr, FoulCx, FoulCy, FoulW, FoulH);
            _zeitStation = _stations.Count;
            AddStation("Stations/station_zeit_har", 96f, 236f, 0.5f, () => _def != null && _def.zeit, () => PutTopping(Topping.Zeit), top(Topping.Zeit));
            _cheese = Place(_kit, "Dishes/cheese", 700f, 236f, 44f, OStation);
            AddHit(Layer.Play, _cheese, TapCheese, () => _def != null && _def.cheese);

            // the dish of the day, in the free corner beside عم إبراهيم, over the tea glasses
            _feature = Slice(_playRoot, "btn_orange", FeatureX, FeatureY, 108f, 58f, OStationTop);
            _feature.transform.localScale = Vector3.Scale(_feature.transform.localScale, new Vector3(FeatureK, FeatureK, 1f));
            _featureArt = Spr(_playRoot, null, OStationTop + 1);
            _featureLabel = Spr(_playRoot, null, OStationTop + 1);
            AddHit(Layer.Play, _feature, TapFeature, () => _def != null && _def.featured != null, 3, -6f);     // what is seen of it, not the margin of its picture
            _coachSkip = Fit(Spr(_playRoot, "Text/btn_skip_coach", OLesson + 5), 770f, 374f, 128f, 29f);
            _coachSkip.gameObject.SetActive(false);
            Spotlight(null, 0f);
            AddHit(Layer.Play, _coachSkip, EndCoach, () => _coaching, 6, 4f);
            _skipHit = _hits[_hits.Count - 1];
            _hits[_hits.Count - 1].startsShift = false;
            _hintArrow = Spr(_playRoot, "Kit/hand", OLesson + 6);
            _hintArrow.gameObject.SetActive(false);

            for (int i = 0; i < PlateSpot.Length; i++)
            {
                // the front pair is drawn whole over the back pair: ring, plate, food
                int over = i < 2 ? 0 : 4;
                var p = new PrepPlate { x = PlateSpot[i].x, y = PlateSpot[i].y, k = PlateSpot[i].z };
                p.plate = Stretch(Spr(_kit, "Web/plate", OPlate + over), p.x, p.y, PlateBoxW * p.k, PlateBoxH * p.k);
                Shade(p.plate, p.x, p.y + 19f * p.k, 104f * p.k);
                p.food = new GameObject("food").AddComponent<SpriteRenderer>();
                p.food.transform.SetParent(_kit, false);
                p.food.sortingOrder = OPlate + 1 + over;
                p.food.gameObject.SetActive(false);
                int index = i;
                // The whole plate is the target: a tap serves the customer it fits when it is ready, and selects
                // it otherwise. Ahmed asked for the green tick to go and the plate itself to do the sending.
                AddHit(Layer.Play, p.plate, () =>
                {
                    if (PlateTapServes(_plates[index].open, _plates[index].matched, _plates[index].content != null))
                        ServePlate(index);
                    else TapPlate(index);
                }, () => _plates[index].open, 2, 1f);
                _hits[_hits.Count - 1].plateIndex = index;
                _plates.Add(p);

            }
            // the fourth plate's place, waiting for the bigger cart
            _plateGhost = Stretch(Spr(_kit, "Web/plate", OPlate + 4), PlateSpot[3].x, PlateSpot[3].y, PlateBoxW * PlateSpot[3].z, PlateBoxH * PlateSpot[3].z);
            _plateGhost.color = new Color(.42f, .24f, .12f, .38f);
            _plateLock = Center(Spr(_kit, "Kit/lock", OPlate + 5), PlateSpot[3].x, PlateSpot[3].y - 4f, 22f);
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
            _cartBand = Spr(_playRoot, "Web/cart-front", OFront + 2);
            for (int i = 0; i < _cartBands.Length; i++) _cartBands[i] = Spr(_playRoot, "Web/cart-front", OFront + 1);
            // the band's motto, «يا ولي النعم», as the web writes it across the middle panel
            Center(Spr(_playRoot, "Text/band_motto", OFront + 3), W / 2f, H - CartBandH / 2f + .5f, 17f);
            foreach (var (item, x, y, w) in new[] { (_basket, BreadX, BreadY + 29f, 106f), (_stations[_foulStation].sr, FoulCx, 353f, 104f),
                (_stations[3].sr, TahiniX, SauceY + 33f, 37f), (_stations[4].sr, ShattaX, SauceY + 33f, 37f), (_tomato.art, TomatoX, TrayY + 17f, 66f), (_lettuce.art, LettuceX - 3f, TrayY + 17f, 66f),
                (_friesDish.plate, FriesDishX, DishY + 25f * DishK, 96f * DishK), (_falafelDish.plate, FalafelDishX, DishY + 25f * DishK, 96f * DishK),
                (_eggDish.plate, EggDishX, DishY + 25f * DishK, 96f * DishK) }) Shade(item, x, y, w);
            // the ful pot's own little stool, in front of the cart
            Stretch(Spr(_kit, "Kit/stool", OFront + 5), FoulCx, 334f + 94f, 160f, 188f);
            BuildStove();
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
            if (art == null) return;
            _street.sprite = art;
            // the lane keeps its own shape and stands on the road's edge; whatever is taller goes out at the top. On a tablet
            // it is large enough to fill the picture up to the top edge.
            float shape = art.bounds.size.y / art.bounds.size.x, spare = _cam == null ? 0f : Mathf.Max(0f, _cam.orthographicSize / U - H / 2f);
            float foot = StreetY + StreetH, wide = Mathf.Max(StreetW, (foot + spare + 2f) / shape, _cam == null ? 0f : _cam.orthographicSize * 2f * _cam.aspect / U + 6f);
            Stretch(_street, StreetX + StreetW / 2f, foot - wide * shape / 2f, wide, wide * shape);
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
            Say("kettleImage", _kettle);
            if (_boil.unlocked) SayInset("tagEgg", _boil.tag, TagMargin);
            if (_taameya.unlocked) SayInset("tagFalafel", _taameya.tag, TagMargin);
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
        const float PinGap = 5.5f, PinBob = 2.5f, PinLoop = 2f;
        // how far the generated texture reaches: the shadow's edge plus three sigma, where it has faded to nothing
        const float RingGlowEdge = 18.2f;

        static Sprite _bubbleSprite;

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
            if (_cook == null || _upsetUntil > Now) return;
            float reach = Mathf.Clamp01((720f - x) / 600f);            // 0 near him, 1 at the far end of the cart
            float low = y > 300f ? 1f : 0f;                              // the plates and board on the front ledge
            _lean = 3f + 6f * reach + 3f * low;                          // degrees, toward the customers' side
            _leanHop = 0.012f + 0.01f * reach;
            _leanT = 0f;
            if (_cheerUntil < 0f) CookPose("point");
        }

        /// <summary>Idle life for the hero: slow breathing, and a head shake while he is upset.</summary>
        float _cookSway, _cookJoy, _blinkAt = -1f;
        const float CookX = 94.516f, CookY = 221f, CookH = 266.25f, CookFoot = 394f;

        /// <summary>He blinks every few seconds, now and then twice (art approved by Ahmed, 2026-12-24).</summary>
        void Blink(float t)
        {
            if (_blinkAt < 0f) { _blinkAt = t + 1.2f; Art("Web/host_blink"); Art("Web/host_blink_half"); }
            float into = t - _blinkAt;
            string face = into < 0f ? "Web/host" : into < .045f ? "Web/host_blink_half" : into < .125f ? "Web/host_blink" : into < .175f ? "Web/host_blink_half" : "Web/host";
            var art = Art(face);
            if (art != null && _cook.sprite != art) _cook.sprite = art;
            if (into >= .175f) _blinkAt = t + (Random.value < .2f ? .16f : Random.Range(2.2f, 4.8f));
        }


        void TickCook()
        {
            if (_cook == null) return;
            float t = Now;
            Blink(t);
            float breath = 0.005f * Mathf.Sin(t * 2.3f);
            _cook.transform.localScale = new Vector3(_cookScale.x, _cookScale.y * (1f + breath), 1f);
            float shake = _upsetUntil > t ? Mathf.Sin(t * 38f) * 0.025f * Mathf.Clamp01((_upsetUntil - t) / 0.5f) : 0f;
            // lean: snaps out in 0.08 s, eases back over 0.45 s
            _leanT += ReviewNow >= 0f ? 1f / 30f : Time.deltaTime;
            float k = _leanT < 0.08f ? _leanT / 0.08f : Mathf.Clamp01(1f - (_leanT - 0.08f) / 0.45f);
            k = k * k * (3f - 2f * k);
            // his own life between taps: a slow sway, two proud hops when a customer is happy, a droop when one walks off
            bool cheering = _cheerUntil > t, upset = _upsetUntil > t;
            float sway = .7f * Mathf.Sin(t * 1.25f) + (cheering ? 2.6f * Mathf.Sin(t * 13f) : 0f) + (upset ? -2.2f : 0f);
            float joy = cheering ? .1f * Mathf.Abs(Mathf.Sin(t * 7.5f)) : 0f;
            _cookSway = Mathf.Lerp(_cookSway, sway, .25f); _cookJoy = Mathf.Lerp(_cookJoy, joy, .4f);
            // his robe goes on out of the screen, so he turns about his feet and not about his chest
            var turn = Quaternion.Euler(0f, 0f, (_lean * k + _cookSway) * .3f);
            Vector3 foot = D(CookX, CookFoot), up = _cookHome - foot; up.y *= 1f + breath;
            _cook.transform.localRotation = turn;
            _cook.transform.localPosition = foot + turn * up + new Vector3(shake - 0.02f * k * _lean / 9f, _cookJoy + _leanHop * Mathf.Sin(Mathf.Clamp01(_leanT / 0.3f) * Mathf.PI), 0f);
            if (_upsetUntil > 0f && t > _upsetUntil) { _upsetUntil = -1f; if (_cheerUntil < 0f) CookPose("point"); }
        }

        /// <summary>A customer walked off or a pot burnt: he drops his pointing hand and shakes his head.</summary>
        void Upset()
        {
            _cheerUntil = -1f;
            CookPose("stand");
            _upsetUntil = Now + 1.1f;
        }

        void Cheer()
        {
            CookPose("cheer");
            _cheerUntil = Now + 0.9f;
            Fx.Pop(_cook.transform, 0.05f, 0.3f);
        }

        SpriteRenderer[] _steam, _foulSlots;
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
                var sr = _steam[i];
                var glass = i >= 6 ? _glasses[(i - 6) / 2] : null;
                sr.enabled = glass != null ? glass.there && glass.air <= 0f : i >= 3 ? KettleSteams : _beans > 0;
                if (!sr.enabled) continue;
                int k = i % 3;
                float t = Mathf.Repeat(_steamTime / 1.8f + (glass != null ? i * .43f : k / 3f), 1);
                bool tea = i >= 3;
                float x = glass != null ? glass.x + (i % 2 == 0 ? -5f : 4f) : tea ? TeaX + (k == 0 ? -36 : k == 1 ? -13 : 25) * TeaScale : FoulCx + (k - 1) * 13;
                float y = glass != null ? GlassY - GlassH * .42f : tea ? TeaY + (k == 0 ? 0 : -6) : 262;
                float size = glass != null ? .55f : 1f;
                sr.transform.localPosition = D(x + Mathf.Sin(t * 6.283f) * 2, y - t * 12 * size);
                sr.transform.localScale = new Vector3((k == 1 ? -U : U) * size, U * (.65f + t * .55f) * size, 1);
                sr.color = new Color(1, .98f, .94f, (glass != null ? .7f : .85f) * Mathf.Sin(t * Mathf.PI));
            }
        }

        Dial _foulBar, _teaBar;
        int _beans;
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
            // the back pair of the hob is drawn behind the front pair
            bool back = fill != Fill.Egg; int order = back ? OStation + 8 : OStation + Front;
            c.potX = fill == Fill.Egg ? EggX : fill == Fill.Fries ? FriesX : FalafelX;
            c.y = back ? HobBack : HobFront; c.k = back ? HobBackK : HobFrontK;
            c.pot = Spr(_kit, art, order);
            c.overlay = Spr(_kit, null, order + 1);
            foreach (var dot in c.slots) dot.sortingOrder = order + 3;
            if (fill == Fill.Egg)
                c.shells = new[] { Spr(_kit, "Web/rawEgg", OStation + Front + 1), Spr(_kit, "Web/rawEgg", OStation + Front + 1) };
            c.bar = MakeDial(_kit, 0f, 0f, 24f, OStationTop + Front, fill != Fill.Egg);
            c.bar.Place(c.potX - 37f * c.k, c.y - 45f * c.k);
            AddHit(Layer.Play, c.potX - 46f * c.k, c.y - 54f * c.k, 92f * c.k, 78f * c.k, () => TapCooker(c), () => c.unlocked, 3);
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
            public Dial bar;
            public string label;
            public float x, y, timer;
            public int left;
            public bool open;
        }
        Tray _tomato, _lettuce;

        Tray BuildTray(Topping topping, string art, string label)
        {
            var tray = new Tray { topping = topping, label = "Web/" + label, slots = Slots(5),
                art = Spr(_kit, "Web/" + art, OStation), tag = Spr(_kit, "Web/" + label, OStationTop),
                bar = MakeDial(_kit, 0f, 0f, 25f, OStationTop + 1) };
            AddHit(Layer.Play, tray.art, () => TapTray(tray), () => tray.open, 0, 2); TapArea(GreensTap(topping));
            return tray;
        }

        void ResetTray(Tray tray, bool open, float x)
        {
            tray.open = open;
            tray.x = x; tray.y = TrayY;
            tray.timer = 0;
            tray.left = Upgrades.GreensCapacity;
            tray.art.gameObject.SetActive(open);
            tray.tag.gameObject.SetActive(open);
            bool green = tray == _lettuce; Stretch(tray.art, tray.x, tray.y, green ? LettuceW : TomatoW, green ? LettuceH : TomatoH);
            tray.bar.Place(tray.x, tray.y - 1f);
            RefreshTray(tray);
        }

        void RefreshTray(Tray tray)
        {
            tray.bar.Show(tray.open && tray.timer > 0);
            ShowSlots(tray.slots, tray.x, tray.y + 15.8f, tray.open ? Upgrades.GreensCapacity : 0, tray.left);
            if (!tray.open) return;
            tray.art.color = tray.left == 0 ? new Color(.56f, .56f, .56f, .65f) : Color.white;
            bool note = tray.timer <= 0 && tray.left == 0;
            tray.tag.enabled = note;
            if (note) tray.tag.sprite = Art("Text/tag_refill");
            Center(tray.tag, tray.x, tray.y + 7f, 25);
        }

        void TapTray(Tray tray)
        {
            if (!tray.open || tray.timer > 0) return;
            if (tray.left == 0)
            {
                RefillTray(tray);
                RefreshTray(tray);
                return;
            }
            // A tap on the tray acts on the selected plate, and when that plate already carries this green, or
            // cannot take it, the selection moves on to the next plate that can and does not, as Ahmed asked.
            var p = PlateFor(q => q.content != null && WithTopping(q.content, tray.topping) != null,
                q => q.content != null && (q.content.top & tray.topping) != 0);
            if (p == null) { Refuse(tray.art); SayNoRoom(); return; }
            p.content.Dress(tray.topping);
            tray.left--;
            if (tray.left == 0) RefillTray(tray);
            RefreshTray(tray);
            Sound.Play(tray.topping == Topping.Lettuce ? "leaf" : "slice", .47f, 0f);
            Changed(p);
        }

        void RefillTray(Tray tray)
        {
            tray.timer = Upgrades.GreensRefillTime; tray.bar.Set(0, Cooked);
            Sound.Play("cut", .47f, 0f);
        }

        void TickTray(Tray tray, float dt)
        {
            if (tray.timer <= 0) return;
            tray.timer = Mathf.Max(0, tray.timer - dt);
            tray.bar.Set(1 - tray.timer / Upgrades.GreensRefillTime, Cooked);
            if (tray.timer == 0) { tray.left = Upgrades.GreensCapacity; RefreshTray(tray); Sound.Play("place"); }
        }

        void ResetKitchen()
        {
            Upgrades.CompleteAll();
            if (_cartBand != null)
            {
                int finish = Weekly.Finish;
                _cartBand.sprite = Art(finish == 0 ? "Web/cart-front" : "Web/cart-finish-" + finish);
                // lengths of the front board side by side, their end posts on top of each other, run past both screen edges
                Center(_cartBand, W / 2f, H - CartBandH / 2f, CartBandH);
                float length = WidthOf(_cartBand) * .968f;
                for (int i = 0; i < _cartBands.Length; i++)
                {
                    _cartBands[i].sprite = _cartBand.sprite;
                    Center(_cartBands[i], W / 2f + (i < 3 ? i - 3 : i - 2) * length, H - CartBandH / 2f, CartBandH);
                }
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
            _taameya.burnTime = Upgrades.BurnTime;
            _fries.burnTime = Upgrades.BurnTime;
            _boil.unlocked = _def.eggs;
            _taameya.unlocked = _def.taameya;
            _fries.unlocked = _def.fries;
            // a station is drawn only when the day can ask for it, as the web does: day 1 shows the pot, the bread,
            // the plates and the kettle, and the rest arrive with the menu
            foreach (var s in _stations) if (s.sr != null) s.sr.gameObject.SetActive(s.unlocked());
            // the web draws the tea kettle on every day (main.ts renders station('tea', 'kettle') unconditionally),
            // whether or not the day's menu asks for tea, so it is not gated here either
            if (_kettle != null) _kettle.gameObject.SetActive(true);
            if (_cheese != null) _cheese.gameObject.SetActive(_def.cheese);
            _beans = Upgrades.FoulCapacity; _heat = _refill = 0;
            ResetTea();
            bool hasFeature = _def.featured != null;
            _feature.gameObject.SetActive(hasFeature);
            _featureArt.gameObject.SetActive(hasFeature);
            _featureLabel.gameObject.SetActive(hasFeature);
            if (hasFeature)
            {
                _featureArt.sprite = Art("Special/" + _def.featured);
                _featureLabel.sprite = Art("Kit/w_sp_" + _def.featured);
                Fit(_featureArt, FeatureX, FeatureY - 11f * FeatureK, 78f * FeatureK, 40f * FeatureK);
                Fit(_featureLabel, FeatureX, FeatureY + 15.5f * FeatureK, 92f * FeatureK, 20f * FeatureK);
            }
            Steam(0);
            RefreshSupplies();
            // every station has its own place from the first day, so the hands learn it once
            ResetTray(_tomato, _def.n >= 3, TomatoX);
            ResetTray(_lettuce, _def.n >= 19, LettuceX);
            foreach (var b in new[] { _tahiniBottle, _shattaBottle }) PutBottleBack(b);
            foreach (var d in new[] { _friesDish, _falafelDish, _eggDish }) { d.count = 0; d.plate.gameObject.SetActive(d.pan.unlocked); RefreshDish(d); }
            foreach (var s in _stations) s.sr.gameObject.SetActive(s.unlocked());
            _bin.gameObject.SetActive(false);
            int plates = Mathf.Min(_plates.Count, _def.plates + (_expanded ? 1 : 0));
            for (int i = 0; i < _plates.Count; i++)
            {
                _plates[i].open = i < plates;
                _plates[i].content = null;
                _plates[i].plate.gameObject.SetActive(i < plates);
            }
            _plateGhost.gameObject.SetActive(plates < 4); _plateLock.gameObject.SetActive(plates < 4);
            foreach (var (shade, owner) in _shades) shade.enabled = owner != null && owner.gameObject.activeSelf;
            _selected = 0;
            RefreshKitchen();
        }

        void RefreshKitchen()
        {
            foreach (var c in new[] { _boil, _taameya, _fries }) RefreshCooker(c);
            TickStove(0f);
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
                if (it == null) { p.hold = null; p.empty = false; ClearLines(p); }
                p.food.gameObject.SetActive(it != null);
                if (it == null) continue;
                p.food.enabled = !p.empty;
                p.food.sprite = p.hold != null ? p.hold : it.kind == Kind.Half ? Art(it.HalfSprite())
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
                float fk = FoodZoom(p.food.sprite.name) * (it.kind == Kind.Dish && it.dish == DishKind.Foul ? 1.25f : 1f) * Mathf.Min(FoodBoxW / (fb.x / U), FoodBoxH / (fb.y / U)) * p.k;
                p.food.transform.localScale = Vector3.one * fk;
                p.food.transform.localPosition = D(p.x, p.FoodY) - p.food.sprite.bounds.center * fk;     // some pictures hang from a corner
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
                bool pinned = showRing && ringOn.y < 240f;
                if (_pin != null) _pin.gameObject.SetActive(pinned);
                if (showRing && liveRing != null)
                {
                    Center(liveRing, ringOn.x, ringOn.y, 2f * (RingAy + RingGlowEdge) * ringOn.k);
                    liveRing.sortingOrder = ringOn.plate.sortingOrder - 1;
                    _pin.sortingOrder = OPlate + 6;
                    _pin.gameObject.SetActive(pinned);
                    // the arrow's own bob, on its own transform: the plate, the ring and the food never move
                    float bob = PinBob * (0.5f + 0.5f * Mathf.Cos(2f * Mathf.PI * Now / PinLoop));
                    if (_pinTop) bob = PinBob;
                    Center(_pin, ringOn.x, ringOn.y - PinUp * ringOn.k - bob, PinH + 4f);
                    if (Now < 1.5f)
                        Debug.Log("[Maeda] ring: plate " + ringOn.x + " bounds " + liveRing.bounds
                            + " plate bounds " + ringOn.plate.bounds + " ring scale " + liveRing.transform.localScale);
                }
            }
        }

        static bool IsPrefix(Item it, Item want)
        {
            if (it == null || want == null || it.kind != want.kind) return false;
            if (it.kind == Kind.Half) return (it.fills & ~want.fills) == 0 && (it.top & ~want.top) == 0;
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
                if (c == null || c.leaving || !c.here) continue;
                for (int i = 0; i < c.items.Count; i++)
                    if (!c.served[i] && IsPrefix(after, c.items[i])) return true;
            }
            return false;
        }

        // Validate the target before consuming stock. Null leaves both the pan and the plate intact.
        internal static bool CanAddFilling(Item cur, int fill)
        {
            if (cur == null || cur.kind != Kind.Half) return false;
            // Every filling goes into empty bread, egg too. Ful mixes with falafel or with egg, in either order.
            if (cur.fills == 0) return fill == Fill.Foul || fill == Fill.Fries || fill == Fill.Taameya || fill == Fill.Egg;
            bool eggAndFoul = (cur.fills == Fill.Foul && fill == Fill.Egg) || (cur.fills == Fill.Egg && fill == Fill.Foul);
            if (eggAndFoul) return (cur.top & ~(Topping.Tahini | Topping.Shatta)) == 0;
            // Ful and falafel go together in any order, tomato, lettuce and sauces already in or not (Ahmed, 26 Dec 2026).
            return (cur.fills == Fill.Foul && fill == Fill.Taameya) || (cur.fills == Fill.Taameya && fill == Fill.Foul);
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
            if ((current.fills == Fill.Foul && added == Fill.Taameya) || (current.fills == Fill.Taameya && added == Fill.Foul))
                return wantsMix;
            if ((current.fills == Fill.Foul && added == Fill.Egg) || (current.fills == Fill.Egg && added == Fill.Foul)) return wantsFoulEgg;
            return true;
        }

        /// <summary>
        /// A second filling on a sandwich that is already dressed needs an order for exactly that: ful with tomato made
        /// for one customer must not swallow the falafel another one wants without tomato.
        /// </summary>
        bool MixFits(Item cur, int fill)
        {
            if (cur.fills == 0 || cur.top == Topping.None) return true;
            var after = cur.Clone(); after.fills |= fill;
            foreach (var customer in _slots)
            {
                if (customer == null || customer.leaving) continue;
                for (int i = 0; i < customer.items.Count; i++)
                    if (!customer.served[i] && MixAnswers(after, customer.items[i])) return true;
            }
            return false;
        }
        internal static bool MixAnswers(Item mix, Item want) => IsPrefix(mix, want) && mix.fills == want.fills;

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

        /// <summary>The bottom of the pan's picture box. The pan itself ends higher in it, the egg pot most of all, and that is what stands on the grate.</summary>
        static float PanFoot(Cooker c) => c.PanY + StationArtH * c.k * (c.fill == Fill.Egg ? .122f : .052f);

        void RefreshCooker(Cooker c)
        {
            c.pot.gameObject.SetActive(c.unlocked);
            bool stocked = c.unlocked && (c.state == CookState.Ready || c.state == CookState.Cooking);
            float foot = PanFoot(c), artH = StationArtH * c.k, artW = StationArtW * c.k;
            ShowSlots(c.slots, c.potX, c.PanY - (c == _boil ? 14.5f : 9.5f) * c.k, stocked ? c.batch : 0, c.inPot);
            c.tag.gameObject.SetActive(c.unlocked && c.state == CookState.Burnt);
            c.overlay.enabled = false;
            if (c.shells != null)
            {
                for (int i = 0; i < c.shells.Length; i++)
                {
                    var shell = c.shells[i];
                    shell.enabled = c.unlocked && c.state == CookState.Idle && i < c.batch - 2;
                    if (shell.enabled)
                        Stretch(shell, c.potX + (94.5f - i * 44 - 120) * artW / 240,
                            foot - (34 + i * 13) * artH / 240, 69 * artW / 240, 78 * artH / 240);
                }
            }
            if (!c.unlocked) { c.bar.Show(false); return; }
            string key = c == _boil ? "egg" : c == _fries ? "fries" : "falafel";
            string suffix = c.state == CookState.Idle ? "idle" : c.state == CookState.Cooking ? "cooking"
                : c == _boil ? "ready" : c == _fries && c.inPot >= 2 ? "two" : "one";
            Center(c.tag, c.potX, c.y + 9f * c.k, 26);
            // the falafel waiting in the pan are the ones it will cook: a new player's two used to be drawn as five
            c.pot.sprite = c == _taameya && c.state == CookState.Idle ? Art("Web/falafelidle" + Mathf.Clamp(c.batch, 2, 4))
                : Art("Web/" + key + suffix);
            // Original SVG batch artwork, rasterized at 320px against the pan's 240-unit viewBox.
            if (stocked && c.inPot > 0 && (c != _fries || (c.inPot >= 3 && c.state == CookState.Ready)))
            {
                c.overlay.sprite = Art("Web/batch_" + key + (c.state == CookState.Ready ? "r" : "c") + c.inPot);
                c.overlay.enabled = c.overlay.sprite != null;
                Stretch(c.overlay, c.potX, foot - artH / 2, artW, artH);
            }
            c.pot.color = c.state == CookState.Burnt ? Hex(0x684537) : Color.white;
            Stretch(c.pot, c.potX, foot - artH / 2f, artW, artH);
            // ready food hops to be taken, and the pan shakes in the last seconds before it burns
            float hop = 0f, tilt = 0f;
            if (c.state == CookState.Ready)
            {
                bool danger = c.burnTime > 0f && c.t > c.burnTime - 4f;
                hop = danger ? 0f : Mathf.Max(0f, Mathf.Sin(Now * 4.2f)) * 2.2f;
                tilt = danger ? Mathf.Sin(Now * 34f) * 2.4f : 0f;
            }
            c.pot.transform.localRotation = Quaternion.Euler(0f, 0f, tilt);
            c.pot.transform.localPosition += new Vector3(0f, hop * U, 0f);
            c.overlay.transform.localRotation = c.pot.transform.localRotation;
            if (c.overlay.enabled) c.overlay.transform.localPosition += new Vector3(0f, hop * U, 0f);
            bool bar = c.state == CookState.Cooking || (c.state == CookState.Ready && c.burnTime > 0f);
            c.bar.Show(bar);
            // green fills while it cooks; once ready the face is orange with a flame, and red eats it up until it burns
            bool soon = c.state == CookState.Ready && c.t > c.burnTime - 4f;
            c.bar.Burning(bar && c.state == CookState.Ready);
            if (c.state == CookState.Cooking) c.bar.Set(c.t / c.cookTime, Cooked);
            else if (bar) c.bar.Set(c.t / c.burnTime, Red);
            c.bar.Beat(soon && bar ? .09f + .09f * Mathf.Sin(Now * 16f) : 0f);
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

        void RefreshSupplies()
        {
            _tagFoul.sprite = Art("Text/tag_refill");
            _tagFoul.gameObject.SetActive(_refill <= 0 && _beans == 0);
            Center(_tagFoul, FoulCx, TagY - 6f, 26);
            ShowSlots(_foulSlots, FoulCx, 336f, Upgrades.FoulCapacity, _beans);
            _foulBar.Show(_refill > 0);
            RefreshTea();
        }

        void TickKitchen(float dt)
        {
            Steam(dt);
            TickTea(dt);
            TickStove(dt);
            // A lesson stops the day's clock, the customers' patience and the burning, never the kitchen itself. It used to
            // run only the timer the arrow was waiting for, and a player who cooked ahead of the arrow saw a dead game.
            TickTray(_tomato, dt);
            TickTray(_lettuce, dt);
            if (_refill > 0)
            {
                _refill = Mathf.Max(0, _refill - dt);
                _foulBar.Set(1 - _refill / Upgrades.FoulRefillTime, Cooked);
                if (_refill == 0) { _beans = Upgrades.FoulCapacity; RefreshSupplies(); Sound.Play("place"); }
            }
            foreach (var c in new[] { _boil, _taameya, _fries })
            {
                if (!c.unlocked) continue;
                if (c.state == CookState.Cooking)
                {
                    c.t += dt;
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
                    RefreshCooker(c);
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
                        Break(Rule.NoBurn);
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
                    if (c.state == CookState.Ready && c.t > c.burnTime - 4f)
                    {
                        c.fxT -= dt;
                        if (c.fxT <= 0f)
                        {
                            c.fxT = .22f;
                            var hot = c.pot.bounds;
                            Fx.Puffs(_playRoot, new Vector3(hot.center.x, hot.max.y - .15f, 0f), new Color(.42f, .38f, .35f, .55f), 1, .2f, .5f, .9f, OStationTop - 1, .15f);
                        }
                    }
                    RefreshCooker(c);
                }
            }
        }

        /// <summary>
        /// Food travels from its station to the plate. The order counts from the tap; only the picture waits for the
        /// landing, so a quick player loses nothing.
        /// </summary>
        void Toss(PrepPlate p, Vector3 from, Color colour, string picture, Sprite before)
        {
            int toss = ++p.toss;
            p.hold = before; p.empty = before == null;
            p.food.enabled = !p.empty; if (before != null) p.food.sprite = before;
            var to = _playRoot.TransformPoint(D(p.x, p.FoodY));
            if (picture != null)
            {
                var sr = Spr(_playRoot, picture, OBubble - 3);
                Fit(sr, 0f, 0f, 62f, 40f); sr.transform.position = from;
                Fx.Fly(sr, to, .2f, .5f, 1.05f);
            }
            else Fx.Drops(_playRoot, from, to, colour, 7, .12f, OBubble - 3);
            Later(.19f, () =>
            {
                if (p.toss != toss) return;
                Land(p); RefreshKitchen();
                if (p.content != null && p.food.gameObject.activeInHierarchy) WobbleOf(p.food).Pop();
            });
        }

        static void Land(PrepPlate p) { p.toss++; p.hold = null; p.empty = false; ClearLines(p); if (p.food != null) p.food.enabled = true; }

        static Sprite Shown(PrepPlate p) => p.content == null || p.empty || !p.food.gameObject.activeSelf ? null : p.food.sprite;

        PrepPlate Selected => _selected >= 0 && _selected < _plates.Count && _plates[_selected].open ? _plates[_selected] : null;

        void Changed(PrepPlate p)
        {
            Haptics.Play(Haptics.Kind.Light);
            RefreshKitchen();
            if (p != null && p.food.gameObject.activeInHierarchy) WobbleOf(p.food).Pop();
        }

        /// <summary>An empty pot is filled again by itself: tapping an empty pot was a chore, not a choice.</summary>
        void RefillFoul()
        {
            if (_beans > 0 || _refill > 0f) return;
            _refill = Upgrades.FoulRefillTime; _foulBar.Set(0, Cooked);    // no sound of its own: the splat of the last portion is still playing
        }

        void TapFoul()
        {
            if (_refill > 0) return;
            if (_beans == 0)
            {
                RefillFoul(); RefreshSupplies();
                return;
            }
            // Ful behaves like every other item: the selected plate first, then the next plate that can take it and
            // does not already carry it; a foul bowl only when one is wanted and a plate is free.
            bool wantsMix = WaitingForFilling(Fill.Foul | Fill.Taameya);
            if (_def.dishes && BowlFirst(Selected != null && Selected.content == null) && ServeBowl()) return;
            var p = PlateFor(
                q => q.content != null && CanAddFilling(q.content, Fill.Foul) && MixFits(q.content, Fill.Foul)
                     && CombinationRequested(q.content, Fill.Foul, wantsMix, WaitingForFilling(Fill.Foul | Fill.Egg)),
                q => q.content != null && (q.content.fills & Fill.Foul) != 0);
            if (p != null)
            {
                var was = Shown(p);
                p.content.fills |= Fill.Foul; _beans--; RefillFoul(); RefreshSupplies(); Sound.Play("splat_ahmed", SplatGain, 0f); Fx.Pop(_stations[_foulStation].sr.transform, 0.06f); Changed(p);
                Toss(p, _playRoot.TransformPoint(D(FoulCx, 262f)), Hex(0x8a4a1c), null, was); return;
            }
            bool bowlRequested = OldestWanting(item => item.kind == Kind.Dish && item.dish == DishKind.Foul, out _) != null
                || Specials.Base(_def.featured) == "bowl";
            if (_def.dishes && bowlRequested && ServeBowl()) return;
            Refuse(_stations[_foulStation].sr); SayNoRoom();
        }

        /// <summary>Ful without bread, on a free plate that does not already hold it.</summary>
        bool ServeBowl()
        {
            var bowl = PlateFor(q => q.content == null,
                q => q.content != null && q.content.kind == Kind.Dish && q.content.dish == DishKind.Foul);
            if (bowl == null) return false;
            bowl.content = Item.MakeDish(DishKind.Foul); _beans--; RefillFoul(); RefreshSupplies(); Sound.Play("splat_ahmed", SplatGain, 0f); Fx.Pop(_stations[_foulStation].sr.transform, 0.06f); Changed(bowl);
            Toss(bowl, _playRoot.TransformPoint(D(FoulCx, 262f)), Hex(0x8a4a1c), null, null);
            return true;
        }

        /// <summary>
        /// Bread on a plate used to take the ful every time, so a customer who wanted a bowl could not be served until
        /// the bread was gone. A bowl comes first while one is still owed and either no sandwich is, or the player has
        /// picked an empty plate for it.
        /// </summary>
        bool BowlFirst(bool emptyPicked)
        {
            int bowls = 0, breads = 0;
            foreach (var c in _slots)
            {
                if (c == null || c.leaving) continue;
                for (int i = 0; i < c.items.Count; i++)
                {
                    if (c.served[i]) continue;
                    var it = c.items[i];
                    if ((it.kind == Kind.Dish && it.dish == DishKind.Foul) || (it.kind == Kind.Special && Specials.Base(it.special) == "bowl")) bowls++;
                    else if (it.kind == Kind.Half && (it.fills & Fill.Foul) != 0) breads++;
                }
            }
            foreach (var p in _plates)
            {
                if (!p.open || p.content == null) continue;
                if (p.content.kind == Kind.Dish && p.content.dish == DishKind.Foul) bowls--;
                else if (p.content.kind == Kind.Half && (p.content.fills & Fill.Foul) != 0) breads--;
            }
            return BowlFirst(bowls, breads, emptyPicked);
        }

        internal static bool BowlFirst(int bowlsOwed, int breadsOwed, bool emptyPicked) => bowlsOwed > 0 && (emptyPicked || breadsOwed <= 0);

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
            if (p == null) { Refuse(_stations[top == Topping.Tahini ? 3 : top == Topping.Shatta ? 4 : _zeitStation].sr); if (top != Topping.Zeit) NoSauce(BottleOf(top)); SayNoRoom(); return; }
            var was = Shown(p) ?? (p.content.kind == Kind.Half ? Art(p.content.HalfSprite()) : null);     // tapped while the filling is still in the air
            if (p.content.Dress(top))
            {
                if (top != Topping.Tahini && top != Topping.Shatta) { Sound.Play("leaf", .8f, 0f); Changed(p); return; }
                Sound.Play("tap", .7f); Haptics.Play(Haptics.Kind.Light);
                Squeeze(p, top, was); RefreshKitchen();
                return;
            }
            p.content.top = top; Sound.Play("squeeze", .47f); Changed(p);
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
                    Collect(DishOf(c));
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

        /// <summary>
        /// One portion onto a plate: the selected plate first, then the next one that can take it and does not already
        /// carry it. A mix nobody ordered stays refused. An egg looks at the orders: bread when somebody wants an egg
        /// sandwich, an empty plate when somebody wants a boiled egg, and wherever it fits when nobody is asking.
        /// </summary>
        bool Portion(int fill, ref int left, SpriteRenderer source, Vector3 from)
        {
            bool eggDish = _def.eggDish, wantsMix = WaitingForFilling(Fill.Foul | Fill.Taameya), wantsFoulEgg = WaitingForFilling(Fill.Foul | Fill.Egg);
            bool inBread = wantsFoulEgg || WaitingForFilling(Fill.Egg);
            bool onPlate = OldestWanting(o => o.kind == Kind.Dish && o.dish == DishKind.Eggs, out _) != null || Specials.Base(_def.featured) == "egg";
            bool Takes(Item on, bool any)
            {
                if (on == null) return fill == Fill.Egg && eggDish && (any || onPlate || !inBread);
                if (!CanAddFilling(on, fill) || !MixFits(on, fill) || !CombinationRequested(on, fill, wantsMix, wantsFoulEgg)) return false;
                return any || fill != Fill.Egg || on.fills != 0 || inBread || !onPlate;
            }
            bool Holds(PrepPlate q) => q.content != null && (q.content.fills & fill) != 0;
            var plate = PlateFor(q => Takes(q.content, false), Holds) ?? PlateFor(q => Takes(q.content, true), Holds);
            var next = plate == null ? null : TakePortion(fill, plate.content, eggDish, _def.dishes, ref left);
            if (next == null) { Refuse(source); SayNoRoom(); return false; }
            var had = Shown(plate);
            plate.content = next;
            Sound.Play(fill == Fill.Egg ? "place" : "crisp", .47f, 0f);
            Changed(plate);
            Toss(plate, from, Hex(fill == Fill.Fries ? 0xe9a92c : fill == Fill.Egg ? 0xfff4dc : 0x8b5a24), null, had);
            Fx.Pop(source.transform, 0.08f);
            return true;
        }

        // ---------------------------------------------------------------- the three big dishes

        /// <summary>Fries, falafel and boiled eggs wait here once they are done, safe from burning, with the number of portions on it.</summary>
        sealed class HoldDish
        {
            public Cooker pan;
            public string key;
            public float x;
            public int count, shown, move;
            public SpriteRenderer plate, heap, badge;
            public Transform number;
        }
        HoldDish _friesDish, _falafelDish, _eggDish;
        HoldDish DishOf(Cooker c) => c == _fries ? _friesDish : c == _boil ? _eggDish : _falafelDish;
        const int DishHolds = 8;

        readonly List<(SpriteRenderer shade, SpriteRenderer owner)> _shades = new List<(SpriteRenderer, SpriteRenderer)>();

        /// <summary>A soft shadow under something that stands on the worktop; it is there only while its owner is.</summary>
        void Shade(SpriteRenderer owner, float cx, float cy, float w) =>
            _shades.Add((Stretch(Spr(_kit, "Kit/shade", owner.sortingOrder - 1), cx, cy, w, w * .24f), owner));

        HoldDish BuildDish(Cooker pan, string key, float x)
        {
            var d = new HoldDish { pan = pan, key = key, x = x, plate = Stretch(Spr(_kit, "Kit/big_dish", OStation), x, DishY, 112f * DishK, 56.5f * DishK) };
            d.heap = Spr(_kit, "Kit/heap_" + key + "_1", OStation + 1);
            d.badge = Center(Spr(_kit, "Kit/badge", OStationTop + 2), x + 48f * DishK, DishY - 20f, 20f);
            d.number = new GameObject("count").transform; d.number.SetParent(_kit, false);
            AddHit(Layer.Play, x - 44.5f, DishY - 36f, 89f, 62f, () => TapDish(d), () => d.pan.unlocked, 1);
            return d;
        }

        void RefreshDish(HoldDish d)
        {
            d.shown = d.count;
            bool any = d.pan.unlocked && d.count > 0;
            d.heap.gameObject.SetActive(any); d.badge.gameObject.SetActive(any);
            Clear(d.number);
            if (!any) return;
            d.heap.sprite = Art("Kit/heap_" + d.key + "_" + Mathf.Min(8, d.count));
            Stretch(d.heap, d.x, DishY - 15f * DishK, 112f * DishK, 73.2f * DishK);
            Number(d.number, d.count.ToString(), d.x + 48f * DishK, DishY - 20.5f, OStationTop + 3, 12f, true);
        }

        internal static int Collected(int inPan, int inDish) => Mathf.Clamp(DishHolds - inDish, 0, inPan);

        /// <summary>Empties the pan into its big dish: the food flies over and the number counts up when it lands.</summary>
        void Collect(HoldDish d)
        {
            var pan = d.pan;
            int n = Collected(pan.inPot, d.count);
            if (n == 0) { Refuse(d.plate); Kick(pan.pot); Say("no_room"); return; }
            d.count += n; pan.inPot -= n;
            if (pan.inPot == 0) { pan.state = CookState.Idle; pan.t = 0f; }
            Sound.Play(d == _eggDish ? "eggs" : "crisp", .47f, 0f); Haptics.Play(Haptics.Kind.Light);
            Fx.Pop(pan.pot.transform, .08f);
            RefreshKitchen();
            var from = pan.pot.bounds.center; var to = _playRoot.TransformPoint(D(d.x, DishY - 10f));
            for (int i = 0; i < n; i++)
            {
                var sr = Fit(Spr(_playRoot, "Kit/heap_" + d.key + "_1", OBubble - 3), 0f, 0f, (d == _friesDish ? 74f : 96f) * DishK, 60f * DishK);
                sr.transform.position = from + new Vector3((i - (n - 1) / 2f) * .13f, 0f, 0f);
                Fx.Fly(sr, to, .24f + i * .05f, .7f, 1f);
            }
            int move = ++d.move;
            Later(.25f + n * .05f, () => { if (d.move != move) return; RefreshDish(d); Fx.Pop(d.heap.transform, .14f, .3f); Fx.Pop(d.badge.transform, .3f, .3f); Sound.Play("place", .4f, 0f); });
        }

        void TapDish(HoldDish d)
        {
            if (d.count == 0)
            {
                // an empty dish passes the tap on to its pan: empty it, start it or clean it. Only a busy pan says wait.
                if (d.pan.state == CookState.Ready) Collect(d);
                else if (d.pan.state == CookState.Cooking) { Kick(d.pan.pot); Say("no_done"); }
                else TapCooker(d.pan);
                return;
            }
            if (Portion(d.pan.fill, ref d.count, d.plate, _playRoot.TransformPoint(D(d.x, DishY - 14f)))) { d.move++; RefreshDish(d); }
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
            if (targets.Count == 0) { Refuse(_basket); Say("no_plate"); return; }
            foreach (int index in targets) _plates[index].content = Item.Half(0);
            _selected = targets[0];
            Sound.Play("cut", .34f, 0f);
            LaterInShift(.055f, () => Sound.Play("breadSnap", .62f, 0f));
            Fx.Pop(_basket.transform, 0.06f);
            RefreshKitchen();
            foreach (int index in targets) Toss(_plates[index], _basket.bounds.center, Color.white, "Sandwich/plate_loaf", null);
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
            // A finished plate that nobody ordered used to swallow the tap without a word.
            if (_selected != index) Sound.Play("tap", 0.7f);
            else if (p.content != null && !p.matched && !(p.content.kind == Kind.Half && p.content.fills == 0)
                && !Array.Exists(_slots, c => WantedIndex(c, want => IsPrefix(p.content, want) || (want.kind == Kind.Special && Specials.Accepts(want.special, p.content))) >= 0))
                Say("no_want");
            _selected = index;
            RefreshKitchen();
            Fx.Pop(p.plate.transform, 0.05f, 0.18f);
        }

        void ServePlate(int index)
        {
            var plate = _plates[index];
            if (plate.open && plate.matched && plate.content != null) Serve(plate);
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
                tint.transform.localPosition = new Vector3(-300f * U, -300f * U, 0f);
                tint.transform.localScale = new Vector3((W + 600f) * U, (H + 600f) * U, 1f);
            }
            tint.sortingOrder = order;
            tint.color = hood == 2 ? new Color(0.10f, 0.12f, 0.34f, 0.13f) : hood == 1 ? new Color(0.62f, 0.30f, 0.40f, 0.06f) : Color.clear;
            tint.gameObject.SetActive(hood != 0);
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
        bool _extraUsed, _watched;       // the extra minute was had today; a video was watched in this day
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
            Spotlight(null, 0f);
            _hintArrow.gameObject.SetActive(false);
            StopSpeech();
            ClearCustomers();
            _cook.enabled = _robe.enabled = _ladleFront.enabled = true; _streak = 0; _lastServe = -99f; _upsetUntil = -1f; _dishes = _likes = 0; _broken = _bonus = false; if (_stamp != null) Kill(_stamp.gameObject);
            _fed = 0; _angry = 0; _coins = 0; _bankedCoins = 0; _perfect = 0; _wasted = 0; _tips = 0; _lastBurnFill = 0; _missedTea = 0; _serviceTime = 0f; _sales.Clear(); _dailyFastBonus = false; _weeklyPrizeEarned = false; _weeklyCreditedWeek = int.MinValue; _weeklyCredited = 0; _extraUsed = _watched = false; _endAt = -1f;
            _timeLeft = _variant == PlayVariant.Rush ? 60f : _def.clock;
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
            LayoutBleed();
            _hudRoot.gameObject.SetActive(true);
            ResetHud();
            _pose = "";                 // the outfit may have changed in the market
            CookPose("point");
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

        // The animation rate has to be a number in the log, not an impression: frames per second, every five seconds.
        static float _perfT;
        static int _perfFrames;

        void Update()
        {
            _perfFrames++;
            _perfT += Time.unscaledDeltaTime;
            if (_perfT >= 5f)
            {
                Debug.Log("[Maeda] perf " + (_perfFrames / _perfT).ToString("0.0") + " fps, "
                    + _mode + ", "
                    + Waiting() + " at counter, " + _leaving.Count + " leaving");
                _perfT = 0f; _perfFrames = 0;
            }
            FitCamera();
            // once, a few seconds in, when the play screen has been laid out and the ring and pin have been placed
            if (!_layoutLogged && Now > 3f && _playRoot != null && _playRoot.gameObject.activeInHierarchy) LogLayout();
            KeepAwake(_mode == Mode.Playing);
            TickPlateHold();
            HandleTaps();
            TickVolumeDrag();
            CookingSounds();
            WatchMode();
            CloudSave.Tick();
            DayAds.Tick(Save.Unlocked, _mode == Mode.Playing);
            Ads.Tick(Time.unscaledDeltaTime, JustPressed);
            TickCountdown();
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
            _robe.enabled = _cook.enabled;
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
                    if (!_coaching && Timed) _timeLeft = Mathf.Max(0, _timeLeft - dt);
                    Sound.Hurry(!_coaching && Timed && _timeLeft > 0f && _timeLeft < 15f);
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
            if (_cheerUntil > 0f && Now > _cheerUntil) { _cheerUntil = -1f; CookPose("point"); }
            TickCook();
            TickHint(dt);
            UpdateGlows();
            TickHud(dt);
            if (_variant != PlayVariant.Story && _shiftStarted && GameModes.Finished(_variant, _angry, _timeLeft))
            { FinishVariant(); return; }
            if (_variant == PlayVariant.Story && _endAt < 0f && _shiftStarted && !_coaching
                && (Timed ? _timeLeft <= 0f : _fed + _angry >= _def.total))
            {
                // the last cheer, the last coins, then the word the day ends on
                bool out_ = Timed;
                _endAt = _clock + (out_ ? 2.2f : 3.1f);
                foreach (var pile in _piles) pile.age = PileWait;
                LaterInShift(out_ ? .1f : 1.6f, () => { foreach (var pile in _piles) pile.age = PileWait; Stamp(out_ ? "end_time" : "end_day"); });
            }
            if (_endAt >= 0f && _clock >= _endAt) { if (Reached && !_broken) Win(); else Lose(); return; }

            RefreshClock();
        }

        // ---------------------------------------------------------------- balance bot

        /// <summary>
        /// Plays a level without drawing, faster than real time, to check it can be won: every <paramref name="reaction"/>
        /// seconds the bot taps where the in-game hint arrow would point (the next useful step). Returns
        /// "won stars timeLeft fed goal angry". Used by the editor's balance check, never in the game.
        /// </summary>
        public static Action<string> SimLog;

        /// <summary>What a finger presses when it goes for the arrow: the arrow sits on an object's top edge, so a little lower counts too.</summary>
        Hit HintHit(Vector2 t)
        {
            foreach (float dy in new[] { 0f, 10f, 20f, 32f })
            {
                Hit best = null;
                var w = new Vector2(t.x * U, (H - t.y - dy) * U);
                foreach (var h in _hits)
                    if (h.layer == Layer.Play && h.active() && h.rect().Contains(w) && (best == null || h.priority > best.priority)) best = h;
                if (best != null) return best;
            }
            return null;
        }

        /// <summary>
        /// Plays a day's lesson the way a real player may: everything is put on the fire at once and the arrow is ignored
        /// for a while. All of it must be done by then, and following the arrow afterwards must still finish the lesson.
        /// </summary>
        public string LessonCheck(int level)
        {
            Init();
            Random.InitState(level);
            StartLevel(level);
            ClosePanel();
            _layer = Layer.Play; _mode = Mode.Playing;
            BeginCoach(); _shiftStarted = true;
            const float dt = 1f / 30f;
            for (int i = 0; i < 60; i++) { Fx.Step(dt); Step(dt); }
            foreach (var c in new[] { _fries, _taameya, _boil }) if (c.unlocked) TapCooker(c);
            if (_def.tea) TapKettle();
            TapBasket(); TapFoul(); _selected = 0; RefreshKitchen();
            float clock = _timeLeft;
            for (int i = 0; i < 30 * 12; i++) { Fx.Step(dt); Step(dt); }
            var stuck = new List<string>();
            foreach (var c in new[] { _fries, _taameya, _boil }) if (c.unlocked && c.state != CookState.Ready) stuck.Add(c.name + " " + c.state);
            if (_def.tea && Cups == 0) stuck.Add("tea");
            if (!Mathf.Approximately(clock, _timeLeft) && _coaching) stuck.Add("the clock ran");
            string last = "";
            for (int i = 0; i < 30 * 90 && _coaching; i++)
            {
                Fx.Step(dt); Step(dt);
                if (i % 18 != 0) continue;
                var t = NextHint();
                last = _hintKey;
                if (t == null) continue;
                if (_hintKey == "discard") { if (Selected != null) { Selected.content = null; RefreshKitchen(); } continue; }
                var hit = HintHit(t.Value);
                if (hit != null) hit.tap(); else last += " (nothing under the arrow)";
            }
            if (_coaching) stuck.Add("lesson never ends, last step " + last);
            return stuck.Count == 0 ? "ok" : string.Join("; ", stuck);
        }

        public string Simulate(int level, float reaction, int seed)
        {
            Init();
            Random.InitState(seed);
            StartLevel(level);
            ClosePanel();
            _layer = Layer.Play;
            _mode = Mode.Playing;
            const float dt = 1f / 30f;
            float next = reaction, limit = 300f;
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
                Hit best = HintHit(t.Value);
                if (SimLog != null)
                {
                    var cust = new System.Text.StringBuilder();
                    foreach (var c in _slots) if (c != null) cust.Append($"[x{c.x:0}->{c.targetX:0} p{c.patience:0} items{c.items?.Count}]");
                    SimLog($"t{_clock:0.0} target({t.Value.x:0},{t.Value.y:0}) hit={(best == null ? "none" : best.rect().ToString())} fed{_fed} plates[{string.Join(",", _plates.ConvertAll(pl => pl.open ? (pl.content == null ? "_" : pl.content.kind.ToString()) : "x"))}] {cust}");
                }
                if (best != null) { _shiftStarted = true; best.tap(); }
            }
            bool won = _mode == Mode.Won;
            return $"{(won ? 1 : 0)} {stars} {_clock:0} {Progress} {Target} {_angry} {_fed} {(_broken ? 1 : 0)}";
        }

        /// <summary>Three stars: nobody left angry and nothing burnt. Two: one slip. One: the goal was reached all the same.</summary>
        internal static int StarsFor(int lost, int burnt) => lost + burnt == 0 ? 3 : lost + burnt == 1 ? 2 : 1;

        void Win()
        {
            int stars = StarsFor(_angry, _burnt);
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
            ShowVariantResult(stars);
            var p = _panel;
            Sound.Play(stars > 0 ? "win" : "lose", .9f, 0f);
            if (stars > 0) Later(1.1f, () => { if (_panel == p) Sound.Uncle("madad_win", "madad_long"); });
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
            ShowWebResult(false, 0);
        }

        // ---------------------------------------------------------------- HUD

        // .round in the web's stylesheet: 12em = 46.8 across, a 0.68em #ffda60 border, the cyan gradient
        // (#48eeff, #07bce4 at half, #0774bf just past it) and a 0.52em #562015 shade outside the border
// Measured on the web's own play screen at 2 px per design unit: the blue disc is 42 across, its gold border 3.3,
        // the #562015 shade ring 2.5, and the HUD's em is 4.8 (the 10.4em .round in .pauseRow is 50 across with the
        // border on). Ours was a 46.8 disc at 78, which drew the button a tenth too big and 7.75 right of the web's.
        const float RoundBtnSize = 43f, RoundBtnBorder = 2.2f, RoundBtnShade = 2.2f, HudEm = 4.8f;
        const float RoundBtnOut = RoundBtnSize + 2f * (RoundBtnBorder + RoundBtnShade);
        /// <summary>Width in design units of everything drawn under a group.</summary>
        static float GroupWidth(Transform g)
        {
            bool any = false;
            Bounds b = default;
            foreach (var r in g.GetComponentsInChildren<SpriteRenderer>())
            {
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            // in its parent's units: a sheet is still springing open while its numbers are being laid out
            return any ? b.size.x / U / (g.parent != null ? Mathf.Max(.01f, Mathf.Abs(g.parent.lossyScale.x)) : 1f) : 0f;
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

        void RememberLesson()
        {
            if (_variant != PlayVariant.Story) return;
            PlayerPrefs.SetInt("maeda.lesson." + _level, 1);
            PlayerPrefs.Save();
        }

        void StartAfterIntro(bool guided, bool remember)
        {
            if (remember) RememberLesson();
            if (_panel != null) SheetOut();
            _layer = Layer.Play; _mode = Mode.Playing;
            Sound.Street(true);
            void Go() { if (guided) BeginCoach(); else Sound.Uncle("yalla", "ya_waly"); }
            if (_variant == PlayVariant.Story && Application.isPlaying) GoalCard(Go); else Go();
        }

        void Pause()
        {
            _mode = Mode.Paused;
            StopSpeech();
            Sound.Play("button", ClickVolume);
            Sound.Street(false);
            ShowSettings(true);
        }


        void ShowWin(int stars)
        {
            ShowWebResult(true, stars);
        }

        internal static string SuccessTip(int lost, int burnt)
            => lost + burnt == 0 ? "perfect" : lost == 0 ? "all_burn" : burnt == 0 ? "serve_all" : "no_burn";

        /// <summary>Why the day was lost, the most useful reason first.</summary>
        internal static string FailureTip(Rule broken, Aim aim, int lastBurnFill, int missedTea, int teaRank, int lost, bool clock, float part)
        {
            if (broken != Rule.None) return broken == Rule.NoBurn ? "rule_burn" : broken == Rule.NoBin ? "rule_bin" : "rule_loss";
            if (lastBurnFill == Fill.Fries) return "burn_fries";
            if (lastBurnFill == Fill.Taameya) return "burn_falafel";
            if (missedTea > 0 && teaRank < Upgrades.Steps) return "tea";
            if (lost > 1) return "lost";
            return aim == Aim.Likes ? "likes" : part >= .75f ? "short" : clock ? "timeout" : aim == Aim.Coins ? "combo" : "timeout";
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
            if (won)
            {
                Haptics.Play(Haptics.Kind.Success); CookPose("cheer");
                // he is on the card with his thumb up, so the one behind the counter steps out until the next day starts
                _cook.enabled = _robe.enabled = _ladleFront.enabled = false;
            }
            Later(won ? 1.1f : .9f, () =>
            {
                if (_fading || _panel != p || _mode != (won ? Mode.Won : Mode.Lost)) return;      // not once the player is leaving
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
            if (!won && _def.aim == Aim.Coins) Fit(Spr(p, "UI/icon_coin", OPanelItem), centre - 80f, 191f, 29f, 29f);
            else if (_def.aim == Aim.Dishes) FitFood(Spr(p, "Sandwich/plate_foul", OPanelItem), centre - 82f, 191f, 46f, 30f);
            else Fit(Spr(p, _def.aim == Aim.Likes ? "Kit/mood_heart" : "Web/result-smile", OPanelItem), centre - 78f, 191f, 29f, 29f);
            // left: how far the goal got (on a money day the coins say it, so there it is the customers served)
            bool money = _def.aim == Aim.Coins;
            string part = !won ? Progress + "/" + Target : money ? _fed + "/" + (_fed + _angry) : Progress + "/" + Target;
            var score = Number(p, part, centre - 30f, 191f, OPanelItem, part.Length > 4 ? 19f : 23f);
            Fit(Spr(p, "UI/icon_coin", OPanelItem), centre + 30f, 191f, 27f, 27f);
            Transform coins = null; int counted = -1;
            void ShowCoins(int n)
            {
                if (n == counted || p == null) return;
                counted = n;
                if (coins != null) Kill(coins.gameObject);
                coins = Number(p, "+" + n, centre + 72f, 191f, OPanelItem, 23f);
                foreach (var digit in coins.GetComponentsInChildren<SpriteRenderer>()) digit.color = Hex(0x7b350e);
            }
            ShowCoins(0);
            int earned = _coins; float tally = -.35f;
            Fx.Run(dt =>        // the coins count up as the stars land
            {
                if (p == null || counted > earned) return false;
                tally += dt;
                ShowCoins(Mathf.RoundToInt(earned * Fx.EaseOut(Mathf.Clamp01(tally / .8f))));
                if (tally < .8f) return true;
                Fx.Pop(coins, .18f, .3f); if (earned > 0) Sound.Play("coin", .5f);
                return false;
            });
            foreach (var digit in score.GetComponentsInChildren<SpriteRenderer>()) digit.color = Hex(0x7b350e);

            bool opensHood = won && _level % LevelDef.Count == 0 && _level < LevelDef.Total;
            string tip = _weeklyPrizeEarned ? "Text/weekly_prize_earned" : _dailyFastBonus ? "Kit/w_rt_fast"
                : opensHood ? "Text/hood_unlocked_" + LevelDef.HoodOf(_level + 1)
                : "Kit/w_rt_" + (won ? SuccessTip(_angry, _burnt) : FailureTip(_broken ? _def.rule : Rule.None, _def.aim, _lastBurnFill, _missedTea, Upgrades.Level("up_plates"), _angry, Timed, (float)Progress / Mathf.Max(1, Target)));
            Fit(Spr(p, tip, OPanelItem), centre, 224f, 330f, 24f);
            ResultReward(p, won, centre, ShowCoins);
            if (CanBuyUpgrade())
            {
                // straight to the market while the coins are fresh, instead of home first
                float shopX = won ? 291f : 243f;
                KitRound(p, "shop", shopX, 93f, () => LeaveDay(() => { ShowHome(); _marketFromHome = true; ShowShop(); }));
                Center(Spr(p, "Kit/dot", OPanelItem + 6), shopX + 14f, 79f, 15f);
            }
            SheetIn(p);

            float receiptX = won ? 597f : 552f;
            AddHit(Layer.Panel, receiptX, 76f, 74f, 34f, ShowReceipt, null, 3);
            AddHit(Layer.Panel, won ? 320f : 314f, 247f, 62f, 58f,
                () => { Sound.Play("button", ClickVolume); LeaveDay(ShowHome); }, null, 3);
            if (won)
            {
                AddHit(Layer.Panel, 386f, 247f, 62f, 58f,
                    () => { Sound.Play("button", ClickVolume); ClosePanel(); StartLevel(_level); }, null, 3);
                AddHit(Layer.Panel, 454f, 247f, 158f, 58f, () =>
                {
                    Sound.Play("button", ClickVolume);
                    if (_level < LevelDef.Total) LeaveDay(() => { ClosePanel(); StartLevel(_level + 1); });
                    else LeaveDay(ShowJourneyFromGame);
                }, null, 3);
            }
            else AddHit(Layer.Panel, 382f, 247f, 150f, 58f,
                () => { Sound.Play("button", ClickVolume); ClosePanel(); StartLevel(_level); }, null, 3);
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



        SpriteRenderer HomeImage(string name, float x, float y, float w, float h, int order)
            => Stretch(Spr(_mapRoot, "Web/home-" + name, order), x + w / 2f, y + h / 2f, w, h);

        void ShowHome() => ShowHome(true);

        void ShowHome(bool arriving)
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
            if (arriving) Fx.SpringIn(brand.transform, .55f, .35f);
            // the play button is one object: its face, the word and the day breathe together around its middle
            var play = new GameObject("home play").transform; play.SetParent(_mapRoot, false); play.localPosition = D(PlayX, PlayY);
            var playFace = new GameObject("face").transform; playFace.SetParent(play, false); playFace.localPosition = -D(PlayX, PlayY);
            Stretch(Spr(playFace, "Kit/home_play", OStation + 4), PlayX, PlayY, 220f, 110f);
            var day = Stretch(Spr(playFace, "Kit/home_day", OStation + 5), PlayX, PlayY + 18.3f, 44f, 20.2f);
            var number = Number(playFace, Save.Unlocked.ToString(), PlayX, PlayY + 18.3f, OStation + 5, 16f);
            foreach (var digit in number.GetComponentsInChildren<SpriteRenderer>()) digit.color = Hex(0xffd93a);
            const float DayWord = 27f, DayGap = 6f; float digits = GroupWidth(number);
            day.transform.localPosition += new Vector3((digits + DayGap) / 2f * U, 0f, 0f);
            number.localPosition -= new Vector3((DayWord + DayGap) / 2f * U, 0f, 0f);
            var levels = Stretch(Spr(_mapRoot, "Kit/home_levels", OStation + 4), 419f, 317f, 88f, 109f);
            var shop = Stretch(Spr(_mapRoot, "Kit/home_shop", OStation + 4), 713f, 317f, 88f, 109f);
            var journal = HomeImage("journal", 346f, 0f, 152f, 71f, OStation + 4);
            var decorate = HomeImage("decorate", 678f, 0f, 149f, 71f, OStation + 4);

            var gear = Center(Spr(_mapRoot, "Text/round_btn_dark", OStation + 5), 70.6f, 37.4f, 46.8f);
            Center(Spr(_mapRoot, "Fx/gear", OStation + 6), 70.6f, 37.4f, 26f);
            AddHit(Layer.Map, gear, ShowSettingsFromHome, null, 2, 3f);
            var today = Center(Spr(_mapRoot, "Kit/round_gift", OStation + 5), 70.6f, 92f, 60f);
            AddHit(Layer.Map, 42f, 65f, 57f, 55f, () => HomeAction(() => ShowToday()), null, 2);
            if (TodayWaiting) Fx.Pop(Center(Spr(_mapRoot, "Kit/dot", OStation + 6), 87f, 76f, 18f).transform, .3f, .5f);
            if (Extras.AnyAchClaimable) Center(Spr(_mapRoot, "Kit/dot", OStation + 6), 366f, 17f, 18f);
            if (CanBuyUpgrade()) Fx.Pop(Center(Spr(_mapRoot, "Kit/dot", OStation + 6), 740f, 278f, 18f).transform, .3f, .5f);
            // the gift opens by itself once a day, but never over a brand new player's first look at the game
            if (Extras.GiftWaiting && !_giftShown && Save.Unlocked > 1 && Application.isPlaying && !AutoPlay)
                Later(1.1f, () =>
                {
                    if (_giftShown || !_homeActive || _panel != null || _mode != Mode.Map || _fading) return;
                    _giftShown = true; ShowToday();
                });
            // The web overlaps the coin counter and decoration button; the counter sits in the open space here.
            Center(Spr(_mapRoot, "Text/chip_dark", OStation + 4), 584f, 31f, 30f);
            Center(Spr(_mapRoot, "UI/icon_coin", OStation + 5), 620f, 31f, 19f);
            _homeCoins = Number(_mapRoot, Save.Coins.ToString(), 570f, 32f, OStation + 5, 25f);
            var plus = Center(Spr(_mapRoot, "Kit/round_plus", OStation + 6), 518f, 31f, 33f);
            AddHit(Layer.Map, 499f, 9f, 145f, 44f, () => HomeAction(() => { Fx.Pop(plus.transform, -.07f, .14f); ShowCoins(BackHome); }), null, 3);
            AddHit(Layer.Map, PlayX - 104f, PlayY - 50f, 208f, 100f, () => HomeAction(() => Go(() => StartLevel(Save.Unlocked))), null, 2);
            AddHit(Layer.Map, 381f, 264f, 77f, 106f, () => HomeAction(() => { Fx.Pop(levels.transform, -.07f, .14f); _journeyHood = LevelDef.HoodOf(Save.Unlocked); ShowJourney(false); }), null, 2);
            AddHit(Layer.Map, 674f, 264f, 77f, 106f, () => HomeAction(() => { _marketFromHome = true; Fx.Pop(shop.transform, -.07f, .14f); ShowShop(); }), null, 2);
            AddHit(Layer.Map, 362f, 11f, 120f, 36f, () => HomeAction(() => { Fx.Pop(journal.transform, -.07f, .14f); ShowModes(); }), null, 2);
            AddHit(Layer.Map, 694f, 11f, 116f, 36f, () => HomeAction(() => { Fx.Pop(decorate.transform, -.07f, .14f); ShowFinish(Weekly.Finish, true); }), null, 2);
            AnimateHome(heroRoot, play);
        }

        const float PlayX = 566f, PlayY = 310f;
        static float _homeTime;       // carries on when the home is redrawn behind a closing sheet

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

        void AnimateHome(Transform heroRoot, Transform play)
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
            Fx.Run(dt =>
            {
                if (!_homeActive || heroRoot == null || play == null) return false;
                float time = _homeTime += dt;
                float breathe = .5f - .5f * Mathf.Cos(2f * Mathf.PI * time / 3.2f);
                heroRoot.localScale = new Vector3(1f, 1f - .019f * breathe, 1f);
                heroRoot.localRotation = Quaternion.Euler(0f, 0f, -.55f * breathe);
                float invite = .5f - .5f * Mathf.Cos(2f * Mathf.PI * time / 2.5f);
                // a soft cushion: it swells, and every few seconds it gives a small wobble to call the finger
                float beat = Mathf.Repeat(time, 5f), wobble = beat < .9f ? Mathf.Sin(beat * 14f) * (1f - beat / .9f) : 0f;
                play.localScale = new Vector3(1f + .03f * invite + .022f * wobble, 1f + .03f * invite - .03f * wobble, 1f);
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
            bool arriving = _panel == null || _panel.name != "journey";
            _journeyZoom = zoom;
            _journeyHood = Mathf.Clamp(_journeyHood, 0, 6);
            var behind = LiftBackdrop();
            ClosePanel();
            _panel = new GameObject("journey").transform;
            _panel.SetParent(_overlayRoot, false);
            _panelBody = _panel;
            _layer = Layer.Panel;
            Backdrop(_panel, behind);
            // The capture is a 714 x 330 region at 1.5 px per unit; the page puts the sheet's paper at y 75 and ours
            // landed at 67, so the whole panel sits 8 units lower than it used to.
            Stretch(Spr(_panel, "Web/journey-frame", OPanel), 422f, 195f, 714f, 330f);
            PanelDismiss(_panel, () =>
            {
                Sound.Play("button", ClickVolume);
                _journeyHood = LevelDef.HoodOf(Save.Unlocked);
                SheetOut(); _layer = Layer.Map;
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
                SheetOut(); _layer = Layer.Map;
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
                            () => { Sound.Play("button", ClickVolume); Go(() => { ClosePanel(); StartLevel(day); }); }, null, 2);
                    }
                    else
                        AddHit(Layer.Panel, xs[i] - 32f, ys[i] - 32f, 64f, 64f, () => JourneyLocked(pin), null, 2);
                }
                var back = Stretch(Spr(_panel, "Web/journey-back", OPanel + 5), 159f, 132f, 72f, 42f);
                AddHit(Layer.Panel, back, () => { Sound.Play("button", ClickVolume); ShowJourney(false); }, null, 4, 4f);
            }
            if (arriving) SheetIn(_panel);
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

        // The old map repeated the journey on art this game no longer has. Home is the one place everything returns to.
        void ShowMap() => ShowHome();


        // ---------------------------------------------------------------- the market



        // ---------------------------------------------------------------- the cart's decorations in play



        int _shopPage;
        int _shopRevision;
        float _lastShopPurchase = -10f;

        Transform _shopHint;
        static readonly string[] ShopKeys = { "up_fpan", "up_plates", "up_foul", "up_egg", "up_falafel", "up_greens" };
        static readonly string[] ShopArtKeys = { "fries", "tea", "foul", "egg", "falafel", "greens" };
        internal static string ShopCard(string key) => ShopArtKeys[Array.IndexOf(ShopKeys, key)];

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

        /// <summary>Buys the cart expansion from the store row, at the page's own extensionCost.</summary>
        void BuyExpansion(SpriteRenderer target)
        {
            if (Save.Expanded) return;
            if (!Save.CanExpand) { Sound.Play("button", ClickVolume); ShowExpansion(); return; }
            if (Save.Coins < 400) { ShopNotice(target); return; }
            if (!Save.SetExpanded(true)) { ShopNotice(target); return; }      // the coins go only once the cart has grown
            Save.Coins -= 400;
            Sound.Play("unlock", .8f); Haptics.Play(Haptics.Kind.Success);
            RefreshHomeCoins();
            CloudSave.Touch(); PlayerPrefs.Save();
            ShowShop();
        }


        static readonly float[] SkipTimerX = { 377.66f, 374.66f, 371.45f, 373.34f, 382.04f, 360.84f };
        // The web buttons shift as the price text changes; keep the touch boundary in their visible gap.
        internal static float SkipButtonSplit(int cost) => cost <= 0 ? 401f : cost < 10 ? 389f : cost <= 29 ? 385f : 406f;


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

        /// <summary>
        /// Leaves the result card of a finished day. This is the only way out that may pass an ad (DayAds has the rule); the
        /// retry button does not come through here.
        /// </summary>
        void LeaveDay(Action change) => Go(change, DayAds.Allowed(_level, Save.Unlocked, _watched));

        /// <summary>Did a finger or the mouse go down on the game itself this frame?</summary>
        static bool JustPressed => (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
            || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);

        /// <summary>Fades to dark, swaps the screen, fades back. With an ad allowed and waiting, it shows while the screen is dark.</summary>
        void Go(Action change, bool adAllowed = false)
        {
            if (_fading) return;
            if (!Application.isPlaying) { change(); return; }
            var ad = adAllowed && DayAds.Ready ? new AdBreak() : null;
            _fading = true;
            if (_fader == null)
            {
                _fader = Block(_root, -400f, -400f, W + 800f, H + 800f, Hex(0x2a140c), 300);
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
                    if (t < 0.16f) return true;
                    if (ad != null)
                    {
                        // the card goes first, and with it whatever عم إبراهيم was about to say
                        if (!ad.Begun) { StopSpeech(); ClosePanel(); }
                        if (!ad.Step(dt, JustPressed)) return true;
                    }
                    swapped = true; t = 0f; change();
                    return true;
                }
                _fader.color = new Color(_fader.color.r, _fader.color.g, _fader.color.b, 1f - Mathf.Clamp01(t / 0.22f));
                if (t >= 0.22f) { _fader.gameObject.SetActive(false); _fading = false; return false; }
                return true;
            });
        }

        bool _giftShown;




        // ---------------------------------------------------------------- the helping arrow

        float _hintIdle, _arrowT;
        float _coachLost;        // how long a lesson has had nothing to point at

        void BeginCoach()
        {
            _coaching = true; _coachLost = 0f;
            _hintIdle = 0f;
            _coachSkip.gameObject.SetActive(true);
            if (_tagTea != null) _tagTea.gameObject.SetActive(false);      // the board at the top says it already
            Guide("");
        }

        void EndCoach()
        {
            if (_coaching && !_teaCoach) RememberLesson();
            if (_coaching && _def.tea && (_teaCoach || _def.n == 2)) RememberTea();
            _coaching = _teaCoach = false;
            _hintIdle = 0f;
            if (_coachSkip != null) _coachSkip.gameObject.SetActive(false);
            if (_hintArrow != null) _hintArrow.gameObject.SetActive(false);
            Spotlight(null, 0f);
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
            // a lesson with nothing left to show must hand the day back, or the clock would stand still for good
            _coachLost = _coaching && !target.HasValue && _hintKey == "" ? _coachLost + dt : 0f;
            if (_coachLost > 6f) { EndCoach(); return; }
            string say = Now < _guideFlashUntil ? _guideFlash
                : _hintKey == "discard" && target.HasValue ? "discard"
                : _coaching && (target.HasValue || _hintKey == "wait" || _hintKey == "wait_fill") ? _hintKey
                : _hintIdle > wait && guided != null && (guided.Length == 0 || Array.IndexOf(guided, _hintKey) >= 0 || _hintKey == "refill" || _hintKey == "wait_fill")
                  && (target.HasValue || _hintKey == "wait" || _hintKey == "wait_fill") ? _hintKey : "";
            Guide(_coaching ? "" : say);
            Spotlight(target, dt);
            if (_hintArrow == null) return;
            _hintArrow.gameObject.SetActive(target.HasValue);
            if (!target.HasValue) return;
            _arrowT += dt * 6f;
            // the finger comes from below, so it never hides the name or the food it points at
            float press = Mathf.Max(0f, Mathf.Sin(_arrowT));
            Center(_hintArrow, target.Value.x + 19f + 5f * press, target.Value.y + 34f + 7f * press, 50f - 3f * press);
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
                case 4: case 5: return new[] { "egg", "take", "dish_egg", "wait" };
                case 6: return new[] { "bowl" };
                case 7: return new[] { "taameya", "take_pan", "dish_falafel", "wait" };
                case 9: return new[] { "foul", "taameya", "take_pan", "dish_falafel", "wait" };
                case 12: return new[] { "egg", "take", "dish_egg", "wait", "tahini" };
                case 11: return new[] { "tahini" };
                case 14: return new[] { "shatta" };
                case 16: return new[] { "tahini", "shatta" };
                case 19: case 20: case 21: case 22: case 23: case 24:
                    return new[] { "lettuce", "tomato", "tahini", "shatta" };
                case 25: case 28: case 31: case 34: case 37:
                case 40: case 43: case 46: case 49: case 53:
                    return new[] { "feature", "bread", "foul", "bowl", "egg", "taameya", "tea", "boil_tea", "take", "dish_egg", "take_pan", "dish_falafel", "wait", "pick", "plate" };
                default: return null;
            }
        }

        /// <summary>Shows one line in a speech bubble beside عم إبراهيم (or hides it for ""), springing in when it changes.</summary>
        void Guide(string key)
        {
            if (_guide == null)
            {
                _guide = Spr(_playRoot, "Kit/guide_bread", OBubble + 4);
                _guide.gameObject.SetActive(false);
            }
            if (key == _guideShown) return;
            _guideShown = key;
            var art = key == "" ? null : Art("Kit/guide_" + key);
            _guide.gameObject.SetActive(art != null);
            if (art == null) return;
            _guide.sprite = art;
            // over his head, its tail pointing down at him; the first customer's place starts right of it
            FitCenter(_guide, 0f, 62f, 172f);
            float wide = WidthOf(_guide), tall = art.bounds.size.y / U * _guide.transform.localScale.y;
            Center(_guide, Mathf.Max(92f, wide / 2f - 4f), 94f - tall / 2f, tall);
            Fx.Pop(_guide.transform, 0.1f, 0.2f);
        }

        /// <summary>A line that stays up for a moment whatever the hint says (praise after the first plate).</summary>
        void GuideFlash(string key, float seconds)
        {
            _guideFlash = key;
            _guideFlashUntil = Now + seconds;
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
            Vector2 PlateTopPt(PrepPlate pl) => K(pl.x + 44f * pl.k, pl.y - PlateH * pl.k / 2f + 4f);

            _hintKey = ""; _waitOn = null;
            Customer c = null; int i = -1;
            if (_coaching)
            {
                foreach (var guest in _slots)
                {
                    if (!LessonGuest(guest)) continue;
                    int wanted = WantedIndex(guest, item => !_teaCoach || item.kind == Kind.Tea);
                    if (wanted >= 0) { c = guest; i = wanted; }
                    break;
                }
                if (c == null) return null;
                if (!_teaCoach) foreach (var pl in _plates)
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
                    if (TeaOnItsWay) { _hintKey = "wait"; _waitOn = _kettle; return null; }
                    _hintKey = Cups > 0 ? "feature" : "boil_tea";
                    return Top(Cups > 0 ? _feature : _kettle, 8f);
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
                if (TeaOnItsWay) { _hintKey = "wait"; _waitOn = _kettle; return null; }
                var glass = ReadyGlass();
                _hintKey = glass != null ? "tea" : "boil_tea"; return Top(glass != null ? glass.art : _kettle, 10f);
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
                    if ((missing & ck.fill) != 0) return DishHint(DishOf(ck));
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
            if (want.dish == DishKind.Eggs) return DishHint(_eggDish);
            return null;
        }

        internal static string SupplyGuide(int left, float timer, string ingredient)
            => timer > 0f ? "wait_fill" : left <= 0 ? "refill" : ingredient;

        Vector2? SupplyHint(SpriteRenderer station, int left, float timer, string ingredient)
        {
            _hintKey = SupplyGuide(left, timer, ingredient);
            if (_hintKey == "wait_fill") { _waitOn = station; return null; }
            var bounds = station.bounds;
            return new Vector2(bounds.center.x / U, H - bounds.max.y / U + 14f);
        }

        Vector2? CookerHint(Cooker ck)
        {
            var pan = new Vector2(ck.potX, ck.PanY + (18f - StationArtH) * ck.k);
            if (ck.state == CookState.Ready) { _hintKey = ck == _boil ? "take" : "take_pan"; return pan; }
            if (ck.state == CookState.Burnt) { _hintKey = "clean"; return pan; }
            if (ck.state == CookState.Cooking)
            {
                _hintKey = "wait"; _waitOn = ck.pot;
                return null;
            }
            _hintKey = ck == _boil ? "egg" : ck == _taameya ? "taameya" : "fries";
            return pan;
        }

        /// <summary>Fries, falafel and eggs come from their big dish; an empty dish sends the player to its pan.</summary>
        Vector2? DishHint(HoldDish d)
        {
            if (d.count == 0) return CookerHint(d.pan);
            _hintKey = "dish_" + d.key;
            return new Vector2(d.x, DishY - 22f * DishK);
        }

        Vector2? DishSource(DishKind d)
        {
            Vector2 Top(SpriteRenderer sr) { var b = sr.bounds; return new Vector2(b.center.x / U, H - b.max.y / U + 6f); }
            switch (d)
            {
                case DishKind.Foul: return SupplyHint(_stations[_foulStation].sr, _beans, _refill, "bowl");
                case DishKind.Taameya: return DishHint(_falafelDish);
                case DishKind.Eggs: return DishHint(_eggDish);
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
            if (!paused) { CloudSave.Back(); Purchases.Refresh(); }       // the internet may be back, and a purchase with it
        }

        // ---------------------------------------------------------------- camera and setup

        int _sw, _sh;
        Rect _safe;

        // The design frame is 844x390. On a phone whose screen is a different shape, or whose safe area pushes the
        // frame in, there is room left over around it. These two copies of the street and the ground, blown up to
        // cover the whole screen, fill that room, so the picture runs to every edge.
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
            LayoutBleed();
        }

        void LayoutBleed()
        {
            PlaceStreet();
            if (_bleedWall == null || _cam == null) return;
            // On the home screen the sky and the table simply go on, in their own light. In the kitchen the wood under the
            // cart steps back, so that the eye stays on the food.
            _bleedWall.color = _bleedGround.color = _playRoot != null && _playRoot.gameObject.activeSelf ? new Color(.62f, .62f, .66f) : Color.white;
            float visH = _cam.orthographicSize * 2f;
            float visW = visH * _cam.aspect;
            // The street covers the whole screen and the worktop everything below the design. Both are sized by their own
            // pictures: they used to be scaled as if each were the size of the design, so neither reached the edges.
            var mid = _cam.transform.position;
            float x0 = mid.x - visW / 2f - .1f, y0 = mid.y - visH / 2f - .1f;
            if (_bleedWall.sprite != null)
            {
                var b = _bleedWall.sprite.bounds;
                float k = Mathf.Max((visW + .2f) / b.size.x, (visH + .2f) / b.size.y);
                _bleedWall.transform.localScale = Vector3.one * k;
                _bleedWall.transform.position = new Vector3(mid.x - b.center.x * k, mid.y - b.center.y * k, 0f);
            }
            if (_bleedGround != null && _bleedGround.sprite != null)
            {
                var b = _bleedGround.sprite.bounds;
                float tall = H * U * .4f - y0, kx = (visW + .2f) / b.size.x, ky = tall / b.size.y;
                _bleedGround.transform.localScale = new Vector3(kx, ky, 1f);
                _bleedGround.transform.position = new Vector3(mid.x - b.center.x * kx, y0 + tall / 2f - b.center.y * ky, 0f);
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
            CloudSave.Changed += () => { if (CloudSave.Google && _mode == Mode.Map) _hood = LevelDef.HoodOf(Save.Unlocked); if (_mode == Mode.Map && _panel == null && _mapRoot != null && _mapRoot.gameObject.activeSelf) { if (_homeActive) ShowHome(); else ShowMap(); } };
            GoogleSave.Turned += GoogleTurned;
            CloudSave.Start();
            Purchases.Changed += StoreChanged;
            if (Application.isPlaying && (!Application.isBatchMode || StoreCheck) && !AutoPlay) Purchases.Start();      // not while the cloud check walks the menus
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
                            if (customer == null || customer.leaving || !customer.here) continue;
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
                if (!_expanded || _plates.FindAll(plate => plate.open).Count != 4)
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
                            || (Sound.CurrentMusic != "day1" && Sound.CurrentMusic != "day2")) return false;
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
                        keys.Add(upgrade.save); keys.Add(upgrade.save + ".target"); keys.Add(upgrade.save + ".until");
                    }
                    var saved = new Dictionary<string, (bool exists, int value)>();
                    foreach (string key in keys) saved[key] = (PlayerPrefs.HasKey(key), PlayerPrefs.GetInt(key, 0));
                    bool hadStamp = PlayerPrefs.HasKey("maeda.cloud.stamp");
                    string oldStamp = PlayerPrefs.GetString("maeda.cloud.stamp", "");
                    int oldPage = _shopPage; float oldPurchase = _lastShopPurchase; bool oldFromHome = _marketFromHome;
                    bool passed = false;
                    try
                    {
                        PlayerPrefs.SetInt("maeda.unlocked", 4); PlayerPrefs.SetInt("maeda.coins", 1000);
                        PlayerPrefs.SetInt("maeda.expanded", 0);
                        for (int day = 1; day <= LevelDef.Total; day++) PlayerPrefs.SetInt("maeda.stars." + day, 0);
                        Upgrades.SetAll(0);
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
                        if (Upgrades.Level("up_egg") != 1 || Save.Coins != 940) return false;
                        _lastShopPurchase = -10f; buy = At(587f, 299f);
                        if (buy == null) return false;
                        buy.tap();
                        if (!Upgrades.Pending(egg) || Save.Coins != 790) return false;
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
                        if (Upgrades.Pending(egg) || Upgrades.Level("up_egg") != 2 || Save.Coins != 740) return false;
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
                    ShowWebResult(false, 0);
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
                        + " weeklyOpen=" + weeklyOpen + " designGrid=" + designGrid);
                    if (applied && artwork && lamps && weeklyOpen && designGrid)
                        Debug.Log("[Maeda] weekly flow passed");
                    return false;
                }
                if (flow == "priority")
                {
                    if (_slots[0] == null || _slots[1] == null || _slots[2] == null) return true;
                    var first = _slots[0]; var other = _slots[1]; var gift = _slots[2];
                    foreach (var guest in new[] { first, other, gift })
                    {
                        PutAtCounter(guest);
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
                    first.talkUntil = Now + 10f;
                    Pause();
                    bool pauseSilencedSpeech = first.talkUntil == 0f;
                    Hit resumePause = null; var pausePoint = new Vector2(640f * U, (H - 315f) * U);
                    foreach (var hit in _hits)
                        if (hit.layer == Layer.Panel && hit.active() && hit.rect().Contains(pausePoint)) resumePause = hit;
                    resumePause?.tap();
                    bool pauseResumed = _mode == Mode.Playing && _panel == null;
                    first.talkUntil = Now + 10f;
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
                    bool volumePaused = _mode == Mode.Paused && _panel != null;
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
                    var student = _slots[0]; PutAtCounter(student); student.gift = false; student.patience = .1f;
                    foreach (var guest in _slots) if (guest != null) guest.arrivalId = guest == student ? 0 : 2;
                    student.items = new List<Item> { Item.Teas(1) }; student.served = new bool[1];
                    SetCups(0); _heat = 3f; _fries.state = CookState.Cooking; _fries.t = 0f;
                    BeginCoach();
                    _shiftStarted = true;
                    float timeBefore = _timeLeft;
                    Step(.25f);
                    bool frozen = Mathf.Approximately(timeBefore, _timeLeft);
                    bool kitchenRuns = _heat < 3f && _fries.t > 0f;
                    var refillPoint = SupplyHint(_stations[_foulStation].sr, 0, 0f, "foul");
                    bool refillHint = refillPoint.HasValue && _hintKey == "refill";
                    var waitingPoint = SupplyHint(_stations[_foulStation].sr, 0, 1f, "foul");
                    bool waitingHint = !waitingPoint.HasValue && _hintKey == "wait_fill";
                    for (int i = 0; i < _plates.Count; i++) _plates[i].content = null;
                    _selected = 0; _plates[0].content = Item.Half(Fill.Foul);
                    TapBasket();
                    bool breadSelection = _selected == 1 && _plates[1].content != null && _plates[1].content.fills == 0
                        && _plates[2].content != null && _plates[2].content.fills == 0;
                    _selected = 0; _taameya.state = CookState.Ready; _taameya.inPot = 2;
                    for (int i = 1; i < _plates.Count; i++) _plates[i].content = Item.MakeDish(DishKind.Foul);
                    TapCooker(_taameya); TapDish(_falafelDish);
                    bool rejectedMix = _plates[0].content.fills == Fill.Foul && _falafelDish.count == 2 && _taameya.state == CookState.Idle;
                    student.items = new List<Item> { LevelDef.Code("mixT") }; student.served = new bool[1];
                    PutTopping(Topping.Tomato);
                    TapDish(_falafelDish);
                    bool acceptedMix = _plates[0].content.Same(LevelDef.Code("mixT")) && _falafelDish.count == 1;
                    _plates[0].content = Item.Half(Fill.Foul); _boil.state = CookState.Ready; _boil.inPot = 2;
                    TapCooker(_boil); TapDish(_eggDish);
                    bool rejectedEgg = _plates[0].content.fills == Fill.Foul && _eggDish.count == 2 && _boil.state == CookState.Idle;
                    student.items = new List<Item> { Item.Half(Fill.Foul | Fill.Egg) }; student.served = new bool[1];
                    TapDish(_eggDish);
                    bool acceptedEgg = _plates[0].content.fills == (Fill.Foul | Fill.Egg) && _eggDish.count == 1;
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
                    if (frozen && kitchenRuns && refillHint && waitingHint && breadSelection && rejectedMix && acceptedMix
                        && rejectedEgg && acceptedEgg && bowlUnchanged && movedToNextPlate && _timeLeft < timeBefore && !_coaching)
                        Debug.Log("[Maeda] coach flow passed");
                    return false;
                }
                if (flow == "reserve")
                {
                    // the bigger cart boils one round ahead while the glasses are still on the table
                    if (!_expanded) return false;
                    SetCups(1); TapKettle();
                    TickTea(Upgrades.TeaTime);
                    if (!_reserve.Full || Cups != 1) return false;
                    SetCups(0); TickTea(.02f);
                    if (Cups == Upgrades.TeaBatch && !_reserve.Full) Debug.Log("[Maeda] reserve flow passed");
                    return false;
                }
                Customer featured = null;
                foreach (var customer in _slots)
                    if (customer != null && !customer.leaving && customer.here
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
                    ShowFinish(0, true);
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
            if (screen == 9) { ShowToday(); return; }
            if (screen == 10) { ShowToday(); return; }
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
                PlayerPrefs.SetInt("maeda.unlocked", 13); Save.Coins = 230; Upgrades.Set("up_plates", 1);
                ShowShop();
                PlayerPrefs.SetInt("maeda.unlocked", u); Save.Coins = coins; Upgrades.Set("up_plates", pl);
                return;
            }
            StartLevel(level);
            if (screen == 2) return;
            ClosePanel();
            _layer = Layer.Play;
            _mode = Mode.Playing;
            if (screen == 3) { _coins = 37; ShowWin(2); return; }
            if (screen == 8) { _mode = Mode.Lost; ShowWebResult(false, 0); return; }
            if (screen == 16)
            {
                // the first level as a new player meets it: one customer, an empty cart, عم إبراهيم saying what to do
                Spawn(1);
                var c1 = _slots[1];
                PutAtCounter(c1);
                _hintIdle = 5f;
                TickHint(0.02f);
                RefreshHud();
                return;
            }
            for (int s = 0; s < _def.slots; s++)
            {
                Spawn(s);
                var c = _slots[s];
                if (_def.tea && s == 0)
                {
                    // show the later neighbourhoods' orders in their shots
                    c.items = _def.cheese
                        ? new List<Item> { Item.MakeDish(DishKind.Foul, 0, Topping.Zeit), Item.Cheeses(2), Item.Teas(1) }
                        : new List<Item> { Item.Half(Fill.Foul | Fill.Taameya), Item.Teas(2) };
                    c.served = new bool[c.items.Count];
                    BuildTicket(c);
                }
                PutAtCounter(c);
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
