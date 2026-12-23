using UnityEngine;

namespace Bastion.UI
{
    /// <summary>휴대폰에서만 터치 조작 화면을 보인다. 에디터에서는 시험할 수 있게 켜 둘 수 있다.</summary>
    public sealed class TouchControlsVisibility : MonoBehaviour
    {
        [SerializeField] bool showInEditor = true;

        void Awake()
        {
            bool show = Application.isMobilePlatform || (Application.isEditor && showInEditor);
            gameObject.SetActive(show);
        }
    }
}
