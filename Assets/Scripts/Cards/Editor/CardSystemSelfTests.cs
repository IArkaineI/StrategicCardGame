// Dosya: Assets/Scripts/Cards/Editor/CardSystemSelfTests.cs
// Kart sisteminin testleri (Core modelleriyle). Unity'de: Tools → Card System → Run Self Tests.

using System;
using System.Collections.Generic;
using System.Linq;
using Core;
using UnityEngine;

namespace StrategicCardGame.Cards.EditorTools
{
    public static class CardSystemSelfTests
    {
        public sealed class Result
        {
            public string Name;
            public bool Passed;
            public string Message;
        }

        public static List<Result> RunAll()
        {
            var results = new List<Result>();
            Run(results, "Deste 25 kart, iki oyuncuda aynı içerik", Test_DeckComposition);
            Run(results, "Instance kimlikleri benzersiz", Test_UniqueInstanceIds);
            Run(results, "Karıştırma kart kaybetmez, desteler bağımsız", Test_ShuffleIndependent);
            Run(results, "10 kart çekince el 10 / deste 15", Test_InitialDraw);
            Run(results, "Boş desteden çekmek güvenli", Test_EmptyDeckDraw);
            Run(results, "Mulligan: 3 hak, 4. reddedilir, el 10 kalır", Test_MulliganLimit);
            Run(results, "Mulligan: değiştirilen kopya tekrar çekilmez", Test_MulliganNoRedraw);
            Run(results, "Mulligan bitince deste 15, biten oyuncu değiştiremez", Test_MulliganFinish);
            Run(results, "Damage: rakip karta hasar, 0 güçte yok edilir", Test_Damage);
            Run(results, "Damage: geçersiz hedef ya da hedef yok = etkisiz", Test_DamageInvalidTarget);
            Run(results, "Boost: diğer dost karta güç, kendine değil", Test_Boost);
            Run(results, "AreaDamage: rakip sahanın tamamı", Test_AreaDamage);
            Run(results, "AreaBoost: oynanan kart hariç dost kartlar", Test_AreaBoost);
            Run(results, "DrawCard: kart çeker, boş destede etkisiz", Test_DrawCard);
            return results;
        }

        // ---------------- deste ve mulligan ----------------

        private static void Test_DeckComposition()
        {
            var m = NewMatch(1);
            foreach (var p in m.Players)
            {
                Check(p.Deck.Count == 25, $"Oyuncu {p.PlayerId} destesi {p.Deck.Count} kart");
                Check(p.Deck.All(c => c.currentZone == CardZone.Deck), "Bölge Deck değil");
            }
            var a = m.Players[0].Deck.Select(c => c.cardId).OrderBy(x => x);
            var b = m.Players[1].Deck.Select(c => c.cardId).OrderBy(x => x);
            Check(a.SequenceEqual(b), "İki destenin içeriği farklı");
            foreach (var spec in StarterDeckData.Cards)
                Check(m.Players[0].Deck.Count(c => c.cardId == spec.Id) == spec.Count, $"{spec.Id} adedi yanlış");
        }

        private static void Test_UniqueInstanceIds()
        {
            var m = NewMatch(2);
            var ids = m.Players.SelectMany(p => p.Deck).Select(c => c.instanceId).ToList();
            Check(ids.Count == 50, "Toplam 50 kopya olmalı");
            Check(ids.Distinct().Count() == ids.Count, "Aynı instanceId iki kez var");
        }

        private static void Test_ShuffleIndependent()
        {
            var m = NewMatch(3);
            var order0 = string.Join(",", m.Players[0].Deck.Select(c => c.cardId));
            var order1 = string.Join(",", m.Players[1].Deck.Select(c => c.cardId));
            Check(order0 != order1, "İki deste aynı sırada");

            var list = m.Players[0].Deck.ToList();
            var before = list.Select(c => c.instanceId).OrderBy(x => x).ToList();
            DeckManager.Shuffle(list, new System.Random(99));
            Check(before.SequenceEqual(list.Select(c => c.instanceId).OrderBy(x => x)), "Karıştırma kart kaybetti");
        }

        private static void Test_InitialDraw()
        {
            var p = NewMatch(4).Players[0];
            int drawn = DeckManager.Draw(p, 10);
            Check(drawn == 10, $"Çekilen {drawn}");
            Check(p.Hand.Count == 10 && p.Deck.Count == 15, $"El {p.Hand.Count} / deste {p.Deck.Count}");
            Check(p.Hand.All(c => c.currentZone == CardZone.Hand), "Eldeki kartın bölgesi Hand değil");
        }

