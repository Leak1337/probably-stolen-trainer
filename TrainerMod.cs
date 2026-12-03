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
        private const float WindowWidth = 460;
        private const float WindowHeight = 425;
        private static readonly Rect DefaultWindow = new Rect(24, 40, WindowWidth, WindowHeight);
        private static readonly CultureInfo German = CultureInfo.GetCultureInfo("de-DE");
        private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-US");
        private static readonly Color PanelBorder = new Color32(68, 86, 105, 255);
        private static readonly Color PanelBackground = new Color32(24, 30, 39, 255);
        private static readonly Color PanelHeader = new Color32(37, 48, 62, 255);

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
            german = config.Define("german_menu", SystemUsesGerman, "Trainer",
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
                    window = GUI.Window(GetInstanceID(), window, DrawPanel, GUIContent.none);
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
            DrawPanelBackground();

            GUILayout.BeginArea(new Rect(8, 28, Math.Max(1, window.width - 16), Math.Max(1, window.height - 36)));
            scrollPosition = GUILayout.BeginScrollView(scrollPosition);
            GUILayout.BeginHorizontal();
            GUILayout.Label(Text("Sprache", "Language"));
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(Text("EN", "DE"), GUILayout.Width(50)))
            {
                german.Set(!IsGerman);
                message = "";
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(6);
            var nextTab = (PanelTab)GUILayout.Toolbar((int)selectedTab, new[]
            {
                Text("Guthaben", "Balances"), Text("Gegenstände", "Items"), Text("Analyse", "Inspection"),
                Text("Laden", "Shop"), Text("Wartung", "Maintenance")
            });
            if (nextTab != selectedTab)
            {
                selectedTab = nextTab;
                scrollPosition = Vector2.zero;
                message = "";
                GUIUtility.ExitGUI();
            }

            GUILayout.Space(8);
            DrawSelectedTab();

            GUILayout.Space(8);
            GUILayout.Label(message);
            if (GUILayout.Button(Text("Schließen (F7)", "Close (F7)"), GUILayout.Height(26)))
                visible = false;
            GUILayout.EndScrollView();
            GUILayout.EndArea();

            GUI.DragWindow(new Rect(0, 0, window.width, 23));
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

        private void DrawPanelBackground()
        {
            if (Event.current.type != EventType.Repaint)
                return;

            Color previous = GUI.color;
            try
            {
                GUI.color = PanelBorder;
                GUI.DrawTexture(new Rect(0, 0, window.width, window.height), Texture2D.whiteTexture);
                GUI.color = PanelBackground;
                GUI.DrawTexture(new Rect(1, 1, window.width - 2, window.height - 2), Texture2D.whiteTexture);
                GUI.color = PanelHeader;
                GUI.DrawTexture(new Rect(1, 1, window.width - 2, 23), Texture2D.whiteTexture);

                if (titleStyle == null)
                {
                    titleStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };
                    titleStyle.normal.textColor = Color.white;
                }

                GUI.color = Color.white;
                GUI.Label(new Rect(10, 2, window.width - 20, 22), "Probably Stolen Trainer", titleStyle);
            }
            finally
            {
                GUI.color = previous;
            }
        }

        private void DrawBalance(string name, ref int balance, BalanceControl control, int small, int large)
        {
            GUILayout.Label($"{name}   {Number(balance)}");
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

        private static bool IsGerman => german?.Value ?? SystemUsesGerman;
        private static bool SystemUsesGerman => Application.systemLanguage == SystemLanguage.German;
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
