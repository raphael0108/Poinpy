using UnityEditor;
using UnityEngine;

namespace Poinpy.Editor.Audio
{
    /// <summary>Áp <see cref="AudioImportRules"/> cho mọi file âm thanh dưới Assets/_Project/Audio khi import.</summary>
    public class AudioImportPostprocessor : AssetPostprocessor
    {
        private const uint Version = 1;

        public override uint GetVersion() => Version;

        private void OnPreprocessAudio()
        {
            if (!AudioImportRules.AppliesTo(assetPath)) return;
            var rules = AudioImportRules.Resolve(assetPath);
            var importer = (AudioImporter)assetImporter;
            importer.forceToMono = rules.ForceToMono;
            importer.loadInBackground = rules.IsMusic;
            importer.defaultSampleSettings = new AudioImporterSampleSettings
            {
                loadType = rules.Streaming ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad,
                compressionFormat = AudioCompressionFormat.Vorbis,
                quality = rules.Quality,
                sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate,
            };
        }
    }
}