        private static void Test_EmptyDeckDraw()
        {
            var p = NewMatch(5).Players[0];
            DeckManager.Draw(p, 25);
            Check(p.Deck.Count == 0, "Deste boşalmadı");
            Check(DeckManager.Draw(p, 3) == 0 && p.Hand.Count == 25, "Boş desteden kart çekildi");
        }

        private static void Test_MulliganLimit()
        {
            var m = NewMatch(6);
            var p = m.Players[0];
            DeckManager.Draw(p, 10);
            for (int i = 0; i < 3; i++)
                Check(MulliganManager.TrySwap(p, p.Hand[0].instanceId), $"{i + 1}. mulligan reddedildi");
            Check(p.MulligansRemaining == 0, "Hak sayısı 0 olmalı");
            Check(!MulliganManager.TrySwap(p, p.Hand[0].instanceId), "4. mulligan kabul edildi");
            Check(p.Hand.Count == 10, $"El {p.Hand.Count} kart");
            Check(!MulliganManager.TrySwap(m.Players[1], "olmayan-kart"), "Elde olmayan kart kabul edildi");
        }

        private static void Test_MulliganNoRedraw()
        {
            var p = NewMatch(7).Players[0];
            DeckManager.Draw(p, 10);
            var swapped = new List<string>();
            for (int i = 0; i < 3; i++)
            {
                var id = p.Hand[0].instanceId;
                swapped.Add(id);
                MulliganManager.TrySwap(p, id);
                Check(p.Hand.All(c => !swapped.Contains(c.instanceId)), "Değiştirilen kopya ele geri geldi");
            }
            Check(p.MulliganBuffer.Count == 3, "Geçici alanda 3 kart olmalı");
        }

        private static void Test_MulliganFinish()
        {
            var p = NewMatch(8).Players[0];
            DeckManager.Draw(p, 10);
            MulliganManager.TrySwap(p, p.Hand[0].instanceId);
            MulliganManager.TrySwap(p, p.Hand[0].instanceId);
            MulliganManager.Finish(p, new System.Random(1));
            Check(p.IsMulliganDone, "Mulligan bitmiş sayılmadı");
            Check(p.MulliganBuffer.Count == 0, "Geçici alan boşalmadı");
            Check(p.Deck.Count == 15 && p.Hand.Count == 10, $"El {p.Hand.Count} / deste {p.Deck.Count}");
            Check(!MulliganManager.TrySwap(p, p.Hand[0].instanceId), "Biten oyuncu mulligan yapabildi");
        }

        // ---------------- yetenekler ----------------

        private static void Test_Damage()
        {
            var b = new Boards();
            var target = b.Put(b.Enemy, "akhilleus");          // 7
            var helios = b.Put(b.Own, "helios");               // 2 hasar
            b.Resolve(helios, target.instanceId);
            Check(target.currentPower == 5, $"Akhilleus gücü {target.currentPower}, 5 olmalı");

            var weak = b.Put(b.Enemy, "kirke");                // 1
            var helios2 = b.Put(b.Own, "helios");
            b.Resolve(helios2, weak.instanceId);
            Check(!b.Enemy.Contains(weak) && weak.isDestroyed, "0 güçlü kart yok edilmedi");
            Check(weak.currentZone == CardZone.Graveyard, "Bölge Graveyard değil");
        }

        private static void Test_DamageInvalidTarget()
        {
            var b = new Boards();
            var mine = b.Put(b.Own, "kerberos");
            var theirs = b.Put(b.Enemy, "kerberos");
            var medusa = b.Put(b.Own, "medusa");
            b.Resolve(medusa, mine.instanceId);
            b.Resolve(medusa, null);
            b.Resolve(medusa, "yok-boyle-kart");
            Check(mine.currentPower == 6 && theirs.currentPower == 6, "Geçersiz hedefte güç değişti");
        }

        private static void Test_Boost()
        {
            var b = new Boards();
            var pegasus = b.Put(b.Own, "pegasus");             // 4
            var athena = b.Put(b.Own, "athena");               // +3
            b.Resolve(athena, athena.instanceId);
            Check(athena.currentPower == 3, "Athena kendini güçlendirdi");
            b.Resolve(athena, pegasus.instanceId);
            Check(pegasus.currentPower == 7, $"Pegasus gücü {pegasus.currentPower}, 7 olmalı");
        }

