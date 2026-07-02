using UnityEngine;
using System.Collections.Generic;
using System.Linq;

namespace Interfaces.UI
{
    public class WristMenuManager : MonoBehaviour
    {
        public static WristMenuManager Instance { get; private set; }

        [Header("Panel Container")]
        [SerializeField] private Transform panelContainer;

        [Header("Start Panel")]
        [SerializeField] private string defaultPanelId = "health"; // ← Im Inspector setzen!

        private readonly Dictionary<string, WristMenuPanel> panelsDict = new();
        private WristMenuPanel activePanel;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            // DEBUG: Alle gefundenen Panels ausgeben
            var allPanels = GetComponentsInChildren<WristMenuPanel>(true);
            Debug.Log($"Gefundene Panels: {allPanels.Length}");
    
            foreach (var p in allPanels)
            {
                Debug.Log($"Panel: {p.gameObject.name} | ID: '{p.PanelId}'");
            }
            RegisterAllPanels();
            ShowDefaultPanel();
        }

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

            Debug.Log($"[WristMenuManager] {this.panelsDict.Count} Panel(s) registriert.");
        }

        private void ShowDefaultPanel()
        {
            if (panelsDict.Count == 0)
            {
                Debug.LogWarning("[WristMenuManager] Keine Panels zum Anzeigen!");
                return;
            }

            // Versuche das definierte Standard-Panel zu öffnen
            if (!string.IsNullOrEmpty(defaultPanelId) && panelsDict.ContainsKey(defaultPanelId))
            {
                ShowPanel(defaultPanelId);
                return;
            }

            // Fallback: Erstes verfügbares Panel nehmen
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

        private void RegisterPanel(WristMenuPanel panel)
        {
            // Null Check
            if (panel == null)
            {
                Debug.LogError("[WristMenuManager] Panel ist null!");
                return;
            }

            // Panel ID Check
            if (string.IsNullOrEmpty(panel.PanelId))
            {
                Debug.LogError($"[WristMenuManager] Panel '{panel.gameObject.name}' " +
                               $"hat keine Panel ID! Bitte im Inspector setzen.");
                return;
            }

            // Doppelte ID Check
            if (panelsDict.ContainsKey(panel.PanelId))
            {
                Debug.LogWarning($"[WristMenuManager] Panel mit ID '{panel.PanelId}' " +
                                 $"existiert bereits!");
                return;
            }

            panelsDict.Add(panel.PanelId, panel);
            panel.gameObject.SetActive(false);
            Debug.Log($"[WristMenuManager] Panel '{panel.PanelId}' registriert.");
        }

        private void ShowPanel(string panelId)
        {
            // Null Check
            if (string.IsNullOrEmpty(panelId))
            {
                Debug.LogError("[WristMenuManager] ShowPanel: panelId ist null oder leer!");
                return;
            }

            // Panel existiert?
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

        public T GetPanel<T>(string panelId) where T : WristMenuPanel
        {
            if (string.IsNullOrEmpty(panelId))
            {
                Debug.LogError("[WristMenuManager] GetPanel: panelId ist null oder leer!");
                return null;
            }

            if (panelsDict.TryGetValue(panelId, out var panel))
                return panel as T;

            Debug.LogError($"[WristMenuManager] GetPanel: '{panelId}' nicht gefunden!");
            return null;
        }

        // Alle registrierten Panel IDs im Editor anzeigen
        [ContextMenu("Debug: Zeige alle Panels")]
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