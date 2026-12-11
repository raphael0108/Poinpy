using Poinpy.Core;
using UnityEngine;

namespace Poinpy.Meta
{
    /// <summary>
    /// Art + id của một skin. Số liệu buff KHÔNG nằm ở đây: luôn tra <see cref="GameBalance.GetSkinBuff"/>.
    /// <see cref="rarity"/> chỉ là bản chép của <c>GameBalance.skinRarities</c> do menu Build ghi (test bắt buộc khớp).
    /// </summary>
    [CreateAssetMenu(menuName = "Poinpy/Skin Definition", fileName = "Skin")]
    public class SkinDefinition : ScriptableObject
    {
        public string skinId;
        [Tooltip("Key localization tên skin (strings.csv): skin.<id>.name.")]
        public string nameKey;
        public Rarity rarity;
        [Tooltip("Thứ tự hiển thị: Common → Legendary.")]
        public int order;
        public RuntimeAnimatorController overrideController;
        public Sprite[] idleFrames;
        public float idleFps = 6f;
        [Tooltip("Khoảng từ pivot (Bottom Center) tới đáy pixel đặc của frame Idle, units chưa nhân scale.")]
        public float footOffset;
        [Tooltip("Large_Poses – ảnh skin trong thẻ Shop/Tủ đồ/lưới (không chữ).")]
        public Sprite poseSprite;
        public Sprite[] revealFrames;
        public float revealFps = 12f;
        [Tooltip("Cards/ – lưu sẵn, CHƯA dùng (chữ vẽ sẵn).")]
        public Sprite cardSprite;

        public SkinRarityBuff Buff(GameBalance balance) => balance.GetSkinBuff(rarity);
    }
}
