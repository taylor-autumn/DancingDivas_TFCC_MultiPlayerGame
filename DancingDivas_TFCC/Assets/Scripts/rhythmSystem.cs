using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using UnityEngine.Windows;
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

    [SerializeField] private float recordInputWindow = 0.2f; // Time window for record beat

    //private List<bool> beatsMap;
    [SerializeField] private int currentBeatIndex = 0;

    //private bool[] recordingBeats = new bool[8];
    private bool[] targetBeatsMap = new bool[8];
    private bool[] replayBeatsMap = new bool[8];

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
    private double dspSmoothingDuration = 0.5;
    private const double maxDspCorrectionRatio = 0.05;
    private bool musicScheduled;
    private double rhythmStartDspTime;
    private double processedRhythmTime;
    private double previousInputTime;
    // Both DSP endpoints use the same smoothed clock for input and display.
    private double previousDspTime;
    private double currentInputTime;
    private double currentDspTime;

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
    [SerializeField] private RectTransform beatBar;
    [SerializeField] private RectTransform beatIndicator;
    //[SerializeField] private RectTransform deadZone;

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
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip beatTic;
    [SerializeField] private AudioClip beatTac;
    [SerializeField] private bool playMetronome = true;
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
    void Start()
    {
        audioSource = GetComponent<AudioSource>();
        beatInterval = 60.0 / bpm / 2.0;

        // Non-overlapping windows keep nearest-slot ownership unambiguous.
        if (double.IsNaN(beatInterval) || double.IsInfinity(beatInterval) || beatInterval <= 0 ||
            float.IsNaN(successRecordTimeRange) || float.IsNaN(successRespondTimeRange) ||
            successRecordTimeRange <= 0 || successRecordTimeRange >= beatInterval / 2 ||
            successRespondTimeRange <= 0 || successRespondTimeRange >= beatInterval / 2 ||
            float.IsNaN(preparationDuration) || float.IsInfinity(preparationDuration) ||
            preparationDuration < successRecordTimeRange ||
            float.IsNaN(firstBeatOffset) || float.IsInfinity(firstBeatOffset) || firstBeatOffset < 0 ||
            meterNumerator != 4 || meterDenominator != 4)
        {
            Debug.LogError("Rhythm settings require 4/4, a positive BPM, windows below half a slot, preparation covering the first early window, and a finite non-negative First Beat Offset.");
            enabled = false;
            return;
        }

        if (InputSystem.settings.updateMode != InputSettings.UpdateMode.ProcessEventsInDynamicUpdate)
        {
            Debug.LogError("Rhythm input requires Process Events In Dynamic Update.");
            enabled = false;
            return;
        }

        pendingInputPlayers.Clear();
        pendingInputTimes.Clear();
        pendingFirstBeat = false;
        firstBeatDamaged = false;
        ClearBeatsMap(player1BeatsMap);

        previousInputTime = Time.realtimeSinceStartupAsDouble;
        previousDspTime = AudioSettings.dspTime;
        currentInputTime = previousInputTime;
        currentDspTime = previousDspTime;
        if (audioManager.instance == null || audioManager.instance.bgMusic == null ||
            loopSourceA == null || loopSourceB == null || introClip == null || loopClip == null)
        {
            Debug.LogError("Assign Intro Clip, Loop Clip, audioManager.bgMusic, Loop Source A and Loop Source B.");
            enabled = false;
            return;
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
            return;
        }
        if (float.IsNaN(introToLoopDuration) || float.IsInfinity(introToLoopDuration) || introToLoopDuration <= 0 ||
            float.IsNaN(loopInterval) || float.IsInfinity(loopInterval) || loopInterval <= 0 ||
            float.IsNaN(musicScheduleAhead) || float.IsInfinity(musicScheduleAhead) || musicScheduleAhead <= 0 ||
            musicScheduleAhead >= introToLoopDuration || musicScheduleAhead >= loopInterval ||
            preparationDuration < musicScheduleAhead || firstBeatOffset >= introToLoopDuration ||
            introClip.loadState != AudioDataLoadState.Loaded || loopClip.loadState != AudioDataLoadState.Loaded ||
            introClip.length < introToLoopDuration || loopClip.length < loopInterval ||
            loopClip.length > 2.0 * loopInterval - musicScheduleAhead)
        {
            Debug.LogError("Music requires loaded clips (Preload Audio Data), positive finite timing, preparation >= schedule ahead, and first beat before the Intro transition. Intro must cover the transition; Loop length must be between Loop Interval and 2 * Loop Interval - Schedule Ahead so its tail ends before that source is reused.");
            enabled = false;
            return;
        }

        double songStartDspTime = previousDspTime + preparationDuration;
        rhythmStartDspTime = songStartDspTime + firstBeatOffset;
        // Intro starts once. Loop scheduling stays in ScheduleLoopMusic, never in turn or input methods.
        audioManager.instance.bgMusic.Stop();
        loopSourceA.Stop();
        loopSourceB.Stop();
        audioManager.instance.bgMusic.clip = introClip;
        loopSourceA.clip = loopClip;
        loopSourceB.clip = loopClip;
        audioManager.instance.bgMusic.PlayScheduled(songStartDspTime);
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
    }

    private void OnDisable()
    {
        StopMusic();
        InputSystem.onBeforeUpdate -= CaptureInputUpdateTime;
        pendingInputPlayers.Clear();
        pendingInputTimes.Clear();
    }

    private void CaptureInputUpdateTime()
    {
        if (InputState.currentUpdateType != InputUpdateType.Dynamic)
        {
            return;
        }

        double inputTime = Time.realtimeSinceStartupAsDouble;
        double dspTime = AudioSettings.dspTime;

        // Repeated raw DSP samples must not freeze input processing or the indicator.
        if (inputTime > currentInputTime)
        {
            currentDspTime = GetSmoothedDspTime(inputTime, dspTime);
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
            pendingInputPlayers.Clear();
            pendingInputTimes.Clear();
            if (turnStatusText != null)
            {
                turnStatusText.text = "Game Over";
            }
            return;
        }

        ScheduleLoopMusic();

        if (currentInputTime <= previousInputTime || currentDspTime <= previousDspTime)
        {
            return;
        }

        while (true)
        {
            int inputPlayer = 0;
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
                    turnManager.instance.NextTurn();
                }

                var currentTurn = turnManager.instance.turn;
                // At a phase boundary, use the new turn before deciding who can idle.
                if (currentBeatIndex % 2 == 0)
                {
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

        // Muting the metronome must not stop beat counting or turn changes.
        if (!playMetronome)
        {
            return;
        }

        if (currentBeatIndex == 0)
        {
            audioSource.PlayOneShot(beatTic);
        }
        else if (currentBeatIndex % 2 == 0)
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
        if (!isActiveAndEnabled || !input.performed || !input.ReadValueAsButton())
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
            //audioSource.PlayOneShot(beatReplay);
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
        if (!isActiveAndEnabled || !input.performed || !input.ReadValueAsButton())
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
            //audioSource.PlayOneShot(beatReplay);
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
            audioSource.PlayOneShot(beatReplay);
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
        audioSource.PlayOneShot(beatReplay);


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
                    audioSource.PlayOneShot(respondBeat);
                    return;
                }
            }
            else
            {
                if (respondResults[i] == ResponseResult.Miss ||
                    (playerBeatMap[i] && respondResults[i] != ResponseResult.Hit))
                {
                    audioSource.PlayOneShot(respondBeat);
                    return;
                }
            }
        }

        // All targets are complete with no mistakes up to this input.
        audioSource.PlayOneShot(successRespondSound);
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
