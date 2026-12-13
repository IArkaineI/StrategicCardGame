// Dosya: Assets/Scripts/Cards/Editor/CardSystemSelfTests.cs
// Kart sisteminin kendi kendine testleri (TEST_PLAN.md'deki kart maddeleri).
// Unity'de çalıştırmak için: Tools → Card System → Run Self Tests. Sonuçlar Console'a yazılır.
// Not: NUnit/Test Runner kullanılmadı, çünkü ortak kodlar Assembly-CSharp içinde ve test asmdef'i oraya erişemez.

using System;
using System.Collections.Generic;
using System.Linq;
using StrategicCardGame.Shared;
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
            Run(results, "Mulligan bitince deste 15, hazır olan değiştiremez", Test_MulliganFinish);
            Run(results, "Damage: rakip karta hasar, 0 güçte mezarlık", Test_Damage);
            Run(results, "Damage: geçersiz hedef ya da hedef yok = etkisiz", Test_DamageInvalidTarget);
            Run(results, "Boost: diğer dost karta güç, kendine değil", Test_Boost);
            Run(results, "AreaDamage: rakip sahanın tamamı", Test_AreaDamage);
            Run(results, "AreaBoost: oynanan kart hariç dost kartlar", Test_AreaBoost);
            Run(results, "DrawCard: kart çeker, boş destede etkisiz", Test_DrawCard);
            return results;
        }

        // ---------------- testler ----------------

        private static void Test_DeckComposition()
        {
            var state = NewMatch(1).State;
            foreach (var p in state.Players)
            {
                Check(p.Deck.Count == 25, $"Oyuncu {p.PlayerId} destesi {p.Deck.Count} kart");
                Check(p.Deck.All(c => c.OwnerId == p.PlayerId), "Sahip numarası yanlış");
                Check(p.Deck.All(c => c.Zone == CardZone.Deck), "Bölge Deck değil");
            }
            var a = state.Players[0].Deck.Select(c => c.CardId).OrderBy(x => x);
            var b = state.Players[1].Deck.Select(c => c.CardId).OrderBy(x => x);
            Check(a.SequenceEqual(b), "İki destenin içeriği farklı");
            foreach (var spec in StarterDeckData.Cards)
                Check(state.Players[0].Deck.Count(c => c.CardId == spec.Id) == spec.Count, $"{spec.Id} adedi yanlış");
        }

        private static void Test_UniqueInstanceIds()
        {
            var state = NewMatch(2).State;
            var ids = state.Players.SelectMany(p => p.Deck).Select(c => c.InstanceId).ToList();
            Check(ids.Count == 50, "Toplam 50 instance olmalı");
            Check(ids.Distinct().Count() == ids.Count, "Aynı InstanceId iki kez var");
        }

        private static void Test_ShuffleIndependent()
        {
            var state = NewMatch(3).State;
            var order0 = string.Join(",", state.Players[0].Deck.Select(c => c.CardId));
            var order1 = string.Join(",", state.Players[1].Deck.Select(c => c.CardId));
            Check(order0 != order1, "İki deste aynı sırada (bağımsız karıştırılmamış olabilir)");

            var list = state.Players[0].Deck.ToList();
            var before = list.Select(c => c.InstanceId).OrderBy(x => x).ToList();
            DeckManager.Shuffle(list, new System.Random(99));
            var after = list.Select(c => c.InstanceId).OrderBy(x => x).ToList();
            Check(before.SequenceEqual(after), "Karıştırma kart kaybetti veya ekledi");
        }

        private static void Test_InitialDraw()
        {
            var match = NewMatch(4); var system = match.System; var state = match.State;
            var p = state.Players[0];
            int drawn = system.Draw(p, GameConfig.StartingHandSize);
            Check(drawn == 10, $"Çekilen {drawn}");
            Check(p.Hand.Count == 10 && p.Deck.Count == 15, $"El {p.Hand.Count} / deste {p.Deck.Count}");
            Check(p.Hand.All(c => c.Zone == CardZone.Hand), "Eldeki kartın bölgesi Hand değil");
        }

        private static void Test_EmptyDeckDraw()
        {
            var match = NewMatch(5); var system = match.System; var state = match.State;
            var p = state.Players[0];
            system.Draw(p, 25);
            Check(p.Deck.Count == 0, "Deste boşalmadı");
            int drawn = system.Draw(p, 3);
            Check(drawn == 0 && p.Hand.Count == 25, "Boş desteden kart çekildi");
        }

        private static void Test_MulliganLimit()
        {
            var match = NewMatch(6); var system = match.System; var state = match.State;
            var p = state.Players[0];
            system.Draw(p, 10);
            for (int i = 0; i < 3; i++)
                Check(system.Mulligan(p, p.Hand[0].InstanceId), $"{i + 1}. mulligan reddedildi");
            Check(p.MulligansRemaining == 0, "Hak sayısı 0 olmalı");
            Check(!system.Mulligan(p, p.Hand[0].InstanceId), "4. mulligan kabul edildi");
            Check(p.Hand.Count == 10, $"El {p.Hand.Count} kart");
            Check(!system.Mulligan(state.Players[1], "olmayan-kart"), "Elde olmayan kart kabul edildi");
        }

        private static void Test_MulliganNoRedraw()
        {
            var match = NewMatch(7); var system = match.System; var state = match.State;
            var p = state.Players[0];
            system.Draw(p, 10);
            var swapped = new List<string>();
            for (int i = 0; i < 3; i++)
            {
                var id = p.Hand[0].InstanceId;
                swapped.Add(id);
                system.Mulligan(p, id);
                Check(p.Hand.All(c => !swapped.Contains(c.InstanceId)), "Değiştirilen kopya ele geri geldi");
            }
            Check(p.MulliganBuffer.Count == 3, "Geçici alanda 3 kart olmalı");
            Check(p.MulliganBuffer.All(c => c.Zone == CardZone.MulliganBuffer), "Geçici alan bölgesi yanlış");
        }

        private static void Test_MulliganFinish()
        {
            var match = NewMatch(8); var system = match.System; var state = match.State;
            var p = state.Players[0];
            system.Draw(p, 10);
            system.Mulligan(p, p.Hand[0].InstanceId);
            system.Mulligan(p, p.Hand[0].InstanceId);
            system.FinishMulligan(p, new System.Random(1));
            Check(p.IsReady, "Oyuncu hazır olmadı");
            Check(p.MulliganBuffer.Count == 0, "Geçici alan boşalmadı");
            Check(p.Deck.Count == 15 && p.Hand.Count == 10, $"El {p.Hand.Count} / deste {p.Deck.Count}");
            Check(p.Deck.All(c => c.Zone == CardZone.Deck), "Desteye dönen kartın bölgesi yanlış");
            Check(!system.Mulligan(p, p.Hand[0].InstanceId), "Hazır oyuncu mulligan yapabildi");
        }

        private static void Test_Damage()
        {
            var match = NewMatch(9); var system = match.System; var state = match.State;
            var me = state.Players[0]; var enemy = state.Players[1];
            var knight = PutOnBoard(enemy, "akhilleus");      // 7
            var archer = PutOnBoard(me, "helios");         // 2 hasar
            system.ResolveAbility(state, archer, knight.InstanceId);
            Check(knight.CurrentPower == 5, $"Akhilleus gücü {knight.CurrentPower}, 5 olmalı");

            var spy = PutOnBoard(enemy, "kirke");            // 1 güç
            var archer2 = PutOnBoard(me, "helios");
            system.ResolveAbility(state, archer2, spy.InstanceId);
            Check(!enemy.Board.Contains(spy) && enemy.Graveyard.Contains(spy), "0 güçlü kart mezarlığa gitmedi");
            Check(spy.Zone == CardZone.Graveyard, "Bölge Graveyard değil");
        }

        private static void Test_DamageInvalidTarget()
        {
            var match = NewMatch(10); var system = match.System; var state = match.State;
            var me = state.Players[0]; var enemy = state.Players[1];
            var myGuard = PutOnBoard(me, "kerberos");
            var enemyGuard = PutOnBoard(enemy, "kerberos");
            var assassin = PutOnBoard(me, "medusa");
            system.ResolveAbility(state, assassin, myGuard.InstanceId);   // kendi kartı: geçersiz
            system.ResolveAbility(state, assassin, null);                  // hedef yok
            system.ResolveAbility(state, assassin, "yok-boyle-kart");
            Check(myGuard.CurrentPower == 6 && enemyGuard.CurrentPower == 6, "Geçersiz hedefte güç değişti");
        }

        private static void Test_Boost()
        {
            var match = NewMatch(11); var system = match.System; var state = match.State;
            var me = state.Players[0];
            var infantry = PutOnBoard(me, "pegasus");     // 4
            var healer = PutOnBoard(me, "athena");         // +3
            system.ResolveAbility(state, healer, healer.InstanceId);
            Check(healer.CurrentPower == 3, "Athena kendini güçlendirdi");
            system.ResolveAbility(state, healer, infantry.InstanceId);
            Check(infantry.CurrentPower == 7, $"Pegasus gücü {infantry.CurrentPower}, 7 olmalı");
        }

        private static void Test_AreaDamage()
        {
            var match = NewMatch(12); var system = match.System; var state = match.State;
            var me = state.Players[0]; var enemy = state.Players[1];
            var spy = PutOnBoard(enemy, "kirke");            // 1 -> ölür
            var knight = PutOnBoard(enemy, "akhilleus");      // 7 -> 6
            var myKnight = PutOnBoard(me, "akhilleus");
            var mage = PutOnBoard(me, "hydra");
            system.ResolveAbility(state, mage, null);
            Check(knight.CurrentPower == 6, "Rakip Akhilleus'a hasar gitmedi");
            Check(enemy.Graveyard.Contains(spy) && !enemy.Board.Contains(spy), "Ölen kart mezarlığa gitmedi");
            Check(myKnight.CurrentPower == 7 && mage.CurrentPower == 4, "Dost kartlar hasar aldı");
        }

        private static void Test_AreaBoost()
        {
            var match = NewMatch(13); var system = match.System; var state = match.State;
            var me = state.Players[0]; var enemy = state.Players[1];
            var a = PutOnBoard(me, "pegasus");            // 4 -> 5
            var b = PutOnBoard(me, "kerberos");               // 6 -> 7
            var enemyCard = PutOnBoard(enemy, "kerberos");
            var commander = PutOnBoard(me, "poseidon");   // 5 kalır
            system.ResolveAbility(state, commander, null);
            Check(a.CurrentPower == 5 && b.CurrentPower == 7, "Dost kartlar güçlenmedi");
            Check(commander.CurrentPower == 5, "Poseidon kendini güçlendirdi");
            Check(enemyCard.CurrentPower == 6, "Rakip kart güçlendi");
        }

        private static void Test_DrawCard()
        {
            var match = NewMatch(14); var system = match.System; var state = match.State;
            var me = state.Players[0];
            system.Draw(me, 10);
            var spy = PutOnBoard(me, "kirke");
            int handBefore = me.Hand.Count, deckBefore = me.Deck.Count;
            system.ResolveAbility(state, spy, null);
            Check(me.Hand.Count == handBefore + 1 && me.Deck.Count == deckBefore - 1, "Kirke kart çekmedi");

            system.Draw(me, 100);
            int hand = me.Hand.Count;
            var spy2 = PutOnBoard(me, "kirke");
            system.ResolveAbility(state, spy2, null);
            Check(me.Hand.Count == hand, "Boş desteden kart çekildi");
        }

        // ---------------- yardımcılar ----------------

        private sealed class CheckFailed : Exception { public CheckFailed(string m) : base(m) { } }

        private static void Check(bool condition, string message)
        {
            if (!condition) throw new CheckFailed(message);
        }

        private static void Run(List<Result> results, string name, Action test)
        {
            try
            {
                test();
                results.Add(new Result { Name = name, Passed = true });
            }
            catch (Exception e)
            {
                results.Add(new Result { Name = name, Passed = false, Message = e is CheckFailed ? e.Message : e.ToString() });
            }
        }

        private sealed class TestMatch
        {
            public CardSystem System;
            public MatchState State;
        }

        /// <summary>Asset'lere dokunmadan bellekte bir deste ve iki oyunculu maç kurar.</summary>
        private static TestMatch NewMatch(int seed)
        {
            var deck = ScriptableObject.CreateInstance<DeckDefinition>();
            var entries = new List<DeckEntry>();
            foreach (var spec in StarterDeckData.Cards)
            {
                var data = ScriptableObject.CreateInstance<CardData>();
                StarterDeckData.Apply(spec, data);
                entries.Add(new DeckEntry { Card = data, Count = spec.Count });
            }
            deck.Entries = entries.ToArray();

            var system = new CardSystem(deck);
            var state = new MatchState();
            system.InitializeDeck(state.Players[0], deck, new System.Random(seed));
            system.InitializeDeck(state.Players[1], deck, new System.Random(seed + 1000));
            return new TestMatch { System = system, State = state };
        }

        private static int _testSerial;

        /// <summary>Test için sahaya doğrudan bir kart koyar (Core'un yapacağı işi taklit eder).</summary>
        private static CardInstance PutOnBoard(PlayerState player, string cardId)
        {
            var spec = StarterDeckData.Cards.First(c => c.Id == cardId);
            var card = new CardInstance
            {
                InstanceId = $"test-{player.PlayerId}-{cardId}-{++_testSerial}",
                CardId = cardId,
                OwnerId = player.PlayerId,
                CurrentPower = spec.Power,
                Zone = CardZone.Board
            };
            player.Board.Add(card);
            return card;
        }
    }
}
