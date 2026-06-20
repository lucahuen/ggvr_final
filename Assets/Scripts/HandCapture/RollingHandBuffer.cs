using System.Collections.Generic;
using UnityEngine;

public class RollingHandBuffer : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private HandPoseSampler sampler;

    [Header("Buffer")]
    [SerializeField] private float bufferSeconds = 8f;

    private readonly List<HandFrameSample> frames = new List<HandFrameSample>();

    private bool isCapturing;
    private bool hasLoggedMissingSampler;

    public bool IsCapturing => isCapturing;
    public int FrameCount => frames.Count;
    public float BufferSeconds => Mathf.Max(0.1f, bufferSeconds);

    public float NewestSourceTime =>
        frames.Count > 0 ? frames[frames.Count - 1].sourceTime : 0f;

    private void Awake()
    {
        ResolveReferences();
    }

    private void OnEnable()
    {
        StartCapture();
    }

    private void OnDisable()
    {
        StopCapture();
    }

    private void Update()
    {
        if (!isCapturing)
        {
            return;
        }

        SampleCurrentFrame(Time.time);
    }

    public HandFrameSample[] GetRange(float fromSourceTime, float toSourceTime)
    {
        if (frames.Count == 0)
        {
            return new HandFrameSample[0];
        }

        List<HandFrameSample> result = new List<HandFrameSample>();

        for (int i = 0; i < frames.Count; i++)
        {
            HandFrameSample frame = frames[i];

            if (frame.sourceTime < fromSourceTime)
            {
                continue;
            }

            if (frame.sourceTime > toSourceTime)
            {
                break;
            }

            result.Add(frame);
        }

        return result.ToArray();
    }

    private void StartCapture()
    {
        ResolveReferences();

        if (sampler == null)
        {
            Debug.LogError("[RollingHandBuffer] Cannot start capture. HandPoseSampler is missing.");
            return;
        }

        frames.Clear();
        isCapturing = true;
    }

    private void StopCapture()
    {
        isCapturing = false;
    }

    private void SampleCurrentFrame(float now)
    {
        if (sampler == null)
        {
            if (!hasLoggedMissingSampler)
            {
                Debug.LogError("[RollingHandBuffer] HandPoseSampler is missing.");
                hasLoggedMissingSampler = true;
            }

            return;
        }

        HandFrameSample sample = sampler.Sample(now);

        if (sample == null)
        {
            return;
        }

        frames.Add(sample);
        TrimOldFrames(now);
    }

    private void TrimOldFrames(float now)
    {
        float minAllowedTime = now - BufferSeconds;
        int removeCount = 0;

        while (removeCount < frames.Count &&
               frames[removeCount].sourceTime < minAllowedTime)
        {
            removeCount++;
        }

        if (removeCount > 0)
        {
            frames.RemoveRange(0, removeCount);
        }
    }

    private void ResolveReferences()
    {
        if (sampler == null)
        {
            sampler = GetComponent<HandPoseSampler>();
        }
    }
}
