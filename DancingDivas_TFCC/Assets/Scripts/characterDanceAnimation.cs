using System.Collections;
using System.Collections.Generic;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.LowLevelPhysics2D.PhysicsLayers;

//HANDLES CHARACTER DANCE ANIMATION
public class characterDanceAnimation : MonoBehaviour
{
    [Header("Flash speed")]
    public float player1FlashTime;
    public float player2FlashTime;

    [Header("Player 1")]
    public Sprite player1IdleSprite;
    public Sprite player1StunSprite;
    public List<Sprite> player1DanceMoves;
    public Image player1Sprite;
    public bool player1InCoroutine = false;
    private Coroutine player1Coroutine;
    public Vector3 player1OriginalPosition;
    public Vector3 player1OriginalScale;
    public RectTransform play1RT;

    [Header("Player 2")]
    public Sprite player2IdleSprite;
    public Sprite player2StunSprite;
    public List<Sprite> player2DanceMoves;
    public Image player2Sprite;
    public bool player2InCoroutine = false;
    private Coroutine player2Coroutine;
    public Vector3 player2OriginalPosition;
    public Vector3 player2OriginalScale;
    public RectTransform play2RT;

    [Header("Bounce/Dance Stuff")]
    public float squashDuration = 0.1f;
    public float bounceDuration = 0.2f;
    public float returnDuration = 0.3f;
    public float widenAmount = 1.1f;
    public float shrinkAmount = 0.85f;
    public float bounceAmount = 30f;

    [Header("Idle Bounce Stuff")]
    public float idleDuration = 0.3f;
    public float idleWidenAmount = 0.8f;
    public float idleShrinkAmount = 0.7f;

    [Header("Stun Stuff")]
    public float stunDuration = 0.3f;
    public float stunWidenAmount = 0.8f;
    public float stunShrinkAmount = 0.7f;
    public float fallAmount = 30f;

    [Header("Heartbeat Stuff")]
    public Vector3 heartOriginalScale;
    public float heartShrinkAmount = 0.1f;

    private void Start()
    {
        //initialize not in coroutine
        player1InCoroutine = false;
        player2InCoroutine = false;

        //get the original scale and position for each of the players and the heart
        //player 1
        play1RT = player1Sprite.GetComponent<RectTransform>();
        player1OriginalPosition = play1RT.anchoredPosition;
        player1OriginalScale=play1RT.localScale;

        //player 2
        play2RT = player2Sprite.GetComponent<RectTransform>();
        player2OriginalPosition = play2RT.anchoredPosition;
        player2OriginalScale = play2RT.localScale;

        //heart stuff
        //just get the scale of the first one cause they all the same anyway
        GameObject firstHeart = statusSystem.instance.player1Hearts[0];
        heartOriginalScale = firstHeart.GetComponent<RectTransform>().localScale;
    }

    // Update is called once per frame
    void Update()
    {
        ////temp input for wherever the input is actually being called

        //if (Input.GetKeyDown(KeyCode.LeftShift))
        //{
        //    //player 1 going
        //    dance("player1");
        //}

        //if (Input.GetKeyDown(KeyCode.RightShift))
        //{
        //    //playerr 2 going
        //    dance("player2");
        //}

        //if (Input.GetKeyDown(KeyCode.LeftControl))
        //{
        //    //playerr 1 idle
        //    idle("player1"); //ideally this will be called ONCE every beat, this is just temporary
        //    beatAliveHearts(); //ideally this will be called ONCE every beat, this is just temporary
        //}

        //if (Input.GetKeyDown(KeyCode.RightControl))
        //{
        //    //player 2 idle
        //    idle("player2"); //ideally this will be called ONCE every beat, this is just temporary
        //}

        //if (Input.GetKeyDown(KeyCode.LeftAlt))
        //{
        //    //player 1 stun
        //    stun("player1");
        //}

        //if (Input.GetKeyDown(KeyCode.RightAlt))
        //{
        //    //player 2 stun
        //    stun("player2");
        //}

    }

