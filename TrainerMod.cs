using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace ProbablyStolenTrainer
{
    public sealed class TrainerMod : IMod
    {
        private TrainerPanel panel;
        private InspectionOptions inspection;
        private bool enabled;

        public void Init(ModManifest manifest)
        {
            ModConfig config = ModHelper.GetConfig(manifest.ID);
            TrainerPanel.ConfigureLanguage(config);
            inspection = new InspectionOptions(config);
            TradeWarnings.Initialize(config);
        }

        public void OnEnable()
        {
            if (enabled)
                return;

            enabled = true;
            ModHook.OnGameLoadedNormal += CreatePanel;
            ModHook.OnNewGameStarted += OnNewGame;
            ModHook.OnCreateTooltipLate += inspection.AppendItemDetails;
            TradeWarnings.Start();

            if (PlayerStore.HasInstance)
                CreatePanel();
        }

        public void OnDisable()
        {
            if (!enabled)
                return;

            enabled = false;
            ModHook.OnGameLoadedNormal -= CreatePanel;
            ModHook.OnNewGameStarted -= OnNewGame;
            ModHook.OnCreateTooltipLate -= inspection.AppendItemDetails;
            TradeWarnings.Stop();

            TrainerPanel previousPanel = panel;
            panel = null;
            if (previousPanel != null)
            {
                previousPanel.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(previousPanel.gameObject);
            }
        }

        private void OnNewGame(string scenarioId) => CreatePanel();

        private void CreatePanel()
        {
            if (!enabled)
                return;

            if (panel == null)
            {
                // Gehört zur Spielszene / Owned by the gameplay scene.
                var panelObject = new GameObject("Probably Stolen Trainer");
                panel = panelObject.AddComponent<TrainerPanel>();
                panel.Inspection = inspection;
            }

            panel.ResetSession();
        }
    }

    public sealed partial class TrainerPanel : MonoBehaviour
    {
        private const float WindowWidth = 560;
        private const float WindowHeight = 460;
        private const float HeaderHeight = 46;
        private const float PanelPadding = 12;
        private const float TabHeight = 29;
        private const float TabGap = 5;
        private const int TabCount = 5;
        private static readonly Rect DefaultWindow = new Rect(24, 40, WindowWidth, WindowHeight);
        private static readonly CultureInfo German = CultureInfo.GetCultureInfo("de-DE");
        private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-US");
        private static readonly Color PanelBorder = new Color32(63, 83, 106, 255);
        private static readonly Color PanelBackground = new Color32(18, 26, 37, 255);
        private static readonly Color PanelHeader = new Color32(30, 43, 59, 255);
        private static readonly Color ControlBackground = new Color32(35, 50, 67, 255);
        private static readonly Color ControlHover = new Color32(50, 69, 89, 255);
        private static readonly Color SelectedBackground = new Color32(37, 74, 81, 255);
        private static readonly Color Accent = new Color32(140, 233, 207, 255);
        private static readonly string[] EnglishTabs = { "Balances", "Items", "Inspection", "Shop", "Maintenance" };
        private static readonly string[] GermanTabs = { "Guthaben", "Gegenstände", "Analyse", "Laden", "Wartung" };

        private static ConfigEntry<bool> german;
        private readonly BalanceControl credits = new BalanceControl();
        private readonly BalanceControl favor = new BalanceControl();
        private readonly HashSet<PanelTab> unavailableTabs = new HashSet<PanelTab>();
        private bool visible;
        private PanelTab selectedTab;
        private string message = "";
        private Rect window = DefaultWindow;
        private Vector2 scrollPosition;
        private GUIStyle titleStyle;
        private GUIStyle controlStyle;
        private GUIStyle feedbackStyle;
        private GUIStyle balanceStyle;

        private enum PanelTab
        {
            Balances,
            Items,
            Inspection,
            Shop,
            Maintenance
        }

        internal InspectionOptions Inspection { get; set; }

        internal static void ConfigureLanguage(ModConfig config)
        {
            german = config.Define("german_menu", false, "Trainer",
                () => Text("Deutsche Menüsprache", "German menu language"));
        }

        internal void ResetSession()
        {
            credits.Reset();
            favor.Reset();
            ResetItems();
            ResetStoreTools();
            TradeWarnings.Reset();
            selectedTab = PanelTab.Balances;
            scrollPosition = Vector2.zero;
            visible = false;
            message = "";
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F7))
            {
                bool resetPosition = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                if (resetPosition)
                {
                    window = DefaultWindow;
                    scrollPosition = Vector2.zero;
                }
                visible = resetPosition || !visible;
                message = "";
            }
        }

        private void LateUpdate()
        {
            if ((!credits.Minimum.HasValue && !favor.Minimum.HasValue) ||
                unavailableTabs.Contains(PanelTab.Balances) || !PlayerStore.HasInstance)
                return;

            try
            {
                ApplyBalanceMinimums(PlayerStore.Instance);
            }
            catch (Exception error) when (IsGameApiError(error))
            {
                MarkTabUnavailable(PanelTab.Balances, error);
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private void ApplyBalanceMinimums(PlayerStore store)
        {
            store.playerCash = credits.ApplyMinimum(store.playerCash);
            store.wildFavor = favor.ApplyMinimum(store.wildFavor);
        }

        private void OnGUI()
        {
            if (!PlayerStore.HasInstance)
                return;

            int previousDepth = GUI.depth;
            try
            {
                GUI.depth = -100;
                Inspection.DrawCustomer(PlayerStore.Instance);
                if (visible)
                {
                    int screenWidth = Screen.width;
                    int screenHeight = Screen.height;
                    window = FitWindow(window, screenWidth, screenHeight);
                    window = GUI.Window(GetInstanceID(), window, DrawPanel, GUIContent.none, GUIStyle.none);
                    window = FitWindow(window, screenWidth, screenHeight);
                }
            }
            finally
            {
                GUI.depth = previousDepth;
            }
        }

        internal static Rect FitWindow(Rect bounds, int screenWidth, int screenHeight)
        {
            float width = Math.Min(WindowWidth, screenWidth);
            float height = Math.Min(WindowHeight, screenHeight);
            return new Rect(
                Math.Clamp(bounds.x, 0, screenWidth - width),
                Math.Clamp(bounds.y, 0, screenHeight - height),
                width, height);
        }

        private void DrawPanel(int id)
        {
            Color previousColor = GUI.color;
            Color previousContent = GUI.contentColor;
            Color previousBackground = GUI.backgroundColor;
            try
            {
                GUI.color = GUI.contentColor = GUI.backgroundColor = Color.white;
                PreparePanelStyles();
                DrawHeader();
                DrawTabs();

                GUILayout.BeginArea(GetContentBounds(window.width, window.height));
                scrollPosition = GUILayout.BeginScrollView(scrollPosition);
                DrawSelectedTab();
                GUILayout.Space(8);
                GUILayout.Label(message, feedbackStyle);
                GUILayout.EndScrollView();
                GUILayout.EndArea();

                // Leave the header buttons outside the drag region.
                GUI.DragWindow(new Rect(0, 0, Math.Max(0, window.width - 140), HeaderHeight));
            }
            finally
            {
                GUI.color = previousColor;
                GUI.contentColor = previousContent;
                GUI.backgroundColor = previousBackground;
            }
        }

        private void PreparePanelStyles()
        {
            if (titleStyle != null)
                return;

            titleStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleLeft,
                clipping = TextClipping.Clip,
                fontSize = 17,
                fontStyle = FontStyle.Bold
            };
            titleStyle.normal.textColor = Color.white;
            controlStyle = new GUIStyle(titleStyle) { alignment = TextAnchor.MiddleCenter, fontSize = 12 };
            controlStyle.hover.textColor = Color.white;
            controlStyle.active.textColor = Color.white;
            controlStyle.focused.textColor = Accent;
            balanceStyle = new GUIStyle(titleStyle) { fontSize = 19 };
            balanceStyle.normal.textColor = Accent;
            feedbackStyle = new GUIStyle(GUI.skin.label) { wordWrap = true };
            feedbackStyle.normal.textColor = Accent;
        }

        private void DrawHeader()
        {
            DrawSurface(new Rect(0, 0, window.width, window.height), PanelBorder);
            DrawSurface(new Rect(1, 1, window.width - 2, window.height - 2), PanelBackground);
            DrawSurface(new Rect(1, 1, window.width - 2, HeaderHeight - 1), PanelHeader);
            DrawSurface(new Rect(1, 1, 3, HeaderHeight - 1), Accent);

            GUI.Label(new Rect(PanelPadding, 0, Math.Max(0, window.width - 152), HeaderHeight),
                window.width < 380 ? "Trainer" : "Probably Stolen Trainer", titleStyle);
            if (DrawChromeButton(new Rect(window.width - 138, 9, 36, 28), Text("EN", "DE"), false))
            {
                german.Set(!IsGerman);
                message = "";
                GUIUtility.ExitGUI();
            }
            if (DrawChromeButton(new Rect(window.width - 96, 9, 84, 28), Text("Schließen · F7", "Close · F7"), false))
            {
                visible = false;
                GUIUtility.ExitGUI();
            }
        }

        private void DrawTabs()
        {
            string[] labels = IsGerman ? GermanTabs : EnglishTabs;
            for (int index = 0; index < labels.Length; index++)
            {
                var tab = (PanelTab)index;
                if (!DrawChromeButton(GetTabBounds(window.width, index), labels[index], selectedTab == tab) || selectedTab == tab)
                    continue;

                selectedTab = tab;
                scrollPosition = Vector2.zero;
                message = "";
                GUIUtility.ExitGUI();
            }
        }

        private bool DrawChromeButton(Rect bounds, string label, bool selected)
        {
            Color background = selected ? SelectedBackground :
                bounds.Contains(Event.current.mousePosition) ? ControlHover : ControlBackground;
            DrawSurface(bounds, background);
            if (selected)
                DrawSurface(new Rect(bounds.x, bounds.yMax - 2, bounds.width, 2), Accent);
            return GUI.Button(bounds, label, controlStyle);
        }

        private static void DrawSurface(Rect bounds, Color color)
        {
            if (Event.current.type != EventType.Repaint || bounds.width <= 0 || bounds.height <= 0)
                return;

            GUI.color = color;
            GUI.DrawTexture(bounds, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        private static int TabColumns(float width) => width >= 480 ? TabCount : width >= 290 ? 3 : 2;

        private static Rect GetTabBounds(float width, int index)
        {
            int columns = TabColumns(width);
            float tabWidth = Math.Max(0, (width - 2 * PanelPadding - (columns - 1) * TabGap) / columns);
            return new Rect(PanelPadding + index % columns * (tabWidth + TabGap),
                HeaderHeight + PanelPadding + index / columns * (TabHeight + TabGap), tabWidth, TabHeight);
        }

        private static Rect GetContentBounds(float width, float height)
        {
            float top = GetTabBounds(width, TabCount - 1).yMax + PanelPadding;
            return new Rect(PanelPadding, top, Math.Max(1, width - 2 * PanelPadding),
                Math.Max(1, height - top - PanelPadding));
        }

        private void DrawSelectedTab()
        {
            if (unavailableTabs.Contains(selectedTab))
            {
                GUILayout.Label(Text("Dieser Reiter ist mit der Spiel-API nicht kompatibel. Details stehen im Spielprotokoll.",
                    "This tab is incompatible with the game API. See the game log for details."));
                return;
            }

            try
            {
                DrawTabContents();
            }
            catch (Exception error) when (IsGameApiError(error))
            {
                MarkTabUnavailable(selectedTab, error);
                message = "";
                // A failed tab can leave a GUILayout group open.
                GUIUtility.ExitGUI();
            }
        }

        // Keep API binding inside the guarded call and separate from the other tabs.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private void DrawTabContents()
        {
            switch (selectedTab)
            {
                case PanelTab.Items:
                    DrawItems();
                    break;
                case PanelTab.Inspection:
                    Inspection.DrawOptions();
                    break;
                case PanelTab.Shop:
                    DrawStoreTools(PlayerStore.Instance);
                    break;
                case PanelTab.Maintenance:
                    DrawMaintenance(PlayerStore.Instance);
                    break;
                default:
                    DrawBalances(PlayerStore.Instance);
                    break;
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private void DrawBalances(PlayerStore store)
        {
            DrawBalance("Credits", ref store.playerCash, credits, 1000, 10000);
            GUILayout.Space(10);
            DrawBalance("Wild Favor", ref store.wildFavor, favor, 100, 1000);
        }

        private void MarkTabUnavailable(PanelTab tab, Exception error)
        {
            unavailableTabs.Add(tab);
            Debug.LogWarning($"Probably Stolen Trainer: {tab} tab disabled due to a game API error. {error}");
        }

        internal static bool IsGameApiError(Exception error) =>
            error is MemberAccessException || error is TypeLoadException ||
            (error is TypeInitializationException initialization && IsGameApiError(initialization.InnerException));

        private void DrawBalance(string name, ref int balance, BalanceControl control, int small, int large)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(name, titleStyle);
            GUILayout.FlexibleSpace();
            GUILayout.Label(Number(balance), balanceStyle);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button($"+{Number(small)}", GUILayout.Height(26)))
                AddBalance(name, ref balance, control, small);
            if (GUILayout.Button($"+{Number(large)}", GUILayout.Height(26)))
                AddBalance(name, ref balance, control, large);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label(Text("Neuer Stand", "New balance"), GUILayout.Width(105));
            control.Input = GUILayout.TextField(control.Input);
            if (GUILayout.Button(Text("Setzen", "Set"), GUILayout.Width(75)))
                SetBalance(name, ref balance, control);
            if (EnabledButton(Text("Rückgängig", "Undo"), control.HasUndo, 92))
                UndoBalance(name, ref balance, control);
            GUILayout.EndHorizontal();

            if (control.Minimum is int minimum)
            {
                if (GUILayout.Button(Text($"Mindeststand {Number(minimum)} · Ausschalten", $"Minimum {Number(minimum)} · Turn off")))
                    control.Minimum = null;
            }
            else if (GUILayout.Button(Text("Aktuellen Stand als Minimum halten", "Keep current balance as minimum")))
            {
                control.Minimum = balance;
            }
        }

        private void AddBalance(string name, ref int balance, BalanceControl control, int amount)
        {
            int next = BalanceControl.Increase(balance, amount);
            int added = next - balance;
            control.ApplyManualChange(ref balance, next);
            message = added == 0 ? Text("Obergrenze erreicht", "Upper limit reached") : $"+{Number(added)} {name}";
        }

        private void SetBalance(string name, ref int balance, BalanceControl control)
        {
            if (!BalanceControl.TryParse(control.Input, out int value))
            {
                message = Text("Ganze Zahl von 0 bis 2.147.483.647 eingeben.", "Enter an integer from 0 to 2,147,483,647.");
                return;
            }

            if (control.Minimum is int minimum && value < minimum)
            {
                message = Text("Schalte zuerst den Mindeststand aus.", "Turn off the minimum first.");
                return;
            }

            control.ApplyManualChange(ref balance, value);
            message = Text($"{name} auf {Number(value)} gesetzt", $"{name} set to {Number(value)}");
        }

        private void UndoBalance(string name, ref int balance, BalanceControl control)
        {
            switch (control.Undo(ref balance))
            {
                case BalanceUndoResult.Applied:
                    message = Text($"{name} rückgängig · {Number(balance)}", $"{name} undone · {Number(balance)}");
                    break;
                case BalanceUndoResult.Minimum:
                    message = Text("Schalte zuerst den Mindeststand aus.", "Turn off the minimum first.");
                    break;
                case BalanceUndoResult.Limit:
                    message = Text("Rückgängig würde den Wertebereich überschreiten.", "Undo would exceed the balance range.");
                    break;
            }
        }

        private static bool EnabledButton(string label, bool enabled, float width)
        {
            bool previous = GUI.enabled;
            GUI.enabled = previous && enabled;
            try
            {
                return GUILayout.Button(label, GUILayout.Width(width));
            }
            finally
            {
                GUI.enabled = previous;
            }
        }

        internal static string Text(string de, string en) => IsGerman ? de : en;

        internal static string Number(int value) => value.ToString("N0", IsGerman ? German : English);

        private static string DecimalNumber(double value) => value.ToString("0.##", IsGerman ? German : English);

        private static bool IsGerman => german?.Value == true;
    }

    internal sealed class BalanceControl
    {
        private const int UndoLimit = 10;
        private readonly List<long> changes = new List<long>(UndoLimit);
        internal string Input = "";
        internal int? Minimum;
        internal bool HasUndo => changes.Count > 0;

        internal void Reset()
        {
            Input = "";
            Minimum = null;
            changes.Clear();
        }

        internal void ApplyManualChange(ref int balance, int newBalance)
        {
            if (newBalance == balance)
                return;

            if (changes.Count == UndoLimit)
                changes.RemoveAt(0);
            changes.Add((long)newBalance - balance);
            balance = newBalance;
        }

        internal BalanceUndoResult Undo(ref int balance)
        {
            if (!HasUndo)
                return BalanceUndoResult.Unavailable;

            int lastIndex = changes.Count - 1;
            long previous = balance - changes[lastIndex];
            if (previous < int.MinValue || previous > int.MaxValue)
                return BalanceUndoResult.Limit;
            if (Minimum is int minimum && previous < minimum)
                return BalanceUndoResult.Minimum;

            balance = (int)previous;
            changes.RemoveAt(lastIndex);
            return BalanceUndoResult.Applied;
        }

        internal int ApplyMinimum(int balance) => Math.Max(balance, Minimum ?? balance);

        internal static int Increase(int balance, int amount) => (int)Math.Min(int.MaxValue, (long)balance + amount);

        internal static bool TryParse(string input, out int value) =>
            int.TryParse(input, NumberStyles.None, CultureInfo.InvariantCulture, out value);
    }

    internal enum BalanceUndoResult
    {
        Unavailable,
        Applied,
        Minimum,
        Limit
    }
}
