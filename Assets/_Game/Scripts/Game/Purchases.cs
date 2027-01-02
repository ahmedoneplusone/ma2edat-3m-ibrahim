using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Purchasing;

namespace Maeda
{
    /// <summary>What came of a tap on a price or on «رجّع مشترياتي».</summary>
    public enum StoreAnswer
    {
        /// <summary>Paid and in the save; for a restore, he owns "no ads".</summary>
        Done,
        /// <summary>He closed the store's sheet himself: nothing to say.</summary>
        Cancelled,
        /// <summary>A parent has to approve it, or he pays in a shop: it arrives by itself when that is done.</summary>
        Waiting,
        /// <summary>Restore: this store account never bought "no ads".</summary>
        NothingToRestore,
        /// <summary>The store cannot be reached, or it does not have the product.</summary>
        NoStore,
        Failed,
    }

    /// <summary>
    /// The one door to real money: Unity IAP over the App Store and Google Play, in the way of Save the Dates. In the Editor
    /// Unity's pretend store answers.
    ///
    /// A purchase is handed over and saved first (Paid.Take) and closed at the store after. One that was paid and not closed,
    /// because the app was killed or the connection dropped, is handed over again by the store at the next start, and the
    /// save knows it by its number. The same path brings a purchase that a parent approved, or that was paid in a shop, later.
    /// On Android it is closed only when Google has a copy of the save too (CloudSave.WhenKept): a game that is deleted in
    /// that moment gets the purchase from the store again.
    /// "No ads" belongs to the store account: it is read at every start, so it is back after a reinstall without a tap.
    /// </summary>
    public static class Purchases
    {
        const float AskAgainAfter = 15f;     // seconds before the store is asked again

        static StoreController _store;
        static string _wanted;
        static Action<StoreAnswer> _buying, _restoring;
        static float _askedAt = float.NegativeInfinity, _boughtAt = float.NegativeInfinity;
        // handed over and saved, and the store is being told; the ones it did not hear are told again when it is back
        static readonly Dictionary<string, PendingOrder> _closing = new Dictionary<string, PendingOrder>();
        static readonly List<string> _unheard = new List<string>();
        // in the save, and not yet closed
        static readonly Dictionary<string, PendingOrder> _saved = new Dictionary<string, PendingOrder>();

        /// <summary>
        /// The coin store and the coin counter draw themselves again: prices came, or (true) something paid for arrived with
        /// no tap waiting for it, as one that a parent approved does.
        /// </summary>
        public static event Action<bool> Changed;

        // play mode in the Editor keeps static fields from the last run
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            _store = null; _wanted = null; _buying = _restoring = null; Changed = null; PriceForTests = null;
            _askedAt = _boughtAt = float.NegativeInfinity;
            _closing.Clear(); _unheard.Clear(); _saved.Clear();
        }

        // ---------------------------------------------------------------- what the store has

        /// <summary>For the self tests and the review pictures: a product's price, or null for a store without it.</summary>
        internal static Func<string, (decimal price, string currency)?> PriceForTests;

        static Product Find(string id)
        {
            var product = _store?.GetProducts().FirstOrDefault(x => x.definition.id == id);
            return product != null && product.availableToPurchase ? product : null;
        }

        public static bool Has(string id) => PriceForTests != null ? PriceForTests(id) != null : Find(id) != null;

        /// <summary>The store is there and has given products.</summary>
        public static bool Answered => Has(CoinStore.NoAds) || CoinStore.Packs.Any(p => Has(p.id));

        public static bool Price(string id, out decimal price, out string currency)
        {
            price = 0m; currency = null;
            if (PriceForTests != null)
            {
                var given = PriceForTests(id);
                if (given == null) return false;
                (price, currency) = given.Value;
                return true;
            }
            var product = Find(id)?.metadata;
            if (product == null || product.localizedPrice <= 0m || string.IsNullOrEmpty(product.isoCurrencyCode)) return false;
            price = product.localizedPrice; currency = product.isoCurrencyCode;
            return true;
        }

        // ---------------------------------------------------------------- the store

