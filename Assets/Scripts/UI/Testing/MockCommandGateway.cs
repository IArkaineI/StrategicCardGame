using System;
using System.Collections;
using System.Collections.Generic;
using StrategicCardGame.Shared;
using UnityEngine;

namespace StrategicCardGame.UI.Testing
{
    public sealed class MockCommandGateway : MonoBehaviour, ICommandGateway
    {
        [Header("Dependencies")]
        [SerializeField] private MonoBehaviour cardCatalogSource;

        [Header("Simulation Settings")]
        [SerializeField, Range(0, 1)] private int localPlayerId = 0;
        [SerializeField] private int randomSeed = 0;
        [SerializeField, Min(0.05f)] private float aiActionDelaySeconds = 0.4f;
        [SerializeField, Range(0, 9)] private int aiPassHandThreshold = 2;
        [SerializeField] private bool startMatchOnStart = false;

        public event Action<PlayerView> ViewChanged;
        public event Action<CommandResult> CommandCompleted;

        public PlayerView CurrentView { get; private set; }

        private ICardCatalog _catalog;
        private MatchState _state;
        private System.Random _rng;
        private readonly HashSet<string> _processedCommandIds = new HashSet<string>(StringComparer.Ordinal);
        private Coroutine _aiTurnCoroutine;
        private int _nextInstanceNumber;

        private int OpponentId => 1 - localPlayerId;

        private void Awake()
        {
            ResolveCatalog();
        }

        private void Start()
        {
            if (startMatchOnStart)
            {
                StartNewMatch();
            }
        }

        private void OnDisable()
        {
            StopAiCoroutine();
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (cardCatalogSource != null && !(cardCatalogSource is ICardCatalog))
            {
                Debug.LogWarning("[MockCommandGateway] cardCatalogSource must implement ICardCatalog.", this);
                cardCatalogSource = null;
            }
        }
#endif

        [ContextMenu("Restart Mock Match")]
        public void StartNewMatch()
        {
            StopAiCoroutine();
            ResolveCatalog();

            if (_catalog == null)
            {
                Debug.LogError("[MockCommandGateway] ICardCatalog reference is missing. Assign CoreCardCatalogAdapter.", this);
                return;
            }

            IReadOnlyList<CardVisualInfo> allCards = _catalog.GetAllCards();
            if (allCards == null || allCards.Count == 0)
            {
                Debug.LogError("[MockCommandGateway] Card catalog is empty. Populate cards before starting match.", this);
                return;
            }

            _processedCommandIds.Clear();
            _nextInstanceNumber = 1;
            _rng = randomSeed == 0 ? new System.Random() : new System.Random(randomSeed);
            _state = new MatchState();

            for (int playerId = 0; playerId < 2; playerId++)
            {
                PlayerState player = _state.Players[playerId];
                BuildDeck(player, allCards);
                Shuffle(player.Deck);
                DrawCards(player, GameConfig.StartingHandSize);
                player.MulligansRemaining = GameConfig.MaxMulligans;
                player.IsReady = false;
                player.HasPassed = false;
            }

            // AI opponent finishes mulligan immediately so single-player flow proceeds once local player is ready.
            _state.Players[OpponentId].IsReady = true;

            _state.Phase = GamePhase.Mulligan;
            _state.CurrentPlayerId = -1;
            _state.TurnNumber = 0;
            _state.Result = MatchResult.Pending;
            _state.Revision = 1;

            PublishView();
        }

        [ContextMenu("Simulate Opponent Disconnect (Abort)")]
        public void SimulateAbort()
        {
            if (_state == null) return;

            StopAiCoroutine();
            _state.Phase = GamePhase.Aborted;
            _state.Result = MatchResult.Aborted;
            _state.Revision++;
            PublishView();
        }

