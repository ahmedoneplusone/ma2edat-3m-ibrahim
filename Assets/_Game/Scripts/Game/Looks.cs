using UnityEngine;

namespace Maeda
{
    /// <summary>
    /// What عم إبراهيم wears and how the cart is decorated, bought with coins in the market's «الشكل» tab.
    /// One outfit is worn at a time; each decoration is on or off. The original outfit is free and owned from the start.
    /// </summary>
    public static partial class Extras
    {
        public sealed class Look
        {
            public string id;
            public int price;
            public bool deco;
        }

        public static readonly Look[] Outfits =
        {
            new Look { id = "orig", price = 0 },
            new Look { id = "red", price = 150 },
            new Look { id = "navy", price = 200 },
            new Look { id = "green", price = 200 },
            new Look { id = "eid", price = 400 },
        };

        public static readonly Look[] Decos =
        {
            new Look { id = "lantern", price = 120, deco = true },
            new Look { id = "lights", price = 180, deco = true },
            new Look { id = "flowers", price = 150, deco = true },
            new Look { id = "flag", price = 100, deco = true },
        };

        public static bool Owns(Look l) => l.price == 0 || PlayerPrefs.GetInt("maeda.look.own." + l.id, 0) == 1;

        public static string Outfit
        {
            get
            {
                int i = Mathf.Clamp(PlayerPrefs.GetInt("maeda.look.outfit", 0), 0, Outfits.Length - 1);
                return Owns(Outfits[i]) ? Outfits[i].id : "orig";
            }
        }

        public static bool DecoOn(Look d) => Owns(d) && PlayerPrefs.GetInt("maeda.look.on." + d.id, 0) == 1;

        /// <summary>Buys a look (and puts it on). False if it costs more than the coins.</summary>
        public static bool Buy(Look l)
        {
            if (Owns(l) || Save.Coins < l.price) return false;
            Save.Coins -= l.price;
            PlayerPrefs.SetInt("maeda.look.own." + l.id, 1);
            if (l.deco) PlayerPrefs.SetInt("maeda.look.on." + l.id, 1);
            else Wear(l);
            CloudSave.Touch();
            PlayerPrefs.Save();
            Diagnostics.Breadcrumb("bought " + l.id);
            return true;
        }

        public static void Wear(Look o)
        {
            int i = System.Array.IndexOf(Outfits, o);
            if (i < 0 || !Owns(o)) return;
            PlayerPrefs.SetInt("maeda.look.outfit", i);
            CloudSave.Touch();
            PlayerPrefs.Save();
        }

        public static void ToggleDeco(Look d)
        {
            if (!Owns(d)) return;
            PlayerPrefs.SetInt("maeda.look.on." + d.id, DecoOn(d) ? 0 : 1);
            CloudSave.Touch();
            PlayerPrefs.Save();
        }

        /// <summary>The sprite path for a pose in the worn outfit.</summary>
        public static string CookSprite(string pose)
        {
            string o = Outfit;
            return o == "orig" ? "Characters/AmIbrahim/am_ibrahim_" + pose : $"Characters/AmIbrahim/Outfits/{o}/am_ibrahim_{pose}";
        }

        static partial void TrackLooks()
        {
            foreach (var l in Outfits) if (l.price > 0) CloudSave.Track("maeda.look.own." + l.id, CloudSave.Rule.Max);
            foreach (var d in Decos)
            {
                CloudSave.Track("maeda.look.own." + d.id, CloudSave.Rule.Max);
                CloudSave.Track("maeda.look.on." + d.id, CloudSave.Rule.Latest);
            }
            CloudSave.Track("maeda.look.outfit", CloudSave.Rule.Latest);
        }
    }
}
