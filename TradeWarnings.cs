using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using static ProbablyStolenTrainer.TrainerPanel;

namespace ProbablyStolenTrainer
{
    internal static class TradeWarnings
    {
        private const int PageSize = 4;
        private static object pending;
        private static bool advancing;
        private static bool active;
        private static bool resuming;

        internal static ConfigEntry<bool> Option { get; private set; }
        internal static ConfigEntry<bool> Purchases { get; private set; }
        internal static ConfigEntry<bool> Sales { get; private set; }
        internal static bool ApiUnavailable { get; private set; }
        internal static bool SingleAvailable { get; private set; }
        internal static bool BulkAvailable { get; private set; }

        internal static void Initialize(ModConfig config)
        {
            Option = config.Define("warn_risky_trade", true, "Inspection",
                () => Text("Vor riskanter Ware beim Handel warnen", "Warn about risky goods when trading"));
            Purchases = config.Define("warn_risky_purchases", true, "Inspection",
                () => Text("Bei Käufen warnen", "Warn on purchases"));
            Sales = config.Define("warn_risky_sales", true, "Inspection",
                () => Text("Bei Verkäufen warnen", "Warn on sales"));
        }

        internal static void Reset()
        {
            pending = null;
            advancing = false;
        }

        internal static void Start() => active = true;

        internal static void Stop()
        {
            active = false;
            Reset();
        }

        private static bool CanPatch(string methodName, Type[] parameters)
        {
            var method = AccessTools.DeclaredMethod(typeof(NegociationUIManager), methodName, parameters);
            if (method != null && !method.IsStatic && !method.ContainsGenericParameters &&
                method.ReturnType == typeof(void) &&
                method.GetParameters().Select(parameter => parameter.ParameterType).SequenceEqual(parameters))
                return true;

            UnityEngine.Debug.LogWarning($"Probably Stolen Trainer: trade warning hook {methodName} has an unsupported signature.");
            return false;
        }

        [HarmonyPatch(typeof(NegociationUIManager), nameof(NegociationUIManager.OnOfferAcceptClick), new Type[] { })]
        private static class SingleOfferPatch
        {
            [HarmonyPrepare]
            private static bool Prepare() =>
                SingleAvailable = CanPatch(nameof(NegociationUIManager.OnOfferAcceptClick), Type.EmptyTypes);

            private static bool Prefix(NegociationUIManager __instance) =>
                CheckPrefix(() => CheckOffer(__instance));

            [MethodImpl(MethodImplOptions.NoInlining)]
            private static bool CheckOffer(NegociationUIManager manager)
            {
                if (!TryGetTradeStore(out PlayerStore store) || !TryGetSingleOffer(store, out GameItem item, out bool buying))
                    return true;

                List<GameItem> ReadCurrent() => TryGetSingleOffer(store, out GameItem current, out bool currentBuying) && currentBuying == buying
                    ? new List<GameItem> { current } : new List<GameItem>();

                return AllowOrWarn(manager, store, new[] { item }, buying, ReadCurrent, _ => manager.OnOfferAcceptClick());
            }
        }

        [HarmonyPatch(typeof(NegociationUIManager), nameof(NegociationUIManager.SellMultiple), typeof(List<GameItem>), typeof(bool))]
        private static class BulkSalePatch
        {
            [HarmonyPrepare]
            private static bool Prepare() =>
                BulkAvailable = CanPatch(nameof(NegociationUIManager.SellMultiple), new[] { typeof(List<GameItem>), typeof(bool) });

            private static bool Prefix(NegociationUIManager __instance, List<GameItem> __0, bool __1) =>
                CheckPrefix(() => CheckOffer(__instance, __0, __1));

            [MethodImpl(MethodImplOptions.NoInlining)]
            private static bool CheckOffer(NegociationUIManager manager, List<GameItem> items, bool budgetOverride)
            {
                if (!TryGetTradeStore(out PlayerStore store) || items == null || items.Count == 0)
                    return true;

                return AllowOrWarn(manager, store, items, false, manager.GetSellableItem, order => manager.SellMultiple(order, budgetOverride));
            }
        }

        private static bool CheckPrefix(Func<bool> check) =>
            !active || resuming || ApiUnavailable || CheckGameApi(check);

