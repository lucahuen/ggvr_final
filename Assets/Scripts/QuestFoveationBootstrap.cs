using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

public class QuestFoveationBootstrap : MonoBehaviour
{
    [Range(0f, 1f)]
    [SerializeField] private float foveationLevel = 0.5f;

    private readonly List<XRDisplaySubsystem> displays = new();

    private IEnumerator Start()
    {
        yield return null;
        yield return null;

        SubsystemManager.GetSubsystems(displays);

        foreach (var display in displays)
        {
            if (display.running)
            {
                display.foveatedRenderingLevel = foveationLevel;
            }
        }
    }
}