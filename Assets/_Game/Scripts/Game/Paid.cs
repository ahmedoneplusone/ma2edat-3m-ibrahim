using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace Maeda
{
    /// <summary>
    /// What was paid for, in the save. Every paid purchase is written down under its own number from the store, in the same
    /// save as the coins it brought, so the stores may hand one over as often as they like (they do, after a crash or a lost
    /// connection) and it still pays once. The list travels with the cloud save, so coins bought on one phone are neither
    /// lost nor paid twice when two phones meet (<see cref="Merge"/>).
    /// </summary>
    public static class Paid
    {
        internal const string List = "maeda.paid", NoAdsKey = "maeda.noads", Coins = "maeda.coins";

        /// <summary>The ad after a day is gone for good. The videos a player may choose to watch stay.</summary>
        public static bool NoAds => PlayerPrefs.GetInt(NoAdsKey, 0) == 1;

        /// <summary>The player owns "no ads": just bought, or read from his store account.</summary>
        internal static void OwnNoAds()
        {
            if (NoAds) return;
            PlayerPrefs.SetInt(NoAdsKey, 1);
            CloudSave.Touch(); PlayerPrefs.Save();
            Diagnostics.Breadcrumb("no ads");
        }

        /// <summary>This purchase is in the save already.</summary>
        internal static bool Has(string product, string transaction)
            => product == CoinStore.NoAds ? NoAds : Read(PlayerPrefs.GetString(List, "")).ContainsKey(Number(product, transaction));

        /// <summary>
        /// Hands over one paid product and saves it. True when it is in the save, now or from an earlier time: only then may
        /// the store be told that the purchase is finished.
        /// </summary>
        internal static bool Take(string product, string transaction)
        {
            if (product == CoinStore.NoAds) { OwnNoAds(); return NoAds; }
            var pack = CoinStore.Find(product);
            if (pack == null) { Debug.LogWarning("[Maeda] paid for something that is not sold any more: " + product); return false; }
            string number = Number(product, transaction);
            var list = Read(PlayerPrefs.GetString(List, ""));
            if (list.ContainsKey(number)) return true;
            list[number] = pack.coins;
            // the coins and the line that says they were paid go into one save: never one without the other
            PlayerPrefs.SetString(List, Write(list));
            PlayerPrefs.SetInt(Coins, PlayerPrefs.GetInt(Coins, 0) + pack.coins);
            CloudSave.Touch(); PlayerPrefs.Save();
            Diagnostics.Breadcrumb("bought " + product);
            return true;
        }

        // ---------------------------------------------------------------- the list: «number:coins;number:coins»

        /// <summary>A purchase's own short number: 64 bits of its name in the store (Google's are some 150 letters long).</summary>
        internal static string Number(string product, string transaction)
        {
            ulong h = 14695981039346656037UL;
            foreach (char c in product + "|" + transaction) { h ^= c; h *= 1099511628211UL; }
            return h.ToString("x16", CultureInfo.InvariantCulture);
        }

        internal static Dictionary<string, int> Read(string text)
        {
            var list = new Dictionary<string, int>();
            foreach (var line in (text ?? "").Split(';'))
            {
                int colon = line.IndexOf(':');
                if (colon > 0 && int.TryParse(line.Substring(colon + 1), NumberStyles.None, CultureInfo.InvariantCulture, out int coins)) list[line.Substring(0, colon)] = coins;
            }
            return list;
        }

        internal static string Write(Dictionary<string, int> list)
        {
            var text = new StringBuilder();
            foreach (var line in list) text.Append(text.Length > 0 ? ";" : "").Append(line.Key).Append(':').Append(line.Value.ToString(CultureInfo.InvariantCulture));
            return text.ToString();
        }

        /// <summary>Android: adds what another save knows as paid. The wallet is put together in Wallet.Merge. True if anything was new.</summary>
        internal static bool Join(string cloudList)
        {
            var here = Read(PlayerPrefs.GetString(List, "")); int known = here.Count;
            foreach (var line in Read(cloudList)) if (!here.ContainsKey(line.Key)) here[line.Key] = line.Value;
            if (here.Count != known) PlayerPrefs.SetString(List, Write(here));
            return here.Count != known;
        }

        /// <summary>
        /// Two phones meet. The wallet is the newer phone's, as for all coins (CloudSave), so what was bought on the other one
        /// and is not in it yet is added, as far as it was not spent there. Call it after the wallet was chosen, with both
        /// phones' wallets from before. True if anything here changed.
        /// </summary>
        internal static bool Merge(string cloudList, bool cloudNewer, int coinsHere, int coinsThere)
        {
            var here = Read(PlayerPrefs.GetString(List, "")); var there = Read(cloudList);
            var newer = cloudNewer ? there : here; var older = cloudNewer ? here : there;
            int owed = 0;
            foreach (var line in older) if (!newer.ContainsKey(line.Key)) owed += line.Value;
            owed = Mathf.Min(owed, Mathf.Max(0, cloudNewer ? coinsHere : coinsThere));
            int known = here.Count;
            foreach (var line in there) here[line.Key] = line.Value;
            if (here.Count != known) PlayerPrefs.SetString(List, Write(here));
            if (owed > 0) PlayerPrefs.SetInt(Coins, PlayerPrefs.GetInt(Coins, 0) + owed);
            return owed > 0 || here.Count != known;
        }
    }
}
