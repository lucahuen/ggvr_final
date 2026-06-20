using System;
using System.Globalization;
using System.Text;
using UnityEngine;

public static class RecordingSegmentBuilder
{
    private const string LeftHandLabel = "Left";
    private const string RightHandLabel = "Right";
    private const string FrameSchemaVersion = "openxr_hand_26_v1";

    private const string JointsCsvHeader =
        "frame_index," +
        "hand," +
        "joint_name," +
        "px," +
        "py," +
        "pz," +
        "rx," +
        "ry," +
        "rz," +
        "rw";

    private const string FrameStateCsvHeader =
        "frame_index," +
        "elapsed_time," +
        "hmd_px," +
        "hmd_py," +
        "hmd_pz," +
        "hmd_rx," +
        "hmd_ry," +
        "hmd_rz," +
        "hmd_rw," +
        "left_hand_scale," +
        "right_hand_scale";

    private static readonly CultureInfo InvariantCulture = CultureInfo.InvariantCulture;
    private static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(false);

    public static bool TryBuildFromFrames(
        HandFrameSample[] frames,
        string gestureLabel,
        DateTime recordedAtUtc,
        out RecordingSegmentPayload payload
    )
    {
        payload = null;

        if (frames == null || frames.Length == 0)
        {
            Debug.LogWarning("[RecordingSegmentBuilder] Cannot build segment from empty frames.");
            return false;
        }

        DateTime safeRecordedAtUtc = recordedAtUtc.Kind == DateTimeKind.Utc
            ? recordedAtUtc
            : recordedAtUtc.ToUniversalTime();

        string recordingId = Guid.NewGuid().ToString();
        string recordedAtUtcText = safeRecordedAtUtc.ToString("o", InvariantCulture);

        StringBuilder jointsCsv = new StringBuilder();
        StringBuilder frameStateCsv = new StringBuilder();

        jointsCsv.AppendLine(JointsCsvHeader);
        frameStateCsv.AppendLine(FrameStateCsvHeader);

        float startSourceTime = frames[0].sourceTime;
        float lastElapsedTime = 0f;

        for (int i = 0; i < frames.Length; i++)
        {
            HandFrameSample frame = frames[i];

            int frameIndex = i;
            float elapsedTime = Mathf.Max(0f, frame.sourceTime - startSourceTime);

            lastElapsedTime = elapsedTime;

            AppendFrameStateRow(frameStateCsv, frameIndex, elapsedTime, frame);
            AppendHandRows(jointsCsv, frameIndex, LeftHandLabel, frame.leftHand);
            AppendHandRows(jointsCsv, frameIndex, RightHandLabel, frame.rightHand);
        }

        string metadataJson = BuildMetadataJson(
            recordingId,
            recordedAtUtcText,
            gestureLabel,
            lastElapsedTime,
            frames.Length
        );

        payload = new RecordingSegmentPayload
        {
            recordingId = recordingId,
            gestureLabel = gestureLabel,

            jointsCsvBytes = Utf8NoBom.GetBytes(jointsCsv.ToString()),
            frameStateCsvBytes = Utf8NoBom.GetBytes(frameStateCsv.ToString()),
            metadataJsonBytes = Utf8NoBom.GetBytes(metadataJson),

            frameCount = frames.Length,
            durationSeconds = lastElapsedTime
        };

        Debug.Log(
            $"[RecordingSegmentBuilder] Segment built. " +
            $"Recording ID: {recordingId}, " +
            $"Gesture: {gestureLabel}, " +
            $"Frames: {frames.Length}, " +
            $"Duration: {lastElapsedTime.ToString("G9", InvariantCulture)}"
        );

        return true;
    }

