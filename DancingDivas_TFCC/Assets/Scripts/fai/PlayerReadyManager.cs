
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

        fresaReadyText.text = "NOT READY";
        lemonaReadyText.text = "NOT READY";
    }

    public void ToggleFresa()
    {
        if (starting || string.IsNullOrWhiteSpace(fresaInput.text))
            return;

        fresaReady = !fresaReady;

        fresaReadyText.text = fresaReady ? "READY!" : "NOT READY";
        fresaInput.interactable = !fresaReady;

        CheckReady();
    }

    public void ToggleLemona()
    {
        if (starting || string.IsNullOrWhiteSpace(lemonaInput.text))
            return;

        lemonaReady = !lemonaReady;

        lemonaReadyText.text = lemonaReady ? "READY!" : "NOT READY";
        lemonaInput.interactable = !lemonaReady;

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
        yield return new WaitForSeconds(1f);

        SceneManager.LoadScene("3_game");
    }
}
