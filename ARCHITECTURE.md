# Mimari
Shared bağımlılık içermez (CardData/GameConfig UnityEngine kullanır). Core ve Cards ortak modelleri kullanır. UI ve Network yalnızca ortak sözleşmeler üzerinden Core ile konuşur.
```mermaid
flowchart TD
 UI --> Gateway[ICommandGateway]
 Gateway --> Network[Local veya Network adapter]
 Network --> Engine[IGameEngine / Host]
 Engine --> Cards[ICardSystem]
 Engine --> State[Yetkili MatchState]
 Engine --> View[Oyuncuya özel PlayerView]
 View --> UI
```
## Sahiplik
Core tek yetkili MatchState sahibidir. Cards yalnızca Core tarafından verilen durum üzerinde işlem yapar. UI salt okunur görünüm kopyası alır. Network gönderen kimliğini bağlantıdan çıkarır, istemcinin beyanına güvenmez. Host tüm bilgiyi görebilir; bu MVP tam hile koruması sağlamaz.
## Durumlar
WaitingForPlayers -> Initializing -> DrawingCards -> Mulligan -> CoinFlip -> Playing -> ResolvingAbility -> Playing veya GameOver. Bağlantı kesilirse Aborted. Yetenek çözümü atomik; ara durumda yeni hamle yok.
## Unity sahneleri
MainMenu, Lobby, Game; diğer geliştiriciler ayrı test sahneleri kullanır. Game: Canvas/EnemyHand, EnemyBoard, Status, OwnBoard, OwnHand, MulliganPanel, ResultPanel, EventSystem. Network nesneleri yalnız ağ katmanında.
## Ağ
NGO + uyumlu Multiplayer Services (Relay/session). Paket sürümleri henüz seçilmedi. Shared DTO'lar doğrudan NGO serileştirme garantisi vermez; Network geliştiricisi wire DTO/adaptör yazar. Her istemciye yalnız kendi eli, açık sahalar ve rakip kart sayısı gönderilir. Tam MatchState asla broadcast edilmez.
