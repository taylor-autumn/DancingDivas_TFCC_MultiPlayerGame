using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// 게임 씬 -> 결과 씬으로 넘어갈 때: 화면이 순간 까맣게 끊겼다가 결과 씬으로 바로 컷.
/// 그 뒤의 화려한 연출(얼굴 클로즈업 -> 흔들림 -> 번쩍 -> 딱)은 결과 씬의 ResultIntro 가 담당.
/// 사용법: SceneManager.LoadScene("씬이름") 대신 ResultTransition.LoadScene("씬이름")
public class ResultTransition : MonoBehaviour
{
    const float BlackoutTime = 0.12f; // 까맣게 덮이는 시간(초)

    static bool running;

    public static void LoadScene(string sceneName)
    {
        if (running) return; // 전환 중에 또 불리는 것 방지
        running = true;

        GameObject go = new GameObject("ResultTransition");
        DontDestroyOnLoad(go); // 씬이 바뀌는 동안에도 화면을 가리고 있어야 함

        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 2000;
        go.AddComponent<GraphicRaycaster>(); // 전환 중 버튼이 눌리지 않게 막음
        Image black = go.AddComponent<Image>();
        black.color = Color.clear;

        go.AddComponent<ResultTransition>().StartCoroutine(Run(go, black, sceneName));
    }

    static IEnumerator Run(GameObject go, Image black, string sceneName)
    {
        float time = 0f;
        while (time < BlackoutTime)
        {
            time += Time.unscaledDeltaTime;
            black.color = new Color(0f, 0f, 0f, Mathf.Clamp01(time / BlackoutTime));
            yield return null;
        }

        yield return SceneManager.LoadSceneAsync(sceneName);
        yield return null;

        running = false;
        Destroy(go);
    }
}