        private static bool CheckGameApi(Func<bool> check)
        {
            try
            {
                return check();
            }
            catch (Exception error) when (IsGameApiError(error))
            {
                ApiUnavailable = true;
                Reset();
                UnityEngine.Debug.LogWarning($"Probably Stolen Trainer: trade warnings disabled. {error}");
                return false;
            }
        }

        private static bool TryGetTradeStore(out PlayerStore store)
        {
            store = null;
            if (!active || resuming || ApiUnavailable || Option?.Value != true || !PlayerStore.HasInstance || NegociationUIManager.IsTradeLocked())
                return false;

            store = PlayerStore.Instance;
            return store.currentClientInstance?.GetClientBlueprint()?.isBusinessComplete == false;
        }

        private static bool TryGetSingleOffer(PlayerStore store, out GameItem item, out bool buying)
        {
            item = store.GetCurrentlyNegociatedItem();
            buying = false;
            if (item == null)
                return false;

            bool owned = GeneralHelper.IsItemOwned(item);
            StoreClient.ClientIntent intent = store.GetCurrentClientIntent();
            buying = !owned && (intent == StoreClient.ClientIntent.SELL || intent == StoreClient.ClientIntent.SELLNBUY);
            if (buying)
                return store.CanBuyItemFromTable();

            // Budgetfreigaben laufen über die Sammelbestätigung / Budget overrides use the batch confirmation.
            return owned && (intent == StoreClient.ClientIntent.BUY || intent == StoreClient.ClientIntent.SELLNBUY) &&
                store.CanSellItemFromTable(false);
        }

        private static bool AllowOrWarn(NegociationUIManager manager, PlayerStore store, IReadOnlyList<GameItem> items,
            bool buying, Func<List<GameItem>> readCurrent, Action<List<GameItem>> proceed)
        {
            if (advancing)
                return false;

            GenericConfirmationUIManager dialog = GenericConfirmationUIManager.Instance;
            if (dialog == null || dialog.panel == null)
                return true;
            if (pending != null && dialog.panel.activeSelf)
                return false;
            Reset();
            if (!IsEnabledFor(buying))
                return true;

            List<TradeLine> lines = ReadOffer(items);
            string[] warnings = lines.Where(line => line.Risks != ItemAuthenticity.None).Select(DescribeWarning).ToArray();
            if (warnings.Length == 0)
                return true;
            if (dialog.panel.activeSelf)
                return false;

            var token = new object();
            pending = token;
            StoreClientInstance client = store.currentClientInstance;
            List<GameItem> originalOrder = items.ToList();

            void CompleteTrade()
            {
                Reset();

                if (!CheckGameApi(IsOfferStillValid))
                    return;

                resuming = true;
                try
                {
                    proceed(originalOrder);
                }
                finally
                {
                    resuming = false;
                }
            }

            bool IsOfferStillValid()
            {
                if (manager == null || !manager.IsOpen || !TryGetTradeStore(out PlayerStore currentStore) ||
                    !ReferenceEquals(currentStore, store) || !ReferenceEquals(currentStore.currentClientInstance, client))
                    return false;

                if (SameOffer(lines, ReadOffer(readCurrent())))
                    return true;

                StoreUIManager notice = StoreUIManager.Instance;
                if (notice != null)
                    notice.Notify(Text("Das Angebot hat sich geändert. Bestätige es erneut.", "The offer changed. Confirm it again."), "sec");
                return false;
            }

            ShowWarning(dialog, token, warnings, buying, 0, CompleteTrade);
            return false;
        }

        private static string DescribeWarning(TradeLine line)
        {
            string name = line.Item.GetDisplayName(true) ?? line.Item.identifier ?? Text("Unbekannter Gegenstand", "Unknown item");
            name = name.Replace('<', '‹').Replace('>', '›').Replace('\n', ' ').Replace('\r', ' ');
            var risks = new List<string>();
            InspectionOptions.AddAuthenticity(risks, line.Risks);
            return $"{name} ×{Number(line.Quantity)} · {string.Join(", ", risks)}";
        }

