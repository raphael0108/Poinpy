using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Poinpy.UI
{
    public class SliderReleaseNotifier : MonoBehaviour, IPointerUpHandler
    {
        public event Action Released;

        public void OnPointerUp(PointerEventData eventData) => Released?.Invoke();
    }
}