        /// <summary>Once, when the game starts: reaches the store, which then hands over whatever was paid and never delivered.</summary>
        public static void Start()
        {
            if (_store != null) return;
            try
            {
                _store = UnityIAPServices.StoreController();
                // all of them before Connect: a purchase left open last time can arrive the moment the store answers
                _store.OnStoreDisconnected += why => Debug.Log("[Maeda] store not connected: " + why.Message);
                _store.OnProductsFetched += _ => { Changed?.Invoke(false); _store.FetchPurchases(); };
                _store.OnProductsFetchFailed += why => Debug.Log("[Maeda] the store did not give every product: " + why.FailureReason);
                _store.OnPurchasesFetched += orders => Owned(orders.ConfirmedOrders.SelectMany(Ids));
                _store.OnPurchasesFetchFailed += why => { Debug.Log("[Maeda] purchases not read: " + why.Message); Restored(StoreAnswer.Failed); };
                _store.OnPurchasePending += order =>
                {
                    string number = Transaction(order);
                    _saved[number] = order;         // the store may hand it over again while it waits; it is closed once
                    Arrived(Ids(order).ToArray(), number, () => { if (_saved.Remove(number, out var open)) Close(open); });
                };
                _store.OnPurchaseConfirmed += Closed;
                _store.OnPurchaseFailed += order => Failed(Ids(order).ToArray(), order.FailureReason, order.Details);
                _store.OnPurchaseDeferred += order => Bought(Ids(order).ToArray(), StoreAnswer.Waiting);
            }
            catch (Exception e)
            {
                _store = null;
                Debug.LogWarning("[Maeda] store off: " + e.Message);
                return;
            }
            Refresh();
        }

        /// <summary>
        /// At the start, when the coin store opens and when the game comes back to the front: reaches a store that has not
        /// answered yet, and asks one that has for purchases that were finished outside the game.
        /// </summary>
        public static async void Refresh()
        {
            if (_store == null) return;
            foreach (string number in _unheard.ToArray()) if (_closing.TryGetValue(number, out var order)) Close(order);
            if (Time.realtimeSinceStartup - _askedAt < AskAgainAfter) return;
            _askedAt = Time.realtimeSinceStartup;
            try
            {
                if (_store.GetConnectionState() != ConnectionState.Connected) await _store.Connect();
                if (_store.GetConnectionState() != ConnectionState.Connected) return;
                if (Answered) { _store.FetchPurchases(); return; }
                var wanted = CoinStore.Packs.Select(p => new ProductDefinition(p.id, ProductType.Consumable)).ToList();
                wanted.Add(new ProductDefinition(CoinStore.NoAds, ProductType.NonConsumable));
                _store.FetchProductsWithNoRetries(wanted);
            }
            catch (Exception e) { Debug.Log("[Maeda] store not reached: " + e.Message); }
        }

        /// <summary>Opens the store's own payment sheet. The answer comes once; a second tap while the sheet is on its way does nothing.</summary>
        public static void Buy(string id, Action<StoreAnswer> done)
        {
            if (id == CoinStore.NoAds && Paid.NoAds) { done?.Invoke(StoreAnswer.Done); return; }
            var product = Find(id);
            if (product == null) { Refresh(); done?.Invoke(StoreAnswer.NoStore); return; }
            if (_buying != null && Time.realtimeSinceStartup - _boughtAt < 2f) return;
            _boughtAt = Time.realtimeSinceStartup;
            Diagnostics.Breadcrumb("buying " + id);
            _wanted = id; _buying = done;
            if (CloudSave.Google && Open(id)) BuyAgain(product); else _store.PurchaseProduct(product);
        }

        static bool Open(string id) => _saved.Values.Concat(_closing.Values).Any(order => Ids(order).Contains(id));

        /// <summary>The same pack twice in a few seconds: Google sells it again only after the first one is closed.</summary>
        static async void BuyAgain(Product product)
        {
            string id = product.definition.id;
            await Free(6f);           // most often the copy is on its way, and a second is enough
            GoogleSave.CloseNow();
            await Free(5f);
            if (_store != null && _buying != null && _wanted == id) _store.PurchaseProduct(product);
            async System.Threading.Tasks.Task Free(float patience)
            {
                for (float until = Time.realtimeSinceStartup + patience; Open(id) && Time.realtimeSinceStartup < until; ) await System.Threading.Tasks.Task.Delay(100);
            }
        }