        private static void ShowWarning(GenericConfirmationUIManager dialog, object token, string[] warnings, bool buying,
            int offset, Action completeTrade)
        {
            var entries = new List<string> { buying ? Text("Riskanter Kauf", "Risky purchase") : Text("Riskanter Verkauf", "Risky sale") };
            int end = Math.Min(offset + PageSize, warnings.Length);
            for (int index = offset; index < end; index++)
                entries.Add(warnings[index]);

            bool hasMore = end < warnings.Length;
            if (warnings.Length > PageSize)
                entries.Add($"{offset + 1}–{end} / {warnings.Length}");

            Action onConfirm = () => ContinueAfterDialog(dialog, token, buying, hasMore ? OpenNextPage : completeTrade);
            dialog.OpenPanel(string.Join("\n", entries), hasMore ? Text("Weiter", "Next") : Text("Trotzdem handeln", "Trade anyway"),
                Text("Abbrechen", "Cancel"), onConfirm, () => { if (pending == token) Reset(); });

            void OpenNextPage() => CheckGameApi(ShowNextPage);

            bool ShowNextPage()
            {
                ShowWarning(dialog, token, warnings, buying, end, completeTrade);
                return true;
            }
        }

        private static bool IsEnabledFor(bool buying) =>
            Option?.Value == true && (buying ? Purchases : Sales)?.Value == true;

        private static void ContinueAfterDialog(GenericConfirmationUIManager dialog, object token, bool buying, Action continuation)
        {
            if (pending != token || advancing)
                return;

            advancing = true;
            CheckGameApi(QueueContinuation);

            bool QueueContinuation()
            {
                if (ModHelper.StartCoroutine(Option.Config.ModId, WaitForDialogToClose(dialog, token, buying, continuation)) != null)
                    return true;

                Reset();
                UnityEngine.Debug.LogWarning("Probably Stolen Trainer: could not schedule the trade confirmation. Confirm the offer again.");
                return false;
            }
        }

        private static IEnumerator WaitForDialogToClose(GenericConfirmationUIManager dialog, object token, bool buying, Action continuation)
        {
            // The game closes its confirmation after the callback returns.
            yield return null;
            if (pending != token)
                yield break;

            advancing = false;
            if (!IsEnabledFor(buying) || dialog == null || dialog.panel == null || dialog.panel.activeSelf)
            {
                Reset();
                yield break;
            }

            continuation();
        }

        private static List<TradeLine> ReadOffer(IReadOnlyList<GameItem> roots)
        {
            var lines = new List<TradeLine>();
            if (roots == null)
                return lines;

            var seen = new HashSet<GameItem>();
            foreach (GameItem root in roots)
            {
                if (root == null || !seen.Add(root))
                    continue;

                lines.Add(new TradeLine(root, true, root.GetNegociatedValue()));
            }

            int rootCount = lines.Count;
            for (int index = 0; index < rootCount; index++)
            {
                foreach (GameItem child in lines[index].Item.FindAllChildItems())
                {
                    if (child != null && seen.Add(child))
                        lines.Add(new TradeLine(child, false, 0));
                }
            }

            return lines;
        }

        internal static bool SameOffer(IReadOnlyList<TradeLine> previous, IReadOnlyList<TradeLine> current)
        {
            if (previous.Count != current.Count)
                return false;

            var byItem = current.ToDictionary(line => line.Item);
            foreach (TradeLine before in previous)
            {
                if (!byItem.TryGetValue(before.Item, out TradeLine after) || !ReferenceEquals(before.Item, after.Item) ||
                    before.IsRoot != after.IsRoot || !ReferenceEquals(before.Inventory, after.Inventory) ||
                    before.Quantity != after.Quantity ||
                    before.Price != after.Price || before.Risks != after.Risks)
                    return false;
            }
            return true;
        }

        internal sealed class TradeLine
        {
            internal TradeLine(GameItem item, bool isRoot, long price)
            {
                Item = item;
                IsRoot = isRoot;
                Inventory = item.parentInventory;
                Quantity = item.unitCount;
                Price = price;
                Risks = InspectionOptions.ReadAuthenticity(item) & ~ItemAuthenticity.Genuine;
            }

            internal GameItem Item { get; }
            internal bool IsRoot { get; }
            internal GameInventory Inventory { get; }
            internal int Quantity { get; }
            internal long Price { get; }
            internal ItemAuthenticity Risks { get; }
        }
    }
}
