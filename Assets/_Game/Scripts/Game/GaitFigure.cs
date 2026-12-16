using System.Collections.Generic;
using UnityEngine;

namespace Maeda
{
    /// <summary>
    /// One customer, composed the way the web game composes it.
    ///
    /// Source of truth: src/gait.ts on balance/skip-cost. The web has no customer pictures: it draws a waist-up
    /// figure into a 110 x 112 space from the five atlases and the tables in <see cref="GaitData"/>, then animates it
    /// on four clocks. This is that drawing, through <see cref="GaitCanvas"/>.
    ///
    /// NOT WIRED IN YET. Nothing calls this; the game still uses the old customer sprites. It is written to be
    /// finished and checked against Tools/art/ref/gait before it replaces anything.
    ///
    /// What is here: the head (profile crop, tilt, gaze), the eyes with the blink, the mouth, and the torso contour.
    /// What is still missing: the arms and their grip targets, the meal and the ladle, the turn frame at wide yaw,
    /// the satisfied and annoyed frames past a reaction, the gradients the web paints the cloth with, and the four
    /// clocks that drive all of it. Each of those is marked below.
    /// </summary>
    public static class GaitFigure
    {
        public const int W = 110, H = 112;      // the web's drawing space
        const int S = GaitCanvas.Supersample;
        const float Chin = 42f, HeadH = 41f;

        static Color32[] _front, _turn, _joy, _anger, _profiles;
        static int _frontW, _frontH, _turnW, _turnH, _profW, _profH;

        static Color32 Hex(string hex)
        {
            return new Color32(
                (byte)System.Convert.ToInt32(hex.Substring(1, 2), 16),
                (byte)System.Convert.ToInt32(hex.Substring(3, 2), 16),
                (byte)System.Convert.ToInt32(hex.Substring(5, 2), 16), 255);
        }

        static void Load()
        {
            if (_front != null) return;
            _front = Load("Web/front", out _frontW, out _frontH);
            _turn = Load("Web/turn", out _turnW, out _turnH);
            _joy = Load("Web/satisfied", out _, out _);
            _anger = Load("Web/annoyed", out _, out _);
            _profiles = Load("Web/profiles", out _profW, out _profH);
        }

        static Color32[] Load(string path, out int w, out int h)
        {
            // The art importer brings these in as sprites, so the texture is the sprite's texture, not the main asset:
            // Resources.Load<Texture2D> comes back null on a sprite-imported PNG, which is why the first frame still
            // showed the old sprites.
            var sprite = Resources.Load<Sprite>("Art/" + path);
            var tex = sprite != null ? sprite.texture : Resources.Load<Texture2D>("Art/" + path);
            if (tex == null)
            {
                Debug.LogWarning("[Maeda] gait: no atlas at Art/" + path);
                w = 0; h = 0;
                return null;
            }
            return GaitCanvas.Readable(tex, out w, out h);
        }