    public void idle(string playerName)
    {
        //print("player " +  player + " is dancing now");
        if (playerName == "player1")
        {
            if (player1InCoroutine)
            {
                //stop if in it already
                resetPlayer("player1");
            }
            //print("player 1 idle");
            player1Coroutine = StartCoroutine(idleMotion("player1"));
            //set to idle sprite
            player1Sprite.sprite = player1IdleSprite;
        }
        else if (playerName == "player2")
        {
            if (player2InCoroutine)
            {
                //stop if in it already
                resetPlayer("player2");
            }
            //print("player 2 idle");
            player2Coroutine = StartCoroutine(idleMotion("player2"));
            //set to idle sprite;
            player2Sprite.sprite = player2IdleSprite;
        }
        else
        {
            Debug.LogError("Misinput in idle bounce function");
        }
    }
    public void dance(string playerName)
    {
        //print("player " +  player + " is dancing now");
        if (playerName == "player1")
        {
            if (player1InCoroutine)
            {
                //stop if in it already
                resetPlayer("player1");
            }
            //print("player 1 dancing");
            player1Coroutine = StartCoroutine(danceMotion("player1", player1Sprite));
            Sprite currentSprite = player1Sprite.sprite;
            Sprite newMove = getDanceMove(player1DanceMoves, currentSprite);
            player1Sprite.sprite = newMove;
        }
        else if (playerName == "player2")
        {
            if (player2InCoroutine)
            {
                //stop if in it already
                resetPlayer("player2");
            }
            //print("player 2 dancing");
            player2Coroutine = StartCoroutine(danceMotion("player2", player2Sprite));
            Sprite currentSprite = player2Sprite.sprite;
            Sprite newMove = getDanceMove(player2DanceMoves, currentSprite);
            player2Sprite.sprite = newMove;
        }
        else
        {
            Debug.LogError("Misinput in dance function");
        }
    }

    public void stun(string playerName)
    {
        //print("player " +  player + " is dancing now");
        if (playerName == "player1")
        {
            if (player1InCoroutine)
            {
                //stop if in it already
                resetPlayer("player1");
            }
            //print("STUN player 1");
            player1Coroutine = StartCoroutine(stunMotion("player1"));
            //set to idle sprite
            player1Sprite.sprite = player1StunSprite;

            //flash the girl
            StartCoroutine(statusSystem.instance.flashMaterial(statusSystem.instance.player1ShaderMaterial, player1Sprite, player1FlashTime));

            //CHAR PLAY STUN FRESA SOUND=================================================
        }
        else if (playerName == "player2")
        {
            if (player2InCoroutine)
            {
                //stop if in it already
                resetPlayer("player2");
            }
            //print("STUN player 2");
            player2Coroutine = StartCoroutine(stunMotion("player2"));
            //set to idle sprite;
            player2Sprite.sprite = player2StunSprite;

            //flash the girl
            StartCoroutine(statusSystem.instance.flashMaterial(statusSystem.instance.player2ShaderMaterial, player2Sprite, player2FlashTime));

            //CHAR PLAY STUN LIMONA SOUND=================================================
        }
        else
        {
            Debug.LogError("Misinput in stun function");
        }
    }

    public void beatAliveHearts()
    {
        //beat alive player 1 hearts
        foreach (GameObject heart in statusSystem.instance.player1Hearts)
        {
            StartCoroutine(beatHeartMotion(heart));
        }

        //beat alive player 2 hearts
        foreach (GameObject heart in statusSystem.instance.player2Hearts)
        {
            StartCoroutine(beatHeartMotion(heart));
        }
    }