        public void Send(GameCommand command)
        {
            if (_state == null)
            {
                EmitResult(command?.CommandId, false, "Match is not initialized.");
                return;
            }

            if (command == null)
            {
                EmitResult(null, false, "Command cannot be null.");
                return;
            }

            if (string.IsNullOrWhiteSpace(command.CommandId))
            {
                EmitResult(command.CommandId, false, "CommandId is required.");
                return;
            }

            if (_processedCommandIds.Contains(command.CommandId))
            {
                EmitResult(command.CommandId, false, "Duplicate CommandId rejected.");
                return;
            }

            if (command.ExpectedRevision != _state.Revision)
            {
                EmitResult(command.CommandId, false, $"Stale revision. Expected {_state.Revision}, got {command.ExpectedRevision}.");
                return;
            }

            string error;
            bool accepted = TryExecuteCommand(localPlayerId, command, out error);
            if (!accepted)
            {
                EmitResult(command.CommandId, false, error);
                return;
            }

            _processedCommandIds.Add(command.CommandId);
            _state.Revision++;
            EmitResult(command.CommandId, true, null);
            PublishView();

            ScheduleAiTurnIfNeeded();
        }

        private bool TryExecuteCommand(int playerId, GameCommand command, out string error)
        {
            switch (command.Type)
            {
                case CommandType.Mulligan:
                    return TryExecuteMulligan(playerId, command.CardInstanceId, out error);
                case CommandType.FinishMulligan:
                    return TryExecuteFinishMulligan(playerId, out error);
                case CommandType.PlayCard:
                    return TryExecutePlayCard(playerId, command.CardInstanceId, command.TargetInstanceId, out error);
                case CommandType.Pass:
                    return TryExecutePass(playerId, out error);
                default:
                    error = "Unsupported command type.";
                    return false;
            }
        }

        private bool TryExecuteMulligan(int playerId, string cardInstanceId, out string error)
        {
            error = null;
            if (_state.Phase != GamePhase.Mulligan)
            {
                error = "Mulligan is only allowed during Mulligan phase.";
                return false;
            }

            PlayerState player = _state.Players[playerId];
            if (player.IsReady)
            {
                error = "Mulligan is already finished.";
                return false;
            }

            if (player.MulligansRemaining <= 0)
            {
                error = "No mulligans remaining.";
                return false;
            }

            if (player.Deck.Count == 0)
            {
                error = "Deck is empty.";
                return false;
            }

            CardInstance card = FindCard(player.Hand, cardInstanceId);
            if (card == null)
            {
                error = "Card not found in hand.";
                return false;
            }

            player.Hand.Remove(card);
            card.Zone = CardZone.MulliganBuffer;
            player.MulliganBuffer.Add(card);

            DrawCards(player, 1);
            player.MulligansRemaining--;
            return true;
        }

        private bool TryExecuteFinishMulligan(int playerId, out string error)
        {
            error = null;
            if (_state.Phase != GamePhase.Mulligan)
            {
                error = "Not in Mulligan phase.";
                return false;
            }

            PlayerState player = _state.Players[playerId];
            if (player.IsReady)
            {
                error = "Player is already ready.";
                return false;
            }

            for (int i = 0; i < player.MulliganBuffer.Count; i++)
            {
                CardInstance buffered = player.MulliganBuffer[i];
                buffered.Zone = CardZone.Deck;
                player.Deck.Add(buffered);
            }

            player.MulliganBuffer.Clear();
            Shuffle(player.Deck);
            player.IsReady = true;

            if (_state.Players[0].IsReady && _state.Players[1].IsReady)
            {
                _state.CurrentPlayerId = _rng.Next(0, 2);
                _state.TurnNumber = 1;
                _state.Phase = GamePhase.Playing;
            }

            return true;
        }

