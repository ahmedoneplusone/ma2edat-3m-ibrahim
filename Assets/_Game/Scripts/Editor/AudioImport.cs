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

        // Changing the importer version makes Unity reimport clips cached under the earlier rules.
        public override uint GetVersion() => 2;

        internal static bool IsLongClip(string path) => path.Contains("/Music/") || path.Contains("/Ambience/street")
            || path.Contains("/Ambience/khan.") || path.Contains("/Ambience/garden.");

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(Root)) return;
            var imp = (AudioImporter)assetImporter;
            bool longClip = IsLongClip(assetPath);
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
