// Dosya: Assets/Scripts/Cards/Editor/CardSystemMenu.cs
// Unity menüsüne iki komut ekler:
//   Tools → Card System → Create Starter Deck Assets : 10 kart asset'i + 25 kartlık StarterDeck asset'i oluşturur
//   Tools → Card System → Run Self Tests              : kart sistemi testlerini çalıştırır, sonucu Console'a yazar
// Editor klasöründe olduğu için oyunun build'ine girmez.

using System.Collections.Generic;
using StrategicCardGame.Shared;
using UnityEditor;
using UnityEngine;

namespace StrategicCardGame.Cards.EditorTools
{
    public static class CardSystemMenu
    {
        private const string CardsFolder = "Assets/ScriptableObjects/Cards";
        private const string DecksFolder = "Assets/ScriptableObjects/Decks";
        private const string DeckPath = DecksFolder + "/StarterDeck.asset";

        [MenuItem("Tools/Card System/Create Starter Deck Assets")]
        public static void CreateStarterDeckAssets()
        {
            EnsureFolder("Assets", "ScriptableObjects");
            EnsureFolder("Assets/ScriptableObjects", "Cards");
            EnsureFolder("Assets/ScriptableObjects", "Decks");

            var entries = new List<DeckEntry>();
            foreach (var spec in StarterDeckData.Cards)
            {
                string path = $"{CardsFolder}/{spec.Id}.asset";
                var card = AssetDatabase.LoadAssetAtPath<CardData>(path);
                if (card == null)
                {
                    card = ScriptableObject.CreateInstance<CardData>();
                    StarterDeckData.Apply(spec, card);
                    AssetDatabase.CreateAsset(card, path);
                }
                // Var olan kartın değerlerine dokunulmaz: ekip Inspector'dan dengelemiş olabilir.
                entries.Add(new DeckEntry { Card = card, Count = spec.Count });
            }

            var deck = AssetDatabase.LoadAssetAtPath<DeckDefinition>(DeckPath);
            if (deck == null)
            {
                deck = ScriptableObject.CreateInstance<DeckDefinition>();
                deck.Entries = entries.ToArray();
                AssetDatabase.CreateAsset(deck, DeckPath);
            }
            else
            {
                deck.Entries = entries.ToArray();
                EditorUtility.SetDirty(deck);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            int total = 0;
            foreach (var e in deck.Entries) total += e.Count;
            Debug.Log($"[Card System] {entries.Count} kart türü ve {total} kartlık StarterDeck hazır: {DeckPath}");
            Selection.activeObject = deck;
        }

        [MenuItem("Tools/Card System/Run Self Tests")]
        public static void RunSelfTests()
        {
            var results = CardSystemSelfTests.RunAll();
            int passed = 0;
            foreach (var r in results)
            {
                if (r.Passed)
                {
                    passed++;
                    Debug.Log($"[Card System Test] GEÇTİ  - {r.Name}");
                }
                else
                {
                    Debug.LogError($"[Card System Test] KALDI - {r.Name}: {r.Message}");
                }
            }

            string summary = $"[Card System Test] {passed}/{results.Count} test geçti.";
            if (passed == results.Count) Debug.Log(summary);
            else Debug.LogError(summary);
        }

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{name}"))
                AssetDatabase.CreateFolder(parent, name);
        }
    }
}