        /// <summary>Brings back "no ads" on a new phone (Apple requires the button). Coins that were paid and never arrived come with it.</summary>
        public static void Restore(Action<StoreAnswer> done)
        {
            if (!Answered || _store == null) { Refresh(); done?.Invoke(StoreAnswer.NoStore); return; }
            if (Application.isEditor) { Read(); return; }       // the pretend store has no restore: read what it sold
            // the answer only says that the store was asked; what this account owns comes with the purchases (Owned)
            _store.RestoreTransactions((asked, error) =>
            {
                if (asked) { Read(); return; }
                Debug.Log("[Maeda] restore failed: " + error);
                done?.Invoke(StoreAnswer.Failed);
            });
            void Read() { _restoring = done; _store.FetchPurchases(); }
        }

        // ---------------------------------------------------------------- what the store says

        static IEnumerable<string> Ids(Order order) => order.CartOrdered.Items().Select(x => x.Product.definition.id);

        /// <summary>The purchase's own name in the store; should it ever have none, its receipt is as unlike any other.</summary>
        static string Transaction(Order order)
        {
            string name = order.Info?.TransactionID;
            return !string.IsNullOrEmpty(name) ? name : order.Info?.Receipt ?? "";
        }

        /// <summary>Paid: into the save, and only then closed at the store; on Android when Google has a copy of that save.</summary>
        internal static void Arrived(string[] ids, string transaction, Action close)
        {
            bool saved = true, news = ids.Any(id => !Paid.Has(id, transaction));
            foreach (string id in ids) saved &= Paid.Take(id, transaction);
            if (saved) CloudSave.WhenKept(close);
            if (Bought(ids, saved ? StoreAnswer.Done : StoreAnswer.Failed)) return;     // the tap's own answer redraws the page
            if (saved && news) Changed?.Invoke(true);
        }

        /// <summary>What this account owns, read at every start and on a restore. Nothing is ever taken away here: offline the list can be empty.</summary>
        internal static void Owned(IEnumerable<string> ids)
        {
            if (!Paid.NoAds && ids.Contains(CoinStore.NoAds)) { Paid.OwnNoAds(); Changed?.Invoke(false); }
            Restored(Paid.NoAds ? StoreAnswer.Done : StoreAnswer.NothingToRestore);
        }

        static void Close(PendingOrder order)
        {
            string number = Transaction(order);
            _closing[number] = order; _unheard.Remove(number);
            _store.ConfirmPurchase(order);
        }

        static void Closed(Order order)
        {
            string number = Transaction(order);
            if (order is FailedOrder failed && failed.FailureReason != PurchaseFailureReason.DuplicateTransaction)
            {
                if (!_unheard.Contains(number)) _unheard.Add(number);
                // it is in the save all the same: Refresh tells the store again, or the store asks again at the next start
                Debug.LogWarning("[Maeda] purchase not closed: " + failed.FailureReason + " " + failed.Details);
                return;
            }
            _closing.Remove(number); _unheard.Remove(number);
        }

        internal static void Failed(string[] ids, PurchaseFailureReason why, string details)
        {
            switch (why)
            {
                case PurchaseFailureReason.UserCancelled:
                case PurchaseFailureReason.OrderCancelled:
                    Bought(ids, StoreAnswer.Cancelled);
                    break;
                case PurchaseFailureReason.ExistingPurchasePending:
                    Bought(ids, StoreAnswer.Waiting);
                    break;
                case PurchaseFailureReason.DuplicateTransaction when _store != null:
                    // this account already owns it (bought on another phone), or it was paid and not closed: read it, don't charge again
                    // (coins that come with the reading have answered the tap by then, in Arrived)
                    _restoring = _ => Bought(ids, Paid.NoAds && ids.Contains(CoinStore.NoAds) ? StoreAnswer.Done : StoreAnswer.Failed);
                    _store.FetchPurchases();
                    break;
                default:
                    Debug.Log("[Maeda] purchase failed: " + why + " " + details);
                    Bought(ids, StoreAnswer.Failed);
                    break;
            }
        }

        /// <summary>Answers the tap it belongs to: a purchase that arrives late must not answer for another one.</summary>
        static bool Bought(string[] ids, StoreAnswer answer)
        {
            if (_buying == null || (ids.Length > 0 && !ids.Contains(_wanted))) return false;
            var done = _buying; _buying = null;
            done(answer);
            return true;
        }

        static void Restored(StoreAnswer answer) { var done = _restoring; _restoring = null; done?.Invoke(answer); }

        /// <summary>For the self tests: a tap on a price, without a store behind it.</summary>
        internal static void WaitFor(string id, Action<StoreAnswer> done) { _wanted = id; _buying = done; }
    }
}
