using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

namespace ProbablyStolenTrainer
{
    public sealed partial class TrainerPanel
    {
        private const int RiskReportPageSize = 6;
        private static readonly ItemAuthenticity[] StockRisks =
        {
            ItemAuthenticity.Counterfeit, ItemAuthenticity.Replica, ItemAuthenticity.Stolen,
            ItemAuthenticity.Contraband, ItemAuthenticity.MisrepresentedDurability
        };
        private List<StockRiskEntry> stockRiskReport;
        private List<StockRiskEntry> stockRiskMatches;
        private GameGridInventory stockRiskInventory;
        private int stockRiskPage;
        private int stockRiskCategory = -1;
        private string stockRiskSearch = "";
        private bool choosingStockRisk;

        private static IEnumerable<GameItem> ReadOwnedStock(GameGridInventory inventory) =>
            DistinctStock(GraphUtils.FindAllChildrenType<GameItem>(inventory, GeneralHelper.IsItemOwned));

        private static IEnumerable<GameItem> DistinctStock(IEnumerable<GameItem> stock)
        {
            var counted = new HashSet<GameItem>();
            foreach (GameItem item in stock)
            {
                if (item != null && item.unitCount > 0 && counted.Add(item))
                    yield return item;
            }
        }

        private static StockRiskSummary CountStockRisks(IEnumerable<GameItem> stock)
        {
            var summary = new StockRiskSummary();
            foreach (GameItem item in stock)
                summary.Add(InspectionOptions.ReadAuthenticity(item), item.unitCount);
            return summary;
        }

        private static List<StockRiskEntry> BuildStockRiskReport(IEnumerable<GameItem> stock) =>
            stock.Where(item => !string.IsNullOrEmpty(item.identifier))
                .GroupBy(item => item.identifier, StringComparer.Ordinal)
                .Select(group => new StockRiskEntry(group.Key, CountStockRisks(group)))
                .Where(entry => entry.Risks.AffectedUnits > 0)
                .OrderByDescending(entry => entry.Risks.AffectedUnits)
                .ThenBy(entry => entry.Id, StringComparer.Ordinal)
                .ToList();

