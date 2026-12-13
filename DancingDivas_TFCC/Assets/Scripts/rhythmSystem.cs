using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using TMPro;

//CHARS WHOLE RHYTHM SCRIPT
public class rhythmSystem : MonoBehaviour
{




    //Beat and Meter Settings
    [Header("BPM Setting")]

    public float bpm = 120f;
    private double beatInterval;
    [SerializeField] private int meterNumerator = 4; // Number of beats in a measure
    [SerializeField] private int meterDenominator = 4; // Note value that represents one beat

    [SerializeField] private int currentBeatIndex = 0;

    private bool[] targetBeatsMap = new bool[8];

    [SerializeField] private bool[] player1BeatsMap = new bool[8];
    [SerializeField] private bool[] player2BeatsMap = new bool[8];




    private double beatTimer = 0;
    private bool pendingFirstBeat;
    private turnManager.turns firstBeatTurn;
    private ResponseResult firstBeatResult;
    private bool firstBeatDamaged;

    [Header("DSP Timing")]
    [Tooltip("Seconds before the music file starts playing.")]
    [SerializeField] private float preparationDuration = 2f;
    [Tooltip("Seconds from the music file start to the first gameplay beat.")]
    [SerializeField] private float firstBeatOffset = 0f;
    [Tooltip("Overall gameplay offset in milliseconds. Positive delays judgement, missed-note deadlines, turns and indicator together; negative advances them. Music scheduling is unchanged. Applies on the next scene restart.")]
    [SerializeField] private float gameplayTimingOffsetMs = 0f;
    private double appliedGameplayTimingOffset;
    [Tooltip("Use the smoothed DSP clock for BOTH judgement and indicator. Changes apply on the next scene restart.")]
    [SerializeField] private bool smoothDspTiming = true;
    private bool useSmoothedDspTiming;
    private double dspSmoothingDuration = 0.5;
    private const double maxDspCorrectionRatio = 0.05;
    private bool musicScheduled;
    private double rhythmStartDspTime;
    private double processedRhythmTime;
    private double previousInputTime;
    // Both DSP endpoints use the same selected clock for input and display.
    private double previousDspTime;
    private double currentInputTime;
    private double currentDspTime;

    [Header("Timing Diagnostics")]
    [Tooltip("Buffer input/feedback timing until Game Over or stopping Play. Space only measures the grid. Negative = early, positive = late.")]
    [SerializeField] private bool enableTimingDiagnostics = false;
    private double currentRawDspTime;
    private InputAction diagnosticBeatInput;
    private Queue<double> pendingDiagnosticTimes = new Queue<double>();
    // Buffer diagnostics until the match stops, away from live input/audio processing.
    private const int timingDiagnosticLimit = 4096;
    private List<string> pendingTimingLogs = new List<string>();
    private List<FeedbackTimingSample> pendingFeedbackTimings = new List<FeedbackTimingSample>();
    private HashSet<AudioClip> diagnosticPlayedClips = new HashSet<AudioClip>();
    private int droppedTimingDiagnostics;
    private int diagnosticInputPlayer;
    private double diagnosticInputTime;
    private double diagnosticProcessTime;

    private struct FeedbackTimingSample
    {
        public int player;
        public double inputTime;
        public double processTime;
        public double callTime;
        public string sound;
        public bool firstCall;
        public AudioDataLoadState loadState;
    }

    // Keep every press, including repeats, until Update reaches its event time.
    private Queue<int> pendingInputPlayers = new Queue<int>();
    private Queue<double> pendingInputTimes = new Queue<double>();
    [SerializeField] private float successRecordTimeRange = 0.08f; // Time range for successful beat recording
    [SerializeField] private bool[] recordAttempted = new bool[8];

    [SerializeField] private float successRespondTimeRange = 0.1f; // Time range for successful beat replay
    private enum ResponseResult
    {
        Pending = 0,
        Hit,
        Miss
    }

    // Response results are separate from the opponent's recorded pattern.
    [SerializeField] private ResponseResult[] respondResults = new ResponseResult[8];
    private bool responseDamaged;



    [Header("Beat Indicator")]
    [SerializeField] private RectTransform beatIndicator;

    [SerializeField] private Image[] beatImages;
    [SerializeField] private RectTransform beatEndPoint;

    [Header("Beat Icons")]
    [UnityEngine.Serialization.FormerlySerializedAs("recordSuccessSprite")]
    [SerializeField] private Sprite recordSuccessSpritePlayer1;
    [SerializeField] private Sprite recordSuccessSpritePlayer2;
    [SerializeField] private Sprite recordMissSprite;
    [SerializeField] private Sprite respondMissSprite;

    [Header("Turn Display")]
    [SerializeField] private TMP_Text turnStatusText;

    [SerializeField]
    private characterDanceAnimation characterDanceAnimationInstance;

    //Audio
    private AudioSource audioSource;
    [SerializeField] private AudioClip beatTic;
    [SerializeField] private AudioClip beatTac;
    [SerializeField] private bool playMetronome = true;
    private double metronomeStartDspTime;
    private int lastMetronomeBeatIndex = -1;
    [SerializeField] private AudioClip beatReplay;
    [SerializeField] private AudioClip respondBeat;
    [SerializeField] private AudioClip successRespondSound;

    [Header("Intro and Loop Music")]
    [SerializeField] private AudioClip introClip;
    [SerializeField] private AudioClip loopClip;
    [SerializeField] private AudioSource loopSourceA;
    [SerializeField] private AudioSource loopSourceB;
    [SerializeField] private float introToLoopDuration = 96f;
    [SerializeField] private float loopInterval = 80f;
    [SerializeField] private float musicScheduleAhead = 1f;
    private double nextLoopDspTime;
    private bool useLoopSourceA;