    private static void AppendFrameStateRow(
        StringBuilder builder,
        int frameIndex,
        float elapsedTime,
        HandFrameSample frame
    )
    {
        AppendInt(builder, frameIndex);
        AppendComma(builder);

        AppendFloat(builder, elapsedTime);
        AppendComma(builder);

        if (frame.hasHmdPose)
        {
            AppendVector3(builder, frame.hmdPosition);
            AppendComma(builder);
            AppendQuaternion(builder, frame.hmdRotation);
        }
        else
        {
            AppendEmptyColumns(builder, count: 7);
        }

        AppendComma(builder);

        if (frame.leftHand != null && frame.leftHand.isRecordable)
        {
            AppendFloat(builder, frame.leftHand.handScale);
        }

        AppendComma(builder);

        if (frame.rightHand != null && frame.rightHand.isRecordable)
        {
            AppendFloat(builder, frame.rightHand.handScale);
        }

        builder.AppendLine();
    }

    private static void AppendHandRows(
        StringBuilder builder,
        int frameIndex,
        string handLabel,
        HandSample hand
    )
    {
        if (hand == null || !hand.isRecordable || !hand.HasJoints)
        {
            return;
        }

        for (int i = 0; i < hand.joints.Length; i++)
        {
            HandJointSample joint = hand.joints[i];

            AppendJointRow(
                builder,
                frameIndex,
                handLabel,
                joint.jointName,
                joint.worldPosition,
                joint.worldRotation
            );
        }
    }

    private static void AppendJointRow(
        StringBuilder builder,
        int frameIndex,
        string handLabel,
        string jointName,
        Vector3 worldPosition,
        Quaternion worldRotation
    )
    {
        AppendInt(builder, frameIndex);
        AppendComma(builder);

        AppendCsvString(builder, handLabel);
        AppendComma(builder);

        AppendCsvString(builder, jointName);
        AppendComma(builder);

        AppendVector3(builder, worldPosition);
        AppendComma(builder);

        AppendQuaternion(builder, worldRotation);

        builder.AppendLine();
    }

    private static string BuildMetadataJson(
        string recordingId,
        string recordedAtUtc,
        string gestureLabel,
        float durationSeconds,
        int frameCount
    )
    {
        RecordingMetadata metadata = new RecordingMetadata
        {
            recording_id = recordingId,
            recorded_at_utc = recordedAtUtc,
            gesture_label = gestureLabel,
            duration_seconds = durationSeconds,
            frame_count = frameCount,
            frame_schema_version = FrameSchemaVersion
        };

        return JsonUtility.ToJson(metadata, prettyPrint: true);
    }

    private static void AppendVector3(StringBuilder builder, Vector3 value)
    {
        AppendFloat(builder, value.x);
        AppendComma(builder);

        AppendFloat(builder, value.y);
        AppendComma(builder);

        AppendFloat(builder, value.z);
    }

    private static void AppendQuaternion(StringBuilder builder, Quaternion value)
    {
        AppendFloat(builder, value.x);
        AppendComma(builder);

        AppendFloat(builder, value.y);
        AppendComma(builder);

        AppendFloat(builder, value.z);
        AppendComma(builder);

        AppendFloat(builder, value.w);
    }

    private static void AppendCsvString(StringBuilder builder, string value)
    {
        if (value == null)
        {
            return;
        }

        bool mustQuote =
            value.Contains(",") ||
            value.Contains("\"") ||
            value.Contains("\n") ||
            value.Contains("\r");

        if (!mustQuote)
        {
            builder.Append(value);
            return;
        }

        builder.Append('"');
        builder.Append(value.Replace("\"", "\"\""));
        builder.Append('"');
    }

    private static void AppendFloat(StringBuilder builder, float value)
    {
        builder.Append(value.ToString("G9", InvariantCulture));
    }

    private static void AppendInt(StringBuilder builder, int value)
    {
        builder.Append(value.ToString(InvariantCulture));
    }

    private static void AppendComma(StringBuilder builder)
    {
        builder.Append(',');
    }

    private static void AppendEmptyColumns(StringBuilder builder, int count)
    {
        for (int i = 0; i < count - 1; i++)
        {
            builder.Append(',');
        }
    }
}
