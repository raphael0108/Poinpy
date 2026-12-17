using System.Collections.Generic;
using Poinpy.Core;
using Poinpy.Meta;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Poinpy.UI
{
    /// <summary>
    /// Popup "Đạt thành tựu!" nhỏ: trượt từ trên xuống rồi lên lại, hàng đợi (mỗi lần một cái), KHÔNG chặn chơi
    /// (không raycast), chạy theo thời gian thật (vẫn hiện khi game dừng/hit-stop). Tự dựng Canvas Overlay lúc chạy trên GameObject Bootstrap
    /// (sống qua mọi scene) nên dùng được ở Game lẫn Hub mà không phải dựng scene. Đặt dưới cụm HUD (xu/điểm/nhãn ải/đồng hồ/combo)
    /// nên không đè HUD; sort dưới hiệu ứng toàn màn hình + chuyển cảnh.
    /// </summary>
    public class AchievementPopupLayer : MonoBehaviour
    {
        public const int SortingOrder = 880;
        /// <summary>Khoảng từ mép trên (trong vùng an toàn) tới đỉnh popup, canvas 1080×1920: dưới ô Combo của HUD (≈ 480px).</summary>
        public const float TopOffset = 520f;
        public static readonly Vector2 Size = new Vector2(760f, 124f);

        private const float SlideSeconds = 0.28f;
        private const float HoldSeconds = 2.4f;
        /// <summary>Quãng trượt nhỏ + mờ dần: khi đang trượt vào popup còn trong suốt nên không "đè" ô Combo ngay phía trên.</summary>
        private const float HiddenRise = 30f;

        private static readonly Color Gold = new Color(1f, 0.85f, 0.3f, 1f);

        private static int holds;

        /// <summary>Có bảng toàn màn (vd. thắng run) đang mở: popup nằm chờ trong hàng đợi, không hiện đè lên bảng.</summary>
        public static bool IsHeld => holds > 0;

        /// <summary>Bảng mở → giữ popup trong hàng đợi. Mỗi lần gọi phải có một <see cref="Release"/> tương ứng.</summary>
        public static void Hold() => holds++;

        public static void Release() => holds = Mathf.Max(0, holds - 1);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => holds = 0;

        private readonly Queue<AchievementDef> queue = new Queue<AchievementDef>();
        private RectTransform panel;
        private CanvasGroup group;
        private TMP_Text header;
        private TMP_Text title;
        private Canvas canvas;
        private AchievementDef current;
        private float timer;
        private int phase; // 0 rảnh, 1 trượt vào, 2 giữ, 3 trượt ra

        public bool IsShowing => phase != 0;
        public int QueueCount => queue.Count;
        public string CurrentTitle => title != null ? title.text : string.Empty;
        public RectTransform Panel => panel;
        public Canvas Canvas => canvas;

        public static AchievementPopupLayer Create(GameObject host)
        {
            var existing = host.GetComponent<AchievementPopupLayer>();
            return existing != null ? existing : host.AddComponent<AchievementPopupLayer>();
        }

        private void Awake()
        {
            var root = new GameObject("AchievementPopupCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            root.transform.SetParent(transform, false);
            canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var go = new GameObject("Popup", typeof(RectTransform), typeof(Image), typeof(CanvasGroup), typeof(UiSkinElement));
            panel = (RectTransform)go.transform;
            panel.SetParent(root.transform, false);
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 1f);
            panel.sizeDelta = Size;
            var background = go.GetComponent<Image>();
            background.raycastTarget = false;
            var skin = go.GetComponent<UiSkinElement>();
            skin.ConfigureSlot(UiSkinSlot.Pill);
            skin.Apply(UiSkin.Current);
            group = go.GetComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;

            header = BuildText("Header", 34, Gold, new Vector2(0f, -14f), 42f);
            title = BuildText("Title", 46, Color.white, new Vector2(0f, -58f), 56f);
            title.enableAutoSizing = true;
            title.fontSizeMax = 46;
            title.fontSizeMin = 28;
            go.SetActive(false);
        }

        private TMP_Text BuildText(string name, int size, Color color, Vector2 position, float height)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            var rt = (RectTransform)go.transform;
            rt.SetParent(panel, false);
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = position;
            rt.sizeDelta = new Vector2(-40f, height);
            var text = go.GetComponent<TextMeshProUGUI>();
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            text.enableWordWrapping = false;
            return text;
        }

        private void OnEnable() => AchievementService.Unlocked += Enqueue;

        private void OnDisable() => AchievementService.Unlocked -= Enqueue;

        public void Enqueue(AchievementDef def)
        {
            if (def == null) return;
            queue.Enqueue(def);
            if (phase == 0 && !IsHeld) StartNext();
        }

        private void StartNext()
        {
            current = null;
            if (queue.Count == 0 || IsHeld)
            {
                phase = 0;
                panel.gameObject.SetActive(false);
                return;
            }
            var def = queue.Dequeue();
            current = def;
            header.text = Localization.Get("ach.popup");
            title.text = Localization.Get(def.NameKey);
            panel.gameObject.SetActive(true);
            phase = 1;
            timer = 0f;
            Place(0f);
        }

        private void Update()
        {
            if (IsHeld)
            {
                // Bảng vừa mở: trả popup đang hiện về đầu hàng đợi (hiện lại sau khi đóng bảng).
                if (phase != 0)
                {
                    if (current != null)
                    {
                        var rest = queue.ToArray();
                        queue.Clear();
                        queue.Enqueue(current);
                        foreach (var d in rest) queue.Enqueue(d);
                        current = null;
                    }
                    phase = 0;
                    panel.gameObject.SetActive(false);
                }
                return;
            }
            if (phase == 0)
            {
                if (queue.Count > 0) StartNext();
                return;
            }
            timer += Time.unscaledDeltaTime;
            switch (phase)
            {
                case 1:
                    Place(Mathf.Clamp01(timer / SlideSeconds));
                    if (timer >= SlideSeconds) { phase = 2; timer = 0f; }
                    break;
                case 2:
                    Place(1f);
                    if (timer >= HoldSeconds) { phase = 3; timer = 0f; }
                    break;
                default:
                    Place(1f - Mathf.Clamp01(timer / SlideSeconds));
                    if (timer >= SlideSeconds) StartNext();
                    break;
            }
        }

        /// <summary>t = 0 ẩn phía trên màn, 1 = đúng vị trí (ease-out).</summary>
        private void Place(float t)
        {
            var eased = 1f - (1f - t) * (1f - t);
            var scale = canvas != null && canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
            var inset = (Screen.height - Screen.safeArea.yMax) / scale; // tai thỏ (canvas units)
            var y = -(TopOffset + inset) + (1f - eased) * HiddenRise;
            panel.anchoredPosition = new Vector2(0f, y);
            group.alpha = Mathf.Clamp01(eased * 1.5f);
        }
    }
}
