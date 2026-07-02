using Interfaces.UI;
using UnityEngine;

public class WristMenuTester : MonoBehaviour
{
    private HeartHealthPanel _healthPanel;

    private void Start()
    {
        _healthPanel = WristMenuManager.Instance
            .GetPanel<HeartHealthPanel>("health");
    }

    private void Update()
    {
        // Tastatur zum Testen
        if (Input.GetKeyDown(KeyCode.Alpha1))
        {
            _healthPanel.LoseHeart();
            Debug.Log("Herz verloren!");
        }

        if (Input.GetKeyDown(KeyCode.Alpha2))
        {
            _healthPanel.GainHeart();
            Debug.Log("Herz gewonnen!");
        }

        if (!Input.GetKeyDown(KeyCode.Alpha3)) return;
        _healthPanel.SetHealth(3);
        Debug.Log("Leben auf 3 gesetzt!");
    }
}