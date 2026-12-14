using Core;
using StrategicCardGame.Cards;
using UnityEngine;

// Core'un el durumunu sorabilmesi için CardSystem'e köprü
public class HandQueryBridge : MonoBehaviour
{
    [SerializeField] private CardSystem cardSystem;

    private void OnEnable() => GameEvents.IsHandEmpty = cardSystem.IsHandEmpty;
    private void OnDisable() => GameEvents.IsHandEmpty = null;
}