using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// 버튼 하나의 호버/클릭 효과음 + 호버 시 밝아지는 색.
/// OpeningEffects 가 실행 중에 버튼마다 자동으로 붙여줌.
public class MenuButtonFx : MonoBehaviour, IPointerEnterHandler
{
    // 씬이 바뀌어도 클릭 소리가 끊기지 않도록, 씬 전환에도 살아남는 스피커 하나를 같이 씀
    private static AudioSource speaker;

    private AudioClip hoverSound;
    private AudioClip clickSound;
    private float volume;
    private Button button;

    public void Setup(AudioClip hover, AudioClip click, float soundVolume, float normalBrightness, float pressedBrightness)
    {
        hoverSound = hover;
        clickSound = click;
        volume = soundVolume;
        button = GetComponent<Button>();

        // 평소엔 살짝 어둡게, 호버하면 원래 색(가장 밝은 상태)으로
        ColorBlock colors = button.colors;
        colors.normalColor = Gray(normalBrightness);
        colors.selectedColor = Gray(normalBrightness);
        colors.highlightedColor = Color.white;
        colors.pressedColor = Gray(pressedBrightness);
        button.colors = colors;

        button.onClick.AddListener(OnClick);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        // 자식 오브젝트(크레딧 창 등) 위에 올라간 건 버튼 호버로 치지 않음
        RectTransform rect = (RectTransform)transform;
        if (!RectTransformUtility.RectangleContainsScreenPoint(rect, eventData.position, eventData.enterEventCamera)) return;

        if (button.interactable) Play(hoverSound);
    }

    void OnClick()
    {
        Play(clickSound);

        // 클릭 후 '선택됨' 상태로 남으면 호버 색이 안 먹어서 선택 해제
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    void Play(AudioClip clip)
    {
        if (clip == null) return;

        if (speaker == null)
        {
            GameObject go = new GameObject("MenuButtonSfx");
            DontDestroyOnLoad(go);
            speaker = go.AddComponent<AudioSource>();
            speaker.playOnAwake = false;
        }

        speaker.PlayOneShot(clip, volume);
    }

    static Color Gray(float brightness)
    {
        return new Color(brightness, brightness, brightness, 1f);
    }
}
