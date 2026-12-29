using UnityEditor;
using UnityEngine;

// Keeps music compressed in memory: a few minutes of uncompressed music would use tens of megabytes on a phone.
public sealed class MusicImportSettings : AssetPostprocessor
{
    private void OnPreprocessAudio()
    {
        if (!assetPath.StartsWith("Assets/Resources/audio/music/"))
        {
            return;
        }

        AudioImporter importer = (AudioImporter)assetImporter;
        AudioImporterSampleSettings settings = importer.defaultSampleSettings;
        settings.loadType = AudioClipLoadType.CompressedInMemory;
        settings.compressionFormat = AudioCompressionFormat.Vorbis;
        settings.quality = 0.6f;
        importer.defaultSampleSettings = settings;
        importer.loadInBackground = true;
    }
}