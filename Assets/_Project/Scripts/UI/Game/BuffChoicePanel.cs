using System;
using System.Collections;
using System.Collections.Generic;
using Poinpy.Core;
using Poinpy.Run;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    public class BuffChoicePanel : MonoBehaviour
    {
        [Serializable]
        public class CardView
        {
            public Button button;
            public Image icon;
            public TMP_Text title;
            public TMP_Text description;
        }

        [SerializeField] private CardView[] cards;
        [Tooltip("Mọi buff có thể rút (RunDirector lọc theo chế độ + buff đã đủ).")]
        [SerializeField] private RoguelikeBuff[] pool;

        private readonly List<RoguelikeBuff> shown = new List<RoguelikeBuff>();
        private Action<RoguelikeBuff> onPicked;
        private Coroutine pickRoutine;
        private Color[] baseColors;

        public int PickedIndex { get; private set; } = -1;

        public float CardAlpha(int index) => cards[index].button.TryGetComponent<CanvasGroup>(out var group) ? group.alpha : 1f;

        public float CardScale(int index) => cards[index].button.transform.localScale.x;

        public IReadOnlyList<RoguelikeBuff> Pool => pool;
        public IReadOnlyList<RoguelikeBuff> Shown => shown;
        public int CardCount => cards.Length;

        private void OnEnable() => transform.SetAsLastSibling();

        private void Awake()
        {
            for (var i = 0; i < cards.Length; i++)
            {
                var index = i;
                cards[i].button.onClick.AddListener(() => Pick(index));
            }
        }

        public void Show(IReadOnlyList<RoguelikeBuff> choices, BuffRules rules, Action<RoguelikeBuff> picked)
        {
            onPicked = picked;
            ResetCards();
            shown.Clear();
            shown.AddRange(choices);
            for (var i = 0; i < cards.Length; i++)
            {
                var card = cards[i];
                var has = i < shown.Count;
                card.button.gameObject.SetActive(has);
                if (!has) continue;
                var buff = shown[i];
                card.icon.sprite = buff.icon;
                card.icon.enabled = buff.icon != null;
                card.title.text = Localization.Get(buff.nameKey);
                card.description.text = BuffText.Description(buff, rules);
            }
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            onPicked = null;
            if (pickRoutine != null) StopCoroutine(pickRoutine);
            pickRoutine = null;
            gameObject.SetActive(false);
        }

        private void ResetCards()
        {
            PickedIndex = -1;
            if (pickRoutine != null) StopCoroutine(pickRoutine);
            pickRoutine = null;
            if (baseColors == null) baseColors = new Color[cards.Length];
            for (var i = 0; i < cards.Length; i++)
            {
                var graphic = cards[i].button.targetGraphic;
                if (graphic != null)
                {
                    if (baseColors[i].a > 0f) graphic.color = baseColors[i];
                    else baseColors[i] = graphic.color;
                }
                cards[i].button.transform.localScale = Vector3.one;
                if (cards[i].button.TryGetComponent<CanvasGroup>(out var group)) group.alpha = 1f;
            }
        }

        public void Pick(int index)
        {
            var callback = onPicked;
            if (callback == null || index < 0 || index >= shown.Count) return;
            onPicked = null;
            AudioManager.Play(SfxId.BuffPick);
            PickedIndex = index;
            pickRoutine = StartCoroutine(PickRoutine(index, callback));
        }

        private IEnumerator PickRoutine(int index, Action<RoguelikeBuff> callback)
        {
            var feel = FeelConfig.Current;
            var seconds = Mathf.Max(0.01f, feel.buffPickSeconds);
            var groups = new CanvasGroup[cards.Length];
            for (var i = 0; i < cards.Length; i++)
            {
                var go = cards[i].button.gameObject;
                groups[i] = go.TryGetComponent<CanvasGroup>(out var existing) ? existing : go.AddComponent<CanvasGroup>();
            }

            var t = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                Animate(index, groups, Mathf.Clamp01(t / seconds), feel);
                yield return null;
            }
            Animate(index, groups, 1f, feel);
            pickRoutine = null;
            callback(shown[index]);
        }

        private void Animate(int picked, CanvasGroup[] groups, float u, FeelConfig feel)
        {
            for (var i = 0; i < cards.Length; i++)
            {
                if (!cards[i].button.gameObject.activeSelf) continue;
                var chosen = i == picked;
                groups[i].alpha = chosen ? 1f : Mathf.Lerp(1f, feel.buffDimAlpha, u);
                cards[i].button.transform.localScale = Vector3.one * (chosen ? Mathf.Lerp(1f, feel.buffPickScale, u) : 1f);
                var graphic = cards[i].button.targetGraphic;
                if (chosen && graphic != null) graphic.color = Color.Lerp(baseColors[i], Color.white, 0.5f * u);
            }
        }
    }
}
