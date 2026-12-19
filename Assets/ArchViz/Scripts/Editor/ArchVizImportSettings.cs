using UnityEditor;

namespace ArchViz.EditorTools
{
    /// <summary>Import settings for the Maya FBX and the ArchViz textures.</summary>
    public class ArchVizImportSettings : AssetPostprocessor
    {
        void OnPreprocessModel()
        {
            if (!assetPath.Contains("ArchViz/Models")) return;
            var m = (ModelImporter)assetImporter;
            m.importCameras = false;
            m.importLights = false;
            m.importAnimation = false;
            m.useFileScale = true;
            m.generateSecondaryUV = true;   // lightmap UVs for baked lighting
            m.meshCompression = ModelImporterMeshCompression.Off;
            m.isReadable = false;
            m.importBlendShapes = false;
            m.importNormals = ModelImporterNormals.Import;
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.Contains("ArchViz/Textures")) return;
            var t = (TextureImporter)assetImporter;
            t.maxTextureSize = 2048;
            t.mipmapEnabled = true;
            t.anisoLevel = 8;
            if (assetPath.EndsWith("_nrm.png"))
                t.textureType = TextureImporterType.NormalMap;
        }
    }
}
