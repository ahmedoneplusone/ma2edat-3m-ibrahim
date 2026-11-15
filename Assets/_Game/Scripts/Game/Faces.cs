using System.Collections.Generic;

namespace Maeda
{
    /// <summary>
    /// Where each customer's face overlays sit (made by Tools/art/gen_faces.py; do not edit by hand): for every customer,
    /// the bottom-left corner of the eyes-shut and the mouth-open sprite, in design units from the feet (y up).
    /// </summary>
    public static class Faces
    {
        public static readonly Dictionary<string, float[]> Offsets = new Dictionary<string, float[]>
        {
            { "geddo", new[] { -31.33f, 234.33f, -13.00f, 208.33f } },
            { "hagg", new[] { -31.33f, 229.00f, -14.33f, 207.67f } },
            { "mowazaf", new[] { -31.33f, 234.33f, -13.00f, 208.33f } },
            { "osta", new[] { -31.33f, 238.67f, -12.67f, 212.33f } },
            { "taleb", new[] { -31.33f, 250.33f, -17.33f, 223.33f } },
            { "delivery", new[] { -31.33f, 246.33f, -17.00f, 222.33f } },
            { "teta", new[] { -30.00f, 214.00f, -17.33f, 189.67f } },
            { "hagga", new[] { -31.00f, 224.33f, -14.33f, 201.33f } },
            { "sitt", new[] { -31.00f, 233.00f, -17.33f, 206.67f } },
            { "mowazafa", new[] { -31.00f, 237.00f, -17.33f, 210.67f } },
            { "taleba", new[] { -33.67f, 239.33f, -15.67f, 213.00f } },
            { "doctora", new[] { -30.67f, 241.33f, -14.67f, 218.33f } },
            { "khala", new[] { -30.00f, 217.33f, -17.33f, 193.67f } },
            { "omm", new[] { -31.00f, 230.67f, -14.33f, 207.67f } },
            { "abla", new[] { -31.00f, 239.33f, -17.33f, 213.00f } },
            { "anesa", new[] { -31.00f, 235.00f, -15.00f, 208.67f } },
            { "halawany", new[] { -31.33f, 236.33f, -13.00f, 213.33f } },
            { "sheikh", new[] { -31.33f, 232.00f, -17.33f, 208.67f } },
            { "fatma", new[] { -31.00f, 230.67f, -14.67f, 207.67f } },
            { "kotobgy", new[] { -31.33f, 235.00f, -13.00f, 208.00f } },
            { "sawa2", new[] { -31.33f, 244.00f, -17.00f, 217.00f } },
            { "nada", new[] { -31.00f, 237.00f, -17.33f, 210.67f } },
            { "saby", new[] { -30.00f, 202.33f, -14.67f, 179.67f } },
            { "telmeez", new[] { -29.67f, 156.67f, -14.33f, 133.67f } },
            { "telmeeza", new[] { -31.67f, 156.67f, -14.33f, 133.67f } },
            { "soghayar", new[] { -28.00f, 133.67f, -12.00f, 112.00f } },
            { "bannouta", new[] { -30.00f, 133.67f, -13.67f, 112.00f } }
        };
    }
}
