using UnityEngine;

public class HandPoseSampler : MonoBehaviour
{
    private const bool RequireHighConfidence = true;
    private const string JointNamePrefixToRemove = "XRHand_";

    [Header("Meta XR References")]
    [SerializeField] private OVRHand leftHand;
    [SerializeField] private OVRHand rightHand;

    [Header("HMD Reference")]
    [SerializeField] private Transform hmdTransform;

    private static readonly HandJointSample[] EmptyJoints = new HandJointSample[0];

    private OVRSkeleton leftSkeleton;
    private OVRSkeleton rightSkeleton;

    private void Awake()
    {
        ResolveSkeletonReferences();
    }

    public HandFrameSample Sample(float sourceTime)
    {
        ResolveSkeletonReferencesIfNeeded();

        return new HandFrameSample
        {
            sourceTime = sourceTime,

            hasHmdPose = hmdTransform != null,
            hmdPosition = hmdTransform != null ? hmdTransform.position : Vector3.zero,
            hmdRotation = hmdTransform != null ? hmdTransform.rotation : Quaternion.identity,

            leftHand = SampleHand(leftHand, leftSkeleton),
            rightHand = SampleHand(rightHand, rightSkeleton)
        };
    }

    private HandSample SampleHand(OVRHand hand, OVRSkeleton skeleton)
    {
        if (!IsHandRecordable(hand, skeleton))
        {
            return CreateEmptyHandSample();
        }

        int jointCount = skeleton.Bones.Count;
        HandJointSample[] joints = new HandJointSample[jointCount];

        for (int i = 0; i < jointCount; i++)
        {
            OVRBone bone = skeleton.Bones[i];

            if (bone == null || bone.Transform == null)
            {
                return CreateEmptyHandSample();
            }

            Transform jointTransform = bone.Transform;

            joints[i] = new HandJointSample
            {
                jointName = NormalizeJointName(jointTransform.name),
                worldPosition = jointTransform.position,
                worldRotation = jointTransform.rotation
            };
        }

        return new HandSample
        {
            isRecordable = true,
            handScale = hand.HandScale,
            joints = joints
        };
    }

    private bool IsHandRecordable(OVRHand hand, OVRSkeleton skeleton)
    {
        if (hand == null || skeleton == null)
        {
            return false;
        }

        if (!hand.IsTracked || !hand.IsDataValid)
        {
            return false;
        }

        if (RequireHighConfidence && !hand.IsDataHighConfidence)
        {
            return false;
        }

        if (!skeleton.IsInitialized || !skeleton.IsDataValid)
        {
            return false;
        }

        if (RequireHighConfidence && !skeleton.IsDataHighConfidence)
        {
            return false;
        }

        return skeleton.Bones != null && skeleton.Bones.Count > 0;
    }

    private HandSample CreateEmptyHandSample()
    {
        return new HandSample
        {
            isRecordable = false,
            handScale = 0f,
            joints = EmptyJoints
        };
    }

    private string NormalizeJointName(string jointName)
    {
        if (string.IsNullOrWhiteSpace(jointName))
        {
            return string.Empty;
        }

        return jointName.StartsWith(JointNamePrefixToRemove, System.StringComparison.Ordinal)
            ? jointName.Substring(JointNamePrefixToRemove.Length)
            : jointName;
    }

    private void ResolveSkeletonReferences()
    {
        leftSkeleton = leftHand != null
            ? leftHand.GetComponent<OVRSkeleton>()
            : null;

        rightSkeleton = rightHand != null
            ? rightHand.GetComponent<OVRSkeleton>()
            : null;
    }

    private void ResolveSkeletonReferencesIfNeeded()
    {
        if (leftHand != null && leftSkeleton == null)
        {
            leftSkeleton = leftHand.GetComponent<OVRSkeleton>();
        }

        if (rightHand != null && rightSkeleton == null)
        {
            rightSkeleton = rightHand.GetComponent<OVRSkeleton>();
        }
    }
}
