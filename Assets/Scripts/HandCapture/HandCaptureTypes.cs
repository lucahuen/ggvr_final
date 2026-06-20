using UnityEngine;

public sealed class HandFrameSample
{
    public float sourceTime;

    public bool hasHmdPose;
    public Vector3 hmdPosition;
    public Quaternion hmdRotation;

    public HandSample leftHand;
    public HandSample rightHand;
}

public sealed class HandSample
{
    public bool isRecordable;
    public float handScale;
    public HandJointSample[] joints;

    public bool HasJoints =>
        joints != null && joints.Length > 0;
}

public struct HandJointSample
{
    public string jointName;
    public Vector3 worldPosition;
    public Quaternion worldRotation;
}
