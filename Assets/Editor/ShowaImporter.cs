using System;
using UnityEditor;
using UnityEngine;

namespace Shiosai.Editor
{
    public sealed class ShowaImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if(!assetPath.StartsWith("Assets/Resources/Showa/",StringComparison.Ordinal)) return;
            var importer=(TextureImporter)assetImporter;
            importer.sRGBTexture=!(assetPath.EndsWith("_arm.jpg")||assetPath.EndsWith("_nor_gl.jpg"));
            importer.npotScale=TextureImporterNPOTScale.None;
            importer.mipmapEnabled=true;
            importer.anisoLevel=6;
            importer.filterMode=FilterMode.Trilinear;
            importer.textureCompression=TextureImporterCompression.CompressedHQ;
        }
    }
}
