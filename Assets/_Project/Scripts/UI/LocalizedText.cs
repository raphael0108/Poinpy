using Poinpy.Core;
using TMPro;
using UnityEngine;

namespace Poinpy.UI
{
    /// <summary>Gắn vào TMP_Text: hiện chuỗi theo <see cref="key"/> và tự đổi khi đổi ngôn ngữ.</summary>
    [RequireComponent(typeof(TMP_Text))]
    public class LocalizedText : MonoBehaviour
    {
        [SerializeField] private string key;

        private TMP_Text label;

        public string Key
        {
            get => key;
            set { key = value; Refresh(); }
        }

        private void Awake() => label = GetComponent<TMP_Text>();

        private void OnEnable()
        {
            Localization.LanguageChanged += Refresh;
            Refresh();
        }

        private void OnDisable() => Localization.LanguageChanged -= Refresh;

        public void Refresh()
        {
            if (label == null) label = GetComponent<TMP_Text>();
            if (label != null && !string.IsNullOrEmpty(key)) label.text = Localization.Get(key);
        }
    }
}
