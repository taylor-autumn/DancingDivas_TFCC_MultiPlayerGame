using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// 결과 씬(승리 화면)이 시작될 때의 연출.
///  1. 배경 그림을 크게 확대한 채 캐릭터 얼굴 쪽으로 "쉭" 지나가서 얼굴 클로즈업
///  2. 화면이 점점 세게 흔들림
///  3. 하얗게 번쩍
///  4. 전체 그림 + 결과 UI 가 살짝 큰 상태에서 "딱" 하고 제자리에 꽂힘
/// 결과 씬의 Background 오브젝트에 붙어 있고, 인스펙터에서 값을 조절하면 됨.
public class ResultIntro : MonoBehaviour
{
    [Header("연결")]
    public RectTransform background;
    [Tooltip("결과 글자/버튼 묶음. 연출 동안 숨겨뒀다가 마지막에 나타남")]
    public RectTransform uiRoot;

    [Header("1. 얼굴 클로즈업")]
    [Tooltip("그림에서 얼굴 중심 위치 (0~1, 왼쪽 아래가 0,0 / 오른쪽 위가 1,1)")]
    public Vector2 faceCenter = new Vector2(0.8f, 0.56f);
    [Tooltip("카메라가 출발하는 위치. 여기서 얼굴까지 쉭 지나감")]
    public Vector2 sweepFrom = new Vector2(0.4f, 0.5f);
    [Tooltip("얼굴 클로즈업 확대 배율")]
    public float faceZoom = 2.3f;
    [Tooltip("얼굴까지 지나가는 시간(초)")]
    public float sweepTime = 0.45f;
    [Tooltip("얼굴에서 잠깐 머무는 시간(초)")]
    public float holdTime = 0.2f;

    [Header("2~3. 흔들림 + 번쩍")]
    public float shakeTime = 0.3f;
    [Tooltip("가장 세게 흔들릴 때의 거리 (캔버스 단위)")]
    public float shakeStrength = 30f;
    [Tooltip("번쩍임이 걷히는 시간(초)")]
    public float flashTime = 0.35f;

    [Header("4. 딱!")]
    [Tooltip("전체 화면이 처음에 얼마나 크게 나오는지 (1 = 원래 크기)")]
    public float slamZoom = 1.12f;
    public float slamTime = 0.4f;

    [Header("전체 속도")]
    [Tooltip("1 = 기본, 0.5 = 절반 속도 (천천히 보면서 조절할 때)")]
    public float speed = 1f;

    private Vector2 bgPos;
    private Vector3 bgScale;

