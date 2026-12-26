using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace ProbablyStolenTrainer
{
    public sealed partial class TrainerPanel
    {
        private const string ToolSearchField = "ProbablyStolenTrainer.ToolSearch";
        private const int RecentToolLimit = 5;
        private static readonly ToolEntry[] Tools =
        {
            new ToolEntry("session-activity", PanelTab.Balances, "View session activity and recent trainer messages",
                "Sitzungsprotokoll und letzte Trainer-Meldungen anzeigen", ToolOptions.Activity),
            new ToolEntry("balance-set", PanelTab.Balances, "Change credits or Wild Favor", "Credits oder Wild Favor ändern"),
            new ToolEntry("balance-adjust", PanelTab.Balances, "Add or subtract an amount", "Betrag addieren oder abziehen", ToolOptions.BalanceAdjustments),
            new ToolEntry("balance-undo", PanelTab.Balances, "Undo a balance change or hold a minimum", "Guthabenänderung rückgängig machen oder Mindeststand halten"),
            new ToolEntry("balance-floor", PanelTab.Balances, "Set a custom minimum balance", "Eigenen Mindeststand für Guthaben setzen", ToolOptions.BalanceAdjustments),
            new ToolEntry("balance-presets", PanelTab.Balances, "Save and reuse credit and Wild Favor amounts",
                "Beträge für Credits und Wild Favor speichern und wiederverwenden", ToolOptions.BalancePresets),
            new ToolEntry("balance-history", PanelTab.Balances, "Show balance change history and undo recorded changes", "Änderungsverlauf für Guthaben und Sammel-Rückgängig", ToolOptions.BalanceHistory),
            new ToolEntry("item-add", PanelTab.Items, "Find and add an item", "Gegenstand suchen und hinzufügen", ToolOptions.ItemCatalog),
            new ToolEntry("junker-ammo", PanelTab.Items, "Junker ammo press and reloading supplies", "Junker-Munitionspresse und Ladezubehör", group: CatalogGroup.Ammo),
            new ToolEntry("junker-print", PanelTab.Items, "3D printer chips and modules", "3D-Druckerchips und Module", group: CatalogGroup.Printing),
            new ToolEntry("junker-guns", PanelTab.Items, "Junker guns and gun mods", "Junker-Waffen und Waffenmods", group: CatalogGroup.Guns),
            new ToolEntry("junker-recycling", PanelTab.Items, "Junker recycler, deconstructor and tools", "Junker-Recycling, Demontage und Werkzeuge", group: CatalogGroup.Recycling),
            new ToolEntry("shop-posters", PanelTab.Items, "Shop posters and Christmas poster", "Ladenposter und Weihnachtsposter", group: CatalogGroup.Posters),
            new ToolEntry("junker-workshop", PanelTab.Maintenance, "Junker workshop · Upgrade ammo presses, refill components and charge module programmers",
                "Junker-Werkstatt · Munitionspressen verbessern, Komponenten auffüllen und Modulprogrammierer laden", ToolOptions.Workshop),
            new ToolEntry("item-favorites", PanelTab.Items, "Save and find favorite items", "Gegenstände als Favoriten speichern und finden"),
            new ToolEntry("item-presets", PanelTab.Items, "Use item quantity presets", "Mengen-Voreinstellungen für Gegenstände"),
            new ToolEntry("item-saved-quantity", PanelTab.Items, "Save a preferred item quantity", "Bevorzugte Gegenstandsmenge speichern"),
            new ToolEntry("item-stock", PanelTab.Items, "Check and top up shop stock", "Ladenbestand prüfen und auffüllen"),
            new ToolEntry("item-owned-stock", PanelTab.Items, "Find owned stock and sort by quantity",
                "Vorhandene Ladenware suchen und nach Stückzahl sortieren", ToolOptions.ItemStock),
            new ToolEntry("item-favorite-restock", PanelTab.Items, "Preview and restock selected favorites",
                "Vorschau prüfen und ausgewählte Favoriten auffüllen", ToolOptions.FavoriteRestock),
            new ToolEntry("inspect-overlays", PanelTab.Inspection, "Inspect customers and item tooltips", "Kunden und Gegenstands-Tooltips analysieren"),
            new ToolEntry("inspect-lottery", PanelTab.Inspection, "Show lottery ticket details in tooltips", "Lotteriedetails im Tooltip anzeigen"),
            new ToolEntry("inspect-trade", PanelTab.Inspection, "Set purchase and sale warnings", "Warnungen für Käufe und Verkäufe einstellen", ToolOptions.TradeWarnings),
            new ToolEntry("shop-reputation", PanelTab.Shop, "Change or undo faction reputation", "Fraktionsruf ändern oder rückgängig machen"),
            new ToolEntry("shop-reputation-history", PanelTab.Shop, "View faction reputation history and undo changes",
                "Rufverlauf je Fraktion anzeigen und Änderungen rückgängig machen", ToolOptions.ReputationHistory),
            new ToolEntry("shop-factions", PanelTab.Shop, "View all factions and their reputation", "Alle Fraktionen und ihren Ruf anzeigen", ToolOptions.FactionOverview),
            new ToolEntry("shop-scavenging", PanelTab.Shop, "Restore scavenging attempts", "Suchversuche auffüllen"),
            new ToolEntry("shop-scavenging-target", PanelTab.Shop, "Set a scavenging attempt target or check injury risk",
                "Ziel für Suchversuche einstellen oder Verletzungsrisiko prüfen", ToolOptions.ScavengingOptions),
            new ToolEntry("lottery-redeem", PanelTab.Shop, "Preview lottery payout and claim prizes", "Lotterieauszahlung prüfen und Gewinne einlösen"),
            new ToolEntry("lottery-luck", PanelTab.Shop, "Preview and raise the luck of current lottery tickets",
                "Glücksbonus für aktuelle Lotterielose prüfen und anwenden"),
            new ToolEntry("scratch-brush", PanelTab.Shop, "Larger scratch brush", "Größerer Rubbelpinsel"),
            new ToolEntry("maintenance-wounds", PanelTab.Maintenance, "Treat wounds", "Wunden behandeln"),
            new ToolEntry("maintenance-service", PanelTab.Maintenance, "Repair and recharge shop inventory", "Ladeninventar reparieren und aufladen", ToolOptions.Maintenance),
            new ToolEntry("maintenance-check", PanelTab.Maintenance, "View service report and maintain individual items", "Wartungsbericht prüfen und einzelne Artikel warten"),
            new ToolEntry("maintenance-risks", PanelTab.Maintenance, "Inspect, filter, and copy shop stock risks", "Risiken im Ladenbestand prüfen, filtern und kopieren")
        };

        private bool findingTool;
        private static ConfigEntry<string> savedToolPins;
        private static readonly HashSet<string> pinnedTools = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<string> recentTools = new List<string>(RecentToolLimit);
        private bool focusFinder;
        private string toolQuery = "";
        private List<ToolEntry> toolMatches;

        internal static void ConfigureToolFinder(ModConfig config)
        {
            savedToolPins = config.Define("pinned_tools", "", "Trainer", () => Text("Angeheftete Werkzeuge", "Pinned tools"));
            pinnedTools.Clear();
            pinnedTools.UnionWith((savedToolPins.Value ?? "").Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries));
        }

        private void HandleMenuShortcut()
        {
            Event current = Event.current;
            if (current.type != EventType.KeyDown)
                return;

            if (current.keyCode == KeyCode.F6)
            {
                current.Use();
                ToggleToolFinder();
            }
            else if (current.control && current.keyCode == KeyCode.H)
            {
                current.Use();
                ToggleActivity();
            }
        }

        private void ToggleToolFinder()
        {
            findingTool = !findingTool;
            if (findingTool)
            {
                showingActivity = false;
                toolQuery = "";
                toolMatches = FindTools(toolQuery, pinnedTools, recentTools);
                focusFinder = true;
            }
            else
            {
                GUI.FocusControl("");
            }

            scrollPosition = Vector2.zero;
            GUIUtility.ExitGUI();
        }

        private void DrawToolFinder()
        {
            Event current = Event.current;
            bool submit = current.type == EventType.KeyDown &&
                (current.keyCode == KeyCode.Return || current.keyCode == KeyCode.KeypadEnter);
            if (submit)
                current.Use();

            GUILayout.BeginVertical(theme.Section);
            GUILayout.Label(Text("Werkzeug suchen", "Find a tool"), theme.Title);
            GUILayout.Space(SectionGap);
            GUI.SetNextControlName(ToolSearchField);
            string query = GUILayout.TextField(toolQuery);
            if (focusFinder && current.type == EventType.Repaint)
            {
                GUI.FocusControl(ToolSearchField);
                focusFinder = false;
            }
            if (query != toolQuery)
            {
                toolQuery = query;
                toolMatches = FindTools(query, pinnedTools, recentTools);
                GUIUtility.ExitGUI();
            }

            if (toolMatches.Count == 0)
                GUILayout.Label(Text("Keine passenden Werkzeuge", "No matching tools"));
            if (submit && toolMatches.Count != 0)
                OpenTool(toolMatches[0]);

            GUILayout.Space(SectionGap);
            foreach (ToolEntry tool in toolMatches)
            {
                GUILayout.BeginHorizontal();
                string label = Text(tool.German, tool.English);
                GUIContent result = tool.Options == ToolOptions.Activity
                    ? Hint(label, "Letzte Trainer-Meldungen öffnen (Strg+H).", "Open recent trainer messages (Ctrl+H).")
                    : TabHint(tool.Tab, label);
                if (GUILayout.Button(result, theme.ToolResult))
                    OpenTool(tool);
                bool pinned = pinnedTools.Contains(tool.Id);
                string pinLabel = pinned ? Text("Lösen", "Unpin") : Text("Anheften", "Pin");
                if (GUILayout.Button(Hint(pinLabel, "Angeheftete Werkzeuge stehen ohne Suchtext ganz oben.",
                    "Pinned tools appear first when the search is empty."),
                    pinned ? theme.SelectedControl : theme.Control, GUILayout.Width(90)))
                {
                    if (!pinnedTools.Add(tool.Id))
                        pinnedTools.Remove(tool.Id);
                    savedToolPins.Set(string.Join("\n", pinnedTools.OrderBy(id => id, StringComparer.Ordinal)));
                    toolMatches = FindTools(toolQuery, pinnedTools, recentTools);
                    GUIUtility.ExitGUI();
                }
                GUILayout.EndHorizontal();
            }
            GUILayout.EndVertical();
        }

        private static List<ToolEntry> FindTools(string query, ISet<string> pins, List<string> recent)
        {
            const CompareOptions comparison = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;
            CompareInfo comparer = CultureInfo.InvariantCulture.CompareInfo;
            string[] words = query.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 0)
            {
                return Tools.OrderBy(tool => pins.Contains(tool.Id) ? 0 : 1)
                    .ThenBy(tool =>
                    {
                        int index = recent.IndexOf(tool.Id);
                        return index < 0 ? int.MaxValue : index;
                    }).ToList();
            }
            string phrase = string.Join(" ", words);
            return Tools.Where(tool => words.All(word =>
                    comparer.IndexOf(tool.English, word, comparison) >= 0 ||
                    comparer.IndexOf(tool.German, word, comparison) >= 0))
                .OrderBy(tool => Math.Min(MatchRank(tool.English), MatchRank(tool.German)))
                .ToList();

            int MatchRank(string label)
            {
                if (comparer.Compare(label, phrase, comparison) == 0)
                    return 0;
                if (comparer.IsPrefix(label, phrase, comparison))
                    return 1;
                return comparer.IndexOf(label, phrase, comparison) >= 0 ? 2 : 3;
            }
        }

        private void OpenTool(ToolEntry tool)
        {
            RememberTool(recentTools, tool.Id);
            if (tool.Group != CatalogGroup.All || tool.Options == ToolOptions.ItemCatalog || tool.Options == ToolOptions.ItemStock)
            {
                catalogGroup = tool.Group;
                search = "";
                favoritesOnly = false;
                stockOnly = tool.Options == ToolOptions.ItemStock;
                catalogStockPending = stockOnly;
                showFavoriteRestock = false;
                catalogItemToOpen = null;
                if (catalog != null)
                    FilterItems();
            }
            switch (tool.Options)
            {
                case ToolOptions.Workshop:
                    showWorkshop = true;
                    break;
                case ToolOptions.Activity:
                    ToggleActivity();
                    return;
                case ToolOptions.BalanceHistory:
                    credits.ShowHistory = true;
                    favor.ShowHistory = true;
                    goto case ToolOptions.BalanceAdjustments;
                case ToolOptions.BalancePresets:
                    credits.ShowPresets = true;
                    favor.ShowPresets = true;
                    goto case ToolOptions.BalanceAdjustments;
                case ToolOptions.BalanceAdjustments:
                    credits.ShowBalanceOptions = true;
                    favor.ShowBalanceOptions = true;
                    break;
                case ToolOptions.TradeWarnings:
                    Inspection.ShowTradeOptions = true;
                    break;
                case ToolOptions.FavoriteRestock:
                    showFavoriteRestock = true;
                    break;
                case ToolOptions.Maintenance:
                    showMaintenanceOptions = true;
                    break;
                case ToolOptions.FactionOverview:
                    showFactionOverview = true;
                    break;
                case ToolOptions.ReputationHistory:
                    showFactionOverview = false;
                    showReputationHistory = true;
                    break;
                case ToolOptions.ScavengingOptions:
                    showScavengingOptions = true;
                    break;
            }
            NavigateTo(tool.Tab);
        }

        private static void RememberTool(List<string> recent, string id)
        {
            recent.Remove(id);
            recent.Insert(0, id);
            if (recent.Count > RecentToolLimit)
                recent.RemoveAt(recent.Count - 1);
        }

        private enum ToolOptions { None, BalanceAdjustments, BalanceHistory, BalancePresets, TradeWarnings, FavoriteRestock, ItemCatalog, ItemStock, Maintenance, Activity, FactionOverview, ReputationHistory, ScavengingOptions, Workshop }

        private sealed class ToolEntry
        {
            internal ToolEntry(string id, PanelTab tab, string english, string german, ToolOptions options = ToolOptions.None,
                CatalogGroup group = CatalogGroup.All)
            {
                Id = id;
                Tab = tab;
                English = english;
                German = german;
                Options = options;
                Group = group;
            }

            internal string Id { get; }
            internal PanelTab Tab { get; }
            internal string English { get; }
            internal string German { get; }
            internal ToolOptions Options { get; }
            internal CatalogGroup Group { get; }
        }
    }
}
