using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

public class RecordingUploader : MonoBehaviour
{
    private const string PendingFolderName = "pending_recordings";
    private const int RequestTimeoutSeconds = 20;

    private const string JointsFormField = "joints";
    private const string FrameStateFormField = "frame_state";
    private const string MetadataFormField = "metadata";

    private const string JointsFileName = "joints.csv";
    private const string FrameStateFileName = "frame_state.csv";
    private const string MetadataFileName = "metadata.json";

    private const string CsvMimeType = "text/csv";
    private const string JsonMimeType = "application/json";

    [Header("Server")]
    [SerializeField] private string uploadUrl = "http://192.168.1.171:8000/upload-recording";

    [Header("Pending Uploads")]
    [SerializeField] private int maxPendingRecordings = 100;

    private bool isUploadPipelineRunning;

    public bool IsUploadPipelineRunning => isUploadPipelineRunning;
    public int PendingRecordingCount => GetPendingDirectories().Length;

    private string PendingRootPath =>
        Path.Combine(Application.persistentDataPath, PendingFolderName);

    public IEnumerator UploadRecordingBytesWithFallback(
        byte[] jointsBytes,
        byte[] frameStateBytes,
        byte[] metadataBytes,
        Action<UploadOutcome> onCompleted = null
    )
    {
        RecordingMetadata metadata = DecodeMetadata(metadataBytes);

        if (!CanUseRecordingBytes(metadata, jointsBytes, frameStateBytes, metadataBytes))
        {
            onCompleted?.Invoke(UploadOutcome.Rejected);
            yield break;
        }

        string recordingId = metadata.recording_id;

        if (isUploadPipelineRunning)
        {
            Debug.LogWarning(
                $"[RecordingUploader] Upload pipeline is already running. " +
                $"Saving current recording to pending: {recordingId}"
            );

            bool saved = SavePendingRecording(recordingId, jointsBytes, frameStateBytes, metadataBytes);
            onCompleted?.Invoke(saved ? UploadOutcome.Queued : UploadOutcome.Rejected);
            yield break;
        }

        isUploadPipelineRunning = true;

        bool pendingQueueDrained = false;

        yield return UploadPendingRecordingsInternal(
            result => pendingQueueDrained = result
        );

        if (!pendingQueueDrained)
        {
            bool saved = SavePendingRecording(recordingId, jointsBytes, frameStateBytes, metadataBytes);
            isUploadPipelineRunning = false;
            onCompleted?.Invoke(saved ? UploadOutcome.Queued : UploadOutcome.Rejected);
            yield break;
        }

        UploadAttemptResult currentUploadResult = UploadAttemptResult.RetryableFailure;

        yield return UploadRecordingBytesDirect(
            recordingId,
            jointsBytes,
            frameStateBytes,
            metadataBytes,
            result => currentUploadResult = result
        );

        UploadOutcome outcome = ResolveFinalOutcome(
            currentUploadResult,
            recordingId,
            jointsBytes,
            frameStateBytes,
            metadataBytes
        );

        isUploadPipelineRunning = false;
        onCompleted?.Invoke(outcome);
    }

    private IEnumerator UploadPendingRecordingsInternal(Action<bool> onCompleted)
    {
        DirectoryInfo[] pendingDirectories = GetPendingDirectories();

        foreach (DirectoryInfo pendingDirectory in pendingDirectories)
        {
            PendingRecording pendingRecording = TryLoadPendingRecording(pendingDirectory);

            if (pendingRecording == null)
            {
                DeleteDirectory(pendingDirectory.FullName);
                continue;
            }

            UploadAttemptResult uploadResult = UploadAttemptResult.RetryableFailure;

            yield return UploadRecordingBytesDirect(
                pendingRecording.recordingId,
                pendingRecording.jointsBytes,
                pendingRecording.frameStateBytes,
                pendingRecording.metadataBytes,
                result => uploadResult = result
            );

            if (uploadResult == UploadAttemptResult.Success)
            {
                DeleteDirectory(pendingDirectory.FullName);
                continue;
            }

            if (uploadResult == UploadAttemptResult.PermanentFailure)
            {
                Debug.LogWarning(
                    $"[RecordingUploader] Pending recording was permanently rejected and will be deleted. " +
                    $"Recording ID: {pendingRecording.recordingId}"
                );

                DeleteDirectory(pendingDirectory.FullName);
                continue;
            }

            Debug.LogWarning(
                $"[RecordingUploader] Pending upload failed. Stop retry loop. " +
                $"Recording ID: {pendingRecording.recordingId}"
            );

            onCompleted?.Invoke(false);
            yield break;
        }

        onCompleted?.Invoke(true);
    }