        private void DrawStockRiskReport(GameGridInventory inventory)
        {
            if (stockRiskInventory != inventory)
            {
                stockRiskReport = null;
                stockRiskMatches = null;
                stockRiskInventory = null;
            }

            GUILayout.BeginVertical(theme.Section);
            GUILayout.Label(Text("Risiken im Ladenbestand", "Shop stock risks"), theme.Title);
            if (GUILayout.Button(Hint(
                stockRiskReport == null ? Text("Gesamten Bestand prüfen", "Inspect all stock") : Text("Bericht aktualisieren", "Refresh report"),
                "Prüft eigene Ware im Laden und in Behältern. Der Bericht ist eine Momentaufnahme.",
                "Check owned items in the shop, including those in containers. The report is a snapshot.")))
            {
                try
                {
                    RefreshStockRiskReport(inventory);
                }
                catch (Exception error) when (IsGameApiError(error))
                {
                    stockRiskReport = null;
                    stockRiskMatches = null;
                    Debug.LogWarning($"Probably Stolen Trainer: stock inspection unavailable. {error}");
                    Feedback = Text("Bestandsanalyse nicht verfügbar. Details im Spielprotokoll.",
                        "Stock inspection is unavailable. See the game log for details.");
                }
                GUIUtility.ExitGUI();
            }

            if (stockRiskReport?.Count > 0)
            {
                DrawStockRiskFilters();
                DrawStockRiskReportPage();
            }
            else if (stockRiskReport != null)
            {
                GUILayout.Label(Text("Keine unterstützten Risiken gefunden.", "No supported risks found."));
            }
            GUILayout.EndVertical();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private void RefreshStockRiskReport(GameGridInventory inventory)
        {
            List<StockRiskEntry> report = BuildStockRiskReport(ReadOwnedStock(inventory));
            if (report.Count > 0)
            {
                StringTable names = LocalizationSettings.StringDatabase.GetTable("Item");
                foreach (StockRiskEntry entry in report)
                    entry.Name = names?.GetEntry($"item_{entry.Id}_name")?.Value;
            }
            stockRiskReport = report;
            stockRiskInventory = inventory;
            UpdateStockRiskMatches();
            Feedback = "";
        }

        private void DrawStockRiskFilters()
        {
            string category = StockRiskCategoryLabel(stockRiskCategory);
            if (GUILayout.Button(Hint(category, "Nur Ware mit dem ausgewählten Risiko anzeigen.",
                "Show only items with the selected risk.")))
            {
                choosingStockRisk = !choosingStockRisk;
                GUIUtility.ExitGUI();
            }
            if (choosingStockRisk)
            {
                for (int index = -1; index < StockRisks.Length; index++)
                {
                    if (GUILayout.Button(StockRiskCategoryLabel(index), index == stockRiskCategory ? theme.SelectedControl : theme.Control))
                    {
                        stockRiskCategory = index;
                        choosingStockRisk = false;
                        UpdateStockRiskMatches();
                        GUIUtility.ExitGUI();
                    }
                }
            }

            GUILayout.Label(Text("Im Bericht nach Name oder ID suchen", "Find by name or ID in this report"));
            string nextSearch = GUILayout.TextField(stockRiskSearch);
            if (nextSearch != stockRiskSearch)
            {
                stockRiskSearch = nextSearch;
                UpdateStockRiskMatches();
                GUIUtility.ExitGUI();
            }

            if (EnabledButton(Hint(Text("Treffer kopieren", "Copy matching results"),
                "Kopiert alle Treffer des aktuellen Filters, auch von weiteren Seiten.",
                "Copy all filtered results, including those on other pages."), stockRiskMatches.Count > 0, GUI.skin.button))
            {
                GUIUtility.systemCopyBuffer = category + Environment.NewLine + string.Join(Environment.NewLine,
                    stockRiskMatches.Select(entry =>
                        $"{entry.Name ?? entry.Id} [{entry.Id}] · {FormatAffectedStock(entry)}" +
                        (stockRiskCategory < 0 ? $" · {entry.Risks.Describe()}" : "")));
                Feedback = Text($"Bestandstreffer kopiert · {Number(stockRiskMatches.Count)}",
                    $"Stock results copied · {Number(stockRiskMatches.Count)}");
            }
        }

        private static string StockRiskCategoryLabel(int category)
        {
            if (category < 0)
                return Text("Alle Risiken", "All risks");

            var labels = new List<string>(1);
            InspectionOptions.AddAuthenticity(labels, StockRisks[category]);
            return labels[0];
        }

        private void UpdateStockRiskMatches()
        {
            stockRiskMatches = FilterStockRiskReport(stockRiskReport, stockRiskSearch, stockRiskCategory);
            stockRiskPage = 0;
        }

        private static List<StockRiskEntry> FilterStockRiskReport(List<StockRiskEntry> report, string search, int category)
        {
            string query = search.Trim();
            if (query.Length == 0 && category < 0)
                return report;

            const CompareOptions comparison = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;
            CompareInfo comparer = CultureInfo.CurrentCulture.CompareInfo;
            return report.Where(entry => entry.Risks.Count(category) > 0 && (query.Length == 0 ||
                    entry.Id.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    comparer.IndexOf(entry.Name ?? "", query, comparison) >= 0))
                .OrderByDescending(entry => entry.Risks.Count(category))
                .ThenBy(entry => entry.Id, StringComparer.Ordinal)
                .ToList();
        }

        private string FormatAffectedStock(StockRiskEntry entry)
        {
            string count = Number(entry.Risks.Count(stockRiskCategory));
            return Text($"{count} betroffen", $"{count} affected");
        }

        private void DrawStockRiskReportPage()
        {
            if (stockRiskMatches.Count == 0)
            {
                GUILayout.Label(Text("Keine Treffer für diese Filter.", "No results match these filters."));
                return;
            }

            int first = stockRiskPage * RiskReportPageSize;
            int end = Math.Min(first + RiskReportPageSize, stockRiskMatches.Count);
            for (int index = first; index < end; index++)
            {
                StockRiskEntry entry = stockRiskMatches[index];
                string heading = $"{entry.Name ?? entry.Id} · {FormatAffectedStock(entry)}";
                if (GUILayout.Button(Hint(heading, "Diesen Gegenstand im Katalog öffnen.",
                    "Open this item in the catalog."), theme.ToolResult))
                {
                    catalogItemToOpen = entry.Id;
                    NavigateTo(PanelTab.Items);
                }
                if (stockRiskCategory < 0)
                    GUILayout.Label(entry.Risks.Describe());
            }

            if (stockRiskMatches.Count <= RiskReportPageSize)
                return;

            GUILayout.BeginHorizontal();
            bool previous = EnabledButton(Text("Zurück", "Previous"), stockRiskPage > 0, 88);
            GUILayout.FlexibleSpace();
            GUILayout.Label($"{Number(first + 1)}–{Number(end)} / {Number(stockRiskMatches.Count)}");
            GUILayout.FlexibleSpace();
            bool next = EnabledButton(Text("Weiter", "Next"), end < stockRiskMatches.Count, 82);
            GUILayout.EndHorizontal();
            if (previous || next)
            {
                stockRiskPage += next ? 1 : -1;
                GUIUtility.ExitGUI();
            }
        }

        private sealed class StockRiskEntry
        {
            internal StockRiskEntry(string id, StockRiskSummary risks)
            {
                Id = id;
                Risks = risks;
            }

            internal string Id { get; }
            internal string Name { get; set; }
            internal StockRiskSummary Risks { get; }
        }

        private sealed class StockRiskSummary
        {
            private readonly long[] counts = new long[StockRisks.Length];
            internal long AffectedUnits { get; private set; }
            internal long Count(int category) => category < 0 ? AffectedUnits : counts[category];

            internal void Add(ItemAuthenticity risks, int quantity)
            {
                bool affected = false;
                for (int index = 0; index < StockRisks.Length; index++)
                {
                    if ((risks & StockRisks[index]) == 0)
                        continue;

                    counts[index] += quantity;
                    affected = true;
                }
                if (affected)
                    AffectedUnits += quantity;
            }

            internal string Describe()
            {
                var details = new List<string>();
                for (int index = 0; index < StockRisks.Length; index++)
                {
                    if (counts[index] <= 0)
                        continue;

                    InspectionOptions.AddAuthenticity(details, StockRisks[index]);
                    details[details.Count - 1] = $"{details[details.Count - 1]} ×{Number(counts[index])}";
                }
                return string.Join("  |  ", details);
            }
        }
    }
}
