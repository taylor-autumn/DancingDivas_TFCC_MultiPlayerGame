using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// 픽셀 블록 씬 전환 효과.
/// 네모 블록들이 왼쪽 위부터 대각선으로 차오르며 화면을 덮고 -> 씬을 바꾸고 ->
/// 같은 방향으로 블록이 사라지며 새 씬이 드러남.
/// 사용법: SceneManager.LoadScene("씬이름") 대신 PixelTransition.LoadScene("씬이름")
public class PixelTransition : MonoBehaviour
{
    // ---- 여기 숫자/색만 바꾸면 느낌 조절 가능 ----
    const int Rows = 12;                // 세로 블록 수 (클수록 블록이 작아짐)
    const float CoverTime = 0.6f;       // 화면을 덮는 시간(초)
    const float RevealTime = 0.6f;      // 새 씬이 드러나는 시간(초)
    const float BlockWindow = 0.35f;    // 블록 하나가 커지는 데 쓰는 비율 (작을수록 대각선 띠가 얇아짐)
    const int ScaleSteps = 5;           // 블록이 커지는 단계 수 (뚝뚝 끊기는 픽셀 느낌)
    static readonly Color BlockColor = new Color(0.09f, 0.04f, 0.2f);   // 다 덮였을 때 색 (짙은 보라)
    static readonly Color AccentColor = new Color(1f, 0.25f, 0.7f);     // 블록이 막 생길 때 색 (핫핑크)

    static bool running;

    RectTransform[] blocks;
    Image[] images;
    float[] delays; // 블록마다 시작이 늦어지는 정도 (0 = 왼쪽 위, 1 = 오른쪽 아래)

    public static void LoadScene(string sceneName)
    {
        if (running) return; // 전환 중에 또 누르는 것 방지
        running = true;

        GameObject go = new GameObject("PixelTransition");
        DontDestroyOnLoad(go); // 씬이 바뀌어도 살아남아야 새 씬에서 블록을 걷어낼 수 있음
        PixelTransition transition = go.AddComponent<PixelTransition>();
        transition.Build();
        transition.StartCoroutine(transition.Run(sceneName));
    }

    void Build()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 2000;

        // 전환 중에는 뒤에 있는 버튼이 안 눌리도록 투명한 막을 깔아둠
        gameObject.AddComponent<GraphicRaycaster>();
        Image blocker = gameObject.AddComponent<Image>();
        blocker.color = Color.clear;

        float size = Mathf.Ceil(Screen.height / (float)Rows);
        int cols = Mathf.CeilToInt(Screen.width / size);
        int count = cols * Rows;

        blocks = new RectTransform[count];
        images = new Image[count];
        delays = new float[count];

        for (int y = 0; y < Rows; y++)
        {
            for (int x = 0; x < cols; x++)
            {
                int i = y * cols + x;

                GameObject cell = new GameObject("Block");
                cell.transform.SetParent(transform, false);

                Image image = cell.AddComponent<Image>();
                image.raycastTarget = false;

                RectTransform rect = image.rectTransform;
                rect.anchorMin = rect.anchorMax = Vector2.zero; // 화면 왼쪽 아래 기준
                rect.sizeDelta = new Vector2(size + 1f, size + 1f); // 틈이 안 보이게 1픽셀 겹침
                rect.anchoredPosition = new Vector2((x + 0.5f) * size, (y + 0.5f) * size);
                rect.localScale = Vector3.zero;

                blocks[i] = rect;
                images[i] = image;
                delays[i] = (x + (Rows - 1 - y)) / (float)(cols + Rows - 2);
            }
        }
    }

    IEnumerator Run(string sceneName)
    {
        // 1) 블록이 차오르며 화면을 덮음
        yield return Animate(CoverTime, true);

        // 2) 화면이 다 가려진 동안 씬 교체
        yield return SceneManager.LoadSceneAsync(sceneName);
        yield return null;

        // 3) 블록이 사라지며 새 씬이 드러남
        yield return Animate(RevealTime, false);

        running = false;
        Destroy(gameObject);
    }

    IEnumerator Animate(float duration, bool covering)
    {
        float time = 0f;
        while (time < duration)
        {
            // 씬 로딩 직후 긴 프레임 때문에 효과가 건너뛰지 않게 제한
            time += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            SetProgress(Mathf.Clamp01(time / duration), covering);
            yield return null;
        }
        SetProgress(1f, covering);
    }

    void SetProgress(float progress, bool covering)
    {
        for (int i = 0; i < blocks.Length; i++)
        {
            // 이 블록 차례가 얼마나 진행됐는지 (0 ~ 1)
            float t = Mathf.Clamp01((progress - delays[i] * (1f - BlockWindow)) / BlockWindow);

            float scale = covering ? t : 1f - t;
            scale = Mathf.Ceil(scale * ScaleSteps) / ScaleSteps; // 단계별로 끊어서 픽셀 느낌

            blocks[i].localScale = new Vector3(scale, scale, 1f);
            images[i].color = Color.Lerp(AccentColor, BlockColor, covering ? t : 1f - t);
        }
    }
}
