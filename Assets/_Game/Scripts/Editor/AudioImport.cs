using UnityEditor;
using UnityEngine;

namespace Maeda.EditorTools
{
    /// <summary>
    /// Import settings for Resources/Audio: music and the street loop stream from disk (they are long), effects and
    /// voices are decompressed once when loaded so they start without delay. All Vorbis, mono where it can be.
    /// </summary>
    public sealed class AudioImport : AssetPostprocessor
    {
        const string Root = "Assets/_Game/Resources/Audio/";

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(Root)) return;
            var imp = (AudioImporter)assetImporter;
            bool longClip = assetPath.Contains("/Music/") || assetPath.Contains("/Ambience/street");
            var s = imp.defaultSampleSettings;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = longClip ? 0.55f : 0.7f;
            s.loadType = longClip ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            s.preloadAudioData = !longClip;
            imp.defaultSampleSettings = s;
            imp.forceToMono = !longClip;
            imp.loadInBackground = longClip;
        }
    }
}
