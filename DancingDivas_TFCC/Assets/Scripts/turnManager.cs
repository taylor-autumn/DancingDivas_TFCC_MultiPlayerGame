using UnityEngine;

//HANDLES THE SEQUENCE OF TURNS
public class turnManager : MonoBehaviour
{
    public static turnManager instance;
    [SerializeField] private rhythmSystem rhythmSystemInstance;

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
        switch (turn)
        {
            case turns.player1Record:
                //put on player 1 spotlight
                rhythmSystemInstance.StartRecording(turn);
                break;
            case turns.player1Respond:
                //put on player 1 spotlight
                rhythmSystemInstance.StartResponding(turn);
                break;
            case turns.player2Record:
                //put on player 2 spotlight
                rhythmSystemInstance.StartRecording(turn);
                break;
            case turns.player2Respond:
                //put on player 1 spotlight
                rhythmSystemInstance.StartResponding(turn);
                break;
        }
    }


}
