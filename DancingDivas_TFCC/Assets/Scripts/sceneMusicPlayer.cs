using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Intro once, then alternating Loop sources; optionally shared by Menu and Name.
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

    [Header("Scene Lifetime")]
    [Tooltip("Keep this music across 1_menu and 2_name only. Enable on both scenes' music objects; leave off in win scenes. Requires a root object containing all three AudioSources.")]
    [SerializeField] private bool persistBetweenMenuAndName = false;
    private static sceneMusicPlayer instance;


    private void Awake()
    {
        if (SceneManager.GetActiveScene().name == "3_game")
        {
            enabled = false;
            Destroy(gameObject);
            return;
        }
        if (!persistBetweenMenuAndName)
        {
            return;
        }
        string sceneName = SceneManager.GetActiveScene().name;
        if (sceneName != "1_menu" && sceneName != "2_name")
        {
            enabled = false;
            Destroy(gameObject);
            return;
        }
        if (instance != null && instance != this)
        {
            enabled = false;
            Destroy(gameObject);
            return;
        }
        if (transform.parent != null || introSource == null || loopSourceA == null || loopSourceB == null ||
            !introSource.transform.IsChildOf(transform) || !loopSourceA.transform.IsChildOf(transform) ||
            !loopSourceB.transform.IsChildOf(transform))
        {
            Debug.LogError("Persistent scene music requires a root GameObject containing all three AudioSources on itself or its children.");
            enabled = false;
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnEnable()
    {
        if (instance == this)
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "1_menu" && scene.name != "2_name")
        {
            StopMusic();
            enabled = false;
            Destroy(gameObject);
        }
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (instance == this)
        {
            instance = null;
        }
    }
    private IEnumerator Start()
    {
        if (introSource == null || loopSourceA == null || loopSourceB == null ||
            introSource == loopSourceA || introSource == loopSourceB || loopSourceA == loopSourceB)
        {
            Debug.LogError("Scene music requires three different AudioSources: Intro, Loop A and Loop B.");
            enabled = false;
            yield break;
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
            yield break;
        }

        // WebGL can still be decoding preloaded clips when Start runs.
        while (introSource.clip.loadState != AudioDataLoadState.Loaded ||
            loopSourceA.clip.loadState != AudioDataLoadState.Loaded)
        {
            if (introSource.clip.loadState == AudioDataLoadState.Failed ||
                loopSourceA.clip.loadState == AudioDataLoadState.Failed)
            {
                Debug.LogError($"Music audio failed to load: {introSource.clip.name} ({introSource.clip.loadState}), {loopSourceA.clip.name} ({loopSourceA.clip.loadState}).");
                enabled = false;
                yield break;
            }
            yield return null;
        }

        if (float.IsNaN(introDuration) || float.IsInfinity(introDuration) || introDuration <= 0 ||
            float.IsNaN(loopDuration) || float.IsInfinity(loopDuration) || loopDuration <= 0 ||
            float.IsNaN(scheduleAhead) || float.IsInfinity(scheduleAhead) || scheduleAhead <= 0 ||
            scheduleAhead >= introDuration || scheduleAhead >= loopDuration ||
            introSource.clip.length < introDuration || loopSourceA.clip.length < loopDuration ||
            loopSourceA.clip.length > 2.0 * loopDuration - scheduleAhead)
        {
            Debug.LogError("Scene music requires positive finite durations, and Schedule Ahead shorter than both durations. Intro must cover Intro Duration; Loop length must be between Loop Duration and 2 * Loop Duration - Schedule Ahead so its tail ends before the source is reused.");
            enabled = false;
            yield break;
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
        StopAllCoroutines(); // Cancel pending startup if disabled while audio loads.
        SceneManager.sceneLoaded -= OnSceneLoaded;
        StopMusic();
    }

    private void StopMusic()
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
