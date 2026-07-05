using UnityEngine;

/// <summary>
/// Keeps the magic book positioned near a tracked anchor and oriented toward the player's head.
/// </summary>
[DisallowMultipleComponent]
public sealed class MagicBookFollowPose : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Magic book controller used to check whether the book is visible.")]
    [SerializeField] private MagicBookController bookController;

    [Tooltip("Scene reference. Assign the transform the book should follow, usually the left controller OVRControllerPrefab or a custom book anchor under it.")]
    [SerializeField] private Transform anchor;

    [Tooltip("Scene reference. Assign CenterEyeAnchor so the book can face the player's head.")]
    [SerializeField] private Transform headReference;

    [Header("Position")]
    [Tooltip("Local offset from the follow anchor. Use this to place the book above/in front of the left controller.")]
    [SerializeField] private Vector3 anchorLocalOffset = new Vector3(0f, 0.05f, 0.12f);

    [Tooltip("Additional world-space vertical offset. Useful for lifting the book without changing the controller-local offset.")]
    [SerializeField] private float worldUpOffset = 0.14f;

    [Header("Rotation")]
    [Tooltip("If enabled, the book rotates toward the player's head reference.")]
    [SerializeField] private bool faceHead = true;

    [Tooltip("If enabled, the book only rotates around world Y when facing the head. This avoids unwanted pitch/roll tilting.")]
    [SerializeField] private bool faceHeadYawOnly = true;

    [Tooltip("Extra rotation applied after the book faces the head. Use this to correct model orientation, for example Y = 180.")]
    [SerializeField] private Vector3 facingEulerOffset = Vector3.zero;

    [Header("Smoothing")]
    [Tooltip("If enabled, the book stops following while hidden and snaps back to the anchor when shown again.")]
    [SerializeField] private bool followOnlyWhenVisible = false;

    [Tooltip("Higher values follow the anchor faster. Set to 0 for instant follow.")]
    [Min(0f)]
    [SerializeField] private float followSmoothing = 30f;

    private bool hasPose;

    /// <summary>
    /// Updates the book pose after tracking transforms have moved.
    /// </summary>
    private void LateUpdate()
    {
        if (followOnlyWhenVisible && bookController != null && !bookController.IsVisible)
        {
            hasPose = false;
            return;
        }

        UpdatePose();
    }

    /// <summary>
    /// Updates the position and rotation of this transform.
    /// </summary>
    private void UpdatePose()
    {
        if (anchor == null)
            return;

        Vector3 desiredPosition =
            anchor.TransformPoint(anchorLocalOffset) +
            Vector3.up * worldUpOffset;

        Quaternion desiredRotation = anchor.rotation;

        if (faceHead && headReference != null)
            desiredRotation = GetRotationFacingHead(desiredPosition);

        if (!hasPose || followSmoothing <= 0f)
        {
            transform.position = desiredPosition;
            transform.rotation = desiredRotation;
            hasPose = true;
            return;
        }

        float t = 1f - Mathf.Exp(-followSmoothing * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, desiredPosition, t);
        transform.rotation = Quaternion.Slerp(transform.rotation, desiredRotation, t);
    }

    /// <summary>
    /// Calculates a rotation that faces the player's head.
    /// </summary>
    /// <param name="bookPosition">The current world-space book position.</param>
    /// <returns>A world-space rotation facing the head reference.</returns>
    private Quaternion GetRotationFacingHead(Vector3 bookPosition)
    {
        Vector3 directionToHead = headReference.position - bookPosition;

        if (faceHeadYawOnly)
            directionToHead = Vector3.ProjectOnPlane(directionToHead, Vector3.up);

        if (directionToHead.sqrMagnitude < 0.0001f)
            return transform.rotation;

        return Quaternion.LookRotation(directionToHead.normalized, Vector3.up) *
               Quaternion.Euler(facingEulerOffset);
    }
}