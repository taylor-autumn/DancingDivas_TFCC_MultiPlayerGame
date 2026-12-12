
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections;

public class PlayerReadyManager : MonoBehaviour
{
    public TMP_InputField fresaInput;
    public TMP_InputField lemonaInput;

    public Button fresaButton;
    public Button lemonaButton;

    public TMP_Text fresaReadyText;
    public TMP_Text lemonaReadyText;

    private bool fresaReady = false;
    private bool lemonaReady = false;
    private bool starting = false;

    void Start()
    {
        fresaButton.onClick.AddListener(ToggleFresa);
        lemonaButton.onClick.AddListener(ToggleLemona);

        fresaReadyText.text = "CLICK WHEN READY";
        lemonaReadyText.text = "CLICK WHEN READY";


    }

    //FOR FAI======================

    //playerNameInfo.instance.playeyr1Name=fresaInput.text;
    //playerNameInfo.instance.player2Name=limonaInput.text;

    //should NOT be able to start unless there is a name inputted, maybe put like an error sound in the ready function,
    //if they haven't inputted their name play error sound, if they have and then they press ready, play good sound

    //sound for when the game is officially starting, like a short success sound fx

    //HOW TO PLAY DIRECTIONS:
    //Player 1 LShift to dance
    //player 2 RShift to dance.

    //HOW TO PLAY
    //use pixelta font

    //on your turn, record a beat, then the next player has to repeat that beat and then record their own beat and so on
    //dont be off beat or miss a beat because it'll cost you a heart
    
    //dancing costs stamina, dont' run out of stamina before your opponent!

    //DANCE UNTIL YOU DIE

    public void ToggleFresa()
    {
        if (starting || string.IsNullOrWhiteSpace(fresaInput.text))
            return;

        fresaReady = !fresaReady;

        fresaReadyText.text = fresaReady ? "READY!" : "CLICK WHEN READY";
        fresaInput.interactable = !fresaReady;

        CheckReady();
    }

    public void ToggleLemona()
    {
        if (starting || string.IsNullOrWhiteSpace(lemonaInput.text))
            return;

        lemonaReady = !lemonaReady;

        lemonaReadyText.text = lemonaReady ? "READY!" : "CLICK WHEN READY";
        lemonaInput.interactable = !lemonaReady;

        //sound for when they click==========================

        CheckReady();
    }

    void CheckReady()
    {
        if (fresaReady && lemonaReady && !starting)
        {
            starting = true;

            PlayerPrefs.SetString("FresaName",
                fresaInput.text.Trim().ToUpperInvariant());

            PlayerPrefs.SetString("LemonaName",
                lemonaInput.text.Trim().ToUpperInvariant());

            PlayerPrefs.Save();

            StartCoroutine(StartGame());
        }
    }

    IEnumerator StartGame()
    {

        //maybe like a quick success sound to indicate that they did it

        yield return new WaitForSeconds(1f);

        SceneManager.LoadScene("3_game");
    }
}
