using System;
using System.Collections.Generic;
using System.Globalization;

namespace Maeda
{
    /// <summary>
    /// What is sold for real money: one "no ads" purchase, kept for ever, and the coin packs. Prices and packs are Ahmed's
    /// (2 January 2027), in Egyptian pounds. The price a player pays is the one set in App Store Connect and in Google Play
    /// Console, and the game shows that one, in his own currency (<see cref="Price"/>); the pounds written here only show in
    /// a test build, where no store answers yet.
    /// </summary>
    public static class CoinStore
    {
        public sealed class Pack
        {
            /// <summary>
            /// The product's name in both stores. A name is used once for ever, so it says neither price nor coins. It starts with
            /// the game, because App Store Connect can refuse a name that another game of the same account has.
            /// </summary>
            public string id;
            public int coins;
            public decimal pounds;
        }

        /// <summary>
        /// A won day pays about 240 coins and the whole market costs 10,800 (Upgrades.cs, Docs/progression.md). The smallest
        /// pack is a bit more than a day, each bigger one gives more for a pound, and the biggest is well under half the
        /// market, so it shortens the climb without ending it. Nothing is ever needed to win a day.
        /// To stop selling a pack, take its line out here: the page spaces out the rest. A pack that the store does not have
        /// is left out by itself.
        /// </summary>
        public static readonly Pack[] Packs =
        {
            new Pack { id = "maeda_coins_1", pounds = 10m, coins = 300 },
            new Pack { id = "maeda_coins_2", pounds = 20m, coins = 650 },
            new Pack { id = "maeda_coins_3", pounds = 30m, coins = 1050 },
            new Pack { id = "maeda_coins_4", pounds = 50m, coins = 1900 },
            new Pack { id = "maeda_coins_5", pounds = 100m, coins = 4200 },
        };

        public const string NoAds = "maeda_no_ads";
        public const decimal NoAdsPounds = 19.99m;

        public static Pack Find(string id) => Array.Find(Packs, p => p.id == id);
        public static bool Sells(string id) => id == NoAds || Find(id) != null;

        /// <summary>The packs to show: all of them until the store has answered, then the ones it has.</summary>
        public static List<Pack> OnSale
        {
            get
            {
                var all = new List<Pack>(Packs);
                if (Purchases.Answered) all.RemoveAll(p => !Purchases.Has(p.id));
                return all;
            }
        }

        /// <summary>
        /// The price to show: the store's own. Without one (no internet, or the product is not in the store yet) a build that
        /// runs on Google's test ads shows the planned pounds, and the version for the stores shows none.
        /// </summary>
        public static bool Price(string id, out string amount, out string currency)
        {
            if (Purchases.Price(id, out decimal price, out currency)) { amount = Amount(price); return true; }
            currency = "EGP";
            amount = Amount(id == NoAds ? NoAdsPounds : Find(id).pounds);
            return Planned;
        }

        /// <summary>A build for playing and testing, known by its ads: the store build is the one with the real AdMob ids.</summary>
        internal static bool Planned => !AdIds.Real(UnityEngine.Application.platform == UnityEngine.RuntimePlatform.Android);

        /// <summary>«19.99», «10», «1.250»: as many decimals as the price has, in the digits the whole game uses.</summary>
        internal static string Amount(decimal price)
        {
            string format = price == decimal.Truncate(price) ? "0" : decimal.Round(price, 2) == price ? "0.00" : "0.000";
            return price.ToString(format, CultureInfo.InvariantCulture);
        }
    }
}