        private bool TryExecutePlayCard(int playerId, string cardInstanceId, string targetInstanceId, out string error)
        {
            error = null;
            if (!ValidatePlayingTurn(playerId, out error))
            {
                return false;
            }

            PlayerState player = _state.Players[playerId];
            PlayerState enemy = _state.Players[1 - playerId];

            CardInstance card = FindCard(player.Hand, cardInstanceId);
            if (card == null)
            {
                error = "Card not found in hand.";
                return false;
            }

            _catalog.TryGetCard(card.CardId, out CardVisualInfo info);
            CardInstance resolvedTarget = null;

            if (info != null && info.RequiresSingleTarget)
            {
                List<CardInstance> validTargets = GetValidSingleTargets(info.Target, player, enemy, card);
                if (validTargets.Count > 0)
                {
                    resolvedTarget = FindCard(validTargets, targetInstanceId);
                    if (resolvedTarget == null)
                    {
                        error = "A valid target is required for this card.";
                        return false;
                    }
                }
            }

            player.Hand.Remove(card);
            card.Zone = CardZone.Board;
            player.Board.Add(card);

            if (info != null && info.Ability != AbilityType.None)
            {
                ResolveAbility(info, card, resolvedTarget, player, enemy);
            }

            AdvanceTurnOrEndMatch();
            return true;
        }

        private bool TryExecutePass(int playerId, out string error)
        {
            error = null;
            if (!ValidatePlayingTurn(playerId, out error))
            {
                return false;
            }

            _state.Players[playerId].HasPassed = true;
            AdvanceTurnOrEndMatch();
            return true;
        }

        private bool ValidatePlayingTurn(int playerId, out string error)
        {
            error = null;
            if (_state.Phase != GamePhase.Playing)
            {
                error = "Action is only allowed during Playing phase.";
                return false;
            }

            if (_state.CurrentPlayerId != playerId)
            {
                error = "It is not your turn.";
                return false;
            }

            if (_state.Players[playerId].HasPassed)
            {
                error = "Player has already passed.";
                return false;
            }

            return true;
        }

        private void ResolveAbility(
            CardVisualInfo info,
            CardInstance playedCard,
            CardInstance target,
            PlayerState owner,
            PlayerState enemy)
        {
            int value = info.AbilityValue;

            switch (info.Ability)
            {
                case AbilityType.Damage:
                    if (target != null)
                    {
                        ApplyDamage(target, value, enemy);
                    }
                    break;

                case AbilityType.Boost:
                    if (target != null && target != playedCard)
                    {
                        target.CurrentPower += value;
                    }
                    break;

                case AbilityType.AreaDamage:
                    for (int i = enemy.Board.Count - 1; i >= 0; i--)
                    {
                        ApplyDamage(enemy.Board[i], value, enemy);
                    }
                    break;

                case AbilityType.AreaBoost:
                    for (int i = 0; i < owner.Board.Count; i++)
                    {
                        CardInstance ally = owner.Board[i];
                        if (ally != playedCard)
                        {
                            ally.CurrentPower += value;
                        }
                    }
                    break;

                case AbilityType.DrawCard:
                    DrawCards(owner, value);
                    break;
            }
        }

        private static void ApplyDamage(CardInstance target, int amount, PlayerState targetOwner)
        {
            target.CurrentPower -= amount;
            if (target.CurrentPower > 0) return;

            target.CurrentPower = 0;
            targetOwner.Board.Remove(target);
            target.Zone = CardZone.Graveyard;
            targetOwner.Graveyard.Add(target);
        }

        private void AdvanceTurnOrEndMatch()
        {
            for (int i = 0; i < 2; i++)
            {
                PlayerState p = _state.Players[i];
                if (!p.HasPassed && p.Hand.Count == 0)
                {
                    p.HasPassed = true;
                }
            }

            if (_state.Players[0].HasPassed && _state.Players[1].HasPassed)
            {
                int score0 = CalculateScore(_state.Players[0]);
                int score1 = CalculateScore(_state.Players[1]);

                _state.Phase = GamePhase.GameOver;
                _state.Result = score0 > score1
                    ? MatchResult.Player0Wins
                    : score1 > score0 ? MatchResult.Player1Wins : MatchResult.Draw;
                return;
            }

            int nextPlayer = 1 - _state.CurrentPlayerId;
            if (!_state.Players[nextPlayer].HasPassed)
            {
                _state.CurrentPlayerId = nextPlayer;
            }

            _state.TurnNumber++;
        }

