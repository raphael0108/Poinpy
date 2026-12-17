using UnityEngine;

namespace Poinpy.Run
{
    [CreateAssetMenu(menuName = "Poinpy/Roguelike Buff", fileName = "Buff_")]
    public class RoguelikeBuff : ScriptableObject
    {
        public string buffId;
        [Tooltip("Key localization tên buff (strings.csv).")]
        public string nameKey;
        [Tooltip("Key localization mô tả buff.")]
        public string descriptionKey;
        public Sprite icon;
        public BuffEffect effect;
        public bool soloAllowed = true;
        public bool coopAllowed;
        [Tooltip("Trọng số khi rút ngẫu nhiên.")]
        public float weight = 1f;

        public bool AllowedIn(BuffMode mode) => mode == BuffMode.Solo ? soloAllowed : coopAllowed;
    }
}
