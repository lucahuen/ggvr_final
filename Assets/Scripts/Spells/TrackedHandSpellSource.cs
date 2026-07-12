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
    [Min(0f)]
    [SerializeField] private float poseGracePeriod = 0.35f;

    [Header("Pose Selection")]
    [SerializeField] private bool preferSkeletonBone = true;
    [SerializeField] private bool usePointerPoseFallback = true;
    [SerializeField] private OVRSkeleton.BoneId spellSpawnBoneId = OVRSkeleton.BoneId.XRHand_Palm;

    private Pose lastValidPose;
    private float lastValidPoseTime = float.NegativeInfinity;

    private void Update()
    {
        TryCacheCurrentPose();
    }

    /// <summary>
    /// Tries to get a world-space pose for spawning a spell.
    /// </summary>
    /// <param name="pose">The resulting world-space spell pose.</param>
    /// <returns>True if a valid hand pose was available.</returns>
    public bool TryGetSpellPose(out Pose pose)
    {
        if (TryCacheCurrentPose())
        {
            pose = lastValidPose;
            return true;
        }

        if (Time.unscaledTime - lastValidPoseTime <= poseGracePeriod)
        {
            pose = lastValidPose;
            return true;
        }

        pose = default;

        return false;
    }

    /// <summary>
    /// Gets a specific tracked skeleton joint without changing the configured spell bone.
    /// </summary>
    public bool TryGetBonePose(OVRSkeleton.BoneId boneId, out Pose pose)
    {
        pose = default;

        if (!IsHandUsable() || skeleton == null || !skeleton.IsDataValid || skeleton.Bones == null)
            return false;

        foreach (OVRBone bone in skeleton.Bones)
        {
            if (bone.Id != boneId || bone.Transform == null)
                continue;

            pose = new Pose(bone.Transform.position, bone.Transform.rotation);
            return true;
        }

        return false;
    }

    /// <summary>
    /// Stores the latest fully valid hand pose so a short tracking-confidence drop during
    /// a recognized gesture does not cancel the spell release.
    /// </summary>
    /// <returns>True if a current pose was stored.</returns>
    private bool TryCacheCurrentPose()
    {
        if (!IsHandUsable())
            return false;

        Pose pose = default;
        bool foundPose =
            preferSkeletonBone && TryGetSkeletonBonePose(out pose) ||
            usePointerPoseFallback && TryGetPointerPose(out pose) ||
            !preferSkeletonBone && TryGetSkeletonBonePose(out pose);

        if (!foundPose)
            return false;

        lastValidPose = pose;
        lastValidPoseTime = Time.unscaledTime;
        return true;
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
