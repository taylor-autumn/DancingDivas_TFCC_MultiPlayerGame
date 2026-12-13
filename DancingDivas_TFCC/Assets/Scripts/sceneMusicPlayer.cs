using System;
using UnityEngine;
using UnityEngine.SceneManagement;

// Scene-local music: Intro once, then the same Loop on alternating sources.
public class sceneMusicPlayer : MonoBehaviour
{
    [Header("Music Sources")]
    [SerializeField] private AudioSource introSource;
    [SerializeField] private AudioSource loopSourceA;
    [SerializeField] private AudioSource loopSourceB;

    [Header("Music Timing (Seconds)")]
    [Tooltip("Time from the start of Intro to the first Loop, excluding the Intro tail.")]
    [SerializeField] private float introDuration = 10f;
    [Tooltip("Time between Loop starts, excluding the Loop tail.")]
    [SerializeField] private float loopDuration = 20f;
    [Tooltip("Advance scheduling time. Also the initial delay before Intro starts.")]
    [SerializeField] private float scheduleAhead = 1f;

    private double nextLoopDspTime;
    private bool useLoopSourceA;
    private bool musicScheduled;

    [SerializeField] private sceneMusicPlayer instance;


    private void Awake()
    {
        // If an instance already exists and it's not this one, destroy this duplicate
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        if (SceneManager.GetActiveScene().name == "3_game")
        {
            Destroy(gameObject);
        }

        // Otherwise, set this as the active instance and keep it across scenes
        instance = this;
        //DontDestroyOnLoad(gameObject);
    }
    private void Start()
    {
        if (introSource == null || loopSourceA == null || loopSourceB == null ||
            introSource == loopSourceA || introSource == loopSourceB || loopSourceA == loopSourceB)
        {
            Debug.LogError("Scene music requires three different AudioSources: Intro, Loop A and Loop B.");
            enabled = false;
            return;
        }

        if (!introSource.isActiveAndEnabled || !loopSourceA.isActiveAndEnabled || !loopSourceB.isActiveAndEnabled ||
            introSource.clip == null || loopSourceA.clip == null || loopSourceB.clip == null ||
            loopSourceA.clip != loopSourceB.clip ||
            introSource.playOnAwake || loopSourceA.playOnAwake || loopSourceB.playOnAwake ||
            introSource.loop || loopSourceA.loop || loopSourceB.loop ||
            introSource.pitch != 1f || loopSourceA.pitch != 1f || loopSourceB.pitch != 1f)
        {
            Debug.LogError("Scene music sources must be active, have clips assigned, use Pitch 1, and disable Play On Awake and Loop. Loop A and B must use the same clip.");
            enabled = false;
            return;
        }

        if (float.IsNaN(introDuration) || float.IsInfinity(introDuration) || introDuration <= 0 ||
            float.IsNaN(loopDuration) || float.IsInfinity(loopDuration) || loopDuration <= 0 ||
            float.IsNaN(scheduleAhead) || float.IsInfinity(scheduleAhead) || scheduleAhead <= 0 ||
            scheduleAhead >= introDuration || scheduleAhead >= loopDuration ||
            introSource.clip.loadState != AudioDataLoadState.Loaded || loopSourceA.clip.loadState != AudioDataLoadState.Loaded ||
            introSource.clip.length < introDuration || loopSourceA.clip.length < loopDuration ||
            loopSourceA.clip.length > 2.0 * loopDuration - scheduleAhead)
        {
            Debug.LogError("Scene music requires loaded clips (enable Preload Audio Data), positive finite durations, and Schedule Ahead shorter than both durations. Intro must cover Intro Duration; Loop length must be between Loop Duration and 2 * Loop Duration - Schedule Ahead so its tail ends before the source is reused.");
            enabled = false;
            return;
        }

        introSource.Stop();
        loopSourceA.Stop();
        loopSourceB.Stop();
        double musicStartDspTime = AudioSettings.dspTime + scheduleAhead;
        introSource.PlayScheduled(musicStartDspTime);
        nextLoopDspTime = musicStartDspTime + introDuration;
        useLoopSourceA = true;
        musicScheduled = true;
    }

    private void Update()
    {
        if (!musicScheduled)
        {
            return;
        }

        double dspTime = AudioSettings.dspTime;
        if (dspTime >= nextLoopDspTime)
        {
            // A long stall cannot be repaired seamlessly; keep future starts on the original grid.
            double missedLoops = Math.Floor((dspTime - nextLoopDspTime) / loopDuration) + 1;
            nextLoopDspTime += missedLoops * loopDuration;
            Debug.LogWarning("Scene music missed a scheduling deadline. Skipping missed loops; check long stalls or increase Schedule Ahead.");
        }
        if (nextLoopDspTime - dspTime > scheduleAhead)
        {
            return;
        }

        if (useLoopSourceA)
        {
            loopSourceA.PlayScheduled(nextLoopDspTime);
        }
        else
        {
            loopSourceB.PlayScheduled(nextLoopDspTime);
        }
        useLoopSourceA = !useLoopSourceA;
        nextLoopDspTime += loopDuration;
    }

    private void OnDisable()
    {
        if (!musicScheduled)
        {
            return;
        }
        if (introSource != null)
        {
            introSource.Stop();
        }
        if (loopSourceA != null)
        {
            loopSourceA.Stop();
        }
        if (loopSourceB != null)
        {
            loopSourceB.Stop();
        }
        musicScheduled = false;
    }
}
