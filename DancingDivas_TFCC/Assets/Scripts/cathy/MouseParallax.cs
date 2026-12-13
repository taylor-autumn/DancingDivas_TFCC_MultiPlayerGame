using UnityEngine;
using UnityEngine.InputSystem;

/// 마우스를 따라 이 UI 오브젝트(배경 이미지 등)가 살짝 움직이는 효과.
/// 배경 이미지 오브젝트에 붙이면 됨. (오프닝 씬 배경과 같은 효과)
public class MouseParallax : MonoBehaviour
{
    [Tooltip("마우스가 화면 끝에 있을 때 움직이는 최대 거리 (캔버스 단위)")]
    public Vector2 maxOffset = new Vector2(40f, 25f);
    [Tooltip("움직여도 가장자리가 안 보이도록 살짝 키우는 배율")]
    public float zoom = 1.08f;
    [Tooltip("클수록 마우스를 빨리 따라옴")]
    public float followSpeed = 4f;

    private RectTransform rect;
    private Vector2 basePos;

    void Awake()
    {
        rect = (RectTransform)transform;
        basePos = rect.anchoredPosition;
        rect.localScale *= zoom;
    }

    void Update()
    {
        if (Mouse.current == null) return;

        // 마우스 위치를 화면 중앙 기준 -1 ~ 1 로 바꿈
        Vector2 mouse = Mouse.current.position.ReadValue();
        float x = Mathf.Clamp(mouse.x / Screen.width * 2f - 1f, -1f, 1f);
        float y = Mathf.Clamp(mouse.y / Screen.height * 2f - 1f, -1f, 1f);

        // 마우스 반대 방향으로 살짝 밀림
        Vector2 target = basePos - new Vector2(x * maxOffset.x, y * maxOffset.y);
        float t = 1f - Mathf.Exp(-followSpeed * Time.unscaledDeltaTime);
        rect.anchoredPosition = Vector2.Lerp(rect.anchoredPosition, target, t);
    }
}