    IEnumerator idleMotion(string playerName)
    {
        RectTransform playerTransform = null;
        Vector3 originalPosition = Vector3.zero;
        Vector3 originalScale = Vector3.zero;

        if (playerName == "player1")
        {
            player1InCoroutine = true;
            playerTransform = play1RT;
            originalPosition = player1OriginalPosition;
            originalScale = player1OriginalScale;
        }
        else if (playerName == "player2")
        {
            player2InCoroutine = true;
            playerTransform = play2RT;
            originalPosition = player2OriginalPosition;
            originalScale = player2OriginalScale;
        }
        else
        {
            Debug.LogError("misinput in idle bounce coroutine");
            yield return null;
        }

        Vector3 squashScale = new Vector3(originalScale.x * idleWidenAmount,
        originalScale.y * shrinkAmount, originalScale.z);

        //initialize timer
        float timer = 0f;
        //shrink down
        while (timer < idleDuration)
        {
            timer += Time.deltaTime;
            playerTransform.localScale = Vector3.Lerp(originalScale, squashScale, timer / squashDuration);
            yield return null;
        }

        //or lerp back up, smoother
        Vector3 bouncePosition = new Vector3(originalPosition.x, originalPosition.y + bounceAmount, originalPosition.z);

        //reset timer
        timer = 0f;
        //now we return back to og position
        while (timer < idleDuration)
        {
            timer += Time.deltaTime;
            playerTransform.anchoredPosition = Vector3.Lerp(bouncePosition, originalPosition, timer / idleDuration);
            playerTransform.localScale = Vector3.Lerp(squashScale, originalScale, timer / idleDuration);
            yield return null;
        }

        //no longer in bool
        if (playerName == "player1")
        {
            player1InCoroutine = false;
            player1Coroutine = null;
        }
        else
        {
            player2InCoroutine = false;
            player2Coroutine = null;
        }

    }

    IEnumerator beatHeartMotion(GameObject heart)
    {
        //print("beating hearts");

        //get the heart status script to check if it is alive or not
        heartStatus heartStatus = heart.GetComponent<heartStatus>();

        if (heartStatus == null)
        {
            Debug.LogError(heart.name + "does not have a heart status it is null");
            yield return null;
        }

        if (heartStatus.alive)
        {
            RectTransform heartTransform = heart.GetComponent<RectTransform>();
            Vector3 originalHeartScale = heartOriginalScale;

            Vector3 squashScale = originalHeartScale * heartShrinkAmount;

            //initialize timer
            float timer = 0f;

            //shrink down
            while (timer < idleDuration)
            {
                timer += Time.deltaTime;
                heartTransform.localScale = Vector3.Lerp(originalHeartScale, squashScale, timer / idleDuration);
                yield return null;
            }

            //reset timer
            timer = 0f;
            //now we return back to og position
            while (timer < idleDuration)
            {
                timer += Time.deltaTime;
                heartTransform.localScale = Vector3.Lerp(squashScale, originalHeartScale, timer / idleDuration);
                yield return null;
            }

            //making sure it ends/snaps at the original heart scale
            heartTransform.localScale = originalHeartScale;
        }
        else
        {
            Debug.LogWarning(heart.name + " is dead, so it shall not beat today");
            yield return null;
        }

    }

    IEnumerator danceMotion(string playerName, Image player)
    {
        RectTransform playerTransform = null;
        Vector3 originalPosition = Vector3.zero;
        Vector3 originalScale = Vector3.zero;

        if (playerName == "player1")
        {
            player1InCoroutine = true;
            playerTransform = play1RT;
            originalPosition = player1OriginalPosition;
            originalScale = player1OriginalScale;
            
        }
        else if (playerName == "player2")
        {
            player2InCoroutine = true;
            playerTransform = play2RT;
            originalPosition = player2OriginalPosition;
            originalScale = player2OriginalScale;
        }
        else
        {
            Debug.LogError("Misinput in dance motion coroutine");
            yield return null;
        }

        Vector3 squashScale = new Vector3(originalScale.x * widenAmount,
        originalScale.y * shrinkAmount, originalScale.z);

        //initialize timer
        float timer = 0f;
        //shrink down
        while (timer < squashDuration)
        {
            timer += Time.deltaTime;
            playerTransform.localScale = Vector3.Lerp(originalScale, squashScale, timer/squashDuration);
            yield return null;
        }

        //or lerp back up, smoother
        Vector3 bouncePosition = new Vector3(originalPosition.x, originalPosition.y + bounceAmount, originalPosition.z);

        //reset timer
        timer = 0f;
        //now we bounce up
        while (timer < bounceDuration)
        {
            timer += Time.deltaTime;
            playerTransform.anchoredPosition = Vector3.Lerp(originalPosition, bouncePosition, timer / bounceDuration);
            yield return null;
        }

        //reset timer
        timer = 0f;
        //now we return back to og position
        while (timer < returnDuration)
        {
            timer += Time.deltaTime;
            playerTransform.anchoredPosition = Vector3.Lerp(bouncePosition, originalPosition, timer / returnDuration);
            playerTransform.localScale = Vector3.Lerp(squashScale, originalScale, timer / returnDuration);
            yield return null;
        }

        //no longer in bool
        if (playerName == "player1")
        {
            player1InCoroutine = false;
            player1Coroutine = null;
        }
        else
        {
            player2InCoroutine = false;
            player2Coroutine = null;
        }

    }

