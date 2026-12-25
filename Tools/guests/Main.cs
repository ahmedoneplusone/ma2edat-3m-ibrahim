// Draws every part of every customer once and writes them for build.py to pack. See build.py.
using System; using System.IO; using UnityEngine; using Maeda;
static class Paint
{
    static void Main()
    {
        Directory.CreateDirectory("parts");
        using var index = new StreamWriter("parts/index.txt");
        for (int id = 0; id < 14; id++)
            for (int view = 0; view < 3; view++)
                foreach (GaitFigure.Part part in Enum.GetValues(typeof(GaitFigure.Part)))
                {
                    if (view > 0 && part > GaitFigure.Part.Head) continue;      // the faces are for the front view only
                    var t = GaitFigure.RenderPart(id, part, view, out var corner);
                    var joint = GaitFigure.Joint(id, part, view);
                    using (var o = new BinaryWriter(File.Create($"parts/{id}_{view}_{part}.rgba")))
                        for (int y = t.height - 1; y >= 0; y--) for (int x = 0; x < t.width; x++) { var q = t.px[y * t.width + x]; o.Write(q.r); o.Write(q.g); o.Write(q.b); o.Write(q.a); }
                    index.WriteLine(FormattableString.Invariant($"{id} {view} {(int)part} {part} {t.width} {t.height} {(joint.x - corner.x) * GaitFigure.PartPx} {(joint.y - corner.y) * GaitFigure.PartPx} {joint.x} {joint.y}"));
                }
    }
}
