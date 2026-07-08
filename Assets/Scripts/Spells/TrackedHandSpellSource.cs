using UnityEngine;

/// <summary>
/// Provides stable world-space spell spawn poses from a tracked OVR hand.
/// </summary>
[DisallowMultipleComponent]
public sealed class TrackedHandSpellSource : MonoBehaviour
{
    [Header("Tracking Source")]
    [SerializeField] private OVRHand hand;
    [SerializeField] private OVRSkeleton skeleton;

    [Header("Validation")]
    [SerializeField] private bool requireHighConfidence = true;

    [Header("Pose Selection")]
    [SerializeField] private bool preferSkeletonBone = true;
    [SerializeField] private bool usePointerPoseFallback = true;
    [SerializeField] private OVRSkeleton.BoneId spellSpawnBoneId = OVRSkeleton.BoneId.XRHand_Palm;

    /// <summary>
    /// Tries to get a world-space pose for spawning a spell.
    /// </summary>
    /// <param name="pose">The resulting world-space spell pose.</param>
    /// <returns>True if a valid hand pose was available.</returns>
    public bool TryGetSpellPose(out Pose pose)
    {
        pose = default;

        if (!IsHandUsable())
            return false;

        if (preferSkeletonBone && TryGetSkeletonBonePose(out pose))
            return true;

        if (usePointerPoseFallback && TryGetPointerPose(out pose))
            return true;

        if (!preferSkeletonBone && TryGetSkeletonBonePose(out pose))
            return true;

        return false;
    }

    /// <summary>
    /// Checks whether the configured hand is currently usable for spell casting.
    /// </summary>
    /// <returns>True if the hand is assigned, active, tracked, and passes confidence validation.</returns>
    private bool IsHandUsable()
    {
        if (hand == null)
            return false;

        if (!hand.isActiveAndEnabled || !hand.gameObject.activeInHierarchy)
            return false;

        if (!hand.IsTracked)
            return false;

        if (requireHighConfidence && hand.HandConfidence != OVRHand.TrackingConfidence.High)
            return false;

        return true;
    }

    /// <summary>
    /// Tries to read the configured skeleton bone pose.
    /// </summary>
    /// <param name="pose">The resulting world-space bone pose.</param>
    /// <returns>True if the skeleton is valid and the configured bone was found.</returns>
    private bool TryGetSkeletonBonePose(out Pose pose)
    {
        pose = default;

        if (skeleton == null || !skeleton.IsDataValid || skeleton.Bones == null)
            return false;

        foreach (OVRBone bone in skeleton.Bones)
        {
            if (bone.Id != spellSpawnBoneId || bone.Transform == null)
                continue;

            Transform boneTransform = bone.Transform;
            pose = new Pose(boneTransform.position, boneTransform.rotation);
            return true;
        }

        return false;
    }

    /// <summary>
    /// Tries to read the OVR hand pointer pose.
    /// </summary>
    /// <param name="pose">The resulting world-space pointer pose.</param>
    /// <returns>True if the pointer pose is currently valid.</returns>
    private bool TryGetPointerPose(out Pose pose)
    {
        pose = default;

        if (!hand.IsPointerPoseValid || hand.PointerPose == null)
            return false;

        Transform pointer = hand.PointerPose;
        pose = new Pose(pointer.position, pointer.rotation);
        return true;
    }
}