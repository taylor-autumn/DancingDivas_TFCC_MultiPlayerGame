using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// 게임 전체에 깔리는 로파이 / Vaporwave 화면 필터.
/// 씬에 따로 넣을 필요 없이 게임이 시작되면 자동으로 만들어지고, 씬이 바뀌어도 계속 유지됨.
///  - 색감: 그림자는 보라, 밝은 곳은 핑크로 물들이고 채도/대비를 살짝 올림
///  - 블룸(밝은 곳 번짐), 색수차(가장자리 무지개 번짐), 필름 그레인(지글거리는 노이즈), 비네트(가장자리 어둡게)
///  - 스캔라인(옛날 모니터 가로줄)
/// Play 중에 Hierarchy 의 DontDestroyOnLoad > ScreenFilter 를 선택하면 값을 바꿔가며 볼 수 있음.
/// (Play 를 끄면 원래대로 돌아가므로, 마음에 드는 값은 아래 기본값 숫자에 직접 적어둘 것)
public class ScreenFilter : MonoBehaviour
{
    // ---- 씬 3 의 GameBeatLights 가 매 프레임 넣어주는 값 ----
    public static float beatPulse; // 비트가 울린 순간 1, 그 뒤 0 으로 줄어듦
    public static float focus;     // -1 = 왼쪽(player1) 차례, +1 = 오른쪽(player2) 차례, 0 = 중립

    [Header("색감")]
    [Range(-100f, 100f)] public float saturation = 18f;
    [Range(-100f, 100f)] public float contrast = 8f;
    public Color colorFilter = new Color(1f, 0.94f, 1f);
    public Color shadowTint = new Color(0.42f, 0.36f, 0.72f);    // 그림자 쪽 색 (보라)
    public Color highlightTint = new Color(0.72f, 0.5f, 0.6f);   // 밝은 쪽 색 (핑크)

    [Header("블룸 (밝은 곳 번짐)")]
    public float bloomThreshold = 0.8f;
    public float bloomIntensity = 0.5f;
    public Color bloomTint = new Color(1f, 0.82f, 1f);

    [Header("로파이 질감")]
    [Range(0f, 1f)] public float chromaticAberration = 0.18f;
    [Range(0f, 1f)] public float filmGrain = 0.35f;
    [Range(0f, 1f)] public float vignette = 0.28f;
    public Color vignetteColor = new Color(0.12f, 0.02f, 0.2f);
    [Range(0f, 1f)] public float scanlineStrength = 0.14f;
    [Tooltip("화면 세로에 들어가는 가로줄 개수")]
    public float scanlineCount = 270f;

    [Header("비트 반응 (씬 3 에서만 쓰임)")]
    public float beatBloom = 1.2f;       // 비트 순간 블룸이 얼마나 더 세지는지
    public float beatExposure = 0.12f;   // 비트 순간 화면이 얼마나 밝아지는지
    public float beatChromatic = 0.35f;  // 비트 순간 색수차가 얼마나 더 세지는지
    public float focusShift = 0.18f;     // 차례인 캐릭터 쪽으로 비네트 중심이 옮겨가는 정도
    public float focusVignette = 0.14f;  // 차례가 있을 때 가장자리가 얼마나 더 어두워지는지

    static ScreenFilter instance;

    Bloom bloom;
    ChromaticAberration chromatic;
    FilmGrain grain;
    Vignette vignetteEffect;
    ColorAdjustments colors;
    SplitToning toning;
    RawImage scanlines;

    // 첫 씬이 열린 직후 한 번 자동 실행됨
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CreateOnce()
    {
        if (instance != null) return;

        GameObject go = new GameObject("ScreenFilter");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<ScreenFilter>();

        SceneManager.sceneLoaded += (scene, mode) => PrepareScene(scene);
        PrepareScene(SceneManager.GetActiveScene());
    }

