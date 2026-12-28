using UnityEditor;
using UnityEngine;

/// Les bruitages courts restent prêts en mémoire ; les voix y restent compressées ; musiques et ambiances sont lues au fil de l'eau : un PC de 8 Go ne s'en aperçoit pas.
class ImportSons : AssetPostprocessor
{
    void OnPreprocessAudio()
    {
        if (!assetPath.Contains("Resources/Sons/")) return; var i = (AudioImporter)assetImporter; var n = System.IO.Path.GetFileName(assetPath); var s = i.defaultSampleSettings; bool long_ = n.StartsWith("mus_") || n.StartsWith("amb_"), voix = assetPath.Contains("/Voix/");
        s.loadType = long_ ? AudioClipLoadType.Streaming : voix || n.StartsWith("switch_marche") || n.StartsWith("cabine_moteur") || n.StartsWith("clavier") ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = long_ ? .45f : voix ? .55f : .75f; s.preloadAudioData = !voix && !long_; i.defaultSampleSettings = s; i.forceToMono = !long_; i.loadInBackground = voix || long_;
    }
}
