using System.Collections;
using UnityEngine;

/// 오브젝트가 켜질 때(SetActive(true)) 작은 상태에서 확 커졌다가
/// 반동으로 살짝 줄어들며 원래 크기에 자리잡는 팝업 애니메이션.
public class PopInOnEnable : MonoBehaviour
{
    public float duration = 0.35f;
    [Tooltip("최종 크기보다 얼마나 더 커졌다가 돌아오는지 (0.12 = 12%)")]
    public float overshoot = 0.12f;
    [Tooltip("시작할 때의 크기 비율")]
    public float startScale = 0.2f;

    private Vector3 baseScale;

    void Awake()
    {
        baseScale = transform.localScale;
    }

    void OnEnable()
    {
        StartCoroutine(Pop());
    }

    void OnDisable()
    {
        transform.localScale = baseScale;
    }

    IEnumerator Pop()
    {
        float peak = 1f + overshoot;
        float growTime = duration * 0.6f;   // 커지는 구간
        float settleTime = duration * 0.4f; // 반동으로 줄어드는 구간

        float time = 0f;
        while (time < growTime)
        {
            time += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(time / growTime);
            t = 1f - (1f - t) * (1f - t); // 처음에 빠르고 끝에 느려짐
            transform.localScale = baseScale * Mathf.Lerp(startScale, peak, t);
            yield return null;
        }

        time = 0f;
        while (time < settleTime)
        {
            time += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, time / settleTime);
            transform.localScale = baseScale * Mathf.Lerp(peak, 1f, t);
            yield return null;
        }

        transform.localScale = baseScale;
    }
}