    // 필터는 "카메라가 찍는 화면"에만 걸리므로, 씬이 열릴 때마다 카메라와 캔버스를 준비시킴
    static void PrepareScene(Scene scene)
    {
        Camera main = Camera.main;

        foreach (Camera cam in FindObjectsByType<Camera>(FindObjectsSortMode.None))
        {
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        }

        if (main == null) return;

        // 카메라가 연결 안 된 캔버스는 화면 맨 위에 따로 그려져서 필터가 안 걸림 (씬 2 가 이 경우).
        // 그런 캔버스는 메인 카메라에 연결해서 필터가 걸리게 함. (방금 열린 씬의 캔버스만 대상)
        foreach (Canvas canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
        {
            if (canvas.gameObject.scene != scene || !canvas.isRootCanvas) continue;
            if (canvas.renderMode == RenderMode.WorldSpace || canvas.worldCamera != null) continue;

            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = main;
        }
    }

    void Awake()
    {
        // 화면 효과 묶음(볼륨)을 만들고 효과를 하나씩 추가
        Volume volume = gameObject.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 10f;

        VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
        bloom = profile.Add<Bloom>();
        chromatic = profile.Add<ChromaticAberration>();
        grain = profile.Add<FilmGrain>();
        vignetteEffect = profile.Add<Vignette>();
        colors = profile.Add<ColorAdjustments>();
        toning = profile.Add<SplitToning>();
        volume.profile = profile;

        bloom.scatter.Override(0.75f);
        grain.type.Override(FilmGrainLookup.Medium1);
        grain.response.Override(0.8f);
        vignetteEffect.smoothness.Override(0.4f);
        toning.balance.Override(0f);

        CreateScanlines();
        Apply();
    }

    void Update()
    {
        Apply();

        // 스캔라인이 아주 천천히 위로 흘러감
        Rect uv = scanlines.uvRect;
        uv.y = Mathf.Repeat(uv.y + Time.unscaledDeltaTime * 0.6f, 1f);
        uv.height = scanlineCount;
        scanlines.uvRect = uv;
        scanlines.color = new Color(0f, 0f, 0f, scanlineStrength);
    }

    // 인스펙터 값 + 비트/포커스 값을 실제 화면 효과에 반영
    void Apply()
    {
        float pulse = Mathf.Clamp01(beatPulse);
        float side = Mathf.Clamp(focus, -1f, 1f);

        colors.saturation.Override(saturation);
        colors.contrast.Override(contrast);
        colors.colorFilter.Override(colorFilter);
        colors.postExposure.Override(pulse * beatExposure);

        toning.shadows.Override(shadowTint);
        toning.highlights.Override(highlightTint);

        bloom.threshold.Override(bloomThreshold);
        bloom.intensity.Override(bloomIntensity + pulse * beatBloom);
        bloom.tint.Override(bloomTint);

        chromatic.intensity.Override(Mathf.Clamp01(chromaticAberration + pulse * beatChromatic));
        grain.intensity.Override(filmGrain);

        vignetteEffect.color.Override(vignetteColor);
        vignetteEffect.intensity.Override(Mathf.Clamp01(vignette + Mathf.Abs(side) * focusVignette));
        vignetteEffect.center.Override(new Vector2(0.5f + side * focusShift, 0.5f));
    }

    // 가로줄 무늬(투명 2줄 + 검정 2줄)를 화면 맨 위에 반복해서 깔아둠
    void CreateScanlines()
    {
        Texture2D texture = new Texture2D(1, 4, TextureFormat.RGBA32, false);
        texture.SetPixels(new[] { Color.clear, Color.clear, Color.white, Color.white });
        texture.Apply();
        texture.wrapMode = TextureWrapMode.Repeat;
        texture.filterMode = FilterMode.Bilinear;

        GameObject go = new GameObject("Scanlines");
        go.transform.SetParent(transform, false);
        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 900; // 게임 화면보다 위, 페이드/전환 효과보다 아래

        scanlines = go.AddComponent<RawImage>();
        scanlines.texture = texture;
        scanlines.raycastTarget = false;
    }
}