    // Start is called once before the first execution of Update after the MonoBehaviour is created
    IEnumerator Start()
    {
        audioSource = GetComponent<AudioSource>();
        beatInterval = 60.0 / bpm / 2.0;
        appliedGameplayTimingOffset = gameplayTimingOffsetMs / 1000.0;

        // Non-overlapping windows keep nearest-slot ownership unambiguous.
        if (double.IsNaN(beatInterval) || double.IsInfinity(beatInterval) || beatInterval <= 0 ||
            float.IsNaN(successRecordTimeRange) || float.IsNaN(successRespondTimeRange) ||
            successRecordTimeRange <= 0 || successRecordTimeRange >= beatInterval / 2 ||
            successRespondTimeRange <= 0 || successRespondTimeRange >= beatInterval / 2 ||
            float.IsNaN(preparationDuration) || float.IsInfinity(preparationDuration) ||
            preparationDuration < successRecordTimeRange ||
            float.IsNaN(firstBeatOffset) || float.IsInfinity(firstBeatOffset) || firstBeatOffset < 0 ||
            float.IsNaN(gameplayTimingOffsetMs) || float.IsInfinity(gameplayTimingOffsetMs) ||
            preparationDuration + (double)firstBeatOffset + appliedGameplayTimingOffset < successRecordTimeRange ||
            meterNumerator != 4 || meterDenominator != 4)
        {
            Debug.LogError("Rhythm settings require 4/4, a positive BPM, windows below half a slot, preparation covering the first early window, a finite non-negative First Beat Offset, and a finite Gameplay Timing Offset that leaves the first early window after startup.");
            enabled = false;
            yield break;
        }

        if (InputSystem.settings.updateMode != InputSettings.UpdateMode.ProcessEventsInDynamicUpdate)
        {
            Debug.LogError("Rhythm input requires Process Events In Dynamic Update.");
            enabled = false;
            yield break;
        }

        pendingInputPlayers.Clear();
        pendingInputTimes.Clear();
        pendingFirstBeat = false;
        firstBeatDamaged = false;
        ClearBeatsMap(player1BeatsMap);

        if (audioManager.instance == null || audioManager.instance.bgMusic == null ||
            loopSourceA == null || loopSourceB == null || introClip == null || loopClip == null)
        {
            Debug.LogError("Assign Intro Clip, Loop Clip, audioManager.bgMusic, Loop Source A and Loop Source B.");
            enabled = false;
            yield break;
        }
        if (audioManager.instance.bgMusic == audioSource || loopSourceA == audioSource || loopSourceB == audioSource ||
            audioManager.instance.bgMusic == audioManager.instance.fx ||
            loopSourceA == audioManager.instance.fx || loopSourceB == audioManager.instance.fx ||
            loopSourceA == loopSourceB || loopSourceA == audioManager.instance.bgMusic ||
            loopSourceB == audioManager.instance.bgMusic ||
            !audioManager.instance.bgMusic.isActiveAndEnabled || !loopSourceA.isActiveAndEnabled || !loopSourceB.isActiveAndEnabled ||
            audioManager.instance.bgMusic.playOnAwake || audioManager.instance.bgMusic.loop ||
            loopSourceA.playOnAwake || loopSourceA.loop || loopSourceB.playOnAwake || loopSourceB.loop ||
            audioManager.instance.bgMusic.pitch != 1f || loopSourceA.pitch != 1f || loopSourceB.pitch != 1f)
        {
            Debug.LogError("Music requires three distinct active AudioSources, separate from FX, with Play On Awake and Loop off and Pitch 1.");
            enabled = false;
            yield break;
        }
        // WebGL can still be decoding preloaded clips when Start runs.
        while (introClip.loadState != AudioDataLoadState.Loaded ||
            loopClip.loadState != AudioDataLoadState.Loaded)
        {
            if (introClip.loadState == AudioDataLoadState.Failed ||
                loopClip.loadState == AudioDataLoadState.Failed)
            {
                Debug.LogError($"Music audio failed to load: {introClip.name} ({introClip.loadState}), {loopClip.name} ({loopClip.loadState}).");
                enabled = false;
                yield break;
            }
            yield return null;
        }

        if (float.IsNaN(introToLoopDuration) || float.IsInfinity(introToLoopDuration) || introToLoopDuration <= 0 ||
            float.IsNaN(loopInterval) || float.IsInfinity(loopInterval) || loopInterval <= 0 ||
            float.IsNaN(musicScheduleAhead) || float.IsInfinity(musicScheduleAhead) || musicScheduleAhead <= 0 ||
            musicScheduleAhead >= introToLoopDuration || musicScheduleAhead >= loopInterval ||
            preparationDuration < musicScheduleAhead || firstBeatOffset >= introToLoopDuration ||
            introClip.length < introToLoopDuration || loopClip.length < loopInterval ||
            loopClip.length > 2.0 * loopInterval - musicScheduleAhead)
        {
            Debug.LogError("Music requires positive finite timing, preparation >= schedule ahead, and first beat before the Intro transition. Intro must cover the transition; Loop length must be between Loop Interval and 2 * Loop Interval - Schedule Ahead so its tail ends before that source is reused.");
            enabled = false;
            yield break;
        }

        // Establish the song and input clocks only after the audio is ready.
        previousInputTime = Time.realtimeSinceStartupAsDouble;
        useSmoothedDspTiming = smoothDspTiming;
        previousDspTime = AudioSettings.dspTime;
        currentRawDspTime = previousDspTime;
        currentInputTime = previousInputTime;
        currentDspTime = previousDspTime;

        double songStartDspTime = previousDspTime + preparationDuration;
        metronomeStartDspTime = songStartDspTime + firstBeatOffset;
        lastMetronomeBeatIndex = -1;
        rhythmStartDspTime = songStartDspTime + firstBeatOffset + appliedGameplayTimingOffset;
        // Intro starts once. Loop scheduling stays in ScheduleLoopMusic, never in turn or input methods.
        audioManager.instance.bgMusic.Stop();
        loopSourceA.Stop();
        loopSourceB.Stop();
        audioManager.instance.bgMusic.clip = introClip;
        loopSourceA.clip = loopClip;
        loopSourceB.clip = loopClip;
        audioManager.instance.bgMusic.PlayScheduled(songStartDspTime);
        if (enableTimingDiagnostics)
        {
            AudioSettings.GetDSPBufferSize(out int bufferLength, out int numBuffers);
            Debug.Log(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "[Timing Start] smooth={0} | bpm={1} | firstBeatOffset={2:F4}s | preparation={3:F3}s | schedule-lead={4:F4}s | sampleRate={5} | buffer={6} x {7} (not total device latency) | gameplay-offset={8:F1}ms",
                useSmoothedDspTiming, bpm, firstBeatOffset, preparationDuration,
                songStartDspTime - AudioSettings.dspTime, AudioSettings.outputSampleRate, bufferLength, numBuffers,
                appliedGameplayTimingOffset * 1000));
        }
        nextLoopDspTime = songStartDspTime + introToLoopDuration;
        useLoopSourceA = true;
        musicScheduled = true;
        processedRhythmTime = previousDspTime - rhythmStartDspTime;

