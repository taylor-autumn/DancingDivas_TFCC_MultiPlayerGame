using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;

//HANDLES WIN LOSE AND GO TO THE NEXT SC STUFF 

public class gameManager : MonoBehaviour
{
    [Header("Player name texts")]
    public TMP_Text player1NameText;
    public TMP_Text player2NameText;

    [Header("Result UI")]
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private TMP_Text resultText;
    [SerializeField] private string menuSceneName = "1_menu";

    private bool resultShown;
    [SerializeField] private string winner;
    [SerializeField] private string endReason;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        resultShown = false;
        winner = "";
        endReason = "";

        if (resultText != null)
        {
            resultText.text = "";
        }
        if (resultPanel != null)
        {
            resultPanel.SetActive(false);
        }

        //set player names
        if (playerNameInfo.instance == null) Debug.LogError("playerNameInfo is null");
        player1NameText.text = playerNameInfo.instance.player1Name;
        player2NameText.text = playerNameInfo.instance.player2Name;
    }

    // Update is called once per frame
    void Update()
    {
        if (resultShown || turnManager.instance == null || statusSystem.instance == null)
        {
            return;
        }

        // Observe the existing end state; statusSystem remains responsible for resource loss.
        if (turnManager.instance.turn == turnManager.turns.end)
        {
            ShowResult();
        }
    }

    private void ShowResult()
    {
        // Capture the result once so later frames cannot overwrite it or reopen the panel.
        resultShown = true;
        winner = "";
        turnManager.instance.turnText.text = "";
        endReason = "Winner unavailable: the end state does not identify a single valid loss.";

        if (statusSystem.instance.player1Dead && !statusSystem.instance.player2Dead &&
            statusSystem.instance.player2Lives > 0 && statusSystem.instance.player2Stamina > 0)
        {
            if (statusSystem.instance.player1Lives <= 0 && statusSystem.instance.player1Stamina > 0)
            {
                winner = playerNameInfo.instance.player2Name;
                endReason = playerNameInfo.instance.player1Name + " ran out of lives.";
            }
            else if (statusSystem.instance.player1Stamina <= 0 && statusSystem.instance.player1Lives > 0)
            {
                winner = playerNameInfo.instance.player2Name;
                endReason = playerNameInfo.instance.player1Name + " ran out of stamina.";
            }
        }
        else if (statusSystem.instance.player2Dead && !statusSystem.instance.player1Dead &&
                 statusSystem.instance.player1Lives > 0 && statusSystem.instance.player1Stamina > 0)
        {
            if (statusSystem.instance.player2Lives <= 0 && statusSystem.instance.player2Stamina > 0)
            {
                winner = playerNameInfo.instance.player1Name;
                endReason = playerNameInfo.instance.player2Name + " ran out of lives.";
            }
            else if (statusSystem.instance.player2Stamina <= 0 && statusSystem.instance.player2Lives > 0)
            {
                winner = playerNameInfo.instance.player1Name;
                endReason = playerNameInfo.instance.player2Name + " ran out of stamina.";
            }
        }

        if (resultText != null)
        {
            if (winner != "")
            {
                resultText.text = winner + " Wins!\n" + endReason;
            }
            else
            {
                resultText.text = "Game Over\n" + endReason;
            }
        }

        // Do not pause time or disable the animation object; the final stun may finish.
        if (resultPanel != null)
        {
            resultPanel.SetActive(true);
        }
    }

    public void RestartGame()
    {
        // Reload saved scene defaults instead of resetting other team members' systems.
        SceneManager.LoadScene(SceneManager.GetActiveScene().path);
    }

    public void ReturnToMenu()
    {
        SceneManager.LoadScene(menuSceneName);
    }

}
