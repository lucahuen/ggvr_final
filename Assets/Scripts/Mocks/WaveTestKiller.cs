using UnityEngine;
using UnityEngine.InputSystem;

public class WaveTestKiller : MonoBehaviour
{
    private void Update()
    {
        if (Keyboard.current.kKey.wasPressedThisFrame)
        {
            foreach (var enemy in FindObjectsByType<Enemy>(FindObjectsInactive.Exclude))
                enemy.TakeDamage(99999f, ElementType.Fire);
        }
    }
}