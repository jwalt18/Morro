using UnityEditor;
using UnityEngine;

// Editor-only. Runs automatically whenever Unity imports an audio file.
// Music under Resources/Music streams from disk (instead of being fully decompressed into memory),
// so 8+ long tracks don't cost hundreds of MB. Short sound effects keep Unity's defaults.
public class AudioImportRules : AssetPostprocessor
{
    void OnPreprocessAudio()
    {
        if (!assetPath.Contains("/Resources/Music/")) return;

        var importer = (AudioImporter)assetImporter;
        var s = importer.defaultSampleSettings;
        s.loadType = AudioClipLoadType.Streaming;
        s.compressionFormat = AudioCompressionFormat.Vorbis;
        s.quality = 0.6f;
        importer.defaultSampleSettings = s;
        importer.loadInBackground = true;
    }
}
