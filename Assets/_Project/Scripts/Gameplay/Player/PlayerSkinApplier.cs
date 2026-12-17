using Poinpy.Meta;
using UnityEngine;

namespace Poinpy.Gameplay
{
    public static class PlayerSkinApplier
    {
        public static bool Apply(GameObject player, SkinCatalog catalog, string skinId)
        {
            if (player == null || catalog == null || string.IsNullOrEmpty(skinId)) return false;
            var skin = catalog.Find(skinId);
            if (skin == null) return false;

            var animator = player.GetComponentInChildren<Animator>();
            if (animator != null && skin.overrideController != null && animator.runtimeAnimatorController != skin.overrideController)
                animator.runtimeAnimatorController = skin.overrideController;

            var renderer = player.GetComponentInChildren<SpriteRenderer>();
            if (renderer != null && skin.idleFrames != null && skin.idleFrames.Length > 0) renderer.sprite = skin.idleFrames[0];
            return animator != null && skin.overrideController != null;
        }
    }
}
