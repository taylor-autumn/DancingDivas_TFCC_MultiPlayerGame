using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// 메인 게임 씬(3_game) 전용 비트 조명 연출. 씬이 열리면 자동으로 만들어짐.
///  - 비트마다 화면이 번쩍 (블룸/밝기/색수차는 ScreenFilter 가 beatPulse 값을 보고 처리)
///  - 배경을 흐리게 깔아서 캐릭터가 앞으로 튀어나와 보이게 하고, 비트 순간엔 살짝 또렷해짐
///  - 지금 차례인 캐릭터 쪽으로 시선이 가도록: 차례가 아닌 캐릭터는 어둡게, 비네트 중심은 차례인 쪽으로
/// 비트 신호는 rhythmSystem 이 GameBeatLights.OnBeat() 를 불러서 알려줌.
public class GameBeatLights : MonoBehaviour
{
    const string GameSceneName = "3_game";

    [Header("비트 반응")]
    [Tooltip("번쩍임이 사라지는 속도 (클수록 빨리 사라짐)")]
    public float pulseFade = 7f;

    [Header("배경 흐림")]
    [Range(0f, 1f)] public float backgroundBlur = 0.45f;
    [Tooltip("비트 순간 배경이 얼마나 또렷해지는지")]
    [Range(0f, 1f)] public float blurBeatDrop = 0.2f;

    [Header("캐릭터 포커스")]
    [Tooltip("차례가 아닌 캐릭터에 입히는 색 (어둡고 보랏빛)")]
    public Color unfocusedColor = new Color(0.55f, 0.5f, 0.72f);
    [Tooltip("포커스가 옮겨가는 속도")]
    public float focusSpeed = 6f;

    static GameBeatLights instance;

    float pulse;
    float focus;
    Image player1;
    Image player2;
    RawImage blurImage;
    RenderTexture blurTexture;

    // rhythmSystem 이 박자마다 부름
    public static void OnBeat()
    {
        if (instance != null) instance.pulse = 1f;
    }

