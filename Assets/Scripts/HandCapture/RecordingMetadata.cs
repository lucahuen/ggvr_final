using System;

[Serializable]
public sealed class RecordingMetadata
{
    public string recording_id;
    public string recorded_at_utc;
    public string gesture_label;
    public float duration_seconds;
    public int frame_count;
    public string frame_schema_version;
}
