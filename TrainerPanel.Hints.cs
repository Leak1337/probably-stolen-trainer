using System;
using UnityEngine;

namespace ProbablyStolenTrainer
{
    public sealed partial class TrainerPanel
    {
        internal static GUIContent Hint(string label, string de, string en) =>
            new GUIContent(label, Text(de, en));

        private static GUIContent TabHint(PanelTab tab, string label)
        {
            switch (tab)
            {
                case PanelTab.Balances:
                    return Hint(label, "Credits und Wild Favor ändern, rückgängig machen oder als Mindeststand halten.",
                        "Change or undo Credits and Wild Favor balances, or set a minimum.");
                case PanelTab.Items:
                    return Hint(label, "Gegenstände ansehen, hinzufügen oder den Ladenbestand auffüllen.",
                        "Preview and add items, or top up shop stock.");
                case PanelTab.Inspection:
                    return Hint(label, "Kundenanzeigen, Hinweise auf Fälschungen und Diebesgut sowie Handelswarnungen einstellen.",
                        "Set up customer overlays, item authenticity hints, and trade warnings.");
                case PanelTab.Shop:
                    return Hint(label, "Fraktionsruf ändern und Suchversuche auf dem Schrottplatz auffüllen.",
                        "Change faction reputation and refill Dumping Grounds scavenging attempts.");
                default:
                    return Hint(label, "Verletzungen behandeln und eigene Ware reparieren oder aufladen.",
                        "Treat wounds and repair or recharge owned shop inventory.");
            }
        }

        private void DrawMenuHint()
        {
            Event current = Event.current;
            if (current.type != EventType.Repaint || string.IsNullOrEmpty(GUI.tooltip))
                return;

            var area = new Rect(0, 0, window.width, window.height);
            if (!area.Contains(current.mousePosition))
                return;

            var content = new GUIContent(GUI.tooltip);
            float width = Math.Min(320, area.width - 12);
            if (width <= 0)
                return;

            float height = Math.Min(theme.Hint.CalcHeight(content, width), area.height - 12);
            if (height <= 0)
                return;

            Rect bounds = HintBounds(area, current.mousePosition, width, height);
            DrawSurface(bounds, PanelBorder);
            DrawSurface(new Rect(bounds.x + 1, bounds.y + 1, width - 2, height - 2), PanelHeader);
            GUI.Label(bounds, content, theme.Hint);
        }

        private static Rect HintBounds(Rect area, Vector2 mouse, float width, float height)
        {
            const float edge = 6;
            float x = Math.Clamp(mouse.x + 14, area.xMin + edge, area.xMax - width - edge);
            float y = mouse.y + 18;
            if (y + height > area.yMax - edge)
                y = mouse.y - height - 10;

            return new Rect(x, Math.Clamp(y, area.yMin + edge, area.yMax - height - edge), width, height);
        }
    }
}
