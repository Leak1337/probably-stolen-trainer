using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace ProbablyStolenTrainer
{
    public sealed partial class TrainerPanel
    {
        private const int BalancePresetLimit = 4;
        private static ConfigEntry<string> creditPresets;
        private static ConfigEntry<string> favorPresets;

        internal static void ConfigureBalancePresets(ModConfig config)
        {
            creditPresets = config.Define("credit_presets", "", "Trainer",
                () => Text("Gespeicherte Credit-Beträge", "Saved credit amounts"));
            favorPresets = config.Define("favor_presets", "", "Trainer",
                () => Text("Gespeicherte Wild-Favor-Beträge", "Saved Wild Favor amounts"));
        }

        private void DrawBalancePresets(string name, ref int balance, BalanceControl control, ConfigEntry<string> setting)
        {
            bool show = GUILayout.Toggle(control.ShowPresets, Text("Gespeicherte Beträge", "Saved amounts"));
            if (show != control.ShowPresets)
            {
                control.ShowPresets = show;
                GUIUtility.ExitGUI();
            }
            if (!control.ShowPresets)
                return;

            List<int> presets = ReadBalancePresets(setting.Value);
            for (int index = 0; index < presets.Count; index++)
            {
                int amount = presets[index];
                GUILayout.BeginHorizontal();
                if (GUILayout.Button(Hint(Number(amount), "Betrag ins Eingabefeld übernehmen.",
                    "Load the amount into the balance field.")))
                    control.Input = amount.ToString(CultureInfo.InvariantCulture);

                if (EnabledButton(Hint("+", "Gespeicherten Betrag addieren.", "Add the saved amount."),
                    CanAdjustBalance(balance, control.Minimum, amount, BalanceChange.Add), GUI.skin.button, GUILayout.Width(34)))
                    ChangeBalance(name, ref balance, control, amount, BalanceChange.Add);
                if (EnabledButton(Hint("−", "Gespeicherten Betrag abziehen.", "Subtract the saved amount."),
                    CanAdjustBalance(balance, control.Minimum, amount, BalanceChange.Subtract), GUI.skin.button, GUILayout.Width(34)))
                    ChangeBalance(name, ref balance, control, amount, BalanceChange.Subtract);
                if (GUILayout.Button(Hint("×", "Gespeicherten Betrag entfernen.",
                    "Remove the saved amount."), GUILayout.Width(34)))
                {
                    presets.RemoveAt(index);
                    SaveBalancePresets(setting, presets);
                    GUIUtility.ExitGUI();
                }
                GUILayout.EndHorizontal();
            }

            bool valid = BalanceControl.TryParse(control.Input, out int entered) && entered > 0;
            bool canSave = valid && presets.Count < BalancePresetLimit && !presets.Contains(entered);
            if (EnabledButton(Hint(Text("Eingegebenen Betrag speichern", "Save entered amount"),
                "Speichert bis zu vier unterschiedliche positive Beträge je Währung.",
                "Save up to four distinct positive amounts per currency."), canSave, GUI.skin.button))
            {
                presets.Add(entered);
                SaveBalancePresets(setting, presets);
                GUIUtility.ExitGUI();
            }
        }

        private static List<int> ReadBalancePresets(string saved)
        {
            var presets = new List<int>(BalancePresetLimit);
            foreach (string value in (saved ?? "").Split(','))
            {
                if (!BalanceControl.TryParse(value, out int amount) || amount <= 0 || presets.Contains(amount))
                    continue;

                presets.Add(amount);
                if (presets.Count == BalancePresetLimit)
                    break;
            }
            return presets;
        }

        private static void SaveBalancePresets(ConfigEntry<string> setting, List<int> presets) =>
            setting.Set(string.Join(",", presets.ConvertAll(amount => amount.ToString(CultureInfo.InvariantCulture))));

        private static bool CanAdjustBalance(int balance, int? minimum, int amount, BalanceChange change) =>
            BalanceControl.TryGetTarget(balance, amount, change, out int target) && target >= minimum.GetValueOrDefault();
    }
}
