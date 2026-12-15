using NUnit.Framework;
using UnityEngine;
using Core;
using System.Reflection;
using System.Collections.Generic;

namespace Tests.EditMode.Tests
{
    [TestFixture]
    public class GameMechanicsTests
    {
        [SetUp]
        public void SetUp()
        {
            GameEvents.ClearAllEvents();
        }

        [TearDown]
        public void TearDown()
        {
            GameEvents.ClearAllEvents();
        }

        // Helper: Awake() metodunu manuel çağır
        private void ForceAwake(MonoBehaviour mb)
        {
            var awake = mb.GetType().GetMethod("Awake",
                BindingFlags.NonPublic | BindingFlags.Instance);
            awake?.Invoke(mb, null);
        }

        // ========== CardInstance Tests ==========

        [Test]
        public void CardInstance_ModifyPower_PositiveIncreases()
        {
            var card = new CardInstance("test", 5);
            card.ModifyPower(3);
            Assert.AreEqual(8, card.currentPower);
        }

        [Test]
        public void CardInstance_ModifyPower_NegativeDoesNotGoBelowZero()
        {
            var card = new CardInstance("test", 5);
            card.ModifyPower(-10);
            Assert.AreEqual(0, card.currentPower);
        }

        [Test]
        public void CardInstance_Destroy_SetsFlag()
        {
            var card = new CardInstance("test", 5);
            card.Destroy();
            Assert.IsTrue(card.isDestroyed);
            Assert.AreEqual(CardZone.Graveyard, card.currentZone);
        }

        [Test]
        public void CardInstance_ChangeZone_UpdatesZone()
        {
            var card = new CardInstance("test", 5);
            card.ChangeZone(CardZone.Hand);
            Assert.AreEqual(CardZone.Hand, card.currentZone);
        }

        // ========== TurnManager Tests ==========

        [Test]
        public void TurnManager_SetFirstPlayer_SetsCorrectPlayer()
        {
            var go = new GameObject("Test");
            var tm = go.AddComponent<TurnManager>();
            ForceAwake(tm);
            tm.SetFirstPlayer(1);
            Assert.AreEqual(1, tm.CurrentPlayerId);
            Object.DestroyImmediate(go);
        }

        [Test]
        public void TurnManager_EndTurn_SwitchesPlayer()
        {
            var go = new GameObject("Test");
            var tm = go.AddComponent<TurnManager>();
            ForceAwake(tm);
            tm.SetFirstPlayer(0);
            tm.StartTurn();
            tm.EndTurn();
            Assert.AreEqual(1, tm.CurrentPlayerId);
            Object.DestroyImmediate(go);
        }

        [Test]
        public void TurnManager_Pass_SetsFlag()
        {
            var go = new GameObject("Test");
            var tm = go.AddComponent<TurnManager>();
            ForceAwake(tm);
            tm.SetFirstPlayer(0);
            tm.StartTurn();
            tm.Pass(0);
            Assert.IsTrue(tm.HasPassed(0));
            Assert.IsFalse(tm.HasPassed(1));
            Object.DestroyImmediate(go);
        }

        [Test]
        public void TurnManager_BothPlayersPassed_ReturnsTrue()
        {
            var go = new GameObject("Test");
            var tm = go.AddComponent<TurnManager>();
            ForceAwake(tm);
            tm.SetFirstPlayer(0);
            tm.StartTurn();
            tm.Pass(0);
            tm.Pass(1);
            Assert.IsTrue(tm.BothPlayersPassed());
            Object.DestroyImmediate(go);
        }

        [Test]
        public void TurnManager_EndTurn_SkipsPassedPlayer()
        {
            var go = new GameObject("Test");
            var tm = go.AddComponent<TurnManager>();
            ForceAwake(tm);
            tm.SetFirstPlayer(0);
            tm.StartTurn();
            tm.Pass(0);
            tm.EndTurn(); // sıra 1. indeksli oyuncuya geçer
            tm.EndTurn(); // rakip pas geçtiği için sıra onda kalır
            Assert.AreEqual(1, tm.CurrentPlayerId);
            Object.DestroyImmediate(go);
        }

        // ========== Kural Testleri ==========

        private static void SetField(object target, string name, object value)
        {
            target.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(target, value);
        }

        // Playing durumunda, sırası 0. oyuncuda olan bir GameEngine kurar
        private GameEngine CreateEngine(GameObject go, out TurnManager tm)
        {
            var gm = go.AddComponent<GameManager>();
            var engine = go.AddComponent<GameEngine>();
            tm = go.AddComponent<TurnManager>();
            ForceAwake(tm);
            tm.SetFirstPlayer(0);
            tm.StartTurn();

            SetField(gm, "currentState", GameState.Playing);
            SetField(engine, "gameManager", gm);
            SetField(engine, "turnManager", tm);
            return engine;
        }

        private static CardInstance CardInHand()
        {
            var card = new CardInstance("test", 5);
            card.ChangeZone(CardZone.Hand);
            return card;
        }

