// Tables lifted from the web game's own character renderer (src/gait.ts on balance/skip-cost).
// Nothing here is invented: the colours, the atlas rectangles, the eye centres and the frame registrations are the
// web's numbers, so a customer drawn from them is the same customer the web draws.
namespace Maeda
{
    public static class GaitData
    {
        /// <summary>The fourteen customers' shirt colours, seams and complexions, indexed by character id.</summary>
        public static readonly string[] Shirt = { "#ffbc25", "#159f9a", "#377adb", "#ac71d2", "#f37629", "#9938ab", "#466b88", "#b01e71", "#d93930", "#a16839", "#347379", "#528038", "#b32531", "#afbdc1" };
        public static readonly string[] Seam = { "#bb570d", "#07595a", "#183a85", "#622b89", "#ae390f", "#57195d", "#19384d", "#680b52", "#882b20", "#673819", "#193438", "#25452f", "#651329", "#556273" };
        public static readonly string[] Skin = { "#ee955a", "#ffbb80", "#e89760", "#e5a173", "#ba6431", "#ffb784", "#cf783c", "#eb9455", "#ae522b", "#d58444", "#ffb277", "#bd6335", "#c77238", "#da8a4b" };

        /// <summary>profiles.png: one head-and-shoulders crop per character, x, y, w, h.</summary>
        public static readonly int[][] Rects =
        {
            new[] { 14, 30, 277, 288 },
            new[] { 308, 25, 287, 316 },
            new[] { 620, 38, 287, 283 },
            new[] { 921, 36, 305, 301 },
            new[] { 1239, 31, 301, 286 },
            new[] { 1540, 7, 320, 330 },
            new[] { 1886, 41, 278, 277 },
            new[] { 4, 391, 311, 311 },
            new[] { 324, 389, 282, 304 },
            new[] { 617, 378, 305, 323 },
            new[] { 929, 390, 289, 316 },
            new[] { 1233, 379, 301, 320 },
            new[] { 1551, 380, 301, 316 },
            new[] { 1862, 382, 305, 313 },
        };

        /// <summary>Per-character eye centres and lid radii, in the atlas's own coordinates.</summary>
        public static readonly int[][] Eyes =
        {
            new[] { 53, 82, 83, 8, 7 },
            new[] { 165, 201, 77, 10, 8 },
            new[] { 283, 314, 69, 9, 7 },
            new[] { 402, 437, 76, 9, 6 },
            new[] { 523, 554, 82, 8, 7 },
            new[] { 641, 675, 83, 9, 7 },
            new[] { 764, 795, 73, 8, 7 },
            new[] { 54, 86, 217, 9, 6 },
            new[] { 170, 200, 219, 8, 7 },
            new[] { 289, 318, 218, 8, 6 },
            new[] { 405, 437, 218, 9, 7 },
            new[] { 522, 553, 218, 8, 6 },
            new[] { 646, 677, 222, 8, 4 },
            new[] { 764, 796, 214, 8, 6 },
        };

        /// <summary>front.png / satisfied.png / annoyed.png: the frame per character, x, y, w, h, then where the lips sit.</summary>
        public static readonly int[][] Faces =
        {
            new[] { 37, 38, 264, 298, 173, 274 },
            new[] { 316, 36, 288, 300, 469, 266 },
            new[] { 610, 48, 294, 290, 761, 256 },
            new[] { 910, 35, 301, 301, 1069, 264 },
            new[] { 1224, 34, 283, 306, 1373, 276 },
            new[] { 1509, 7, 331, 329, 1678, 277 },
            new[] { 1841, 38, 280, 303, 1987, 264 },
            new[] { 0, 384, 319, 320, 176, 621 },
            new[] { 334, 391, 273, 315, 473, 624 },
            new[] { 612, 382, 300, 330, 777, 635 },
            new[] { 927, 392, 279, 314, 1074, 625 },
            new[] { 1218, 382, 295, 329, 1373, 619 },
            new[] { 1530, 385, 298, 326, 1683, 627 },
            new[] { 1840, 392, 288, 329, 1991, 621 },
        };

        /// <summary>turn.png: the half-turned frame per character.</summary>
        public static readonly int[][] Turns =
        {
            new[] { 6, 9, 295, 328 },
            new[] { 302, 12, 315, 337 },
            new[] { 622, 31, 300, 311 },
            new[] { 925, 16, 311, 334 },
            new[] { 1236, 16, 293, 327 },
            new[] { 1531, 0, 345, 349 },
            new[] { 1876, 22, 285, 323 },
            new[] { 0, 371, 333, 339 },
            new[] { 334, 373, 279, 323 },
            new[] { 613, 363, 322, 345 },
            new[] { 935, 365, 289, 345 },
            new[] { 1234, 370, 305, 337 },
            new[] { 1541, 373, 315, 339 },
            new[] { 1864, 365, 308, 343 },
        };

        public static float BlinkAt(int id, float t)
        {
            if (t <= 0f) return 0f;
            float phase = (t + id * 1.637f) % (3.3f + (id % 4) * 0.41f);
            return Pulse(phase, 0.32f, 0.405f, 0.438f, 0.57f);
        }

        static float Ramp(float a, float b, float t) { return System.Math.Min(1f, System.Math.Max(0f, (t - a) / (b - a))); }
        static float Pulse(float t, float a, float b, float c, float d) { return Ramp(a, b, t) * (1f - Ramp(c, d, t)); }
    }
}
