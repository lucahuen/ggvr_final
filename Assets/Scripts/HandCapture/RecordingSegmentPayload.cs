using System;

public sealed class RecordingSegmentPayload
{
    public string recordingId;
    public string gestureLabel;

    public byte[] jointsCsvBytes;
    public byte[] frameStateCsvBytes;
    public byte[] metadataJsonBytes;

    public int frameCount;
    public float durationSeconds;

    public bool IsValid =>
        !string.IsNullOrEmpty(recordingId) &&
        jointsCsvBytes != null &&
        jointsCsvBytes.Length > 0 &&
        frameStateCsvBytes != null &&
        frameStateCsvBytes.Length > 0 &&
        metadataJsonBytes != null &&
        metadataJsonBytes.Length > 0;
}