    IEnumerator stunMotion(string playerName)
    {
        RectTransform playerTransform = null;
        Vector3 originalPosition = Vector3.zero;
        Vector3 originalScale = Vector3.zero;
        float direction; //the direction the player will fall/be stunned towards

        if (playerName == "player1")
        {
            player1InCoroutine = true;
            playerTransform = play1RT;
            originalPosition = player1OriginalPosition;
            originalScale = player1OriginalScale;
            direction = -1;
        }
        else if (playerName == "player2")
        {
            player2InCoroutine = true;
            playerTransform = play2RT;
            originalPosition = player2OriginalPosition;
            originalScale = player2OriginalScale;
            direction = 1;
        }
        else
        {
            Debug.LogError("misinput in idle bounce coroutine");
            direction = 0; //just assigning direction cause it makes me do it for all cases
            yield return null;
        }

        Vector3 squashScale = new Vector3(originalScale.x * idleWidenAmount,
        originalScale.y * shrinkAmount, originalScale.z);

        //initialize timer
        float timer = 0f;
        //shrink down
        while (timer < idleDuration)
        {
            timer += Time.deltaTime;
            playerTransform.localScale = Vector3.Lerp(originalScale, squashScale, timer / squashDuration);
            yield return null;
        }

        //decide fall amount direction
        fallAmount *= direction;

        //or lerp back up, smoother
        Vector3 fallPosition = new Vector3(originalPosition.x + fallAmount, originalPosition.y, originalPosition.z);

        //reset timer
        timer = 0f;
        //now we return back to og position
        while (timer < returnDuration)
        {
            timer += Time.deltaTime;
            playerTransform.anchoredPosition = Vector3.Lerp(fallPosition, originalPosition, timer / returnDuration);
            playerTransform.localScale = Vector3.Lerp(squashScale, originalScale, timer / returnDuration);
            yield return null;
        }

        //no longer in bool
        if (playerName == "player1")
        {
            player1InCoroutine = false;
            player1Coroutine = null;
        }
        else
        {
            player2InCoroutine = false;
            player2Coroutine = null;
        }
    }
    void resetPlayer(string playerName)
    {
        if (playerName == "player1")
        {
            if (player1Coroutine != null)
            {
                StopCoroutine(player1Coroutine);
                player1Coroutine = null;
            }
            player1InCoroutine = false;
            play1RT.anchoredPosition = player1OriginalPosition;
            play1RT.localScale = player1OriginalScale;
        }
        else if (playerName == "player2")
        {
            if (player2Coroutine != null)
            {
                StopCoroutine(player2Coroutine);
                player2Coroutine = null;
            }
            player2InCoroutine = false;
            play2RT.anchoredPosition = player2OriginalPosition;
            play2RT.localScale = player2OriginalScale;
        }
        else
        {
            Debug.LogError("misinput in reset player function");
        }
    }
    public Sprite getDanceMove(List<Sprite> danceOptions, Sprite currentSprite)
    {
        Sprite newMove = null;

        //return if list is empty
        if (danceOptions == null)
        {
            Debug.LogWarning("Returning cause dance options is empty");
            return null;
        }

        while (newMove == null || newMove == currentSprite)
        {
            int randDanceOption = Random.Range(0, danceOptions.Count);
            newMove = danceOptions[randDanceOption];
        }
        return newMove;

    }
}