    // 첫 씬이 열린 직후 한 번 자동 실행됨: 게임 씬이 열릴 때마다 이 연출을 붙이도록 예약
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded += (scene, mode) => CreateIfGameScene(scene);
        CreateIfGameScene(SceneManager.GetActiveScene());
    }

    static void CreateIfGameScene(Scene scene)
    {
        if (scene.name != GameSceneName || instance != null) return;
        instance = new GameObject("GameBeatLights").AddComponent<GameBeatLights>();
    }

    void Start()
    {
        characterDanceAnimation dance = FindFirstObjectByType<characterDanceAnimation>();
        if (dance != null)
        {
            player1 = dance.player1Sprite;
            player2 = dance.player2Sprite;
        }

        GameObject background = GameObject.Find("BackGround");
        if (background != null) CreateBlur(background.GetComponent<Image>());

        SeparateStageFromUI(background);
    }

    // 화면 필터(블룸, 비네트 등)는 무대(배경/스포트라이트/캐릭터)에만 걸리고,
    // 비트바/하트/글자 같은 UI 는 필터 없이 또렷하게 보이도록 캔버스를 둘로 나눔.
    void SeparateStageFromUI(GameObject background)
    {
        if (player1 == null || player2 == null) return;

        Canvas uiCanvas = player1.canvas.rootCanvas;
        CanvasScaler uiScaler = uiCanvas.GetComponent<CanvasScaler>();

        // 무대 전용 캔버스: 원래 캔버스와 똑같은 설정으로 만들어서 위치/크기가 그대로 유지됨
        GameObject stage = new GameObject("StageCanvas");
        stage.layer = uiCanvas.gameObject.layer;
        Canvas stageCanvas = stage.AddComponent<Canvas>();
        stageCanvas.renderMode = RenderMode.ScreenSpaceCamera;
        stageCanvas.worldCamera = uiCanvas.worldCamera != null ? uiCanvas.worldCamera : Camera.main;
        stageCanvas.planeDistance = uiCanvas.planeDistance;
        stageCanvas.sortingOrder = uiCanvas.sortingOrder;

        if (uiScaler != null)
        {
            CanvasScaler stageScaler = stage.AddComponent<CanvasScaler>();
            stageScaler.uiScaleMode = uiScaler.uiScaleMode;
            stageScaler.referenceResolution = uiScaler.referenceResolution;
            stageScaler.screenMatchMode = uiScaler.screenMatchMode;
            stageScaler.matchWidthOrHeight = uiScaler.matchWidthOrHeight;
            stageScaler.referencePixelsPerUnit = uiScaler.referencePixelsPerUnit;
        }

        // 무대에 속하는 것들만 옮김 (뒤에서 앞 순서: 배경 -> 스포트라이트 -> 캐릭터)
        if (background != null) background.transform.SetParent(stage.transform, false);
        GameObject spotlights = GameObject.Find("spotlights");
        if (spotlights != null) spotlights.transform.SetParent(stage.transform, false);
        player1.transform.SetParent(stage.transform, false);
        player2.transform.SetParent(stage.transform, false);

        // 남은 UI 캔버스는 카메라를 거치지 않고 화면 맨 위에 바로 그려서 필터가 안 걸리게 함
        uiCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
    }

    void Update()
    {
        // 번쩍임은 비트 순간 1 이 됐다가 점점 0 으로
        pulse *= Mathf.Exp(-pulseFade * Time.deltaTime);

        // 지금 누구 차례인지: 왼쪽(player1) = -1, 오른쪽(player2) = +1, 그 외 = 0
        float target = 0f;
        if (turnManager.instance != null)
        {
            turnManager.turns turn = turnManager.instance.turn;
            if (turn == turnManager.turns.player1Record || turn == turnManager.turns.player1Respond) target = -1f;
            if (turn == turnManager.turns.player2Record || turn == turnManager.turns.player2Respond) target = 1f;
        }
        focus = Mathf.Lerp(focus, target, 1f - Mathf.Exp(-focusSpeed * Time.deltaTime));

        ScreenFilter.beatPulse = pulse;
        ScreenFilter.focus = focus;

        // 차례가 아닌 캐릭터는 어둡게
        if (player1 != null) player1.color = Color.Lerp(Color.white, unfocusedColor, Mathf.Clamp01(focus));
        if (player2 != null) player2.color = Color.Lerp(Color.white, unfocusedColor, Mathf.Clamp01(-focus));

        // 흐린 배경을 원래 배경 위에 겹쳐두고, 투명도로 흐림 정도를 조절
        if (blurImage != null)
        {
            blurImage.color = new Color(1f, 1f, 1f, Mathf.Clamp01(backgroundBlur - pulse * blurBeatDrop));
        }
    }

    void OnDestroy()
    {
        // 다른 씬에서는 비트 반응이 남지 않게 초기화
        ScreenFilter.beatPulse = 0f;
        ScreenFilter.focus = 0f;
        if (blurTexture != null) blurTexture.Release();
        if (instance == this) instance = null;
    }

    // 배경 그림을 아주 작게 줄였다가 다시 키워서 흐린 버전을 만들고, 배경 바로 위에 겹쳐 둠
    void CreateBlur(Image background)
    {
        if (background == null || background.sprite == null) return;

        Sprite sprite = background.sprite;
        Texture source = sprite.texture;
        Rect rect = sprite.rect;
        Vector2 scale = new Vector2(rect.width / source.width, rect.height / source.height);
        Vector2 offset = new Vector2(rect.x / source.width, rect.y / source.height);

        int width = Mathf.Max(16, (int)rect.width / 2);
        int height = Mathf.Max(16, (int)rect.height / 2);

        // 절반 크기로 여러 번 줄이면서 뭉갬
        RenderTexture current = RenderTexture.GetTemporary(width, height, 0);
        current.filterMode = FilterMode.Bilinear;
        Graphics.Blit(source, current, scale, offset);
        for (int i = 0; i < 2; i++)
        {
            width = Mathf.Max(8, width / 2);
            height = Mathf.Max(8, height / 2);
            RenderTexture smaller = RenderTexture.GetTemporary(width, height, 0);
            smaller.filterMode = FilterMode.Bilinear;
            Graphics.Blit(current, smaller);
            RenderTexture.ReleaseTemporary(current);
            current = smaller;
        }

        // 조금 키워서 저장 (화면에 늘려 그릴 때 부드럽게 퍼짐)
        blurTexture = new RenderTexture(width * 4, height * 4, 0);
        blurTexture.filterMode = FilterMode.Bilinear;
        Graphics.Blit(current, blurTexture);
        RenderTexture.ReleaseTemporary(current);

        GameObject go = new GameObject("BackgroundBlur");
        go.transform.SetParent(background.transform, false);
        blurImage = go.AddComponent<RawImage>();
        blurImage.texture = blurTexture;
        blurImage.raycastTarget = false;

        // 배경과 똑같은 크기로 꽉 채움
        RectTransform rt = blurImage.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
