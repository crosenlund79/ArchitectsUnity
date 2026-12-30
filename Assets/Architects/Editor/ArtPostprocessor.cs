using UnityEditor;
using UnityEngine;

namespace Architects.Editor
{
    /// <summary>Import rules for fetched and generated art, keyed by folder and the _diff/_nor/_mask suffixes.</summary>
    sealed class ArtPostprocessor : AssetPostprocessor
    {
        const string Third = "Assets/Architects/ThirdParty/", Gen = "Assets/Architects/Art/Generated/";

        void OnPreprocessTexture()
        {
            var ti = (TextureImporter)assetImporter;
            if (assetPath.StartsWith(Third))
            {
                ti.maxTextureSize = 2048;
                ti.anisoLevel = 6;
                if (assetPath.Contains("_nor.")) ti.textureType = TextureImporterType.NormalMap;
                else if (assetPath.Contains("_mask.")) ti.sRGBTexture = false;
                else if (assetPath.EndsWith("_diff.png")) { ti.alphaIsTransparency = true; ti.mipMapsPreserveCoverage = true; ti.alphaTestReferenceValue = .4f; }
            }
            else if (assetPath.StartsWith(Gen))
            {
                ti.anisoLevel = 6;
                bool wall = assetPath.Contains("wallpaper") || assetPath.Contains("clapboard") || assetPath.Contains("quarry_rock");
                if (assetPath.Contains("_nor.")) { ti.textureType = TextureImporterType.NormalMap; ti.wrapMode = TextureWrapMode.Repeat; return; }
                if (assetPath.Contains("_mask.")) { ti.sRGBTexture = false; ti.wrapMode = TextureWrapMode.Repeat; return; }
                ti.wrapMode = wall ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                if (assetPath.Contains("cookie")) { ti.sRGBTexture = false; return; }
                if (wall || assetPath.Contains("note_") || assetPath.Contains("drawing")) return;
                ti.alphaIsTransparency = true;
                if (assetPath.Contains("fir_bough") || assetPath.Contains("grass")) { ti.mipMapsPreserveCoverage = true; ti.alphaTestReferenceValue = .4f; }
            }
            else if (assetPath.StartsWith("Assets/Architects/Art/Tokens/"))
            {   // the cut is in the mesh, so alpha is only kept for reuse of the drawings
                bool face = assetPath.Contains("_portrait"); ti.maxTextureSize = 4096; ti.npotScale = TextureImporterNPOTScale.None; ti.wrapMode = TextureWrapMode.Clamp; ti.anisoLevel = 8; ti.mipMapBias = -.6f; ti.alphaSource = TextureImporterAlphaSource.None; ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.mipmapEnabled = true; if (face) ti.mipMapBias = 0;
            }
            else if (assetPath.StartsWith("Assets/Architects/Art/Icons/")) { ti.npotScale = TextureImporterNPOTScale.None; ti.wrapMode = TextureWrapMode.Clamp; ti.alphaIsTransparency = true; ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.mipmapEnabled = true; ti.mipMapBias = -.4f; }
            else if (assetPath.StartsWith("Assets/Architects/Art/Station/")) { ti.npotScale = TextureImporterNPOTScale.None; ti.wrapMode = TextureWrapMode.Clamp; ti.alphaSource = TextureImporterAlphaSource.None; ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.mipmapEnabled = true; ti.mipMapBias = -.5f; }
            else if (assetPath.Contains("/Branding/")) { ti.mipmapEnabled = false; ti.alphaIsTransparency = true; ti.npotScale = TextureImporterNPOTScale.None; }
        }

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Third)) return;
            var mi = (ModelImporter)assetImporter;
            mi.importCameras = mi.importLights = mi.importVisibility = false;
            if (assetPath.Contains("/Rocketbox/"))
            {
                mi.animationType = ModelImporterAnimationType.Human;
                mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                bool anim = assetPath.Contains("/Animations/");
                mi.importAnimation = anim;
                mi.materialImportMode = anim ? ModelImporterMaterialImportMode.None : ModelImporterMaterialImportMode.ImportStandard;
                mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
            }
            else
            {
                mi.animationType = ModelImporterAnimationType.None;
                mi.importAnimation = false;
                mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
            }
        }

        void OnPreprocessAnimation()
        {
            if (!assetPath.Contains("/Rocketbox/Animations/")) return;
            var mi = (ModelImporter)assetImporter;
            var clips = mi.defaultClipAnimations;
            foreach (var c in clips)
            {
                c.name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
                c.loopTime = !(c.name.Contains("crouch_in") || c.name.Contains("crouch_out") || c.name.Contains("door") || c.name.Contains("picture"));
                c.lockRootRotation = c.lockRootHeightY = c.lockRootPositionXZ = true;   // we move characters along the grid ourselves
                c.keepOriginalOrientation = c.keepOriginalPositionY = true;
                c.keepOriginalPositionXZ = false;
            }
            mi.clipAnimations = clips;
        }

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/Architects/Audio/")) return;
            var ai = (AudioImporter)assetImporter;
            var s = ai.defaultSampleSettings;
            bool bed = new System.IO.FileInfo(assetPath).Length > 90_000;
            s.loadType = bed ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = .8f;
            ai.defaultSampleSettings = s;
        }
    }
}
