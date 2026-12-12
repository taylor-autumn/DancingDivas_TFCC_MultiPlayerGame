using System.Collections;
using TMPro;
using UnityEngine;

//HANDLES THE SEQUENCE OF TURNS
public class turnManager : MonoBehaviour
{

    

    public static turnManager instance;
    [SerializeField] private rhythmSystem rhythmSystemInstance;

    [Header("Spotlight Stuff")]
    public GameObject player1Spotlight;
    public GameObject player2Spotlight;

    [Header("Text Stuff")]
    public TMP_Text turnText;
    public Color player1RecordColor;
    public Color player1RespondColor;
    public Color player2RecordColor;
    public Color player2RespondColor;
    public Color defaultColor;
    public Color errorColor;

    public enum turns
    {
        waiting,
        player1Respond,
        player1Record,
        player2Respond,
        player2Record,
        end
    }
    [Header("Current Turn")]
    public turns turn;

    private void Awake()
    {
        //singleton reference
        if (instance != null)
        {
            Debug.LogError("More than one instance of turnManager found!");
            Destroy(this);
            return;
        }

        instance = this;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        // RhythmSystem owns the DSP preparation interval before the first turn.
        turn = turns.waiting;

        StartCurrentTurn();

        setInstructionText("waiting");

        
    }

    // Update is called once per frame
    void Update()
    {

    }

    public void NextTurn()
    {
        switch (turn)
        {
            case turns.waiting:
                turn = turns.player1Record;
                StartCurrentTurn();
                break;

            case turns.player1Record:
                turn = turns.player2Respond;
                StartCurrentTurn();
                break;
            case turns.player1Respond:
                turn = turns.player1Record;
                StartCurrentTurn();
                break;
            case turns.player2Record:
                turn = turns.player1Respond;
                StartCurrentTurn();
                break;
            case turns.player2Respond:
                turn = turns.player2Record;
                StartCurrentTurn();
                break;
        }
    }

    void StartCurrentTurn()
    {
        //manage turn
        switch (turn)
        {
            case turns.player1Record:
                rhythmSystemInstance.StartRecording(turn);
                activateSpotlight("player1");
                setInstructionText("player1Record");
                break;
            case turns.player1Respond:
                rhythmSystemInstance.StartResponding(turn);
                activateSpotlight("player1");
                setInstructionText("player1Respond");
                break;
            case turns.player2Record:
                rhythmSystemInstance.StartRecording(turn);
                activateSpotlight("player2");
                setInstructionText("player2Record");
                break;
            case turns.player2Respond:
                rhythmSystemInstance.StartResponding(turn);
                activateSpotlight("player2");
                setInstructionText("player2Respond");
                break;
        }
    }

    public void activateSpotlight(string playerTurn)
    {
        if (playerTurn == "player1")
        {
            if (player2Spotlight.activeSelf) player2Spotlight.SetActive(false);
            StartCoroutine(flashSpotlight(player1Spotlight));
        }
        else if (playerTurn == "player2")
        {
            if (player1Spotlight.activeSelf) player1Spotlight.SetActive(false);
            StartCoroutine(flashSpotlight(player2Spotlight));
        }
        else
        {
            Debug.LogError("Misinput in activateSpotlight function");
        }
    }

    public IEnumerator flashSpotlight(GameObject spotlightToFlash)
    {
        spotlightToFlash.SetActive(false);
        yield return new WaitForSeconds(0.1f);
        spotlightToFlash.SetActive(true);
    }

    public void setInstructionText(string when)
    {
        Animator textAnim = turnText.GetComponent<Animator>();
        textAnim.SetTrigger("bounce");

        switch (when)
        {
            case "waiting":
                turnText.text = "Get ready " + playerNameInfo.instance.player1Name + "...";
                turnText.color = defaultColor;
                break;
            case "player1Record":
                turnText.text = playerNameInfo.instance.player1Name + ", record a beat!";
                turnText.color = player1RecordColor;
                break;
            case "player1Respond":
                turnText.text = playerNameInfo.instance.player1Name + ", repeat the beat!";
                turnText.color = player1RespondColor;
                break;
            case "player2Record":
                turnText.text = playerNameInfo.instance.player2Name + ", record a beat!";
                turnText.color = player2RecordColor;
                break;
            case "player2Respond":
                turnText.text = playerNameInfo.instance.player2Name + ", repeat the beat!";
                turnText.color = player2RespondColor;
                break;
            case "error":
                turnText.text = "Offbeat! Stamina wasted.";
                turnText.color = errorColor;
                break;
            case "miss":
                turnText.text = "Ouch!!";
                turnText.color = errorColor;
                break;
            default: 
                Debug.LogError("Something wrong in the set insutrction text function");
                break;
        }
    }

}
