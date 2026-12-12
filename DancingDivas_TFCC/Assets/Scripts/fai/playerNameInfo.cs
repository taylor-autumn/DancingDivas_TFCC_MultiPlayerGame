using UnityEngine;

public class playerNameInfo : MonoBehaviour
{
    public static playerNameInfo instance;

    [Header("Player names")]
    public string player1Name;
    public string player2Name;

    [Header("Win stuff")]
    public string winReason;

    private void Awake()
    {
        DontDestroyOnLoad(gameObject); //carry through scenes

        if (instance != null)
        {
            Destroy(this);
            Debug.LogError("More than one player name info, destroying it");
            return;
        }

        instance = this;
    }
}