    private IEnumerator UploadRecordingBytesDirect(
        string recordingId,
        byte[] jointsBytes,
        byte[] frameStateBytes,
        byte[] metadataBytes,
        Action<UploadAttemptResult> onCompleted
    )
    {
        if (string.IsNullOrWhiteSpace(uploadUrl))
        {
            Debug.LogWarning("[RecordingUploader] Upload URL is empty.");
            onCompleted?.Invoke(UploadAttemptResult.PermanentFailure);
            yield break;
        }

        List<IMultipartFormSection> form = new List<IMultipartFormSection>
        {
            new MultipartFormFileSection(
                JointsFormField,
                jointsBytes,
                JointsFileName,
                CsvMimeType
            ),

            new MultipartFormFileSection(
                FrameStateFormField,
                frameStateBytes,
                FrameStateFileName,
                CsvMimeType
            ),

            new MultipartFormFileSection(
                MetadataFormField,
                metadataBytes,
                MetadataFileName,
                JsonMimeType
            )
        };

        using (UnityWebRequest request = UnityWebRequest.Post(uploadUrl, form))
        {
            request.timeout = RequestTimeoutSeconds;

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning(
                    $"[RecordingUploader] Upload failed: {request.responseCode} {request.error}\n" +
                    $"Response body: {request.downloadHandler.text}"
                );

                onCompleted?.Invoke(GetFailureResult(request.responseCode));
                yield break;
            }

            UploadResponse response = ParseResponse(request.downloadHandler.text);

            if (response == null || !response.ok)
            {
                Debug.LogWarning($"[RecordingUploader] Server rejected upload: {request.downloadHandler.text}");
                onCompleted?.Invoke(UploadAttemptResult.PermanentFailure);
                yield break;
            }

            Debug.Log($"[RecordingUploader] Uploaded recording: {recordingId}");
            onCompleted?.Invoke(UploadAttemptResult.Success);
        }
    }

    private UploadOutcome ResolveFinalOutcome(
        UploadAttemptResult uploadResult,
        string recordingId,
        byte[] jointsBytes,
        byte[] frameStateBytes,
        byte[] metadataBytes
    )
    {
        if (uploadResult == UploadAttemptResult.Success)
        {
            return UploadOutcome.Uploaded;
        }

        if (uploadResult == UploadAttemptResult.PermanentFailure)
        {
            Debug.LogWarning(
                $"[RecordingUploader] Current recording was permanently rejected and will not be queued. " +
                $"Recording ID: {recordingId}"
            );

            return UploadOutcome.Rejected;
        }

        bool saved = SavePendingRecording(recordingId, jointsBytes, frameStateBytes, metadataBytes);
        return saved ? UploadOutcome.Queued : UploadOutcome.Rejected;
    }

    private UploadAttemptResult GetFailureResult(long responseCode)
    {
        if (responseCode == 0 || responseCode >= 500)
        {
            return UploadAttemptResult.RetryableFailure;
        }

        return UploadAttemptResult.PermanentFailure;
    }

    private bool SavePendingRecording(
        string recordingId,
        byte[] jointsBytes,
        byte[] frameStateBytes,
        byte[] metadataBytes
    )
    {
        if (!CanSavePendingBytes(recordingId, jointsBytes, frameStateBytes, metadataBytes))
        {
            return false;
        }

        try
        {
            Directory.CreateDirectory(PendingRootPath);

            string recordingDirectory = Path.Combine(PendingRootPath, recordingId);

            if (Directory.Exists(recordingDirectory))
            {
                Directory.Delete(recordingDirectory, true);
            }

            Directory.CreateDirectory(recordingDirectory);

            File.WriteAllBytes(Path.Combine(recordingDirectory, JointsFileName), jointsBytes);
            File.WriteAllBytes(Path.Combine(recordingDirectory, FrameStateFileName), frameStateBytes);
            File.WriteAllBytes(Path.Combine(recordingDirectory, MetadataFileName), metadataBytes);

            EnforcePendingLimit();

            Debug.Log($"[RecordingUploader] Saved pending recording: {recordingId}");
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"[RecordingUploader] Failed to save pending recording: {exception.Message}");
            return false;
        }
    }

    private void EnforcePendingLimit()
    {
        int limit = Mathf.Max(1, maxPendingRecordings);
        DirectoryInfo[] pendingDirectories = GetPendingDirectories();
        int overflowCount = pendingDirectories.Length - limit;

        if (overflowCount <= 0)
        {
            return;
        }

        for (int i = 0; i < overflowCount; i++)
        {
            Debug.LogWarning(
                $"[RecordingUploader] Pending limit exceeded. " +
                $"Deleting oldest pending recording: {pendingDirectories[i].Name}"
            );

            DeleteDirectory(pendingDirectories[i].FullName);
        }
    }

    private DirectoryInfo[] GetPendingDirectories()
    {
        if (!Directory.Exists(PendingRootPath))
        {
            return Array.Empty<DirectoryInfo>();
        }

        DirectoryInfo root = new DirectoryInfo(PendingRootPath);

        return root
            .GetDirectories()
            .OrderBy(GetRecordingCreatedUtc)
            .ToArray();
    }

    private DateTime GetRecordingCreatedUtc(DirectoryInfo directory)
    {
        RecordingMetadata metadata = TryReadPendingMetadata(directory);

        if (metadata != null &&
            !string.IsNullOrWhiteSpace(metadata.recorded_at_utc) &&
            DateTime.TryParse(
                metadata.recorded_at_utc,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal,
                out DateTime parsedUtc
            ))
        {
            return parsedUtc.ToUniversalTime();
        }

        return directory.CreationTimeUtc;
    }

    private PendingRecording TryLoadPendingRecording(DirectoryInfo directory)
    {
        try
        {
            string jointsPath = Path.Combine(directory.FullName, JointsFileName);
            string frameStatePath = Path.Combine(directory.FullName, FrameStateFileName);
            string metadataPath = Path.Combine(directory.FullName, MetadataFileName);

            if (!File.Exists(jointsPath) || !File.Exists(frameStatePath) || !File.Exists(metadataPath))
            {
                Debug.LogWarning($"[RecordingUploader] Pending recording is incomplete: {directory.FullName}");
                return null;
            }

            byte[] metadataBytes = File.ReadAllBytes(metadataPath);
            RecordingMetadata metadata = DecodeMetadata(metadataBytes);

            if (metadata == null || string.IsNullOrWhiteSpace(metadata.recording_id))
            {
                Debug.LogWarning($"[RecordingUploader] Pending metadata is invalid: {directory.FullName}");
                return null;
            }

            return new PendingRecording
            {
                recordingId = metadata.recording_id,
                jointsBytes = File.ReadAllBytes(jointsPath),
                frameStateBytes = File.ReadAllBytes(frameStatePath),
                metadataBytes = metadataBytes
            };
        }
        catch (Exception exception)
        {
            Debug.LogWarning(
                $"[RecordingUploader] Failed to load pending recording: {directory.FullName}. " +
                exception.Message
            );

            return null;
        }
    }

    private RecordingMetadata TryReadPendingMetadata(DirectoryInfo directory)
    {
        string metadataPath = Path.Combine(directory.FullName, MetadataFileName);

        if (!File.Exists(metadataPath))
        {
            return null;
        }

        try
        {
            return DecodeMetadata(File.ReadAllBytes(metadataPath));
        }
        catch
        {
            return null;
        }
    }

    private RecordingMetadata DecodeMetadata(byte[] metadataBytes)
    {
        if (metadataBytes == null || metadataBytes.Length == 0)
        {
            return null;
        }

        string metadataJson = Encoding.UTF8.GetString(metadataBytes).TrimStart('\uFEFF');

        if (string.IsNullOrWhiteSpace(metadataJson))
        {
            return null;
        }

        return JsonUtility.FromJson<RecordingMetadata>(metadataJson);
    }

    private bool CanUseRecordingBytes(
        RecordingMetadata metadata,
        byte[] jointsBytes,
        byte[] frameStateBytes,
        byte[] metadataBytes
    )
    {
        if (metadata == null || string.IsNullOrWhiteSpace(metadata.recording_id))
        {
            Debug.LogWarning("[RecordingUploader] Metadata recording_id is empty.");
            return false;
        }

        return CanSavePendingBytes(metadata.recording_id, jointsBytes, frameStateBytes, metadataBytes);
    }

    private bool CanSavePendingBytes(
        string recordingId,
        byte[] jointsBytes,
        byte[] frameStateBytes,
        byte[] metadataBytes
    )
    {
        if (string.IsNullOrWhiteSpace(recordingId))
        {
            Debug.LogWarning("[RecordingUploader] Recording ID is empty.");
            return false;
        }

        if (jointsBytes == null || jointsBytes.Length == 0)
        {
            Debug.LogWarning("[RecordingUploader] Joints bytes are empty.");
            return false;
        }

        if (frameStateBytes == null || frameStateBytes.Length == 0)
        {
            Debug.LogWarning("[RecordingUploader] Frame state bytes are empty.");
            return false;
        }

        if (metadataBytes == null || metadataBytes.Length == 0)
        {
            Debug.LogWarning("[RecordingUploader] Metadata bytes are empty.");
            return false;
        }

        return true;
    }

    private UploadResponse ParseResponse(string responseText)
    {
        if (string.IsNullOrWhiteSpace(responseText))
        {
            return null;
        }

        try
        {
            return JsonUtility.FromJson<UploadResponse>(responseText);
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"[RecordingUploader] Failed to parse server response: {exception.Message}");
            return null;
        }
    }

    private void DeleteDirectory(string directoryPath)
    {
        if (string.IsNullOrWhiteSpace(directoryPath) || !Directory.Exists(directoryPath))
        {
            return;
        }

        try
        {
            Directory.Delete(directoryPath, true);
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"[RecordingUploader] Failed to delete directory: {directoryPath}. {exception.Message}");
        }
    }

    public enum UploadOutcome
    {
        Uploaded,
        Queued,
        Rejected
    }

    private enum UploadAttemptResult
    {
        Success,
        RetryableFailure,
        PermanentFailure
    }

    [Serializable]
    private sealed class UploadResponse
    {
        public bool ok;
        public string recording_id;
        public string error;
    }

    private sealed class PendingRecording
    {
        public string recordingId;
        public byte[] jointsBytes;
        public byte[] frameStateBytes;
        public byte[] metadataBytes;
    }
}
