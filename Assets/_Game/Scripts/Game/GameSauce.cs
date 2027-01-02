using System.Collections.Generic;
using UnityEngine;

namespace Maeda
{
    /// <summary>
    /// The two sauces (Ahmed, 2 Jan 2027). They stood 21 units apart on the table, their tap areas lay over each other, and a tap
    /// changed nothing but a thin line in the bread's own colour. Now each bottle has a place of its own between the trays, and
    /// one tap does all of it, in sight: the bottle lights up in the yellow of the chosen plate and leaves its place, turns over
    /// the sandwich, draws its line on it from end to end, and goes back. The ring on the table stays until it is back.
    /// The order counts from the tap, as with every other food; only the picture takes its time.
    /// </summary>
    public sealed partial class Game
    {
        // Lettuce, tahini, tomato, shatta: a tall bottle after each flat tray, 11 units of table between any two, and the sauces
        // 105 apart. Every tap area is at least as wide as a thumb needs (44 points on a phone is 43 units here).
        internal const float TahiniX = 273.5f, ShattaX = 378.5f, SauceY = 223.5f, SauceH = 78f;
        const float LettuceX = 223.5f, LettuceW = 69f, LettuceH = 41.4f, TomatoX = 326f, TomatoW = 64f, TomatoH = 40.5f;

        /// <summary>The tap area of a sauce, in design units: up to the trays on both sides, never into the other sauce.</summary>
        internal static Rect SauceTap(Topping sauce) => sauce == Topping.Tahini ? new Rect(252f, 184f, 43f, 78f) : new Rect(357.5f, 184f, 43.5f, 78f);
        internal static Rect GreensTap(Topping green) => green == Topping.Lettuce ? new Rect(187f, 200f, 65f, 54f) : new Rect(295f, 200f, 62.5f, 54f);

        /// <summary>A kitchen tap area given in design units, for the sprite's hit that was added last.</summary>
        void TapArea(Rect r)
        {
            var world = new Rect(r.x * U, (H - r.y - r.height) * U, r.width * U, r.height * U);
            _hits[_hits.Count - 1].rect = () => world;
        }

        sealed class SauceBottle
        {
            public Topping sauce;
            public Station home;
            public float x;
            public SpriteRenderer art, light, ring;      // what is in the air, and the ring on its place; null while it stands there
            public Vector2 from, at;                     // the middle of the bottle, in design units
            public float fromTurn, turn, size, t;
            public PrepPlate plate;
            public SpriteRenderer line;
            public int toss, run;
        }
        SauceBottle _tahiniBottle, _shattaBottle;
        SauceBottle BottleOf(Topping sauce) => sauce == Topping.Tahini ? _tahiniBottle : _shattaBottle;

        const float SauceLift = .07f, SauceGo = .15f, SaucePour = .26f, SauceBack = .17f, SauceSize = 1.24f;

        SauceBottle MakeBottle(Topping sauce, int station, float x)
        {
            var b = new SauceBottle { sauce = sauce, home = _stations[station], x = x };
            b.home.sr.sortingOrder = OStation + 1;
            Center(b.home.sr, x, SauceY, SauceH);
            return b;
        }

        // Where the line lies in the picture of a sandwich, the numbers of Tools/art/gen_sauces.py: the middle, the length and the
        // slope, and how far each sauce keeps from the middle. The ful and egg sandwich is drawn smaller in its picture.
        static Vector2 SaucePoint(Topping sauce, bool egg, float k)
        {
            float x = egg ? .505f : .520f, y = egg ? .560f : .480f, length = egg ? .325f : .575f, slope = (egg ? -22f : -21f) * Mathf.Deg2Rad, lane = egg ? .041f : .058f, waves = egg ? 3.5f : 4.5f, swing = egg ? .029f : .040f;
            float bow = Mathf.Sin(k * Mathf.PI), side = sauce == Topping.Tahini ? -1f : 1f;
            float along = (k - .5f) * length, across = side * lane * (.58f + .42f * bow) + Mathf.Sin(k * Mathf.PI * 2f * waves + (side < 0f ? 0f : Mathf.PI)) * swing * (.5f + .5f * bow);
            const float Shape = 768f / 402f;            // the lengths are parts of the picture's width
            return new Vector2(x + along * Mathf.Cos(slope) - across * Mathf.Sin(slope), y + (along * Mathf.Sin(slope) + across * Mathf.Cos(slope)) * Shape);
        }

        /// <summary>A point of the line on this plate, in design units.</summary>
        static Vector2 SaucePoint(PrepPlate p, Topping sauce, float k)
        {
            var size = p.food.sprite.bounds.size; float fk = p.food.transform.localScale.x / U; var at = SaucePoint(sauce, IsEggAndFoul(p.content), k);
            return new Vector2(p.x + (at.x - .5f) * size.x * fk, p.FoodY + (at.y - .5f) * size.y * fk);
        }

