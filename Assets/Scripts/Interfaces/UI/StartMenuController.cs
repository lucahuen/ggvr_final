using UnityEngine;

namespace UI
{
    public class StartMenuController : MonoBehaviour
    {
        [SerializeField] private GameObject menuPanel;
        [SerializeField] private Transform centerEyeAnchor;
        [SerializeField] private float distance = 0.3f;

        private void Update()
        {
            // OVRInput direkt nutzen
            if (OVRInput.GetDown(OVRInput.Button.Start, OVRInput.Controller.LTouch))
            {
                ToggleMenu();
            }
        }

        private void ToggleMenu()
        {
            var isActive = !menuPanel.activeSelf;
            menuPanel.SetActive(isActive);

            if (!isActive) return;
            var spawnPos = centerEyeAnchor.position
                           + centerEyeAnchor.forward * distance;

            spawnPos.y = centerEyeAnchor.position.y - 0.1f;
            menuPanel.transform.position = spawnPos;
            menuPanel.transform.LookAt(centerEyeAnchor);
            // 180° drehen damit es zum Spieler zeigt
            menuPanel.transform.Rotate(0, 180, 0);
        }
    }
}