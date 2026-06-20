using System;
using System.Collections;
using UnityEngine;

public class HandRecordingSegmenter: MonoBehaviour
{
    private const string FallbackGestureLabel = "debug_recording";

    [Header("References")]
    [SerializeField] private RollingHandBuffer buffer;
    [SerializeField] private RecordingUploader uploader;

    [Header("Segment Around Event")]
    [SerializeField] private float preEventSeconds = 3f;
    [SerializeField] private float postEventSeconds = 2f;

    [Header("Debug")]
    [SerializeField] private string defaultGestureLabel = FallbackGestureLabel;

    private bool isCapturingSegment;

    public bool IsCapturingSegment => isCapturingSegment;

    private void Awake()
    {
        ResolveReferences();
    }

    private void OnValidate()
    {
        preEventSeconds = Mathf.Max(0f, preEventSeconds);
        postEventSeconds = Mathf.Max(0f, postEventSeconds);
    }

    public void CaptureDebugGesture()
    {
        OnGestureRecognized(defaultGestureLabel);
    }

    public void OnGestureRecognized(string gestureLabel)
    {
        string safeGestureLabel = NormalizeGestureLabel(gestureLabel);

        if (isCapturingSegment)
        {
            Debug.LogWarning(
                $"[GestureEventSegmentUploader] Segment capture is already running. " +
                $"Ignored gesture: {safeGestureLabel}"
            );

            return;
        }

        StartCoroutine(CaptureGestureSegmentRoutine(
            safeGestureLabel,
            Time.time,
            DateTime.UtcNow
        ));
    }

    private IEnumerator CaptureGestureSegmentRoutine(
        string gestureLabel,
        float eventSourceTime,
        DateTime eventUtc
    )
    {
        isCapturingSegment = true;

        ResolveReferences();

        if (!CanCaptureSegment())
        {
            isCapturingSegment = false;
            yield break;
        }

        float fromSourceTime = eventSourceTime - preEventSeconds;
        float toSourceTime = eventSourceTime + postEventSeconds;

        Debug.Log(
            $"[GestureEventSegmentUploader] Gesture event received. " +
            $"Gesture: {gestureLabel}, " +
            $"Event time: {eventSourceTime}, " +
            $"Range: {fromSourceTime} - {toSourceTime}"
        );

        yield return WaitForPostEventFrames(toSourceTime);

        HandFrameSample[] frames = buffer.GetRange(fromSourceTime, toSourceTime);

        bool built = RecordingSegmentBuilder.TryBuildFromFrames(
            frames,
            gestureLabel,
            eventUtc,
            out RecordingSegmentPayload payload
        );

        isCapturingSegment = false;

        if (!built || payload == null || !payload.IsValid)
        {
            Debug.LogWarning(
                $"[GestureEventSegmentUploader] Failed to build segment. " +
                $"Gesture: {gestureLabel}, Frames: {(frames != null ? frames.Length : 0)}"
            );

            yield break;
        }

        Debug.Log(
            $"[GestureEventSegmentUploader] Segment built. " +
            $"Recording ID: {payload.recordingId}, " +
            $"Gesture: {payload.gestureLabel}, " +
            $"Frames: {payload.frameCount}, " +
            $"Duration: {payload.durationSeconds}"
        );

        RecordingUploader.UploadOutcome uploadOutcome = RecordingUploader.UploadOutcome.Rejected;

        yield return uploader.UploadRecordingBytesWithFallback(
            payload.jointsCsvBytes,
            payload.frameStateCsvBytes,
            payload.metadataJsonBytes,
            result => uploadOutcome = result
        );

        switch (uploadOutcome)
        {
            case RecordingUploader.UploadOutcome.Uploaded:
                Debug.Log($"[GestureEventSegmentUploader] Segment uploaded: {payload.recordingId}");
                break;

            case RecordingUploader.UploadOutcome.Queued:
                Debug.LogWarning($"[GestureEventSegmentUploader] Segment queued as pending: {payload.recordingId}");
                break;

            case RecordingUploader.UploadOutcome.Rejected:
                Debug.LogError($"[GestureEventSegmentUploader] Segment rejected and was not queued: {payload.recordingId}");
                break;
        }
    }

    private bool CanCaptureSegment()
    {
        if (buffer == null)
        {
            Debug.LogError("[GestureEventSegmentUploader] RollingHandBuffer reference is missing.");
            return false;
        }

        if (uploader == null)
        {
            Debug.LogError("[GestureEventSegmentUploader] RecordingUploader reference is missing.");
            return false;
        }

        if (buffer.FrameCount <= 0)
        {
            Debug.LogWarning("[GestureEventSegmentUploader] Buffer is empty.");
            return false;
        }

        float requiredBufferSeconds = preEventSeconds + postEventSeconds;

        if (buffer.BufferSeconds < requiredBufferSeconds)
        {
            Debug.LogWarning(
                $"[GestureEventSegmentUploader] Buffer Seconds is smaller than segment size. " +
                $"Buffer: {buffer.BufferSeconds}, Required: {requiredBufferSeconds}"
            );
        }

        return true;
    }

    private IEnumerator WaitForPostEventFrames(float targetSourceTime)
    {
        if (postEventSeconds <= 0f)
        {
            yield break;
        }

        float deadlineRealtime = Time.realtimeSinceStartup + postEventSeconds + 0.5f;

        while (buffer != null &&
               buffer.IsCapturing &&
               buffer.NewestSourceTime < targetSourceTime &&
               Time.realtimeSinceStartup < deadlineRealtime)
        {
            yield return null;
        }
    }

    private void ResolveReferences()
    {
        if (buffer == null)
        {
            buffer = GetComponent<RollingHandBuffer>();
        }

        if (uploader == null)
        {
            uploader = GetComponent<RecordingUploader>();
        }

        if (uploader == null)
        {
            uploader = FindAnyObjectByType<RecordingUploader>();
        }
    }

    private string NormalizeGestureLabel(string gestureLabel)
    {
        if (!string.IsNullOrWhiteSpace(gestureLabel))
        {
            return gestureLabel.Trim();
        }

        if (!string.IsNullOrWhiteSpace(defaultGestureLabel))
        {
            return defaultGestureLabel.Trim();
        }

        return FallbackGestureLabel;
    }
}
