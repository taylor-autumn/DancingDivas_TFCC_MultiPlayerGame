using UnityEngine;

/// Makes this object "bounce" (scale up, then shrink back) on every beat.
/// Works on Sprites (SpriteRenderer), UI Images, or any GameObject. I guess?
/// Just drag this script onto the object.

public class BeatPulse : MonoBehaviour
{
    [Header("Tempo")]
    [Tooltip("Beats per minute")]
    [Min(1f)]
    public float bpm = 120f;

    [Header("Pulse")]
    [Tooltip("How much bigger it gets on each beat")]
    [Range(0f, 1f)]
    public float pulseAmount = 0.1f;

    [Tooltip("How snappy the bounce is / Low = soft and floaty, High = sharp and punchy")]
    [Range(0.5f, 10f)]
    public float sharpness = 3f;

    [Tooltip("Shift the timing of the beat (0 to 1 of one beat) Use this to line it up with music")]
    [Range(0f, 1f)]
    public float beatOffset = 0f;

    private Vector3 baseScale;
    private float beatPhase; 
    private bool isPlaying = true;

    void Start()
    {
        baseScale = transform.localScale;
        beatPhase = beatOffset;
    }

    void Update()
    {
        if (!isPlaying) return;

        beatPhase += Time.deltaTime * (bpm / 60f);
        beatPhase %= 1f;

        float bounce = Mathf.Pow(1f - beatPhase, sharpness);
        transform.localScale = baseScale * (1f + pulseAmount * bounce);
    }

    // ---- Optional controls you can call from other scripts ----

    /// Start bouncing
    public void Play() { isPlaying = true; }

    /// Stop bouncing and go back to the original size
    public void Stop()
    {
        isPlaying = false;
        transform.localScale = baseScale;
    }

    /// Change the BPM while running (e.g. when the song speeds up)
    public void SetBPM(float newBpm) { bpm = Mathf.Max(1f, newBpm); }

    /// Restart the beat right now. Call this when your music starts to keep them in sync
    public void ResetBeat() { beatPhase = beatOffset; }
}
