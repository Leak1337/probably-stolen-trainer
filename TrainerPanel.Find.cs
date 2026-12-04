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
        private static readonly ToolEntry[] Tools =
        {
            new ToolEntry(PanelTab.Balances, "Change credits or Wild Favor", "Credits oder Wild Favor ändern"),
            new ToolEntry(PanelTab.Balances, "Add or subtract an amount", "Betrag addieren oder abziehen", ToolOptions.BalanceAdjustments),
            new ToolEntry(PanelTab.Balances, "Undo a balance change or hold a minimum", "Guthabenänderung rückgängig machen oder Mindeststand halten"),
            new ToolEntry(PanelTab.Balances, "Set a custom minimum balance", "Eigenen Mindeststand für Guthaben setzen", ToolOptions.BalanceAdjustments),
            new ToolEntry(PanelTab.Balances, "Show balance change history and undo recorded changes", "Änderungsverlauf für Guthaben und Sammel-Rückgängig", ToolOptions.BalanceHistory),
            new ToolEntry(PanelTab.Items, "Find and add an item", "Gegenstand suchen und hinzufügen"),
            new ToolEntry(PanelTab.Items, "Save and find favorite items", "Gegenstände als Favoriten speichern und finden"),
            new ToolEntry(PanelTab.Items, "Use item quantity presets", "Mengen-Voreinstellungen für Gegenstände"),
            new ToolEntry(PanelTab.Items, "Check and top up shop stock", "Ladenbestand prüfen und auffüllen"),
            new ToolEntry(PanelTab.Inspection, "Inspect customers and item tooltips", "Kunden und Gegenstands-Tooltips analysieren"),
            new ToolEntry(PanelTab.Inspection, "Show lottery ticket details in tooltips", "Lotteriedetails im Tooltip anzeigen"),
            new ToolEntry(PanelTab.Inspection, "Set purchase and sale warnings", "Warnungen für Käufe und Verkäufe einstellen", ToolOptions.TradeWarnings),
            new ToolEntry(PanelTab.Shop, "Change or undo faction reputation", "Fraktionsruf ändern oder rückgängig machen"),
            new ToolEntry(PanelTab.Shop, "Restore scavenging attempts", "Suchversuche auffüllen"),
            new ToolEntry(PanelTab.Shop, "Check lottery tickets and redeem prizes", "Lotterielose prüfen und Gewinne einlösen"),
            new ToolEntry(PanelTab.Shop, "Raise the luck of current lottery tickets", "Glück aktueller Lotterielose erhöhen"),
            new ToolEntry(PanelTab.Shop, "Larger scratch brush", "Größerer Rubbelpinsel"),
            new ToolEntry(PanelTab.Maintenance, "Treat wounds", "Wunden behandeln"),
            new ToolEntry(PanelTab.Maintenance, "Repair and recharge shop inventory", "Ladeninventar reparieren und aufladen", ToolOptions.Maintenance),
            new ToolEntry(PanelTab.Maintenance, "Check repair and recharge needs", "Reparatur- und Ladebedarf prüfen"),
            new ToolEntry(PanelTab.Maintenance, "Inspect risks across the shop inventory", "Risiken im gesamten Ladenbestand prüfen")
        };

        private bool findingTool;
        private bool focusFinder;
        private string toolQuery = "";
        private List<ToolEntry> toolMatches;

        private void HandleFinderShortcut()
        {
            Event current = Event.current;
            if (current.type != EventType.KeyDown || !current.control || current.keyCode != KeyCode.K)
                return;

            current.Use();
            ToggleToolFinder();
        }

        private void ToggleToolFinder()
        {
            findingTool = !findingTool;
            if (findingTool)
            {
                toolQuery = "";
                toolMatches = FindTools(toolQuery);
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
                toolMatches = FindTools(query);
                GUIUtility.ExitGUI();
            }

            if (toolMatches.Count == 0)
                GUILayout.Label(Text("Keine passenden Werkzeuge", "No matching tools"));
            if (submit && toolMatches.Count != 0)
                OpenTool(toolMatches[0]);

            GUILayout.Space(SectionGap);
            foreach (ToolEntry tool in toolMatches)
            {
                if (GUILayout.Button(Text(tool.German, tool.English), theme.Navigation))
                    OpenTool(tool);
            }
            GUILayout.EndVertical();
        }

        private static List<ToolEntry> FindTools(string query)
        {
            const CompareOptions comparison = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;
            CompareInfo comparer = CultureInfo.InvariantCulture.CompareInfo;
            string[] words = query.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            return Tools.Where(tool => words.All(word =>
                comparer.IndexOf(tool.English, word, comparison) >= 0 ||
                comparer.IndexOf(tool.German, word, comparison) >= 0)).ToList();
        }

        private void OpenTool(ToolEntry tool)
        {
            switch (tool.Options)
            {
                case ToolOptions.BalanceHistory:
                    credits.ShowHistory = true;
                    favor.ShowHistory = true;
                    goto case ToolOptions.BalanceAdjustments;
                case ToolOptions.BalanceAdjustments:
                    credits.ShowBalanceOptions = true;
                    favor.ShowBalanceOptions = true;
                    break;
                case ToolOptions.TradeWarnings:
                    Inspection.ShowTradeOptions = true;
                    break;
                case ToolOptions.Maintenance:
                    showMaintenanceOptions = true;
                    break;
            }
            NavigateTo(tool.Tab);
        }

        private enum ToolOptions { None, BalanceAdjustments, BalanceHistory, TradeWarnings, Maintenance }

        private sealed class ToolEntry
        {
            internal ToolEntry(PanelTab tab, string english, string german, ToolOptions options = ToolOptions.None)
            {
                Tab = tab;
                English = english;
                German = german;
                Options = options;
            }

            internal PanelTab Tab { get; }
            internal string English { get; }
            internal string German { get; }
            internal ToolOptions Options { get; }
        }
    }
}