        private void ScheduleAiTurnIfNeeded()
        {
            if (_state == null || _state.Phase != GamePhase.Playing || _state.CurrentPlayerId != OpponentId)
            {
                return;
            }

            if (_aiTurnCoroutine == null && isActiveAndEnabled)
            {
                _aiTurnCoroutine = StartCoroutine(RunOpponentTurnRoutine());
            }
        }

        private IEnumerator RunOpponentTurnRoutine()
        {
            var wait = new WaitForSeconds(aiActionDelaySeconds);

            while (_state != null && _state.Phase == GamePhase.Playing && _state.CurrentPlayerId == OpponentId)
            {
                yield return wait;

                if (_state == null || _state.Phase != GamePhase.Playing || _state.CurrentPlayerId != OpponentId)
                {
                    break;
                }

                ExecuteAiStep();
                _state.Revision++;
                PublishView();
            }

            _aiTurnCoroutine = null;
        }

        private void ExecuteAiStep()
        {
            PlayerState ai = _state.Players[OpponentId];
            PlayerState human = _state.Players[localPlayerId];

            bool humanPassedAndLosing = human.HasPassed && CalculateScore(ai) > CalculateScore(human);
            bool lowHandPass = ai.Hand.Count <= aiPassHandThreshold;

            if (ai.Hand.Count == 0 || humanPassedAndLosing || lowHandPass)
            {
                TryExecutePass(OpponentId, out _);
                return;
            }

            int pickIndex = _rng.Next(0, ai.Hand.Count);
            CardInstance chosenCard = ai.Hand[pickIndex];
            string targetId = SelectAiTarget(chosenCard, ai, human);

            if (!TryExecutePlayCard(OpponentId, chosenCard.InstanceId, targetId, out _))
            {
                TryExecutePass(OpponentId, out _);
            }
        }

        private string SelectAiTarget(CardInstance playedCard, PlayerState ai, PlayerState human)
        {
            if (_catalog == null || !_catalog.TryGetCard(playedCard.CardId, out CardVisualInfo info) || !info.RequiresSingleTarget)
            {
                return null;
            }

            List<CardInstance> validTargets = GetValidSingleTargets(info.Target, ai, human, playedCard);
            if (validTargets.Count == 0)
            {
                return null;
            }

            CardInstance best = validTargets[0];
            if (info.Target == TargetType.EnemyCard)
            {
                for (int i = 1; i < validTargets.Count; i++)
                {
                    if (validTargets[i].CurrentPower > best.CurrentPower)
                    {
                        best = validTargets[i];
                    }
                }
            }

            return best.InstanceId;
        }

        private static List<CardInstance> GetValidSingleTargets(
            TargetType targetType,
            PlayerState owner,
            PlayerState enemy,
            CardInstance playedCard)
        {
            var targets = new List<CardInstance>();

            if (targetType == TargetType.EnemyCard)
            {
                targets.AddRange(enemy.Board);
            }
            else if (targetType == TargetType.FriendlyCard)
            {
                for (int i = 0; i < owner.Board.Count; i++)
                {
                    CardInstance ally = owner.Board[i];
                    if (ally != playedCard)
                    {
                        targets.Add(ally);
                    }
                }
            }

            return targets;
        }

        private void BuildDeck(PlayerState player, IReadOnlyList<CardVisualInfo> catalogCards)
        {
            player.Deck.Clear();
            player.Hand.Clear();
            player.Board.Clear();
            player.Graveyard.Clear();
            player.MulliganBuffer.Clear();

            for (int i = 0; i < GameConfig.DeckSize; i++)
            {
                CardVisualInfo info = catalogCards[i % catalogCards.Count];
                player.Deck.Add(new CardInstance
                {
                    InstanceId = $"mock_{player.PlayerId}_{_nextInstanceNumber++}",
                    CardId = info.CardId,
                    OwnerId = player.PlayerId,
                    CurrentPower = info.BasePower,
                    Zone = CardZone.Deck
                });
            }
        }

