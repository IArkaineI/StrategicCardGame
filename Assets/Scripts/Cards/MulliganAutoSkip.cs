using System.Collections;
using Core;
using StrategicCardGame.Cards;
using UnityEngine;

// Geçici test script'i: Mulligan ekranı hazır olunca silinecek
public class MulliganAutoSkip : MonoBehaviour
{
    [SerializeField] private CardSystem cardSystem;

    private void OnEnable() => GameEvents.OnGameStateChanged += HandleStateChanged;
    private void OnDisable() => GameEvents.OnGameStateChanged -= HandleStateChanged;

    private void HandleStateChanged(GameState state)
    {
        if (state == GameState.Mulligan) StartCoroutine(Skip());
    }

    private IEnumerator Skip()
    {
        // GameManager hazırlığını bitirsin diye bir kare bekle
        yield return null;
        cardSystem.FinishMulligan(0);
        cardSystem.FinishMulligan(1);
    }
}