namespace Poinpy.Core
{
    public static class MusicRules
    {
        public static MusicId ForScene(SceneId scene)
        {
            switch (scene)
            {
                case SceneId.Game: return MusicId.Gameplay;
                case SceneId.Hub:
                case SceneId.Tutorial:
                    return MusicId.Hub;
                default: return MusicId.None;
            }
        }

        public static MusicId ForStage(StageType type) => type == StageType.Boss ? MusicId.Boss : MusicId.Gameplay;
    }
}
