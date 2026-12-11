using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Poinpy.UI
{
    /// <summary>Gắn cùng GameObject với Slider: báo khi người chơi nhả tay (ghi save một lần thay vì mỗi frame kéo).</summary>
    public class SliderReleaseNotifier : MonoBehaviour, IPointerUpHandler
    {
        public event Action Released;

        public void OnPointerUp(PointerEventData eventData) => Released?.Invoke();
    }
}
