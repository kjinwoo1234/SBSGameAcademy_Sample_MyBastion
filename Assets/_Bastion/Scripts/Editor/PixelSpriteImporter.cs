using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace Bastion.EditorTools
{
    /// <summary>
    /// Assets/ThirdParty에 새로 넣은 PNG를 도트 그림 설정으로 가져온다.
    /// 가로로 긴 시트는 높이와 같은 정사각형 프레임으로 자른다. 이미 가져온 그림의 설정은 건드리지 않는다.
    /// </summary>
    public sealed class PixelSpriteImporter : AssetPostprocessor
    {
        const string Folder = "Assets/ThirdParty/";
        const float PixelsPerUnit = 16f;

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder) || !assetImporter.importSettingsMissing)
                return;

            var importer = (TextureImporter)assetImporter;
            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            bool isSheet = width > height && width % height == 0;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = isSheet ? SpriteImportMode.Multiple : SpriteImportMode.Single;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            if (isSheet)
                Slice(importer, width / height, height);
        }

        static void Slice(TextureImporter importer, int count, int size)
        {
            var factories = new SpriteDataProviderFactories();
            factories.Init();
            var provider = factories.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();

            string name = Path.GetFileNameWithoutExtension(importer.assetPath);
            var rects = new List<SpriteRect>();
            for (int i = 0; i < count; i++)
            {
                rects.Add(new SpriteRect
                {
                    name = $"{name}_{i}",
                    spriteID = GUID.Generate(),
                    rect = new Rect(i * size, 0, size, size),
                    alignment = SpriteAlignment.BottomCenter,
                    pivot = new Vector2(0.5f, 0f)
                });
            }
            provider.SetSpriteRects(rects.ToArray());
            provider.Apply();
        }
    }
}
