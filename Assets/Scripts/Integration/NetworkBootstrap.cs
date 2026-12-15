using UnityEngine;
using Core;

namespace StrategicCardGame.Integration
{
    /// <summary>
    /// GameEngine'i NetworkGameManager'e bağlar (sahnede otomatik çalışır)
    /// DEVRE DIŞI — Dev 1 adaptör yazana kadar kapalı
    /// </summary>
    // public class NetworkBootstrap : MonoBehaviour
    // {
    //     [SerializeField] private GameEngine gameEngine;
    //
    //     private void Start()
    //     {
    //         if (gameEngine == null)
    //         {
    //             gameEngine = FindObjectOfType<GameEngine>();
    //         }
    //
    //         if (gameEngine != null && NetworkGameManager.Instance != null)
    //         {
    //             NetworkGameManager.Instance.RegisterGameEngine(gameEngine);
    //             Debug.Log("[NetworkBootstrap] GameEngine bağlandı");
    //         }
    //     }
    // }
}