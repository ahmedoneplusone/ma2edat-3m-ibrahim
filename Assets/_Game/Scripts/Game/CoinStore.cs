using System;

namespace Maeda
{
    /// <summary>
    /// The coin packs, the same three the web game sells (src/economy.ts). Nothing is charged and nothing is granted
    /// until a provider is set: like <see cref="Ads"/>, a build without one only shows the packs and their prices.
    /// </summary>
    public static class CoinStore
    {
        public interface IProvider
        {
            bool Ready { get; }
            /// <summary>Starts the purchase of one product; calls done(true) only when it was paid for.</summary>
            void Buy(string product, Action<bool> done);
        }

        public static IProvider Provider;
        public static readonly int[] Packs = { 150, 400, 900 };
        public static string Product(int amount) => "com.aw.ma2edat3mibrahim.coins" + amount;
        public static bool Ready => Provider != null && Provider.Ready;

        static bool _buying;
        public static void Buy(int amount, Action<bool> done)
        {
            if (!Ready || _buying || Array.IndexOf(Packs, amount) < 0) { done?.Invoke(false); return; }
            _buying = true;
            bool answered = false;
            Provider.Buy(Product(amount), paid =>
            {
                if (answered) return;          // a repeated callback must not pay out twice
                answered = true; _buying = false;
                if (paid) Save.Coins += amount;
                done?.Invoke(paid);
            });
        }
    }
}