        private static void Test_AreaDamage()
        {
            var b = new Boards();
            var weak = b.Put(b.Enemy, "kirke");                // 1 -> yok olur
            var strong = b.Put(b.Enemy, "akhilleus");          // 7 -> 6
            var mine = b.Put(b.Own, "akhilleus");
            var hydra = b.Put(b.Own, "hydra");
            b.Resolve(hydra, null);
            Check(strong.currentPower == 6, "Rakip karta hasar gitmedi");
            Check(weak.isDestroyed && !b.Enemy.Contains(weak), "Ölen kart yok edilmedi");
            Check(mine.currentPower == 7 && hydra.currentPower == 4, "Dost kartlar hasar aldı");
        }

        private static void Test_AreaBoost()
        {
            var b = new Boards();
            var a = b.Put(b.Own, "pegasus");                   // 4 -> 5
            var c = b.Put(b.Own, "kerberos");                  // 6 -> 7
            var enemy = b.Put(b.Enemy, "kerberos");
            var poseidon = b.Put(b.Own, "poseidon");           // 5 kalır
            b.Resolve(poseidon, null);
            Check(a.currentPower == 5 && c.currentPower == 7, "Dost kartlar güçlenmedi");
            Check(poseidon.currentPower == 5, "Poseidon kendini güçlendirdi");
            Check(enemy.currentPower == 6, "Rakip kart güçlendi");
        }

        private static void Test_DrawCard()
        {
            var m = NewMatch(14);
            var b = new Boards { Owner = m.Players[0] };
            DeckManager.Draw(b.Owner, 10);
            var kirke = b.Put(b.Own, "kirke");
            int hand = b.Owner.Hand.Count, deck = b.Owner.Deck.Count;
            b.Resolve(kirke, null);
            Check(b.Owner.Hand.Count == hand + 1 && b.Owner.Deck.Count == deck - 1, "Kirke kart çekmedi");

            DeckManager.Draw(b.Owner, 100);
            hand = b.Owner.Hand.Count;
            b.Resolve(b.Put(b.Own, "kirke"), null);
            Check(b.Owner.Hand.Count == hand, "Boş desteden kart çekildi");
        }

        // ---------------- yardımcılar ----------------

        private sealed class CheckFailed : Exception { public CheckFailed(string m) : base(m) { } }

        private static void Check(bool condition, string message)
        {
            if (!condition) throw new CheckFailed(message);
        }

        private static void Run(List<Result> results, string name, Action test)
        {
            try { test(); results.Add(new Result { Name = name, Passed = true }); }
            catch (Exception e)
            {
                results.Add(new Result { Name = name, Passed = false, Message = e is CheckFailed ? e.Message : e.ToString() });
            }
        }

        private static Dictionary<string, CardData> _cards;

        private static CardData Data(string id)
        {
            if (_cards == null)
            {
                _cards = new Dictionary<string, CardData>();
                foreach (var spec in StarterDeckData.Cards)
                {
                    var data = ScriptableObject.CreateInstance<CardData>();
                    StarterDeckData.Apply(spec, data);
                    _cards[spec.Id] = data;
                }
            }
            return _cards[id];
        }

        private sealed class TestMatch
        {
            public PlayerCards[] Players;
        }

        /// <summary>Asset'lere dokunmadan bellekte bir deste ve iki oyuncu kurar.</summary>
        private static TestMatch NewMatch(int seed)
        {
            var deck = ScriptableObject.CreateInstance<CardDeck>();
            foreach (var spec in StarterDeckData.Cards)
                deck.entries.Add(new CardDeckEntry { card = Data(spec.Id), count = spec.Count });

            var players = new[] { new PlayerCards(0), new PlayerCards(1) };
            for (int i = 0; i < 2; i++)
            {
                DeckManager.BuildDeck(players[i], deck);
                DeckManager.Shuffle(players[i].Deck, new System.Random(seed + i * 1000));
                players[i].MulligansRemaining = 3;
            }
            return new TestMatch { Players = players };
        }

        /// <summary>Testler için iki saha (Core'daki BoardManager'ın yerine).</summary>
        private sealed class Boards
        {
            public readonly List<CardInstance> Own = new List<CardInstance>();
            public readonly List<CardInstance> Enemy = new List<CardInstance>();
            public PlayerCards Owner = new PlayerCards(0);

            public CardInstance Put(List<CardInstance> board, string cardId)
            {
                var card = new CardInstance(cardId, Data(cardId).basePower);
                card.ChangeZone(CardZone.Board);
                board.Add(card);
                return card;
            }

            public void Resolve(CardInstance played, string targetId) =>
                AbilityResolver.Resolve(Data(played.cardId), played, targetId, Own, Enemy, Owner);
        }
    }
}