        static bool IsEggAndFoul(Item it) => it != null && it.kind == Kind.Half && it.fills == (Fill.Foul | Fill.Egg);

        // The line up to where the bottle has come: the same picture, cut off there.
        const int LineSteps = 20;
        static readonly Dictionary<string, Sprite> _lineParts = new Dictionary<string, Sprite>();
        static Sprite LinePart(Topping sauce, bool egg, int step)
        {
            string name = "Sandwich/plate_line" + (sauce == Topping.Tahini ? "A" : "H") + (egg ? "Egg" : "");
            var whole = Art(name);
            if (whole == null || step >= LineSteps) return whole;
            if (_lineParts.TryGetValue(name + step, out var had) && had != null) return had;
            var r = whole.rect; float a = SaucePoint(sauce, egg, 0f).x - .035f, b = SaucePoint(sauce, egg, 1f).x + .035f, cut = Mathf.Lerp(a, b, step / (float)LineSteps) * r.width;
            // tahini is drawn from the left, shatta from the right, each from the side its bottle comes over
            float x0 = sauce == Topping.Tahini ? 0f : r.width * (a + b) - cut, x1 = sauce == Topping.Tahini ? cut : r.width; x0 = Mathf.Floor(x0); x1 = Mathf.Max(x0 + 1f, Mathf.Floor(x1));
            var part = Sprite.Create(whole.texture, new Rect(r.x + x0, r.y, x1 - x0, r.height), new Vector2((r.width * .5f - x0) / (x1 - x0), .5f), r.width / whole.bounds.size.x, 0, SpriteMeshType.FullRect);
            return _lineParts[name + step] = part;
        }

        /// <summary>The sauce is already in the item. This shows it: from the bottle's place, over the sandwich, and back.</summary>
        void Squeeze(PrepPlate p, Topping sauce, Sprite before)
        {
            var b = BottleOf(sauce);
            bool inAir = b.art != null;
            if (inAir) EndLine(b);                       // tapped again on its way: the last sandwich has its sauce, go on to this one
            else
            {
                int over = sauce == Topping.Tahini ? OBubble - 7 : OBubble - 5;
                b.light = Spr(_playRoot, "Kit/bottle_glow", over); b.art = Spr(_playRoot, sauce == Topping.Tahini ? "Web/tahini_art" : "Web/chili_art", over + 1);
                b.ring = Spr(_kit, "Kit/bottle_place", OStation + 2); Center(b.ring, b.x, SauceY + 31f, 31f); Fx.Pop(b.ring.transform, .25f, .22f);
                b.home.sr.color = new Color(1f, 1f, 1f, .3f);
                b.at = new Vector2(b.x, SauceY); b.turn = 0f; b.size = 1.1f;
            }
            b.from = b.at; b.fromTurn = b.turn; b.t = inAir ? SauceLift : 0f;
            b.plate = p; b.toss = ++p.toss; p.hold = before; p.empty = false;
            b.line = Spr(p.food.transform, null, p.food.sortingOrder + 1); b.line.enabled = false; p.lines.Add(b.line);
            PoseBottle(b);
            int run = ++b.run; bool heard = false;
            Fx.Run(dt =>
            {
                if (b.run != run || b.art == null) return false;
                b.t += dt;
                if (!heard && b.t >= SauceLift + SauceGo) { heard = true; if (_mode == Mode.Playing) Sound.Play("squeeze", .47f, 0f); }
                MoveBottle(b);
                if (b.t < SauceLift + SauceGo + SaucePour + SauceBack) return true;
                PutBottleBack(b); WobbleOf(b.home.sr).Pop();
                return false;
            });
        }

        /// <summary>Nothing on the plates takes this sauce: the bottle that was tapped shakes in a red light, and the line below says why.</summary>
        void NoSauce(SauceBottle b)
        {
            if (b.art != null) return;
            var bottle = b.home.sr.transform; var light = Spr(bottle, "Kit/bottle_glow", b.home.sr.sortingOrder - 1); if (light.sprite == null) return;
            light.transform.localScale = Vector3.one * ((SauceH + 28f) * U / light.sprite.bounds.size.y / bottle.localScale.y); light.transform.localPosition = b.home.sr.sprite.bounds.center;
            float t = 0f;
            Fx.Run(dt =>
            {
                if (light == null) return false;
                t += dt; light.color = new Color(1f, .36f, .22f, Mathf.Clamp01((.55f - t) / .2f));
                if (t < .55f && b.art == null) return true;
                Kill(light.gameObject); return false;
            });
        }

