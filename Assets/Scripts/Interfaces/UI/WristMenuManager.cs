using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Interfaces.UI
{
    /// <summary>
    /// Manages the functionality and navigation of wrist menu panels in the user interface.
    /// </summary>
    public class WristMenuManager : MonoBehaviour
    {
        public static WristMenuManager Instance { get; private set; }

        public event Action OnInitialized;
        public bool IsInitialized { get; private set; } = false;

        [Header("Panel Container")] [SerializeField]
        private Transform panelContainer;

        [Header("Start Panel")] [SerializeField]
        private string defaultPanelId = "health";

        private readonly Dictionary<string, WristMenuPanel> panelsDict = new();
        private readonly List<string> panelOrder = new();
        private WristMenuPanel activePanel;

        /// <summary>
        /// Initializes the WristMenuManager instance and ensures there is only one instance in the scene.
        /// If another instance of WristMenuManager exists, it destroys the current game object.
        /// </summary>
        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        /// <summary>
        /// Called once at the start of the script's lifecycle. Initializes the WristMenuManager by
        /// discovering and registering all child panels, displaying the default panel, and setting the
        /// initialization state. Invokes the OnInitialized event upon successful initialization.
        /// </summary>
        private void Start()
        {
            var allPanels = GetComponentsInChildren<WristMenuPanel>(true);
            Debug.Log($"Gefundene Panels: {allPanels.Length}");

            foreach (var p in allPanels)
            {
                Debug.Log($"[WristMenuManager] Panel: {p.gameObject.name} | ID: '{p.PanelId}'");
            }

            RegisterAllPanels();
            ShowDefaultPanel();

            IsInitialized = true;
            OnInitialized?.Invoke();
        }

        /// <summary>
        /// Register all child panels in the game object.
        /// </summary>
        private void RegisterAllPanels()
        {
            var panels = GetComponentsInChildren<WristMenuPanel>(true);

            if (panels.Length == 0)
            {
                Debug.LogWarning("[WristMenuManager] Keine Panels gefunden!");
                return;
            }

            foreach (var panel in panels)
            {
                RegisterPanel(panel);
            }

            Debug.Log($"[WristMenuManager] {panelsDict.Count} Panel(s) registriert.");
        }

        /// <summary>
        /// Show the default panel or the first registered panel.
        /// </summary>
        private void ShowDefaultPanel()
        {
            if (panelsDict.Count == 0)
            {
                Debug.LogWarning("[WristMenuManager] Keine Panels zum Anzeigen!");
                return;
            }

            if (!string.IsNullOrEmpty(defaultPanelId) && panelsDict.ContainsKey(defaultPanelId))
            {
                ShowPanel(defaultPanelId);
                return;
            }

            var firstKey = panelsDict.Keys.First();

            if (!string.IsNullOrEmpty(firstKey))
            {
                Debug.Log($"[WristMenuManager] Standard-Panel nicht gefunden, " +
                          $"öffne erstes Panel: '{firstKey}'");
                ShowPanel(firstKey);
            }
            else
            {
                Debug.LogError("[WristMenuManager] Panel ID ist null oder leer!");
            }
        }

        /// <summary>
        /// Register a new panel.
        /// </summary>
        /// <param name="panel">Wrist menu panel to be registered</param>
        private void RegisterPanel(WristMenuPanel panel)
        {
            if (panel == null)
            {
                Debug.LogError("[WristMenuManager] Panel ist null!");
                return;
            }

            if (string.IsNullOrEmpty(panel.PanelId))
            {
                Debug.LogError($"[WristMenuManager] Panel '{panel.gameObject.name}' " +
                               $"hat keine Panel ID! Bitte im Inspector setzen.");
                return;
            }

            if (panelsDict.ContainsKey(panel.PanelId))
            {
                Debug.LogWarning($"[WristMenuManager] Panel mit ID '{panel.PanelId}' " +
                                 $"existiert bereits!");
                return;
            }

            panelsDict.Add(panel.PanelId, panel);
            panelOrder.Add(panel.PanelId);
            panel.gameObject.SetActive(false);
            Debug.Log($"[WristMenuManager] Panel '{panel.PanelId}' registriert.");
        }

        /// <summary>
        /// Activates the specified panel in the wrist menu, hides the currently active panel,
        /// and ensures the panel transition is handled correctly.
        /// </summary>
        /// <param name="panelId">
        /// The unique identifier of the panel to be shown. Must match the ID of a registered panel.
        /// </param>
        private void ShowPanel(string panelId)
        {
            if (string.IsNullOrEmpty(panelId))
            {
                Debug.LogError("[WristMenuManager] ShowPanel: panelId ist null oder leer!");
                return;
            }

            if (!panelsDict.TryGetValue(panelId, out var panel))
            {
                Debug.LogError($"[WristMenuManager] Panel '{panelId}' nicht gefunden! " +
                               $"Verfügbare Panels: {string.Join(", ", panelsDict.Keys)}");
                return;
            }

            activePanel?.Hide();
            activePanel = panel;
            activePanel.Show();
        }

        /// <summary>
        /// Advances to the next panel in the wrist menu sequence based on the defined panel order.
        /// If the current panel is the last in the order, it will loop back to the first panel.
        /// </summary>
        public void ShowNextPanel()
        {
            if (panelOrder.Count == 0 || activePanel == null) return;

            var current = panelOrder.IndexOf(activePanel.PanelId);
            var next = (current + 1) % panelOrder.Count;
            ShowPanel(panelOrder[next]);
        }

        /// <summary>
        /// Displays the previously active panel in the wrist menu based on the panel navigation order.
        /// If no previous panel exists or the panel order is empty, no action is performed.
        /// </summary>
        public void ShowPreviousPanel()
        {
            if (panelOrder.Count == 0 || activePanel == null) return;

            var current = panelOrder.IndexOf(activePanel.PanelId);
            var prev = (current - 1 + panelOrder.Count) % panelOrder.Count;
            ShowPanel(panelOrder[prev]);
        }

        /// <summary>
        /// Retrieves a panel of the specified type by its unique identifier.
        /// </summary>
        /// <typeparam name="T">The type of the panel to retrieve, which must inherit from WristMenuPanel.</typeparam>
        /// <param name="panelId">The unique identifier of the panel to retrieve.</param>
        /// <returns>
        /// The panel of type T if found and successfully cast, or null if the panel does not exist
        /// or cannot be cast to the specified type.
        /// </returns>
        public T GetPanel<T>(string panelId) where T : WristMenuPanel
        {
            if (string.IsNullOrEmpty(panelId))
            {
                Debug.LogError("[WristMenuManager] GetPanel: panelId ist null oder leer!");
                return null;
            }

            Debug.Log($"[WristMenuManager] GetPanel: '{panelId}'");

            if (panelsDict.TryGetValue(panelId, out var panel))
                return panel as T;

            Debug.LogError($"[WristMenuManager] GetPanel: '{panelId}' nicht gefunden!");
            return null;
        }

        /// <summary>
        /// Debug-Method to show all registered panels.
        /// </summary>
        [ContextMenu("Debug: Show all panels")]
        private void DebugShowAllPanels()
        {
            if (panelsDict.Count == 0)
            {
                Debug.Log("[WristMenuManager] Keine Panels registriert.");
                return;
            }

            Debug.Log($"[WristMenuManager] Registrierte Panels ({panelsDict.Count}):");
            foreach (var kvp in panelsDict)
            {
                Debug.Log($"  → ID: '{kvp.Key}' | GameObject: '{kvp.Value.gameObject.name}'");
            }
        }
    }
}