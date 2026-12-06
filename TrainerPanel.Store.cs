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
        private int factionIndex;
        private string reputationInput = "";
        private readonly Dictionary<StoreReputation, double> reputationUndo = new Dictionary<StoreReputation, double>();

        private void ResetStoreTools()
        {
            factionIndex = 0;
            reputationInput = "";
            reputationUndo.Clear();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private void DrawStoreTools(PlayerStore store)
        {
            GUILayout.BeginVertical(theme.Section);
            DrawReputation(store);
            GUILayout.EndVertical();
            GUILayout.BeginVertical(theme.Section);
            DrawScavenging(store);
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

            factionIndex = Math.Min(factionIndex, factions.Count - 1);
            StoreReputation faction = factions[factionIndex];
            GUILayout.BeginHorizontal();
            bool previous = EnabledButton("<", factionIndex > 0, 36);
            GUILayout.Label(faction == null ? Text("Fraktion nicht verfügbar", "Faction unavailable") : FactionName(faction));
            GUILayout.FlexibleSpace();
            GUILayout.Label($"{factionIndex + 1}/{factions.Count}");
            bool next = EnabledButton(">", factionIndex < factions.Count - 1, 36);
            GUILayout.EndHorizontal();
            if (previous || next)
            {
                factionIndex += next ? 1 : -1;
                reputationInput = "";
                Feedback = "";
                GUIUtility.ExitGUI();
            }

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
            if (EnabledButton(Text("Rufänderung rückgängig", "Undo reputation change"), reputationUndo.ContainsKey(faction)))
                UndoReputation(faction);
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
                reputationUndo.Remove(faction);
            else if (delta != 0)
                reputationUndo[faction] = delta;
            string amount = DecimalNumber(current);
            Feedback = Text($"Ruf gesetzt · {amount}", $"Reputation set · {amount}");
        }

        private void UndoReputation(StoreReputation faction)
        {
            double previous = faction.GetReputationExact() - reputationUndo[faction];
            if (double.IsNaN(previous) || previous < MinReputation || previous > MaxReputation)
            {
                Feedback = Text("Rückgängig würde den Rufbereich überschreiten.", "Undo would exceed the reputation range.");
                return;
            }

            faction.SetReputation(previous);
            reputationUndo.Remove(faction);
            string amount = DecimalNumber(faction.GetReputationExact());
            Feedback = Text($"Ruf rückgängig · {amount}", $"Reputation undone · {amount}");
        }

        private void DrawScavenging(PlayerStore store)
        {
            GUILayout.Label(Text("Schrottplatz", "Dumping Grounds"), theme.Title);
            GUILayout.Space(SectionGap);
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

            int remaining = Math.Max(0, ScavHelper.GetScavTimeLeft());
            GUILayout.Label(Text($"Übrige Suchversuche · {Number(remaining)}", $"Remaining scavenging attempts · {Number(remaining)}"));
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
        }

        private static MapUIManager GetDumpingGroundsMap()
        {
            MapUIManager map = MapUIManager.Instance;
            return map != null && map.isOutside && map.Current?.Id == AfterhourLocation.DUMPING_GROUND ? map : null;
        }
    }
}
