using UnityEngine;

namespace Poinpy.Gameplay
{
    /// <summary>Lật sprite theo dải frame (coin xoay…), fps theo Strips_Manifest (mặc định 10).</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpriteFlipbook : MonoBehaviour
    {
        [SerializeField] private Sprite[] sprites;
        [SerializeField] private float fps = 10f;

        private SpriteRenderer spriteRenderer;
        private float offset;

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            offset = Random.value * 10f; // lệch pha để nhiều coin không xoay đồng bộ
        }

        private void Update()
        {
            if (sprites == null || sprites.Length == 0) return;
            var index = (int)((Time.time + offset) * fps) % sprites.Length;
            spriteRenderer.sprite = sprites[index];
        }
    }
}
