using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class endManager : MonoBehaviour
{
    public TMP_Text winText;
    public TMP_Text reason1Text;
    public TMP_Text reason2Text;

    private void Start()
    {
        string currentSceneName = SceneManager.GetActiveScene().name;

        if (currentSceneName == "04_player1Win")
        {
            setEndText("player1");
        }
        else if (currentSceneName == "05_player2Win")
        {
            setEndText("player2");
        }
        else
        {
            Debug.LogError("Some error in the scene name thing in the endManager script");
        }
    }
    public void LoadScene(string sceneName)
    {
        SceneManager.LoadScene(sceneName);
    }
    public void setEndText(string whichPlayer)
    {
        if (whichPlayer == "player1")
        {
            winText.text = playerNameInfo.instance.player1Name + " wins!";
            reason2Text.text = "Better luck next time " + playerNameInfo.instance.player2Name;
        }
        else if (whichPlayer == "player2")
        {
            winText.text = playerNameInfo.instance.player2Name + " wins!";
            reason2Text.text = "Better luck next time " + playerNameInfo.instance.player1Name;
        }
        else
        {
            Debug.LogError("Misinput in setEndText");
        }
        reason1Text.text = playerNameInfo.instance.winReason;
    }
}