using System;
using UnityEngine;

namespace ProbablyStolenTrainer
{
    public sealed partial class TrainerPanel
    {
        private const float ClassicWidth = 480;
        private const float ClassicHeight = 440;
        private const float ClassicHeaderHeight = 24;
        private const float ClassicPadding = 8;
        private const float ClassicTabTop = 61;
        private const float ClassicTabHeight = 24;
        private const float ClassicFooterHeight = 36;
        private static readonly Color ClassicBorder = new Color32(68, 86, 105, 255);
        private static readonly Color ClassicBackground = new Color32(24, 30, 39, 255);
        private static readonly Color ClassicHeader = new Color32(37, 48, 62, 255);
        private static ConfigEntry<bool> classicMenu;

        private static bool UsesClassicMenu => classicMenu?.Value == true;

        internal static void ConfigureMenuLayout(ModConfig config)
        {
            classicMenu = config.Define("classic_menu", false, "Trainer",
                () => Text("Klassisches Menü verwenden", "Use the classic menu"));
        }

        private void ToggleMenuLayout()
        {
            classicMenu.Set(!UsesClassicMenu);
            scrollPosition = Vector2.zero;
            GUI.FocusControl("");
            focusFinder = findingTool;
            GUIUtility.ExitGUI();
        }

        private void DrawClassicChrome()
        {
            DrawSurface(new Rect(0, 0, window.width, window.height), ClassicBorder);
            DrawSurface(new Rect(1, 1, window.width - 2, window.height - 2), ClassicBackground);
            DrawSurface(new Rect(1, 1, window.width - 2, ClassicHeaderHeight - 1), ClassicHeader);
            GUI.Label(new Rect(ClassicPadding, 0, window.width - 2 * ClassicPadding, ClassicHeaderHeight),
                "Probably Stolen Trainer", theme.Title);

            float right = window.width - ClassicPadding;
            if (GUI.Button(TakeHeaderButton(ref right, 76, 30, 24),
                Hint("Modern", "Zur modernen Ansicht wechseln.", "Switch to the modern layout.")))
                ToggleMenuLayout();
            if (GUI.Button(TakeHeaderButton(ref right, 60, 30, 24),
                Hint(Text("EN", "DE"), "Menüsprache wechseln.", "Switch the menu language.")))
                ToggleLanguage();
            if (GUI.Button(TakeHeaderButton(ref right, 64, 30, 24),
                Hint(Text("Suchen", "Find"), "Werkzeug per Namen finden (Strg+K).", "Find a tool by name (Ctrl+K).")))
                ToggleToolFinder();
            if (right >= 110)
                GUI.Label(new Rect(ClassicPadding, 30, right - ClassicPadding, 24), Text("Sprache", "Language"));

            string[] labels = IsGerman ? GermanTabs : EnglishTabs;
            if (window.width >= 430 && !ShowingToolPanel)
            {
                var toolbar = new Rect(ClassicPadding, ClassicTabTop, window.width - 2 * ClassicPadding, ClassicTabHeight);
                int current = (int)selectedTab;
                var tabs = new GUIContent[labels.Length];
                for (int index = 0; index < labels.Length; index++)
                    tabs[index] = TabHint((PanelTab)index, labels[index]);
                int next = GUI.Toolbar(toolbar, current, tabs);
                if (next >= 0 && next != current)
                    NavigateTo((PanelTab)next);
            }
            else
            {
                for (int index = 0; index < labels.Length; index++)
                {
                    var tab = (PanelTab)index;
                    bool selected = !ShowingToolPanel && selectedTab == tab;
                    if (DrawChromeButton(GetClassicTabBounds(window.width, index), TabHint(tab, labels[index]), selected) && !selected)
                        NavigateTo(tab);
                }
            }

            if (GUI.Button(new Rect(ClassicPadding, window.height - 31, window.width - 2 * ClassicPadding, 26),
                Text("Schließen (F7)", "Close (F7)")))
                CloseMenu();
        }

        private static Rect GetClassicTabBounds(float width, int index)
        {
            int columns = width >= 430 ? TabCount : width >= 280 ? 3 : 2;
            const float gap = 4;
            float tabWidth = Math.Max(0, (width - 2 * ClassicPadding - (columns - 1) * gap) / columns);
            return new Rect(ClassicPadding + index % columns * (tabWidth + gap),
                ClassicTabTop + index / columns * (ClassicTabHeight + gap), tabWidth, ClassicTabHeight);
        }

        private static Rect GetClassicContentBounds(float width, float height)
        {
            float top = GetClassicTabBounds(width, TabCount - 1).yMax + ClassicPadding;
            return new Rect(ClassicPadding, top, Math.Max(1, width - 2 * ClassicPadding),
                Math.Max(1, height - top - ClassicFooterHeight));
        }
    }
}
