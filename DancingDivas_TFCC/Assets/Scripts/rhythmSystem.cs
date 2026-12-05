using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Windows;

//CHARS WHOLE RHYTHM SCRIPT
public class rhythmSystem : MonoBehaviour
{




    //Beat and Meter Settings
    [Header("BPM Setting")]

    public float bpm = 120f;
    private float beatInterval;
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




    private float beatTimer = 0f;
    private bool pendingFirstBeat;
    [SerializeField] private float successRecordTimeRange = 0.15f; // Time range for successful beat recording
    [SerializeField] private bool[] recordAttempted = new bool[8];

    [SerializeField] private float successRespondTimeRange = 0.15f; // Time range for successful beat replay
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

    [SerializeField]
    private characterDanceAnimation characterDanceAnimationInstance;

    //Audio
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip beatTic;
    [SerializeField] private AudioClip beatTac;
    [SerializeField] private AudioClip beatReplay;
    [SerializeField] private AudioClip successRespondSound;



    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        audioSource = GetComponent<AudioSource>();

        //beatsMap = new List<bool>();
        beatInterval = (60f / bpm)/2;

        ClearBeatsMap(player1BeatsMap);

        currentBeatIndex = -1; // Start at -1 so that the first beat is 0 after the first increment
        BeatsCounting(); // Increment to the first beat


    }

    // Update is called once per frame
    void Update()
    {
        if (turnManager.instance.turn == turnManager.turns.end)
        {
            return;
        }


        //Timer every beat
        beatTimer += Time.deltaTime;

        //Timer's times up to next beat
        while (beatTimer >= beatInterval)
        {
            // Settle only up to this boundary before advancing or changing players.
            CheckMissedBeats((currentBeatIndex + 1) * beatInterval);
            if (turnManager.instance.turn == turnManager.turns.end)
            {
                return;
            }

            //print(beatTimer);
            //reset timer
            beatTimer -= beatInterval;

            //update the burrent beat index (+1 everytime, back to 0 if end)
            BeatsCounting();


            if (currentBeatIndex % 2 == 0)
            {
                if (!characterDanceAnimationInstance.player1InCoroutine)
                    characterDanceAnimationInstance.idle("player1");

                if (!characterDanceAnimationInstance.player2InCoroutine)
                    characterDanceAnimationInstance.idle("player2");
            }

            //if is the first beat, clear the map for the next round
            if (currentBeatIndex == 0)
            {

                turnManager.instance.NextTurn();
            }

            var currentTurn = turnManager.instance.turn;
            if(currentTurn == turnManager.turns.player1Respond || currentTurn == turnManager.turns.player2Respond)
            {
                ReplayBeatsMap(targetBeatsMap);
            }


        }


        // Check the remaining fraction of this slot after all crossed boundaries.
        CheckMissedBeats(currentBeatIndex * beatInterval + beatTimer);
        if (turnManager.instance.turn == turnManager.turns.end)
        {
            return;
        }

        //Update the beat indicator position based on the current beat and timer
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

        UpdateBeatIndicator();



    }





    private void BeatsCounting()
    {
        currentBeatIndex = (currentBeatIndex + 1) % (meterNumerator * 2);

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

        float progress = beatTimer / beatInterval;

        beatIndicator.position =
            Vector3.Lerp(startPosition, endPosition, progress);
    }



    //When player press
    public void OnPlayer1Interact(InputValue input)
    {
        if (!input.isPressed)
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

            characterDanceAnimationInstance.dance("player1");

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

            characterDanceAnimationInstance.dance("player1");

            RespondBeatsMap(player2BeatsMap);


        }


    }

    public void OnPlayer2Interact(InputValue input)
    {

        if (!input.isPressed)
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

            characterDanceAnimationInstance.dance("player2");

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

            characterDanceAnimationInstance.dance("player2");

            RespondBeatsMap(player1BeatsMap);
        }
    }


    void RecordBeat(bool[] playerBeatMap)
    {
        int index = currentBeatIndex;
        float timeError = beatTimer;

        if (beatTimer >= beatInterval / 2)
        {
            index++;
            timeError = beatInterval - beatTimer;

        }

        if (index >= playerBeatMap.Length)
            return;

        if (recordAttempted[index])
            return;

        recordAttempted[index] = true;

        if (timeError > successRecordTimeRange)
            return;

        playerBeatMap[index] = true;
        audioSource.PlayOneShot(beatReplay);


    }

    void ReplayBeatsMap(bool[] playerBeatMap)
    {
        //print(string.Join(", ", player1BeatsMap));
        if (playerBeatMap[currentBeatIndex])
        {
            audioSource.PlayOneShot(beatReplay);
        }


    }

    void RespondBeatsMap(bool[] playerBeatMap)
    {
        int index = currentBeatIndex;
        float timeError = beatTimer;

        if (beatTimer >= beatInterval / 2)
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
            // Comment out this call to disable empty-slot damage and stun only.
            FailResponse();
            return;
        }

        if (timeError > successRespondTimeRange)
        {
            respondResults[index] = ResponseResult.Miss;
            FailResponse();
            return;
        }

        respondResults[index] = ResponseResult.Hit;
        //Successful response
        audioSource.PlayOneShot(successRespondSound);
    }

    private void FailResponse()
    {
        if (responseDamaged)
        {
            return;
        }

        // Keep stun in the same player branch: losing the last heart changes turn to end.
        if (turnManager.instance.turn == turnManager.turns.player1Respond)
        {
            responseDamaged = true;
            statusSystem.instance.loseHeart("player1");
            characterDanceAnimationInstance.stun("player1");
        }
        else if (turnManager.instance.turn == turnManager.turns.player2Respond)
        {
            responseDamaged = true;
            statusSystem.instance.loseHeart("player2");
            characterDanceAnimationInstance.stun("player2");
        }
    }

    private void CheckMissedBeats(float responseTime)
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
                if (responseTime > i * beatInterval + successRespondTimeRange)
                {
                    respondResults[i] = ResponseResult.Miss;
                    FailResponse();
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
        }
        else if (turn == turnManager.turns.player2Record)
        {
            ClearBeatsMap(player2BeatsMap);
            Array.Clear(recordAttempted, 0, recordAttempted.Length);
        }

    }

    public void StartResponding(turnManager.turns turn)
    {
        if (turn == turnManager.turns.player1Respond)
        {
            targetBeatsMap = player2BeatsMap;
            Array.Clear(respondResults, 0, respondResults.Length);
            responseDamaged = false;
        }
        else if (turn == turnManager.turns.player2Respond)
        {
            targetBeatsMap = player1BeatsMap;
            Array.Clear(respondResults, 0, respondResults.Length);
            responseDamaged = false;
        }

    }



    void ClearBeatsMap(bool[] playerBeatMap)
    {
        Array.Clear(playerBeatMap, 0, playerBeatMap.Length);
    }


    void ShowBeatsMap(bool[] playerBeatMap)
    {
        for (int i = 0; i < playerBeatMap.Length; i++)
        {
            beatImages[i].enabled = playerBeatMap[i];
        }
    }


}
