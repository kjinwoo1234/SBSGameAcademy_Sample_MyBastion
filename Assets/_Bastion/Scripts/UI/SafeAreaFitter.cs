using UnityEngine;

namespace Bastion.UI
{
    /// <summary>휴대폰 화면의 노치와 둥근 모서리를 피해, 이 오브젝트를 안전 영역 크기에 맞춘다.</summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        RectTransform rect;
        Rect applied;

        void Awake() => rect = GetComponent<RectTransform>();

        void Update()
        {
            if (Screen.safeArea != applied)
                Fit(Screen.safeArea);
        }

        void Fit(Rect area)
        {
            applied = area;

            Vector2 min = area.position;
            Vector2 max = area.position + area.size;
            min.x /= Screen.width;
            min.y /= Screen.height;
            max.x /= Screen.width;
            max.y /= Screen.height;

            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
