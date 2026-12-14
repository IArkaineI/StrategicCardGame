using System.Collections.Generic;
using Core;
using StrategicCardGame.Cards;
using UnityEngine;

// Geçici test paneli: gerçek UI gelince silinecek
public class GameDebugPanel : MonoBehaviour
{
    [SerializeField] private CardSystem cardSystem;
    [SerializeField] private GameManager gameManager;
    [SerializeField] private GameEngine gameEngine;
    [SerializeField] private TurnManager turnManager;
    [SerializeField] private BoardManager boardManager;

    private CardInstance sourceCard;
    private TargetType targetType;
    private int score1, score2;
    private string result = "";

    private void OnEnable()
    {
        GameEvents.OnTargetSelectionRequired += HandleTargetRequired;
        GameEvents.OnScoreChanged += HandleScore;
        GameEvents.OnGameEnded += HandleGameEnded;
    }

    private void OnDisable()
    {
        GameEvents.OnTargetSelectionRequired -= HandleTargetRequired;
        GameEvents.OnScoreChanged -= HandleScore;
        GameEvents.OnGameEnded -= HandleGameEnded;
    }

    private void HandleTargetRequired(CardInstance card, TargetType type)
    {
        sourceCard = card;
        targetType = type;
    }

    private void HandleScore(int p1, int p2) { score1 = p1; score2 = p2; }

    private void HandleGameEnded(int winner) =>
        result = winner == 0 ? "Berabere" : $"Kazanan: Oyuncu {winner}";

    private void OnGUI()
    {
        GUI.matrix = Matrix4x4.Scale(Vector3.one * (Screen.height / 720f));
        GUILayout.BeginArea(new Rect(20, 20, 500, 680));
        GUILayout.Label($"Durum: {gameManager.CurrentState}  Puan: {score1} - {score2}  {result}");

        GameState state = gameManager.CurrentState;
        if (state == GameState.Playing || state == GameState.ResolvingAbility)
        {
            int player = turnManager.CurrentPlayerId;
            GUILayout.Label($"Sıra: Oyuncu {player + 1}");

            if (state == GameState.ResolvingAbility) DrawTargets(player);
            else DrawHand(player);
        }

        GUILayout.EndArea();
    }

    private void DrawHand(int player)
    {
        if (GUILayout.Button("PAS")) gameEngine.TryPass(player);

        foreach (var card in new List<CardInstance>(cardSystem.GetHand(player)))
        {
            if (GUILayout.Button(Describe(card))) gameEngine.TryPlayCard(card, player);
        }
    }

    private void DrawTargets(int player)
    {
        GUILayout.Label("Hedef seç:");
        int owner = targetType == TargetType.EnemyCard ? 1 - player : player;

        foreach (var target in new List<CardInstance>(boardManager.GetPlayerCards(owner)))
        {
            if (target == sourceCard) continue;
            if (GUILayout.Button(Describe(target))) gameEngine.OnTargetSelected(player, target);
        }
    }

    private string Describe(CardInstance card)
    {
        var data = cardSystem.GetCardData(card.cardId);
        string cardName = data != null ? data.cardName : card.cardId;
        return $"{cardName} ({card.currentPower})";
    }
}