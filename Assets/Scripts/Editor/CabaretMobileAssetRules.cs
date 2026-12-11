using UnityEditor;
using UnityEngine;

namespace CabaretClub.Editor
{
    /// <summary>
    /// Enforces mobile ASTC texture compression and Vorbis streaming audio rules across Cabaret Club Mobile.
    /// </summary>
    public class CabaretMobileAssetRules : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            var importer = (TextureImporter)assetImporter;
            string p = assetPath.Replace("\\", "/");

            bool isUI = p.Contains("/Resources/UI/") || p.Contains("/Resources/VFX/");
            bool isRoomAtlas = p.Contains("/ClubRooms/") && (p.EndsWith(".png") || p.EndsWith(".jpg"));
            bool is3DAtlas = p.Contains("/HostessModels") || p.Contains("/CustomerModels") || p.Contains("/Props3D/") || p.Contains("/Assets/Models/");

            if (!isUI && !isRoomAtlas && !is3DAtlas)
                return;

            int maxSize = isUI ? 1024 : (isRoomAtlas ? 2048 : 1024);
            TextureImporterFormat fmt = isUI ? TextureImporterFormat.ASTC_4x4 : TextureImporterFormat.ASTC_6x6;
            importer.mipmapEnabled = !isUI;

            ApplyPlatformTex(importer, "Android", maxSize, fmt);
            ApplyPlatformTex(importer, "iPhone", maxSize, fmt);
        }

        private static void ApplyPlatformTex(TextureImporter importer, string platform, int maxSize, TextureImporterFormat fmt)
        {
            var s = importer.GetPlatformTextureSettings(platform);
            s.overridden = true;
            s.maxTextureSize = maxSize;
            s.format = fmt;
            s.compressionQuality = 50;
            importer.SetPlatformTextureSettings(s);
        }

        private void OnPreprocessAudio()
        {
            var importer = (AudioImporter)assetImporter;
            string p = assetPath.Replace("\\", "/");
            if (!p.Contains("/Audio/")) return;

            bool isBgm = p.Contains("/Audio/Music/") || p.Contains("BGM_");
            var def = importer.defaultSampleSettings;
            def.loadType = isBgm ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            def.compressionFormat = isBgm ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
            def.quality = isBgm ? 0.70f : 0.85f;
            importer.defaultSampleSettings = def;
            importer.loadInBackground = isBgm;
        }
    }
}
