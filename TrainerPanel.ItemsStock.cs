using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace ProbablyStolenTrainer
{
    public sealed partial class TrainerPanel
    {
        private bool stockOnly;
        private bool sortByStock;
        private bool catalogStockPending;
        private GameGridInventory catalogStockInventory;
        private Dictionary<string, long> catalogStock;

        private void DrawCatalogStockOptions()
        {
            bool showStock = GUILayout.Toggle(stockOnly, Hint(Text("Nur Artikel im Bestand", "In-stock items only"),
                "Zeigt Katalogartikel aus deinem Ladenbestand einschließlich eigener Ware in Behältern.",
                "Show catalog items from your shop, including owned items in containers."));
            if (showStock != stockOnly)
            {
                stockOnly = showStock;
                catalogStockPending = showStock;
                if (!showStock)
                    FilterItems();
                GUIUtility.ExitGUI();
            }
            if (!stockOnly)
                return;

            bool sort = GUILayout.Toggle(sortByStock, Hint(Text("Größte Bestände zuerst", "Largest stock first"),
                "Sortiert Suchtreffer nach Stückzahl. Bei gleicher Menge bleibt die Suchreihenfolge erhalten.",
                "Sort matches by quantity and keep search order for ties."));
            if (sort != sortByStock)
            {
                sortByStock = sort;
                FilterItems();
                GUIUtility.ExitGUI();
            }

            if (EnabledButton(Hint(Text("Bestand aktualisieren", "Refresh stock"),
                "Erfasst die aktuellen Stückzahlen erneut.",
                "Take a new snapshot of current quantities."), catalogStockInventory != null, GUI.skin.button))
            {
                catalogStockPending = true;
                GUIUtility.ExitGUI();
            }
        }

        private void UpdateCatalogStock()
        {
            GameGridInventory inventory = GetShopInventory();
            if (!catalogStockPending && ReferenceEquals(catalogStockInventory, inventory))
                return;

            catalogStockPending = false;
            catalogStockInventory = inventory;
            catalogStock = null;
            try
            {
                if (inventory != null)
                    catalogStock = CountStockById(inventory);
            }
            catch (Exception error)
            {
                Debug.LogWarning($"Probably Stolen Trainer: catalog stock snapshot unavailable. {error}");
            }

            FilterItems(clearFeedback: false);
            if (catalogStock == null)
                Feedback = Text("Ladenbestand konnte nicht erfasst werden.", "Could not read shop stock.");
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static Dictionary<string, long> CountStockById(GameGridInventory inventory) =>
            ReadOwnedStock(inventory).Where(item => !string.IsNullOrEmpty(item.identifier))
                .GroupBy(item => item.identifier, StringComparer.Ordinal)
                .ToDictionary(group => group.Key, group => group.Sum(item => (long)item.unitCount), StringComparer.Ordinal);

        private static List<ItemCatalogEntry> FilterCatalogStock(IEnumerable<ItemCatalogEntry> entries,
            IReadOnlyDictionary<string, long> stock, bool largestFirst)
        {
            if (stock == null)
                return new List<ItemCatalogEntry>();

            var available = entries.Where(entry => stock.TryGetValue(entry.Id, out long units) && units > 0);
            return (largestFirst ? available.OrderByDescending(entry => stock[entry.Id]) : available).ToList();
        }

        private void InvalidateStockSnapshots(string changedId = null)
        {
            catalogStockPending = true;
            stockItemId = null;
            if (changedId == null || favorites.Contains(changedId))
                restockPlan = null;
            stockRiskReport = null;
            stockRiskMatches = null;
            ClearServiceReport();
        }

        private void ResetCatalogStock()
        {
            stockOnly = false;
            sortByStock = false;
            catalogStockPending = false;
            catalogStock = null;
            catalogStockInventory = null;
        }
    }
}