        /// <summary>
        /// Draws one customer and returns it as a texture of the web's own 110 x 112 space.
        /// <paramref name="clock"/> drives the idle sway and the blink; the rest are the web's pose inputs.
        /// </summary>
        public static Texture2D Render(int id, float clock, float gaze = 0f, float yaw = 0f, float distance = 0f,
            float step = 0f, float effort = 0f, float speech = -1f, float eat = 0f, float reaction = 0f, bool angry = false)
        {
            Load();
            if (_front == null) return null;
            id = Mathf.Clamp(id, 0, GaitData.Rects.Length - 1);

            // The web's canvas is 110 x 112 design units at 3x, so 330 x 336 device pixels. The supersample multiplies
            // that again. Getting this wrong once put every shape off the canvas and the render came out empty.
            var cv = new GaitCanvas(W * 3 * S, H * 3 * S);
            cv.Clear();

            float side = Mathf.Abs(yaw), face = 1f - side, dir = Mathf.Sign(yaw) == 0f ? 1f : Mathf.Sign(yaw);
            float z = Mathf.Lerp(1.52f, 1.58f, distance);

            // the web's bob: the effort of the walk, the idle sway and the reaction kick
            float bob = effort * (0.72f * Mathf.Cos(step * 4f * Mathf.PI - 0.42f) + 0.23f * Mathf.Sin(step * 2f * Mathf.PI))
                        + 0.45f * Mathf.Sin(clock * 3f) * face
                        - (angry ? -1.2f : 2f) * Mathf.Clamp01(reaction);
            float tilt = gaze * 0.043f + effort * 0.04f * Mathf.Sin(step * 2f * Mathf.PI)
                         + face * 0.033f * Mathf.Sin(clock * 2.3f);

            var f = GaitData.Faces[id];
            int sx = f[0], sy = f[1], sw = f[2], sh = f[3];
            float headH = HeadH, headW = headH * sw / sh;
            float headX = gaze * 0.68f + yaw * 1.4f;
            float headY = bob;
            float originX = 55f, originY = 6f - distance * 3f;

            // the web's space: setTransform(3,0,0,3,0,0), translate(55, 6 - distance*3), scale(z, z). With the
            // supersample that is a factor of 3*z*S on every length and the origin at (55, 6-3d) in design units.
            float k = 3f * z * S;
            Torso(cv, id, dir, side, yaw, step, effort, bob, originX, originY, k, z);
            Arms(cv, id, dir, side, yaw, step, effort, bob, originX, originY, k, z);

            // the head, registered at the chin and tilted, exactly as the web places it
            cv.SetTransform(S * 3f * (originX + z * headX), S * 3f * (originY + z * (headY + Chin)), k, k, tilt);
            cv.DrawImage(_front, _frontW, _frontH, new RectInt(sx, sy, sw, sh), -headW / 2f, -headH, headW, headH);

            // the eyes: the web crops each eye out of the front atlas and closes it with the blink
            float blink = GaitData.BlinkAt(id, clock);
            float ratio = _frontW / 840f;
            var e = GaitData.Eyes[id];
            for (int eye = 0; eye < 2; eye++)
            {
                float cx = e[eye == 0 ? 0 : 1], cy = e[2], rx = e[3], ry = e[4];
                float lx = (cx * ratio - sx - sw / 2f) * headH / sh;
                float ly = (cy * ratio - sy - sh) * headH / sh;
                if (blink > 0.58f)
                {
                    // a closed eye is the skin colour, as the web fills it
                    cv.FillEllipse(lx, ly, rx * ratio * headH / sh, ry * ratio * headH / sh, Hex(GaitData.Skin[id]));
                    continue;
                }
                float open = 1f - blink;
                if (open <= 0.05f) continue;
                cv.DrawImage(_front, _frontW, _frontH,
                    new RectInt((int)((cx - rx * 1.26f) * ratio), (int)((cy - ry * 1.25f) * ratio),
                        Mathf.Max(1, (int)(rx * 2.52f * ratio)), Mathf.Max(1, (int)(ry * 2.5f * ratio))),
                    lx - 1.26f + gaze * 0.145f, ly - 1.25f * open + 0.09f * Mathf.Abs(gaze), 2.52f, 2.5f * open);
            }

            // the mouth: the web draws three bezier shapes; a closed mouth is a thin dark line, an open one shows
            // the teeth and the tongue. This is the closed form only - the talk, sip and chew shapes are the next
            // thing to port.
            float lipY = Chin - ((sy + sh - f[5]) / (float)sh) * headH;
            float lipX = ((f[4] - sx - sw / 2f) * headW) / sw;
            cv.FillEllipse(lipX, lipY - Chin, 4.2f, 1.1f, Hex("#57131a"));

            return cv.ToTexture(W * 3, H * 3);
        }

        /// <summary>The body: the web's contour, filled with the character's shirt colour. The cloth gradients and the
        /// neckline details are still to come, so this is the silhouette only.</summary>
        static void Torso(GaitCanvas cv, int id, float dir, float side, float yaw, float step, float effort,
            float bob, float originX, float originY, float k, float z)
        {
            bool wide = id == 2 || id == 3 || id == 7 || id == 11 || id == 12;
            float breadth = wide ? 16f : (id == 1 || id == 4 || id == 5 || id == 10) ? 12f : 14f;
            float projection = Mathf.Cos(side * Mathf.PI / 2f);
            float chest = Mathf.Lerp(wide ? 13f : 10f, breadth, projection);
            float sway = Mathf.Sin(step * 2f * Mathf.PI - 0.45f) * effort;
            float lean = yaw * 2.3f + sway * 0.55f;
            float waist = wide ? 15f : 11f, belly = wide ? 19f : 14f;

            cv.SetTransform(S * 3f * (originX + z * lean), S * 3f * (originY + z * bob), k * (dir * chest) / 15f, k);

            var contour = new List<Vector2>
            {
                new Vector2(-6f, 36f),
            };
            Quad(contour, -6f, 36f, -7f, 39f, -12f, 40f);
            Cubic(contour, -12f, 40f, -20f, 43f, -14f, 54f, -waist, 62f);
            contour.Add(new Vector2(-15f, 77f));
            contour.Add(new Vector2(16f, 77f));
            Quad(contour, 16f, 77f, belly, 63f, belly, 58f);
            Quad(contour, belly, 58f, belly + 1f, 48f, 13f, 43f);
            Quad(contour, 13f, 43f, 11f, 40f, 6f, 38f);
            contour.Add(new Vector2(5f, 35f));

            cv.FillPolygon(contour, Hex(GaitData.Shirt[id]));
        }