        void MoveBottle(SauceBottle b)
        {
            bool left = b.sauce == Topping.Tahini; float over = left ? -148f : 148f;       // tahini pours from the left, shatta from the right
            // where the middle of the bottle is when its tip is on a point of the line
            Vector2 Above(float k)
            {
                var tip = SaucePoint(b.plate, b.sauce, left ? k : 1f - k); float a = over * Mathf.Deg2Rad, reach = .465f * SauceH * SauceSize;
                return new Vector2(tip.x + Mathf.Sin(a) * reach, tip.y + Mathf.Cos(a) * reach - 3f);
            }
            // served or thrown away under the bottle: nothing left to pour on
            if (b.plate != null && b.plate.content == null) b.t = Mathf.Max(b.t, SauceLift + SauceGo + SaucePour);
            float t = b.t;
            if (t < SauceLift)
            {
                float k = t / SauceLift;
                b.at = new Vector2(b.x, SauceY - 9f * k); b.turn = 0f; b.size = Mathf.Lerp(1.1f, SauceSize, k); b.from = b.at; b.fromTurn = 0f;
            }
            else if ((t -= SauceLift) < SauceGo)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / SauceGo);
                b.at = Vector2.Lerp(b.from, Above(0f), k) + new Vector2(0f, -14f * Mathf.Sin(k * Mathf.PI)); b.turn = Mathf.Lerp(b.fromTurn, over, k); b.size = SauceSize;
            }
            else if ((t -= SauceGo) < SaucePour)
            {
                float k = t / SaucePour; b.at = Above(k); b.turn = over; b.size = SauceSize;
                if (b.line != null)
                {
                    bool egg = IsEggAndFoul(b.plate.content); b.line.sprite = LinePart(b.sauce, egg, Mathf.Clamp(Mathf.CeilToInt(k * LineSteps), 1, LineSteps)); b.line.enabled = true;
                    FitLine(b);
                }
            }
            else
            {
                if (b.line != null) EndLine(b);
                float k = Mathf.SmoothStep(0f, 1f, (t - SaucePour) / SauceBack);
                if (b.plate != null) { b.from = b.at; b.fromTurn = b.turn; b.plate = null; }
                b.at = Vector2.Lerp(b.from, new Vector2(b.x, SauceY), k) + new Vector2(0f, -16f * Mathf.Sin(k * Mathf.PI)); b.turn = Mathf.Lerp(b.fromTurn, 0f, k); b.size = Mathf.Lerp(SauceSize, 1f, k);
            }
            PoseBottle(b);
        }

        /// <summary>The line lies over the sandwich's own picture, whatever size that one is in its file.</summary>
        static void FitLine(SauceBottle b)
        {
            var food = b.plate.food.sprite; var whole = LinePart(b.sauce, false, LineSteps); if (food == null || whole == null) return;
            b.line.transform.localScale = Vector3.one * (food.bounds.size.x / whole.bounds.size.x); b.line.transform.localPosition = food.bounds.center;
        }

        static void PoseBottle(SauceBottle b)
        {
            float squeeze = b.t > SauceLift + SauceGo && b.t < SauceLift + SauceGo + SaucePour ? .1f * Mathf.Sin((b.t - SauceLift - SauceGo) / SaucePour * Mathf.PI) : 0f;
            foreach (var (sr, tall) in new[] { (b.light, SauceH + 28f), (b.art, SauceH) })
            {
                if (sr == null || sr.sprite == null) continue;
                float k = tall * U * b.size / sr.sprite.bounds.size.y; sr.transform.localScale = new Vector3(k * (1f - squeeze), k * (1f + squeeze * .3f), 1f);
                sr.transform.localRotation = Quaternion.Euler(0f, 0f, b.turn); sr.transform.localPosition = D(b.at.x, b.at.y);
            }
        }

        /// <summary>The sandwich has its sauce: its own picture, which has the line in it, takes over.</summary>
        void EndLine(SauceBottle b)
        {
            var p = b.plate; b.line = null;
            if (p == null || p.toss != b.toss) return;
            Land(p); RefreshKitchen();
            if (p.content != null && p.food.gameObject.activeInHierarchy) WobbleOf(p.food).Pop();
        }

        void PutBottleBack(SauceBottle b)
        {
            b.run++; b.plate = null; b.line = null;
            foreach (var sr in new[] { b.art, b.light, b.ring }) if (sr != null) Kill(sr.gameObject);
            b.art = b.light = b.ring = null;
            b.home.sr.color = Color.white;
        }

        static void ClearLines(PrepPlate p)
        {
            foreach (var line in p.lines) if (line != null) Kill(line.gameObject);
            p.lines.Clear();
        }
    }
}
