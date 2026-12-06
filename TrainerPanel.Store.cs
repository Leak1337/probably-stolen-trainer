using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace ProbablyStolenTrainer
{
    public sealed partial class TrainerPanel
    {
        private const int MinReputation = -200;
        private const int MaxReputation = 200;
        private const int ReputationHistoryLimit = 10;
        private int factionIndex;
        private bool showFactionOverview;
        private bool showReputationHistory;
        private bool showScavengingOptions;
        private bool scavengingUnavailable;
        private bool scavengingRiskUnavailable;
        private string scavengingTarget = "";
        private string reputationInput = "";
        private readonly Dictionary<StoreReputation, List<double>> reputationChanges = new Dictionary<StoreReputation, List<double>>();

        private void ResetStoreTools()
        {
            factionIndex = 0;
            showFactionOverview = false;
            showReputationHistory = false;
            reputationInput = "";
            showScavengingOptions = false;
            scavengingTarget = "";
            reputationChanges.Clear();
            ClearLotteryPreviews();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private void DrawStoreTools(PlayerStore store)
        {
            GUILayout.BeginVertical(theme.Section);
            DrawReputation(store);
            GUILayout.EndVertical();
            GUILayout.BeginVertical(theme.Section);
            GUILayout.Label(Text("Schrottplatz", "Dumping Grounds"), theme.Title);
            GUILayout.Space(SectionGap);
            if (scavengingUnavailable)
            {
                GUILayout.Label(Text("Schrottplatz-Werkzeuge sind mit dieser Spielversion nicht kompatibel.",
                    "Dumping Grounds tools are incompatible with this game version."));
            }
            else
            {
                try
                {
                    DrawScavenging(store);
                }
                catch (Exception error) when (IsGameApiError(error))
                {
                    scavengingUnavailable = true;
                    Debug.LogWarning($"Probably Stolen Trainer: scavenging tools disabled. {error}");
                    GUIUtility.ExitGUI();
                }
            }
            GUILayout.EndVertical();
            DrawGambling(store);
        }

        private void DrawReputation(PlayerStore store)
        {
            GUILayout.Label(Text("Fraktionsruf", "Faction reputation"), theme.Title);
            GUILayout.Space(SectionGap);
            var factions = store.storeReputations;
            if (factions == null || factions.Count == 0)
            {
                GUILayout.Label(Text("Für diesen Spielstand sind keine Fraktionen geladen.", "No factions are loaded for this run."));
                return;
            }

            factionIndex = Math.Clamp(factionIndex, 0, factions.Count - 1);
            bool showOverview = GUILayout.Toggle(showFactionOverview, Hint(
                Text("Alle Fraktionen anzeigen", "Show all factions"),
                "Zeigt den aktuellen Ruf aller Fraktionen. Wähle eine zum Bearbeiten aus.",
                "View current reputation for every faction. Select one to edit it."));
            if (showOverview != showFactionOverview)
            {
                showFactionOverview = showOverview;
                GUIUtility.ExitGUI();
            }
            if (showFactionOverview)
            {
                for (int index = 0; index < factions.Count; index++)
                {
                    StoreReputation listedFaction = factions[index];
                    if (listedFaction == null)
                        continue;

                    string label = $"{FactionName(listedFaction)} · {DecimalNumber(listedFaction.GetReputationExact())}";
                    if (GUILayout.Button(label, index == factionIndex ? theme.SelectedControl : theme.Control))
                    {
                        showFactionOverview = false;
                        SelectFaction(index);
                    }
                }
                return;
            }

            StoreReputation faction = factions[factionIndex];
            GUILayout.BeginHorizontal();
            bool previous = EnabledButton("<", factionIndex > 0, 36);
            GUILayout.Label(faction == null ? Text("Fraktion nicht verfügbar", "Faction unavailable") : FactionName(faction));
            GUILayout.FlexibleSpace();
            GUILayout.Label($"{factionIndex + 1}/{factions.Count}");
            bool next = EnabledButton(">", factionIndex < factions.Count - 1, 36);
            GUILayout.EndHorizontal();
            if (previous || next)
                SelectFaction(factionIndex + (next ? 1 : -1));

            if (faction == null)
                return;

            double current = faction.GetReputationExact();
            GUILayout.Label(Text($"Aktueller Ruf · {DecimalNumber(current)}", $"Current reputation · {DecimalNumber(current)}"));
            GUILayout.Space(SectionGap);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("−10"))
                SetReputation(faction, current - 10);
            if (GUILayout.Button("+10"))
                SetReputation(faction, current + 10);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label(Text("Neuer Ruf (−200 bis 200)", "New reputation (−200 to 200)"));
            reputationInput = GUILayout.TextField(reputationInput, GUILayout.Width(75));
            if (GUILayout.Button(Text("Setzen", "Set"), GUILayout.Width(75)))
            {
                if (TryParseReputation(reputationInput, out int value))
                    SetReputation(faction, value);
                else
                    Feedback = Text("Ganze Zahl von −200 bis 200 eingeben.", "Enter a whole number from −200 to 200.");
            }
            GUILayout.EndHorizontal();
            reputationChanges.TryGetValue(faction, out List<double> changes);
            if (EnabledButton(Text("Letzte Rufänderung rückgängig", "Undo last reputation change"), changes?.Count > 0))
                UndoReputation(faction, changes, 1);
            DrawReputationHistory(faction, current, changes);
        }

        private void SelectFaction(int index)
        {
            factionIndex = index;
            reputationInput = "";
            Feedback = "";
            GUIUtility.ExitGUI();
        }

        private static bool TryParseReputation(string input, out int value) =>
            int.TryParse(input?.Trim().Replace('−', '-'), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value) &&
            value >= MinReputation && value <= MaxReputation;

        private static string FactionName(StoreReputation faction) =>
            string.IsNullOrWhiteSpace(faction.factionDisplay) ? faction.factionId : faction.factionDisplay;

        private void SetReputation(StoreReputation faction, double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
            {
                Feedback = Text("Der aktuelle Ruf ist ungültig. Gib einen neuen Wert ein.", "The current reputation is invalid. Enter a new value.");
                return;
            }

            double previous = faction.GetReputationExact();
            faction.SetReputation(Math.Clamp(value, MinReputation, MaxReputation));
            double current = faction.GetReputationExact();
            double delta = current - previous;
            if (double.IsNaN(delta) || double.IsInfinity(delta))
                reputationChanges.Remove(faction);
            else if (delta != 0)
            {
                if (!reputationChanges.TryGetValue(faction, out List<double> changes))
                {
                    changes = new List<double>(ReputationHistoryLimit);
                    reputationChanges.Add(faction, changes);
                }
                RecordReputationChange(changes, delta);
            }
            string amount = DecimalNumber(current);
            string name = FactionName(faction);
            Feedback = Text($"{name} · Ruf gesetzt auf {amount}", $"{name} · Reputation set to {amount}");
            GUIUtility.ExitGUI();
        }

        private static void RecordReputationChange(List<double> changes, double delta)
        {
            if (changes.Count == ReputationHistoryLimit)
                changes.RemoveAt(0);
            changes.Add(delta);
        }

        private void DrawReputationHistory(StoreReputation faction, double current, List<double> changes)
        {
            bool show = GUILayout.Toggle(showReputationHistory, Hint(Text("Rufverlauf anzeigen", "Show reputation history"),
                "Zeigt die letzten zehn Trainer-Änderungen für diese Fraktion.",
                "Show the last ten trainer changes for this faction."));
            if (show != showReputationHistory)
            {
                showReputationHistory = show;
                GUIUtility.ExitGUI();
            }
            if (!showReputationHistory)
                return;
            if (changes == null || changes.Count == 0)
            {
                GUILayout.Label(Text("Keine Rufänderungen in dieser Sitzung.", "No reputation changes in this session."));
                return;
            }

            var amounts = new string[changes.Count];
            for (int index = 0; index < changes.Count; index++)
            {
                double delta = changes[changes.Count - 1 - index];
                amounts[index] = delta > 0 ? $"+{DecimalNumber(delta)}" : DecimalNumber(delta);
            }
            GUILayout.Label(string.Join("  ·  ", amounts));
            if (changes.Count == 1)
                return;

            bool canUndo = TryGetReputationUndoTarget(current, changes, changes.Count, out double target);
            string label = canUndo
                ? Text($"Alle {Number(changes.Count)} Änderungen rückgängig · {DecimalNumber(target)}",
                    $"Undo all {Number(changes.Count)} changes · {DecimalNumber(target)}")
                : Text("Rückgängig würde den Rufbereich überschreiten.", "Undo would exceed the reputation range.");
            if (EnabledButton(Hint(label, "Macht die aufgezeichneten Trainer-Änderungen rückgängig. Rufänderungen aus dem Spiel bleiben erhalten.",
                "Reverse the recorded trainer changes while preserving reputation gained or lost in the game."), canUndo, GUI.skin.button))
                UndoReputation(faction, changes, changes.Count);
        }

        private static bool TryGetReputationUndoTarget(double current, IReadOnlyList<double> changes, int count, out double target)
        {
            double change = 0;
            for (int index = changes.Count - count; index < changes.Count; index++)
                change += changes[index];

            target = current - change;
            return target >= MinReputation && target <= MaxReputation;
        }

        private void UndoReputation(StoreReputation faction, List<double> changes, int count)
        {
            double current = faction.GetReputationExact();
            if (!TryGetReputationUndoTarget(current, changes, count, out double target))
            {
                Feedback = Text("Rückgängig würde den Rufbereich überschreiten.", "Undo would exceed the reputation range.");
                return;
            }

            if (target != current)
                faction.SetReputation(target);
            changes.RemoveRange(changes.Count - count, count);
            if (changes.Count == 0)
                reputationChanges.Remove(faction);
            string amount = DecimalNumber(faction.GetReputationExact());
            string name = FactionName(faction);
            Feedback = Text($"{name} · {Number(count)} rückgängig · Ruf {amount}",
                $"{name} · Undid {Number(count)} · Reputation {amount}");
            GUIUtility.ExitGUI();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private void DrawScavenging(PlayerStore store)
        {
            MapUIManager map = GetDumpingGroundsMap();
            if (map == null)
            {
                GUILayout.Label(Text("Suchversuche können vor Ort aufgefüllt werden.", "Refill scavenging attempts while at the Dumping Grounds."));
                return;
            }

            if (store.healthData?.isWoundedFresh == true)
            {
                GUILayout.Label(Text("Die aktuelle Verletzung verhindert das Suchen.", "Your current injury prevents scavenging."));
                return;
            }

            int maximum = Math.Max(0, ScavHelper.GetMaxScavAttempts());
            int remaining = maximum - Math.Clamp(store.scavengingAttempts, 0, maximum);
            string allowance = $"{Number(remaining)} / {Number(maximum)}";
            GUILayout.Label(Text($"Übrige Suchversuche · {allowance}", $"Remaining scavenging attempts · {allowance}"));
            bool canRefill = store.scavengingAttempts > 0;
            GUILayout.BeginHorizontal();
            if (EnabledButton(Text("Einen Versuch auffüllen", "Restore one attempt"), canRefill))
            {
                store.scavengingAttempts--;
                map.UpdateScavUI();
                Feedback = Text("Ein Suchversuch aufgefüllt.", "One scavenging attempt restored.");
            }
            if (EnabledButton(Text("Alle Versuche auffüllen", "Refill all attempts"), canRefill))
            {
                ScavHelper.ResetScavenging();
                map.UpdateScavUI();
                Feedback = Text("Suchversuche aufgefüllt.", "Scavenging attempts refilled.");
            }
            GUILayout.EndHorizontal();

            bool show = GUILayout.Toggle(showScavengingOptions, Text("Zielwert und Verletzungsrisiko", "Attempt target and injury risk"));
            if (show != showScavengingOptions)
            {
                showScavengingOptions = show;
                GUIUtility.ExitGUI();
            }
            if (!showScavengingOptions)
                return;

            GUILayout.Label(Text($"Ziel für übrige Versuche (bis {Number(maximum)})", $"Remaining attempts target (up to {Number(maximum)})"));
            scavengingTarget = GUILayout.TextField(scavengingTarget);
            bool hasTarget = BalanceControl.TryParse(scavengingTarget, out int target);
            bool canReachTarget = hasTarget && TryGetScavengingRefill(store.scavengingAttempts, maximum, target, out _);
            string targetLabel = canReachTarget ? Text($"Auf {Number(target)} Versuche auffüllen", $"Restore to {Number(target)} attempts") :
                Text("Bis zum Zielwert auffüllen", "Restore to target");
            if (EnabledButton(Hint(targetLabel, "Füllt nur bis zum Ziel auf, höchstens bis zum aktuellen Spielmaximum.",
                "Restore only to the target, up to the game's current allowance."), canReachTarget, GUI.skin.button))
                RefillScavengingToTarget(store, target);

            if (scavengingRiskUnavailable)
            {
                GUILayout.Label(Text("Verletzungsrisiko für diese Spielversion nicht verfügbar.",
                    "Injury risk is unavailable for this game version."));
            }
            else if (EnabledButton(Hint(Text("Verletzungsrisiko prüfen", "Check injury risk"),
                "Zeigt die aktuellen Chancen der leichten und schweren Verletzungswürfe des Spiels.",
                "Show the current chances for the game's minor and major injury rolls."),
                store.scavengingAttempts < maximum, GUI.skin.button))
            {
                try
                {
                    ShowScavengingRisk();
                }
                catch (Exception error) when (IsGameApiError(error))
                {
                    scavengingRiskUnavailable = true;
                    Debug.LogWarning($"Probably Stolen Trainer: scavenging injury risk unavailable. {error}");
                    GUIUtility.ExitGUI();
                }
            }
        }

        private static bool TryGetScavengingRefill(int attemptsUsed, int maximum, int target, out int nextAttemptsUsed)
        {
            nextAttemptsUsed = attemptsUsed;
            if (maximum <= 0 || target <= 0 || target > maximum || attemptsUsed <= maximum - target)
                return false;

            nextAttemptsUsed = maximum - target;
            return true;
        }

        private void RefillScavengingToTarget(PlayerStore store, int target)
        {
            MapUIManager map = GetDumpingGroundsMap();
            if (map == null || store.healthData?.isWoundedFresh == true ||
                !TryGetScavengingRefill(store.scavengingAttempts, ScavHelper.GetMaxScavAttempts(), target, out int nextAttemptsUsed))
            {
                Feedback = Text("Das Ziel ist unter den aktuellen Bedingungen nicht verfügbar.",
                    "The target is unavailable under the current conditions.");
                return;
            }

            store.scavengingAttempts = nextAttemptsUsed;
            map.UpdateScavUI();
            Feedback = Text($"Suchversuche aufgefüllt · {Number(target)} übrig",
                $"Scavenging attempts restored · {Number(target)} remaining");
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private void ShowScavengingRisk()
        {
            string minor = DecimalNumber(Math.Clamp(ScavHelper.GetMinorWoundChance(), 0f, 100f));
            string major = DecimalNumber(Math.Clamp(ScavHelper.GetMajorWoundChance(), 0f, 100f));
            Feedback = Text($"Verletzungswürfe · Leicht {minor} % · Schwer {major} %",
                $"Injury rolls · Minor {minor}% · Major {major}%");
        }

        private static MapUIManager GetDumpingGroundsMap()
        {
            MapUIManager map = MapUIManager.Instance;
            return map != null && map.isOutside && map.Current?.Id == AfterhourLocation.DUMPING_GROUND ? map : null;
        }
    }
}