        /// <summary>
        /// The two sleeves, in the web's relaxed pose: a sleeve from the sloping shoulder to the cuff with the hand
        /// below it. The web paints each sleeve with a three-stop gradient and sweeps its outline; this uses the same
        /// shoulder, elbow and wrist points with a round-capped stroke and the shirt colour, so the pose matches and
        /// the shading does not yet. The grip poses (the meal, the ladle, the tea) are not here.
        /// </summary>
        static void Arms(GaitCanvas cv, int id, float dir, float side, float yaw, float step, float effort,
            float bob, float originX, float originY, float k, float z)
        {
            bool wide = id == 2 || id == 3 || id == 7 || id == 11 || id == 12;
            bool longSleeve = id == 0 || id == 1 || id == 3 || id == 5 || id == 6 || id == 7 || id == 9 || id == 10 || id == 13;
            float breadth = wide ? 16f : (id == 1 || id == 4 || id == 5 || id == 10) ? 12f : 14f;
            float projection = Mathf.Cos(side * Mathf.PI / 2f);
            float sway = Mathf.Sin(step * 2f * Mathf.PI - 0.45f) * effort;
            float lean = yaw * 2.3f + sway * 0.55f;
            float shoulder = breadth * projection;
            var shirt = Hex(GaitData.Shirt[id]);
            var skin = Hex(GaitData.Skin[id]);

            for (int i = 0; i < 2; i++)
            {
                float sgn = i == 0 ? -1f : 1f;
                bool near = Mathf.Approximately(sgn, -dir);
                float swing = Mathf.Cos(step * 2f * Mathf.PI - 0.36f) * effort * sgn;
                float x = shoulder + (near ? 2f : -3f) * side;
                float elbow = Mathf.Lerp((near ? 3f : -4f) + swing * 3.5f, breadth + 4f, projection);
                float wrist = Mathf.Lerp((near ? 1f : -4f) + swing * 8f, breadth + 3f, projection);
                float y = 45f + 0.8f * side * (near ? 1f : -1f) + sway * sgn * 0.65f;
                float cuff = longSleeve ? wrist : elbow;
                float h = longSleeve ? 72f : 56f;

                cv.SetTransform(S * 3f * (originX + z * lean), S * 3f * (originY + z * bob), k * sgn, k);
                if (!longSleeve)
                {
                    // a short sleeve ends at the elbow, and the forearm below it is skin
                    cv.Line(new Vector2(elbow - 4f, 53f), new Vector2(wrist - 3f, 73f), 7.7f, shirt);
                    cv.Line(new Vector2(elbow - 4f, 53f), new Vector2(wrist - 3f, 73f), 5.2f, skin);
                }
                cv.Line(new Vector2(x, y), new Vector2(cuff, h), 7.7f, shirt);
                cv.FillEllipse(cuff, h + 1.2f, 3.4f, 3.6f, skin);
            }
        }

        static void Quad(List<Vector2> into, float x0, float y0, float cx, float cy, float x1, float y1)
        {
            for (int i = 1; i <= 6; i++)
            {
                float t = i / 6f, u = 1f - t;
                into.Add(new Vector2(u * u * x0 + 2f * u * t * cx + t * t * x1, u * u * y0 + 2f * u * t * cy + t * t * y1));
            }
        }

        static void Cubic(List<Vector2> into, float x0, float y0, float ax, float ay, float bx, float by, float x1, float y1)
        {
            for (int i = 1; i <= 8; i++)
            {
                float t = i / 8f, u = 1f - t;
                into.Add(new Vector2(
                    u * u * u * x0 + 3f * u * u * t * ax + 3f * u * t * t * bx + t * t * t * x1,
                    u * u * u * y0 + 3f * u * u * t * ay + 3f * u * t * t * by + t * t * t * y1));
            }
        }
    }
}
