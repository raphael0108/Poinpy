using Poinpy.Core;
using Poinpy.Meta;
using UnityEngine;

namespace Poinpy.UI
{
    /// <summary>Poinpy đang mặc ở giữa Hub, chạy Idle: lấy <see cref="SkinDefinition"/> từ <see cref="SkinCatalog"/> theo <see cref="SaveData.equippedSkin"/>.</summary>
    public class HubSkinPreview : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Animator animator;
        [Tooltip("Dự phòng khi mở thẳng scene Hub (không qua Boot).")]
        [SerializeField] private SkinCatalog catalog;
        [Tooltip("Cao độ mặt trên của bệ (world Y): chân nhân vật đặt đúng ở đây.")]
        [SerializeField] private float standY;

        public string AppliedSkinId { get; private set; }
        public RuntimeAnimatorController AppliedController => animator != null ? animator.runtimeAnimatorController : null;

        private void OnEnable()
        {
            Apply();
            if (SaveSystem.Instance != null) SaveSystem.Instance.Changed += Apply;
        }

        private void OnDisable()
        {
            if (SaveSystem.Instance != null) SaveSystem.Instance.Changed -= Apply;
        }

        private void Apply()
        {
            var skins = Bootstrap.SkinCatalog != null ? Bootstrap.SkinCatalog : catalog;
            if (skins == null) return;
            var equipped = SaveSystem.Instance != null ? SaveSystem.Instance.Data.equippedSkin : SaveData.DefaultSkinId;
            var def = skins.Find(equipped) ?? skins.Find(SaveData.DefaultSkinId);
            if (def == null) return;

            AppliedSkinId = def.skinId;
            if (def.idleFrames != null && def.idleFrames.Length > 0) spriteRenderer.sprite = def.idleFrames[0];
            var position = transform.position;
            position.y = standY - def.footOffset * transform.lossyScale.y;
            transform.position = position;
            if (animator.runtimeAnimatorController != def.overrideController) animator.runtimeAnimatorController = def.overrideController;
        }
    }
}