        private void Shuffle(List<CardInstance> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = _rng.Next(i + 1);
                CardInstance temp = list[i];
                list[i] = list[j];
                list[j] = temp;
            }
        }

        private static int DrawCards(PlayerState player, int count)
        {
            int drawn = 0;
            while (drawn < count && player.Deck.Count > 0)
            {
                CardInstance top = player.Deck[0];
                player.Deck.RemoveAt(0);
                top.Zone = CardZone.Hand;
                player.Hand.Add(top);
                drawn++;
            }

            return drawn;
        }

        private static CardInstance FindCard(List<CardInstance> list, string instanceId)
        {
            if (string.IsNullOrEmpty(instanceId)) return null;

            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].InstanceId == instanceId)
                {
                    return list[i];
                }
            }

            return null;
        }

        private static int CalculateScore(PlayerState player)
        {
            int total = 0;
            for (int i = 0; i < player.Board.Count; i++)
            {
                total += player.Board[i].CurrentPower;
            }

            return total;
        }

        private void PublishView()
        {
            CurrentView = CreatePlayerView(localPlayerId);
            ViewChanged?.Invoke(CurrentView);
        }

        private PlayerView CreatePlayerView(int viewerId)
        {
            PlayerState viewer = _state.Players[viewerId];

            return new PlayerView
            {
                ViewerId = viewerId,
                Revision = _state.Revision,
                Phase = _state.Phase,
                CurrentPlayerId = _state.CurrentPlayerId,
                TurnNumber = _state.TurnNumber,
                MulligansRemaining = viewer.MulligansRemaining,
                Result = _state.Result,
                OwnHand = CloneList(viewer.Hand),
                Players = new[]
                {
                    CreatePublicPlayerView(_state.Players[0]),
                    CreatePublicPlayerView(_state.Players[1])
                }
            };
        }

        private static PublicPlayerView CreatePublicPlayerView(PlayerState player)
        {
            return new PublicPlayerView
            {
                PlayerId = player.PlayerId,
                Score = CalculateScore(player),
                HandCount = player.Hand.Count,
                DeckCount = player.Deck.Count,
                GraveyardCount = player.Graveyard.Count,
                IsReady = player.IsReady,
                HasPassed = player.HasPassed,
                Board = CloneList(player.Board)
            };
        }

        private static CardInstance[] CloneList(List<CardInstance> source)
        {
            var copy = new CardInstance[source.Count];
            for (int i = 0; i < source.Count; i++)
            {
                CardInstance item = source[i];
                copy[i] = new CardInstance
                {
                    InstanceId = item.InstanceId,
                    CardId = item.CardId,
                    OwnerId = item.OwnerId,
                    CurrentPower = item.CurrentPower,
                    Zone = item.Zone
                };
            }

            return copy;
        }

        private void EmitResult(string commandId, bool accepted, string error)
        {
            CommandCompleted?.Invoke(new CommandResult
            {
                CommandId = commandId,
                Accepted = accepted,
                Error = error,
                Revision = _state != null ? _state.Revision : 0
            });
        }

        private void ResolveCatalog()
        {
            if (_catalog != null) return;

            if (cardCatalogSource is ICardCatalog assigned)
            {
                _catalog = assigned;
                return;
            }

            _catalog = GetComponent<ICardCatalog>() ?? GetComponentInParent<ICardCatalog>();
        }

        private void StopAiCoroutine()
        {
            if (_aiTurnCoroutine != null)
            {
                StopCoroutine(_aiTurnCoroutine);
                _aiTurnCoroutine = null;
            }
        }
    }
}
