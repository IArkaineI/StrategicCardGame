// Dosya: Assets/Scripts/Cards/Editor/CardArtworkMenu.cs
// Unity menüsüne bir komut ekler:
//   Tools → Card System → Assign Card Artwork
// Assets/Art/Cards/<kartId>.png görsellerini Sprite yapar ve
// Assets/ScriptableObjects/Cards/<kartId>.asset kartının "Artwork" alanına bağlar.
// Görseli olmayan kartları Console'da listeler. Editor klasöründe olduğu için build'e girmez.

using System.Collections.Generic;
using Core;
using UnityEditor;
using UnityEngine;

namespace StrategicCardGame.Cards.EditorTools
{
    public static class CardArtworkMenu
    {
        private const string ArtFolder = "Assets/Art/Cards";
        private const string CardsFolder = "Assets/ScriptableObjects/Cards";

        [MenuItem("Tools/Card System/Assign Card Artwork")]
        public static void AssignArtwork()
        {
            int assigned = 0;
            var missing = new List<string>();

            foreach (var spec in StarterDeckData.Cards)
            {
                var card = AssetDatabase.LoadAssetAtPath<CardData>($"{CardsFolder}/{spec.Id}.asset");
                if (card == null)
                {
                    Debug.LogError($"[Card System] Kart dosyası yok: {spec.Id}. Önce 'Create Starter Deck Assets' çalıştırın.");
                    continue;
                }

                string imagePath = $"{ArtFolder}/{spec.Id}.png";
                if (!MakeSprite(imagePath))
                {
                    missing.Add(spec.Id);
                    continue;
                }

                card.artwork = AssetDatabase.LoadAssetAtPath<Sprite>(imagePath);
                EditorUtility.SetDirty(card);
                assigned++;
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[Card System] {assigned}/{StarterDeckData.Cards.Length} karta görsel bağlandı.");
            if (missing.Count > 0)
                Debug.LogWarning($"[Card System] Görseli olmayan kartlar: {string.Join(", ", missing)}");
        }

        // Görseli Sprite olarak içe aktarır. Dosya yoksa false döner.
        private static bool MakeSprite(string path)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) return false;

            if (importer.textureType != TextureImporterType.Sprite ||
                importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            return true;
        }
    }
}
