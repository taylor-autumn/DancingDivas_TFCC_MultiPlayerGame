using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// 오프닝(메뉴) 씬 연출 담당.
///  1. 씬 시작 시 검은 화면에서 밝아지는 페이드인
///  2. 버튼 호버 / 클릭 효과음   (실제 처리는 MenuButtonFx)
///  3. 마우스를 따라 배경이 살짝 움직이는 효과
///  4. 버튼 호버 시 밝아지는 색   (실제 처리는 MenuButtonFx)
///  5. 크레딧 창 팝업 애니메이션  (실제 처리는 PopInOnEnable)
///  6. START 누르면 픽셀 블록 전환  (실제 처리는 PixelTransition)
/// 씬의 "OpeningEffects" 오브젝트 인스펙터에서 값을 조절하면 됨.
public class OpeningEffects : MonoBehaviour
{
    [Header("1. Fade In")]
    [Tooltip("페이드인에 걸리는 시간(초)")]
    public float fadeDuration = 1.2f;
    public Color fadeColor = Color.black;

    [Header("2. Button Sounds")]
    public AudioClip hoverSound;
    public AudioClip clickSound;
    [Range(0f, 1f)] public float soundVolume = 0.8f;

    [Header("3. Background Parallax")]
    public RectTransform background;
    [Tooltip("마우스가 화면 끝에 있을 때 배경이 움직이는 최대 거리 (캔버스 단위)")]
    public Vector2 maxOffset = new Vector2(40f, 25f);
    [Tooltip("움직여도 가장자리가 안 보이도록 배경을 살짝 키우는 배율")]
    public float backgroundZoom = 1.08f;
    [Tooltip("클수록 마우스를 빨리 따라옴")]
    public float followSpeed = 4f;

    [Header("4. Button Hover Brightness")]
    public Button[] buttons;
    [Tooltip("평소 버튼 밝기 (호버하면 1 = 원래 색으로 밝아짐)")]
    [Range(0f, 1f)] public float normalBrightness = 0.8f;
    [Range(0f, 1f)] public float pressedBrightness = 0.65f;

    [Header("5. Credits Pop-up")]
    public GameObject creditsPanel;
    public float popDuration = 0.35f;
    [Tooltip("최종 크기보다 얼마나 더 커졌다가 돌아오는지 (0.12 = 12%)")]
    public float popOvershoot = 0.12f;

    private Vector2 backgroundBasePos;

    void Awake()
    {
        if (background != null)
        {
            backgroundBasePos = background.anchoredPosition;
            background.localScale *= backgroundZoom;
        }

        foreach (Button button in buttons)
        {
            if (button == null) continue;
            MenuButtonFx fx = button.gameObject.AddComponent<MenuButtonFx>();
            fx.Setup(hoverSound, clickSound, soundVolume, normalBrightness, pressedBrightness);
        }

        if (creditsPanel != null)
        {
            PopInOnEnable pop = creditsPanel.AddComponent<PopInOnEnable>();
            pop.duration = popDuration;
            pop.overshoot = popOvershoot;
        }
    }

    void Start()
    {
        StartCoroutine(FadeIn());
    }

    /// START 버튼의 OnClick 에 연결됨: 픽셀 블록 전환 효과와 함께 씬 이동
    public void LoadSceneWithTransition(string sceneName)
    {
        PixelTransition.LoadScene(sceneName);
    }

    void Update()
    {
        if (background == null || Mouse.current == null) return;

        // 마우스 위치를 화면 중앙 기준 -1 ~ 1 로 바꿈
        Vector2 mouse = Mouse.current.position.ReadValue();
        float x = Mathf.Clamp(mouse.x / Screen.width * 2f - 1f, -1f, 1f);
        float y = Mathf.Clamp(mouse.y / Screen.height * 2f - 1f, -1f, 1f);

        // 배경은 마우스 반대 방향으로 살짝 밀림
        Vector2 target = backgroundBasePos - new Vector2(x * maxOffset.x, y * maxOffset.y);
        float t = 1f - Mathf.Exp(-followSpeed * Time.unscaledDeltaTime);
        background.anchoredPosition = Vector2.Lerp(background.anchoredPosition, target, t);
    }

    IEnumerator FadeIn()
    {
        // 화면 전체를 덮는 검은 이미지를 맨 위에 만들고 점점 투명하게
        GameObject overlay = new GameObject("FadeOverlay");
        Canvas canvas = overlay.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        Image image = overlay.AddComponent<Image>();
        image.color = fadeColor;
        image.raycastTarget = false;

        float time = 0f;
        while (time < fadeDuration)
        {
            // 씬 로딩 직후 첫 프레임이 길어도 페이드가 건너뛰지 않게 제한
            time += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            Color c = fadeColor;
            c.a = 1f - Mathf.SmoothStep(0f, 1f, time / fadeDuration);
            image.color = c;
            yield return null;
        }

        Destroy(overlay);
    }
}
