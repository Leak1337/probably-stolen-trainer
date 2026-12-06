using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ProbablyStolenTrainer
{
    public sealed partial class TrainerPanel
    {
        private readonly ActivityLog activity = new ActivityLog();
        private bool showingActivity;
        private string feedback = "";

        private string Feedback
        {
            get => feedback;
            set
            {
                feedback = value;
                if (!string.IsNullOrWhiteSpace(value))
                    activity.Record((int)selectedTab, value);
            }
        }

        private bool ShowingToolPanel => findingTool || showingActivity;

        private void ToggleActivity()
        {
            showingActivity = !showingActivity;
            findingTool = false;
            scrollPosition = Vector2.zero;
            GUI.FocusControl("");
            GUIUtility.ExitGUI();
        }

        private void DrawActivity()
        {
            GUILayout.BeginVertical(theme.Section);
            GUILayout.Label(Text("Sitzungsprotokoll", "Session activity"), theme.Title);
            bool hasEntries = activity.Entries.Count > 0;
            GUILayout.BeginHorizontal();
            if (EnabledButton(Text("Protokoll kopieren", "Copy log"), hasEntries))
                GUIUtility.systemCopyBuffer = string.Join(Environment.NewLine, activity.Entries.Reverse().Select(FormatActivity));
            if (EnabledButton(Text("Protokoll leeren", "Clear log"), hasEntries))
            {
                activity.Clear();
                Feedback = "";
                GUIUtility.ExitGUI();
            }
            GUILayout.EndHorizontal();

            if (!hasEntries)
                GUILayout.Label(Text("Noch keine Trainer-Meldungen in dieser Sitzung.", "No trainer messages in this session."));
            for (int index = activity.Entries.Count - 1; index >= 0; index--)
                GUILayout.Label(FormatActivity(activity.Entries[index]));
            GUILayout.EndVertical();
        }

        private static string FormatActivity(ActivityLog.Entry entry)
        {
            string tab = (IsGerman ? GermanTabs : EnglishTabs)[entry.Tab];
            string repeat = entry.Repetitions > 1 ? $" ×{Number(entry.Repetitions)}" : "";
            return $"{tab} · {entry.Text}{repeat}";
        }
    }

    internal sealed class ActivityLog
    {
        private const int EntryLimit = 24;
        private readonly List<Entry> entries = new List<Entry>(EntryLimit);
        internal IReadOnlyList<Entry> Entries => entries;

        internal void Record(int tab, string text)
        {
            if (entries.Count > 0)
            {
                Entry previous = entries[entries.Count - 1];
                if (previous.Tab == tab && previous.Text == text)
                {
                    if (previous.Repetitions < int.MaxValue)
                        previous.Repetitions++;
                    return;
                }
            }
            if (entries.Count == EntryLimit)
                entries.RemoveAt(0);
            entries.Add(new Entry(tab, text));
        }

        internal void Clear() => entries.Clear();

        internal sealed class Entry
        {
            internal Entry(int tab, string text)
            {
                Tab = tab;
                Text = text;
            }

            internal int Tab { get; }
            internal string Text { get; }
            internal int Repetitions { get; set; } = 1;
        }
    }
}