    IEnumerator Start()
    {
        // 연출 동안 마우스 따라 움직이는 효과는 잠깐 꺼둠
        MouseParallax parallax = background.GetComponent<MouseParallax>();
        if (parallax != null) parallax.enabled = false;

        bgPos = background.anchoredPosition;
        bgScale = background.localScale;
        Vector2 uiPos = uiRoot.anchoredPosition;
        Vector3 uiScale = uiRoot.localScale;

        // 결과 UI 는 숨겨두고 클릭도 막음
        CanvasGroup ui = uiRoot.GetComponent<CanvasGroup>();
        if (ui == null) ui = uiRoot.gameObject.AddComponent<CanvasGroup>();
        ui.alpha = 0f;
        ui.blocksRaycasts = false;

        Image flash = CreateFlash();

        // 1) 확대한 채로 얼굴 쪽으로 쉭
        Vector2 from = FocusPosition(sweepFrom, faceZoom);
        Vector2 to = FocusPosition(faceCenter, faceZoom);
        SetBackground(from, faceZoom);
        float time = 0f;
        while (time < sweepTime)
        {
            time += Step();
            float t = Mathf.Clamp01(time / sweepTime);
            float ease = 1f - Mathf.Pow(1f - t, 5f); // 처음엔 아주 빠르고 얼굴에서 급히 멈춤
            SetBackground(Vector2.Lerp(from, to, ease), faceZoom);
            yield return null;
        }

        // 얼굴에서 잠깐 머무는 동안 아주 천천히 더 다가감
        time = 0f;
        float zoom = faceZoom;
        while (time < holdTime)
        {
            time += Step();
            zoom = faceZoom * Mathf.Lerp(1f, 1.05f, time / holdTime);
            SetBackground(FocusPosition(faceCenter, zoom), zoom);
            yield return null;
        }

        // 2) 점점 세게 흔들리다가  3) 끝에서 하얗게 번쩍
        Vector2 center = FocusPosition(faceCenter, zoom);
        time = 0f;
        while (time < shakeTime)
        {
            time += Step();
            float t = Mathf.Clamp01(time / shakeTime);
            SetBackground(center + Random.insideUnitCircle * (shakeStrength * t * t), zoom);
            SetAlpha(flash, Mathf.InverseLerp(shakeTime - 0.1f, shakeTime, time));
            yield return null;
        }
        SetAlpha(flash, 1f);

        // 4) 전체 화면 + UI 가 살짝 큰 상태에서 딱 꽂힘
        ui.alpha = 1f;
        ui.blocksRaycasts = true;
        time = 0f;
        float total = Mathf.Max(slamTime, flashTime);
        while (time < total)
        {
            time += Step();
            float t = Mathf.Clamp01(time / slamTime);
            float k = Mathf.Lerp(slamZoom, 1f, 1f - Mathf.Pow(1f - t, 3f));

            // 화면 중앙을 기준으로 배경과 UI 를 같이 확대
            background.anchoredPosition = bgPos * k;
            background.localScale = bgScale * k;
            uiRoot.anchoredPosition = uiPos * k;
            uiRoot.localScale = uiScale * k;

            SetAlpha(flash, 1f - Mathf.Clamp01(time / flashTime));
            yield return null;
        }

        // 원래 상태로 정확히 되돌리고 마무리
        background.anchoredPosition = bgPos;
        background.localScale = bgScale;
        uiRoot.anchoredPosition = uiPos;
        uiRoot.localScale = uiScale;
        Destroy(flash.gameObject);
        if (parallax != null) parallax.enabled = true;
    }

    // 한 프레임 동안 흐른 시간 (씬 로딩 직후 긴 프레임 때문에 연출이 건너뛰지 않게 제한)
    float Step()
    {
        return Mathf.Min(Time.unscaledDeltaTime, 0.05f) * speed;
    }

    // 그림의 point 지점(0~1)이 화면 중앙에 오게 하려면 배경을 어디에 둬야 하는지 계산
    Vector2 FocusPosition(Vector2 point, float zoom)
    {
        float scale = bgScale.x * zoom;
        Vector2 size = background.rect.size * scale;
        Vector2 pos = -new Vector2((point.x - 0.5f) * size.x, (point.y - 0.5f) * size.y);

        // 그림 바깥이 보이지 않게 제한 (흔들릴 여유분 포함)
        Vector2 screen = ((RectTransform)background.parent).rect.size;
        float maxX = Mathf.Max(0f, (size.x - screen.x) * 0.5f - shakeStrength);
        float maxY = Mathf.Max(0f, (size.y - screen.y) * 0.5f - shakeStrength);
        pos.x = Mathf.Clamp(pos.x, -maxX, maxX);
        pos.y = Mathf.Clamp(pos.y, -maxY, maxY);
        return pos;
    }

    void SetBackground(Vector2 position, float zoom)
    {
        background.anchoredPosition = position;
        background.localScale = bgScale * zoom;
    }

    static Image CreateFlash()
    {
        GameObject go = new GameObject("ResultFlash");
        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1500;
        Image image = go.AddComponent<Image>();
        image.raycastTarget = false;
        SetAlpha(image, 0f);
        return image;
    }

    static void SetAlpha(Image image, float alpha)
    {
        image.color = new Color(1f, 1f, 1f, alpha);
    }
}
