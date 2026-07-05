using UnityEngine;

/// <summary>
/// Inspector notes for setting up the magic book prefab in a new scene.
/// </summary>
[DisallowMultipleComponent]
public sealed class MagicBookSetupNotes : MonoBehaviour
{
    [Header("Setup Notes")]
    [TextArea(10, 18)]
    [SerializeField]
    private string notes =
        "Scene references to assign after placing the MagicBookSystem prefab:\n\n" +
        "1. MagicBookFollowRoot / MagicBookFollowPose\n" +
        "   - Anchor: left controller book anchor, usually OVRControllerPrefab.\n" +
        "   - Head Reference: CenterEyeAnchor.\n\n" +
        "2. BookSwipeNextRightHand / Hand Ref\n" +
        "   - Hand: ComprehensiveInteractorsRight / Hand.\n\n" +
        "3. BookSwipePreviousRightHand / Hand Ref\n" +
        "   - Hand: ComprehensiveInteractorsRight / Hand.\n\n" +
        "4. BookSwipeNextRightHand / ProviderRefs\n" +
        "   - Finger Feature State Provider: ComprehensiveInteractorsRight / Features.\n" +
        "   - Transform Feature State Provider: ComprehensiveInteractorsRight / Features.\n\n" +
        "5. BookSwipePreviousRightHand / ProviderRefs\n" +
        "   - Finger Feature State Provider: ComprehensiveInteractorsRight / Features.\n" +
        "   - Transform Feature State Provider: ComprehensiveInteractorsRight / Features.\n\n" +
        "Do not change PageTurn pivots, turn Euler values, or swipe thresholds unless the book geometry changes.";
}