        // Negative preparation time reaches the same while-loop boundary as later slots.
        currentBeatIndex = -1;
        beatTimer = beatInterval + processedRhythmTime;
        for (int i = 0; i < beatImages.Length; i++)
        {
            beatImages[i].enabled = false;
        }
        beatIndicator.position = beatImages[0].rectTransform.position;
        if (turnStatusText != null)
        {
            turnStatusText.text = "Get Ready — Player 1";
        }
    }

    private void OnEnable()
    {
        InputSystem.onBeforeUpdate += CaptureInputUpdateTime;
        diagnosticBeatInput = new InputAction("BeatTimingDiagnostic", InputActionType.Button, "<Keyboard>/space");
        diagnosticBeatInput.performed += OnDiagnosticBeat;
        diagnosticBeatInput.Enable();
    }

    private void OnDisable()
    {
        StopAllCoroutines(); // Cancel pending startup if disabled while audio loads.
        StopMusic();
        FlushTimingDiagnostics();
        InputSystem.onBeforeUpdate -= CaptureInputUpdateTime;
        if (diagnosticBeatInput != null)
        {
            diagnosticBeatInput.performed -= OnDiagnosticBeat;
            diagnosticBeatInput.Disable();
            diagnosticBeatInput.Dispose();
            diagnosticBeatInput = null;
        }
        pendingDiagnosticTimes.Clear();
        pendingInputPlayers.Clear();
        pendingInputTimes.Clear();
    }

    private void CaptureInputUpdateTime()
    {
        if (!musicScheduled || InputState.currentUpdateType != InputUpdateType.Dynamic)
        {
            return;
        }

        double inputTime = Time.realtimeSinceStartupAsDouble;
        double dspTime = AudioSettings.dspTime;

        // Select one clock for both input mapping and display for the whole match.
        if (inputTime > currentInputTime)
        {
            if (useSmoothedDspTiming)
            {
                currentDspTime = GetSmoothedDspTime(inputTime, dspTime);
            }
            else
            {
                currentDspTime = dspTime;
            }
            currentRawDspTime = dspTime;
            currentInputTime = inputTime;
        }
    }

    private double GetSmoothedDspTime(double inputTime, double rawDspTime)
    {
        double elapsed = inputTime - currentInputTime;
        double predictedDspTime = currentDspTime + elapsed;
        double correction = (rawDspTime - predictedDspTime) *
            (1.0 - Math.Exp(-elapsed / dspSmoothingDuration));
        double correctionLimit = elapsed * maxDspCorrectionRatio;
        correction = Math.Max(-correctionLimit, Math.Min(correctionLimit, correction));
        return predictedDspTime + correction;
    }

    private void OnDiagnosticBeat(InputAction.CallbackContext input)
    {
        if (!enableTimingDiagnostics || !isActiveAndEnabled || !musicScheduled ||
            turnManager.instance == null || turnManager.instance.turn == turnManager.turns.end)
        {
            return;
        }
        pendingDiagnosticTimes.Enqueue(input.time);
    }

    private void LogTimingDiagnostic(int player, double inputTime, double rhythmTime)
    {
        if (!enableTimingDiagnostics)
        {
            return;
        }

        // Measure against the musical grid, not target presence or gameplay eligibility.
        double gridIndex = Math.Max(0, Math.Round(rhythmTime / beatInterval, MidpointRounding.AwayFromZero));
        double error = rhythmTime - gridIndex * beatInterval;
        double quarterBeatInterval = beatInterval * 2;
        double quarterBeatIndex = Math.Max(0, Math.Round(rhythmTime / quarterBeatInterval, MidpointRounding.AwayFromZero));
        double quarterBeatError = rhythmTime - quarterBeatIndex * quarterBeatInterval;
        string inputName = "Space";
        if (player != 0)
        {
            inputName = "Player " + player;
        }
        if (pendingTimingLogs.Count >= timingDiagnosticLimit)
        {
            droppedTimingDiagnostics++;
            return;
        }
        pendingTimingLogs.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture,
            "[Timing] {0} | song={1:F3}s | bar={2:F0}, slot={3:F0}/8 | error={4:+0.0000;-0.0000;0.0000}s ({5:+0.0;-0.0;0.0}ms) | clock-raw={6:+0.0000;-0.0000;0.0000}s | sample-input={7:F4}s | quarter-error={8:+0.0000;-0.0000;0.0000}s | smooth={9} | log-input={10:F4}s | event={11:F6}s | buffered; log-input means capture-input | grid only, not Hit/Miss",
            inputName, rhythmTime + firstBeatOffset + appliedGameplayTimingOffset, Math.Floor(gridIndex / 8) + 1, gridIndex % 8 + 1,
            error, error * 1000, currentDspTime - currentRawDspTime, currentInputTime - inputTime,
            quarterBeatError, useSmoothedDspTiming, Time.realtimeSinceStartupAsDouble - inputTime, inputTime));
    }

    private void PlayInputFeedback(AudioClip clip, string sound)
    {
        if (!enableTimingDiagnostics || diagnosticInputPlayer == 0)
        {
            audioSource.PlayOneShot(clip);
            return;
        }

        AudioDataLoadState loadState = AudioDataLoadState.Unloaded;
        if (clip != null)
        {
            loadState = clip.loadState;
        }
        double callTime = Time.realtimeSinceStartupAsDouble;
        audioSource.PlayOneShot(clip);
        // Collection and formatting happen AFTER the call being measured.
        bool firstCall = diagnosticPlayedClips.Add(clip);
        if (pendingFeedbackTimings.Count < timingDiagnosticLimit)
        {
            pendingFeedbackTimings.Add(new FeedbackTimingSample
            {
                player = diagnosticInputPlayer,
                inputTime = diagnosticInputTime,
                processTime = diagnosticProcessTime,
                callTime = callTime,
                sound = sound,
                firstCall = firstCall,
                loadState = loadState
            });
        }
        else
        {
            droppedTimingDiagnostics++;
        }
    }

    private void FlushTimingDiagnostics()
    {
        if (pendingTimingLogs.Count == 0 && pendingFeedbackTimings.Count == 0 && droppedTimingDiagnostics == 0)
        {
            return;
        }
        // Small batches avoid one Console entry and stack trace for every press.
        System.Text.StringBuilder output = new System.Text.StringBuilder();
        output.AppendLine("[Timing Buffered] Match stopped. Feedback rows measure call time, NOT audible onset.");
        for (int i = 0; i < pendingTimingLogs.Count; i++)
        {
            output.AppendLine(pendingTimingLogs[i]);
            if ((i + 1) % 20 == 0)
            {
                Debug.Log(output.ToString());
                output.Clear();
            }
        }
        for (int i = 0; i < pendingFeedbackTimings.Count; i++)
        {
            FeedbackTimingSample sample = pendingFeedbackTimings[i];
            output.AppendLine(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "[Timing Feedback] Player {0} | event={1:F6}s | result=Hit | sound={2} | first-call={3} | load-before-call={4} | event-to-process={5:F3}ms | process-to-call={6:F3}ms | event-to-call={7:F3}ms | smooth={8} | not audible latency",
                sample.player, sample.inputTime, sample.sound, sample.firstCall, sample.loadState,
                (sample.processTime - sample.inputTime) * 1000,
                (sample.callTime - sample.processTime) * 1000,
                (sample.callTime - sample.inputTime) * 1000, useSmoothedDspTiming));
            if ((i + 1) % 20 == 0)
            {
                Debug.Log(output.ToString());
                output.Clear();
            }
        }
        output.AppendLine("[Timing Buffered End] Dropped records=" + droppedTimingDiagnostics);
        Debug.Log(output.ToString());
        pendingTimingLogs.Clear();
        pendingFeedbackTimings.Clear();
        droppedTimingDiagnostics = 0;
    }

    private void ScheduleLoopMusic()
    {
        if (!musicScheduled)
        {
            return;
        }

        // Schedule against the raw audio clock; never reset the continuous gameplay clock.
        double dspTime = AudioSettings.dspTime;
        if (dspTime >= nextLoopDspTime)
        {
            // A stall longer than the lead time cannot be repaired seamlessly.
            // Skip missed starts instead of shifting every later loop off the beat grid.
            double missedLoops = Math.Floor((dspTime - nextLoopDspTime) / loopInterval) + 1;
            nextLoopDspTime += missedLoops * loopInterval;
            Debug.LogWarning("Missed a music scheduling deadline. Skipped to the next original loop boundary; check long stalls or increase Music Schedule Ahead.");
        }
        if (nextLoopDspTime - dspTime > musicScheduleAhead)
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
        nextLoopDspTime += loopInterval;
    }

    private void StopMusic()
    {
        if (!musicScheduled)
        {
            return;
        }
        if (audioManager.instance != null && audioManager.instance.bgMusic != null)
        {
            audioManager.instance.bgMusic.Stop();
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
        FlushTimingDiagnostics();
    }

    private double MapInputTimeToDsp(double inputTime)
    {
        // Interpolate the already published smoothed endpoints, never refit old input.
        double progress = (inputTime - previousInputTime) / (currentInputTime - previousInputTime);
        return previousDspTime + progress * (currentDspTime - previousDspTime);
    }

    // Update is the only place that advances beats and changes turns.
    void Update()
    {
        if (turnManager.instance.turn == turnManager.turns.end)
        {
            StopMusic();
            pendingDiagnosticTimes.Clear();
            pendingInputPlayers.Clear();
            pendingInputTimes.Clear();
            if (turnStatusText != null)
            {
                turnStatusText.text = "Game Over";
            }
            return;
        }

        if (!musicScheduled)
        {
            return;
        }

        ScheduleLoopMusic();
        UpdateMetronome();

        if (currentInputTime <= previousInputTime || currentDspTime <= previousDspTime)
        {
            return;
        }

        // Space is observed separately; it never advances gameplay to an extra event time.
        while (pendingDiagnosticTimes.Count > 0 && pendingDiagnosticTimes.Peek() <= currentInputTime)
        {
            double diagnosticTime = pendingDiagnosticTimes.Dequeue();
            if (diagnosticTime < previousInputTime)
            {
                if (enableTimingDiagnostics)
                {
                    Debug.LogWarning("[Timing] Ignored a Space event older than the current clock interval.");
                }
                continue;
            }
            LogTimingDiagnostic(0, diagnosticTime, MapInputTimeToDsp(diagnosticTime) - rhythmStartDspTime);
        }

        while (true)
        {
            int inputPlayer = 0;
            diagnosticInputPlayer = 0;
            double targetRhythmTime = currentDspTime - rhythmStartDspTime;

            if (pendingInputTimes.Count > 0 && pendingInputTimes.Peek() <= currentInputTime)
            {
                double inputTime = pendingInputTimes.Dequeue();
                inputPlayer = pendingInputPlayers.Dequeue();
                if (inputTime < previousInputTime)
                {
                    // Do not silently turn a late historical event into a new press.
                    Debug.LogWarning("Ignored a rhythm input older than the processed time interval.");
                    continue;
                }
                targetRhythmTime = MapInputTimeToDsp(inputTime) - rhythmStartDspTime;
                if (targetRhythmTime < processedRhythmTime - 1e-9)
                {
                    Debug.LogWarning("Ignored an out-of-order rhythm input.");
                    continue;
                }
                if (enableTimingDiagnostics)
                {
                    diagnosticInputPlayer = inputPlayer;
                    diagnosticInputTime = inputTime;
                    diagnosticProcessTime = Time.realtimeSinceStartupAsDouble;
                }
                LogTimingDiagnostic(inputPlayer, inputTime, targetRhythmTime);
            }

            beatTimer += Math.Max(0, targetRhythmTime - processedRhythmTime);
            processedRhythmTime = targetRhythmTime;

            // One nanosecond only absorbs floating-point subtraction at exact boundaries.
            while (beatTimer >= beatInterval - 1e-9)
            {
                CheckMissedBeats((currentBeatIndex + 1) * beatInterval);
                if (turnManager.instance.turn == turnManager.turns.end)
                {
                    StopMusic();
                    pendingInputPlayers.Clear();
                    pendingInputTimes.Clear();
                    return;
                }

                beatTimer = Math.Max(0, beatTimer - beatInterval);
                BeatsCounting();

                if (currentBeatIndex == 0)
                {
                    CheckEmptyRecording();
                    if (turnManager.instance.turn == turnManager.turns.end)
                    {
                        StopMusic();
                        pendingInputPlayers.Clear();
                        pendingInputTimes.Clear();
                        return;
                    }
                    turnManager.instance.NextTurn();
                }

                var currentTurn = turnManager.instance.turn;
                // At a phase boundary, use the new turn before deciding who can idle.
                if (currentBeatIndex % 2 == 0)
                {
                    GameBeatLights.OnBeat(); // beat-synced screen lights (Assets/Scripts/cathy/GameBeatLights.cs)

                    if (currentTurn != turnManager.turns.player1Respond &&
                        !characterDanceAnimationInstance.player1InCoroutine)
                    {
                        characterDanceAnimationInstance.idle("player1");
                    }

                    if (currentTurn != turnManager.turns.player2Respond &&
                        !characterDanceAnimationInstance.player2InCoroutine)
                    {
                        characterDanceAnimationInstance.idle("player2");
                    }
                }

            }

            // Strict expiry leaves an input exactly at the deadline eligible.
            CheckMissedBeats(currentBeatIndex * beatInterval + beatTimer);
            if (turnManager.instance.turn == turnManager.turns.end)
            {
                StopMusic();
                pendingInputPlayers.Clear();
                pendingInputTimes.Clear();
                return;
            }

            if (inputPlayer == 1)
            {
                ProcessPlayer1Input();
            }
            else if (inputPlayer == 2)
            {
                ProcessPlayer2Input();
            }
            diagnosticInputPlayer = 0;

            if (turnManager.instance.turn == turnManager.turns.end)
            {
                StopMusic();
                pendingInputPlayers.Clear();
                pendingInputTimes.Clear();
                return;
            }

            if (inputPlayer == 0)
            {
                break;
            }
        }

        previousInputTime = currentInputTime;
        previousDspTime = currentDspTime;

        switch (turnManager.instance.turn)
        {
            case turnManager.turns.player1Record:
                ShowBeatsMap(player1BeatsMap);
                break;
            case turnManager.turns.player2Record:
                ShowBeatsMap(player2BeatsMap);
                break;
            case turnManager.turns.player1Respond:
            case turnManager.turns.player2Respond:
                ShowBeatsMap(targetBeatsMap);
                break;
        }

        if (turnManager.instance.turn != turnManager.turns.waiting)
        {
            UpdateBeatIndicator();
        }
    }


    private void BeatsCounting()
    {
        currentBeatIndex = (currentBeatIndex + 1) % (meterNumerator * 2);
    }

    private void UpdateMetronome()
    {
        if (!musicScheduled)
        {
            return;
        }
        // Follow the unshifted song clock, independently of input processing and gameplay offset.
        double metronomeTime = AudioSettings.dspTime - metronomeStartDspTime;
        if (metronomeTime < 0)
        {
            return;
        }
        int metronomeBeatIndex = (int)Math.Floor(metronomeTime / (beatInterval * 2));
        if (metronomeBeatIndex <= lastMetronomeBeatIndex)
        {
            return;
        }
        // Do not burst-play missed clicks after a stall or accumulate them while muted.
        lastMetronomeBeatIndex = metronomeBeatIndex;
        if (!playMetronome)
        {
            return;
        }

        if (metronomeBeatIndex % meterNumerator == 0)
        {
            audioSource.PlayOneShot(beatTic);
        }
        else
        {

            audioSource.PlayOneShot(beatTac);
        }

    }

    private void UpdateBeatIndicator()
    {
        Vector3 startPosition =
            beatImages[currentBeatIndex].rectTransform.position;

        Vector3 endPosition;

        if (currentBeatIndex + 1 < beatImages.Length)
        {
            endPosition =
                beatImages[currentBeatIndex + 1].rectTransform.position;
        }
        else
        {
            endPosition = beatEndPoint.position;
        }

        float progress = (float)(beatTimer / beatInterval);

        beatIndicator.position =
            Vector3.Lerp(startPosition, endPosition, progress);
    }



    //When player press
    public void OnPlayer1Interact(InputAction.CallbackContext input)
    {
        if (!isActiveAndEnabled || !musicScheduled || !input.performed || !input.ReadValueAsButton())
        {
            return;
        }
        if (turnManager.instance == null || turnManager.instance.turn == turnManager.turns.end)
        {
            return;
        }

        pendingInputPlayers.Enqueue(1);
        pendingInputTimes.Enqueue(input.time);
    }

    private void ProcessPlayer1Input()
    {
        if (TryFirstBeatInput(1))
        {
            return;
        }

        if (turnManager.instance.turn == turnManager.turns.player1Record)
        {
            // Spend stamina before animation and judgement; a fatal input stops here.
            statusSystem.instance.loseStamina("player1");
            if (turnManager.instance.turn == turnManager.turns.end)
            {
                return;
            }



            RecordBeat(player1BeatsMap);
        }



        if (turnManager.instance.turn == turnManager.turns.player1Respond)
        {
            // Spend stamina before animation and judgement; a fatal input stops here.
            statusSystem.instance.loseStamina("player1");
            if (turnManager.instance.turn == turnManager.turns.end)
            {
                return;
            }



            RespondBeatsMap(player2BeatsMap);


        }


    }

    public void OnPlayer2Interact(InputAction.CallbackContext input)
    {
        if (!isActiveAndEnabled || !musicScheduled || !input.performed || !input.ReadValueAsButton())
        {
            return;
        }
        if (turnManager.instance == null || turnManager.instance.turn == turnManager.turns.end)
        {
            return;
        }

        pendingInputPlayers.Enqueue(2);
        pendingInputTimes.Enqueue(input.time);
    }

    private void ProcessPlayer2Input()
    {
        if (TryFirstBeatInput(2))
        {
            return;
        }

        if (turnManager.instance.turn == turnManager.turns.player2Record)
        {
            // Spend stamina before animation and judgement; a fatal input stops here.
            statusSystem.instance.loseStamina("player2");
            if (turnManager.instance.turn == turnManager.turns.end)
            {
                return;
            }



            RecordBeat(player2BeatsMap);

        }

        if (turnManager.instance.turn == turnManager.turns.player2Respond)
        {
            // Spend stamina before animation and judgement; a fatal input stops here.
            statusSystem.instance.loseStamina("player2");
            if (turnManager.instance.turn == turnManager.turns.end)
            {
                return;
            }



            RespondBeatsMap(player1BeatsMap);
        }
    }


    private bool TryFirstBeatInput(int player)
    {
        if (turnManager.instance.turn != turnManager.turns.waiting &&
            currentBeatIndex != player1BeatsMap.Length - 1)
        {
            return false;
        }

        turnManager.turns nextTurn;
        int nextPlayer;
        bool recording;
        bool firstTarget = false;

        switch (turnManager.instance.turn)
        {
            case turnManager.turns.waiting:
            case turnManager.turns.player1Respond:
                nextTurn = turnManager.turns.player1Record;
                nextPlayer = 1;
                recording = true;
                break;
            case turnManager.turns.player1Record:
                nextTurn = turnManager.turns.player2Respond;
                nextPlayer = 2;
                recording = false;
                firstTarget = player1BeatsMap[0];
                break;
            case turnManager.turns.player2Respond:
                nextTurn = turnManager.turns.player2Record;
                nextPlayer = 2;
                recording = true;
                break;
            case turnManager.turns.player2Record:
                nextTurn = turnManager.turns.player1Respond;
                nextPlayer = 1;
                recording = false;
                firstTarget = player2BeatsMap[0];
                break;
            default:
                return false;
        }

        double window;
        if (recording)
        {
            window = successRecordTimeRange;
        }
        else
        {
            window = successRespondTimeRange;
        }

        // A tenth of a microsecond absorbs Inspector float rounding at inclusive edges.
        double timeUntilFirstBeat = beatInterval - beatTimer;
        if (player != nextPlayer || timeUntilFirstBeat <= 0 ||
            timeUntilFirstBeat > window + 1e-7)
        {
            return false;
        }

        if (player == 1)
        {
            statusSystem.instance.loseStamina("player1");
            if (turnManager.instance.turn == turnManager.turns.end)
            {
                return true;
            }

        }
        else
        {
            statusSystem.instance.loseStamina("player2");
            if (turnManager.instance.turn == turnManager.turns.end)
            {
                return true;
            }

        }

        // Repeats spend stamina above, but must not replace a staged result.
        if (pendingFirstBeat)
        {
            return true;
        }

        pendingFirstBeat = true;
        firstBeatTurn = nextTurn;
        firstBeatDamaged = false;
        // Only a successful first attempt starts Dance; failed responses use Stun.
        if (recording || firstTarget)
        {
            if (player == 1)
            {
                characterDanceAnimationInstance.dance("player1");
            }
            else
            {
                characterDanceAnimationInstance.dance("player2");
            }
        }
        if (recording)
        {
            firstBeatResult = ResponseResult.Hit;
            PlayInputFeedback(beatReplay, "beatReplay");
        }
        else if (firstTarget)
        {
            firstBeatResult = ResponseResult.Hit;
            if (nextTurn == turnManager.turns.player2Respond)
            {
                PlayResponseSound(player1BeatsMap, true);
            }
            else
            {
                PlayResponseSound(player2BeatsMap, true);
            }
        }
        else
        {
            firstBeatResult = ResponseResult.Miss;
            // Empty-slot damage can be disabled here, as in RespondBeatsMap.
            FailResponse(nextTurn, true);
            if (turnManager.instance.turn == turnManager.turns.end)
            {
                beatImages[0].sprite = respondMissSprite;
                beatImages[0].enabled = true;
            }
        }

        return true;
    }


    void RecordBeat(bool[] playerBeatMap)
    {
        int index = currentBeatIndex;
        double timeError = beatTimer;

        if (beatTimer >= beatInterval / 2 && currentBeatIndex + 1 < playerBeatMap.Length)
        {
            index++;
            timeError = beatInterval - beatTimer;

        }

        if (index >= playerBeatMap.Length)
            return;

        if (recordAttempted[index])
            return;

        recordAttempted[index] = true;

        if (timeError > successRecordTimeRange + 1e-7)
            return;

        playerBeatMap[index] = true;
        // A recording miss returns above without starting a dance.
        if (turnManager.instance.turn == turnManager.turns.player1Record)
        {
            characterDanceAnimationInstance.dance("player1");
        }
        else if (turnManager.instance.turn == turnManager.turns.player2Record)
        {
            characterDanceAnimationInstance.dance("player2");
        }
        PlayInputFeedback(beatReplay, "beatReplay");


    }

    void RespondBeatsMap(bool[] playerBeatMap)
    {
        int index = currentBeatIndex;
        double timeError = beatTimer;

        if (beatTimer >= beatInterval / 2 && currentBeatIndex + 1 < playerBeatMap.Length)
        {
            index++;
            timeError = beatInterval - beatTimer;
        }

        if (index < 0 || index >= playerBeatMap.Length || index >= respondResults.Length)
        {
            return;
        }

        // Repeated inputs still spend stamina in the input callback, but cannot change a result.
        if (respondResults[index] != ResponseResult.Pending)
        {
            return;
        }

        if (!playerBeatMap[index])
        {
            respondResults[index] = ResponseResult.Miss;
            // Refresh before damage can end the match and stop Update from drawing this result.
            ShowBeatsMap(playerBeatMap);
            // Comment out this call to disable empty-slot damage and stun only.
            FailResponse(turnManager.instance.turn, false);
            return;
        }

        if (timeError > successRespondTimeRange + 1e-7)
        {
            respondResults[index] = ResponseResult.Miss;
            // Refresh before damage can end the match and stop Update from drawing this result.
            ShowBeatsMap(playerBeatMap);
            FailResponse(turnManager.instance.turn, false);
            return;
        }

        respondResults[index] = ResponseResult.Hit;
        if (turnManager.instance.turn == turnManager.turns.player1Respond)
        {
            characterDanceAnimationInstance.dance("player1");
        }
        else if (turnManager.instance.turn == turnManager.turns.player2Respond)
        {
            characterDanceAnimationInstance.dance("player2");
        }
        //Successful response
        PlayResponseSound(playerBeatMap, false);
    }

    private void PlayResponseSound(bool[] playerBeatMap, bool firstBeat)
    {
        for (int i = 0; i < playerBeatMap.Length; i++)
        {
            if (firstBeat)
            {
                // The early first target is already hit; results still belong to the old phase.
                if (i > 0 && playerBeatMap[i])
                {
                    PlayInputFeedback(respondBeat, "respondBeat");
                    return;
                }
            }
            else
            {
                if (respondResults[i] == ResponseResult.Miss ||
                    (playerBeatMap[i] && respondResults[i] != ResponseResult.Hit))
                {
                    PlayInputFeedback(respondBeat, "respondBeat");
                    return;
                }
            }
        }

        // All targets are complete with no mistakes up to this input.
        PlayInputFeedback(successRespondSound, "successRespondSound");
    }

    private void FailResponse(turnManager.turns responseTurn, bool firstBeat)
    {
        if (turnManager.instance.turn == turnManager.turns.end)
        {
            return;
        }
        if (responseTurn != turnManager.turns.player1Respond &&
            responseTurn != turnManager.turns.player2Respond)
        {
            return;
        }

        bool applyDamage;
        if (firstBeat)
        {
            applyDamage = !firstBeatDamaged;
            firstBeatDamaged = true;
        }
        else
        {
            applyDamage = !responseDamaged;
            responseDamaged = true;
        }

        // Every newly settled miss stuns, but each response still loses at most one heart.
        // Keep the explicit owner: losing the final heart changes the global turn to end.
        if (responseTurn == turnManager.turns.player1Respond)
        {
            if (applyDamage)
            {
                statusSystem.instance.loseHeart("player1");
            }
            characterDanceAnimationInstance.stun("player1");
        }
        else if (responseTurn == turnManager.turns.player2Respond)
        {
            if (applyDamage)
            {
                statusSystem.instance.loseHeart("player2");
            }
            characterDanceAnimationInstance.stun("player2");
        }
    }

    private void CheckMissedBeats(double responseTime)
    {
        if (turnManager.instance.turn != turnManager.turns.player1Respond &&
            turnManager.instance.turn != turnManager.turns.player2Respond)
        {
            return;
        }

        for (int i = 0; i < targetBeatsMap.Length && i < respondResults.Length; i++)
        {
            if (targetBeatsMap[i] && respondResults[i] == ResponseResult.Pending)
            {
                // Equality remains valid input time; only a passed deadline is a miss.
                if (responseTime > i * beatInterval + successRespondTimeRange + 1e-7)
                {
                    respondResults[i] = ResponseResult.Miss;
                    // Preserve the final missed icon even if this damage ends the match.
                    ShowBeatsMap(targetBeatsMap);
                    FailResponse(turnManager.instance.turn, false);
                    if (turnManager.instance.turn == turnManager.turns.end)
                    {
                        return;
                    }
                }
            }
        }
    }


    private void CheckEmptyRecording()
    {
        if (turnManager.instance.turn != turnManager.turns.player1Record &&
            turnManager.instance.turn != turnManager.turns.player2Record)
        {
            return;
        }
        // Any attempt counts, including a miss or a restored early first-slot input.
        for (int i = 0; i < recordAttempted.Length; i++)
        {
            if (recordAttempted[i])
            {
                return;
            }
        }
        if (turnManager.instance.turn == turnManager.turns.player1Record)
        {
            statusSystem.instance.loseHeart("player1");
            characterDanceAnimationInstance.stun("player1");
        }
        else
        {
            statusSystem.instance.loseHeart("player2");
            characterDanceAnimationInstance.stun("player2");
        }
    }

    public void StartRecording(turnManager.turns turn)
    {
        if (turn == turnManager.turns.player1Record)
        {
            ClearBeatsMap(player1BeatsMap);
            Array.Clear(recordAttempted, 0, recordAttempted.Length);
            // Apply only after initialization, without charging or playing success audio again.
            if (pendingFirstBeat && firstBeatTurn == turn)
            {
                recordAttempted[0] = true;
                player1BeatsMap[0] = firstBeatResult == ResponseResult.Hit;
                pendingFirstBeat = false;
                firstBeatResult = ResponseResult.Pending;
                firstBeatDamaged = false;
            }
            ShowBeatsMap(player1BeatsMap);
            if (turnStatusText != null)
            {
                turnStatusText.text = "Player 1 — Record";
            }
        }
        else if (turn == turnManager.turns.player2Record)
        {
            ClearBeatsMap(player2BeatsMap);
            Array.Clear(recordAttempted, 0, recordAttempted.Length);
            // Apply only after initialization, without charging or playing success audio again.
            if (pendingFirstBeat && firstBeatTurn == turn)
            {
                recordAttempted[0] = true;
                player2BeatsMap[0] = firstBeatResult == ResponseResult.Hit;
                pendingFirstBeat = false;
                firstBeatResult = ResponseResult.Pending;
                firstBeatDamaged = false;
            }
            ShowBeatsMap(player2BeatsMap);
            if (turnStatusText != null)
            {
                turnStatusText.text = "Player 2 — Record";
            }
        }

    }

    public void StartResponding(turnManager.turns turn)
    {
        if (turn == turnManager.turns.player1Respond)
        {
            targetBeatsMap = player2BeatsMap;
            Array.Clear(respondResults, 0, respondResults.Length);
            responseDamaged = false;
            if (pendingFirstBeat && firstBeatTurn == turn)
            {
                respondResults[0] = firstBeatResult;
                responseDamaged = firstBeatDamaged;
                pendingFirstBeat = false;
                firstBeatResult = ResponseResult.Pending;
                firstBeatDamaged = false;
            }
            ShowBeatsMap(targetBeatsMap);
            if (turnStatusText != null)
            {
                turnStatusText.text = "Player 1 — Respond";
            }
        }
        else if (turn == turnManager.turns.player2Respond)
        {
            targetBeatsMap = player1BeatsMap;
            Array.Clear(respondResults, 0, respondResults.Length);
            responseDamaged = false;
            if (pendingFirstBeat && firstBeatTurn == turn)
            {
                respondResults[0] = firstBeatResult;
                responseDamaged = firstBeatDamaged;
                pendingFirstBeat = false;
                firstBeatResult = ResponseResult.Pending;
                firstBeatDamaged = false;
            }
            ShowBeatsMap(targetBeatsMap);
            if (turnStatusText != null)
            {
                turnStatusText.text = "Player 2 — Respond";
            }
        }

    }



    void ClearBeatsMap(bool[] playerBeatMap)
    {
        Array.Clear(playerBeatMap, 0, playerBeatMap.Length);
    }


    void ShowBeatsMap(bool[] playerBeatMap)
    {
        // Response targets retain the sprite of the player who recorded them.
        Sprite recordSuccessSprite;
        if (turnManager.instance.turn == turnManager.turns.player1Record ||
            turnManager.instance.turn == turnManager.turns.player2Respond)
        {
            recordSuccessSprite = recordSuccessSpritePlayer1;
        }
        else
        {
            recordSuccessSprite = recordSuccessSpritePlayer2;
        }

        for (int i = 0; i < playerBeatMap.Length; i++)
        {
            // Reset both properties so a previous phase's failure sprite cannot remain.
            beatImages[i].sprite = recordSuccessSprite;
            beatImages[i].enabled = false;

            if (turnManager.instance.turn == turnManager.turns.player1Record ||
                turnManager.instance.turn == turnManager.turns.player2Record)
            {
                if (recordAttempted[i])
                {
                    if (playerBeatMap[i])
                    {
                        beatImages[i].sprite = recordSuccessSprite;
                    }
                    else
                    {
                        beatImages[i].sprite = recordMissSprite;
                        turnManager.instance.setInstructionText("error");//=============================
                    }
                    beatImages[i].enabled = true;
                }
            }
            else if (turnManager.instance.turn == turnManager.turns.player1Respond ||
                     turnManager.instance.turn == turnManager.turns.player2Respond)
            {
                if (respondResults[i] == ResponseResult.Miss)
                {
                    // Empty-slot mistakes also need a visible failure icon.
                    beatImages[i].sprite = respondMissSprite;
                    beatImages[i].enabled = true;
                }
                else if (playerBeatMap[i])
                {
                    beatImages[i].sprite = recordSuccessSprite;
                    beatImages[i].enabled = true;
                }
            }
        }
    }


}