        [Test]
        public void GameEngine_TryPlayCard_OutOfTurn_IsRejected()
        {
            var go = new GameObject("Test");
            var engine = CreateEngine(go, out _);
            var card = CardInHand();

            Assert.IsFalse(engine.TryPlayCard(card, 1));
            Assert.AreEqual(CardZone.Hand, card.currentZone);
            Object.DestroyImmediate(go);
        }

        [Test]
        public void GameEngine_TryPlayCard_SecondCardSameTurn_IsRejected()
        {
            var go = new GameObject("Test");
            var engine = CreateEngine(go, out var tm);
            tm.OnCardPlayed();

            Assert.IsFalse(engine.TryPlayCard(CardInHand(), 0));
            Object.DestroyImmediate(go);
        }

        [Test]
        public void GameEngine_TryPlayCard_AfterPass_IsRejected()
        {
            var go = new GameObject("Test");
            var engine = CreateEngine(go, out var tm);
            tm.Pass(0);

            Assert.IsFalse(engine.TryPlayCard(CardInHand(), 0));
            Object.DestroyImmediate(go);
        }

        [Test]
        public void PlayerState_ReflectsManagers()
        {
            var go = new GameObject("Test");
            var tm = go.AddComponent<TurnManager>();
            var bm = go.AddComponent<BoardManager>();
            var sm = go.AddComponent<ScoreManager>();
            ForceAwake(tm);
            ForceAwake(bm);
            ForceAwake(sm);
            SetField(sm, "boardManager", bm);

            tm.SetFirstPlayer(0);
            bm.PlayCard(new CardInstance("c1", 7), 0);
            sm.RecalculateScores();
            var state = new PlayerState(0, tm, sm, bm);

            Assert.AreEqual(7, state.Score);
            Assert.AreEqual(1, state.BoardCardCount);
            Assert.IsTrue(state.IsMyTurn);
            Assert.IsFalse(state.HasPassed);
            Object.DestroyImmediate(go);
        }

        // ========== BoardManager Tests ==========

        [Test]
        public void BoardManager_PlayCard_AddsToBoard()
        {
            var go = new GameObject("Test");
            var bm = go.AddComponent<BoardManager>();
            ForceAwake(bm);
            var card = new CardInstance("test", 5);
            bm.PlayCard(card, 0);
            Assert.AreEqual(1, bm.GetPlayerCards(0).Count);
            Assert.AreEqual(CardZone.Board, card.currentZone);
            Object.DestroyImmediate(go);
        }

        [Test]
        public void BoardManager_DestroyCard_RemovesFromBoard()
        {
            var go = new GameObject("Test");
            var bm = go.AddComponent<BoardManager>();
            ForceAwake(bm);
            var card = new CardInstance("test", 5);
            bm.PlayCard(card, 0);
            bm.DestroyCard(card);
            Assert.AreEqual(0, bm.GetPlayerCards(0).Count);
            Assert.IsTrue(card.isDestroyed);
            Object.DestroyImmediate(go);
        }

        // ========== WinConditionManager Tests ==========

        [Test]
        public void WinConditionManager_Player1Wins()
        {
            var go = new GameObject("Test");
            var bm = go.AddComponent<BoardManager>();
            var sm = go.AddComponent<ScoreManager>();
            var wm = go.AddComponent<WinConditionManager>();
            ForceAwake(bm);
            ForceAwake(sm);

            var smField = typeof(ScoreManager).GetField("boardManager",
                BindingFlags.NonPublic | BindingFlags.Instance);
            if (smField != null) smField.SetValue(sm, bm);

            var wmField = typeof(WinConditionManager).GetField("scoreManager",
                BindingFlags.NonPublic | BindingFlags.Instance);
            if (wmField != null) wmField.SetValue(wm, sm);

            bm.PlayCard(new CardInstance("c1", 10), 0);
            bm.PlayCard(new CardInstance("c2", 5), 1);
            sm.RecalculateScores();

            Assert.AreEqual(1, wm.DetermineWinner());
            Object.DestroyImmediate(go);
        }

        [Test]
        public void WinConditionManager_Draw()
        {
            var go = new GameObject("Test");
            var bm = go.AddComponent<BoardManager>();
            var sm = go.AddComponent<ScoreManager>();
            var wm = go.AddComponent<WinConditionManager>();
            ForceAwake(bm);
            ForceAwake(sm);

            var smField = typeof(ScoreManager).GetField("boardManager",
                BindingFlags.NonPublic | BindingFlags.Instance);
            if (smField != null) smField.SetValue(sm, bm);

            var wmField = typeof(WinConditionManager).GetField("scoreManager",
                BindingFlags.NonPublic | BindingFlags.Instance);
            if (wmField != null) wmField.SetValue(wm, sm);

            bm.PlayCard(new CardInstance("c1", 5), 0);
            bm.PlayCard(new CardInstance("c2", 5), 1);
            sm.RecalculateScores();

            Assert.AreEqual(0, wm.DetermineWinner());
            Object.DestroyImmediate(go);
        }
    }
}