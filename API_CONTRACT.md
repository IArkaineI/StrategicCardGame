# Ortak sözleşme v0.1
Namespace: StrategicCardGame.Shared. Shared dosyaları tek kaynak; imzaları onaysız değiştirmeyin.
## Komut akışı
UI -> ICommandGateway.Send(command) -> yerel/ağ adaptörü -> IGameEngine.Execute(authenticatedPlayerId, command). Komut sonucu gönderen kişiye döner. Başarılı değişiklikten sonra her oyuncuya ayrı CreateView sonucu gönderilir.
CommandId her hamlede benzersiz; host oyuncu bazında tekrarları reddeder. ExpectedRevision güncel durumla uyuşmalıdır. Revision her başarılı komutta artar. İki oyuncunun eşzamanlı mulligan isteğinde eski revision reddedilebilir; yeni görünümle tekrar denenir. Başarısız komut durum değiştirmez.
## Kart sistemi
ICardSystem.InitializeDeck, Draw, Mulligan, FinishMulligan ve ResolveAbility yalnız Core tarafından çağrılır. Core komutun bütün önkoşullarını doğrular. Kart sistemi puan veya sıra yönetmez. ResolveAbility, kart sahaya konduktan sonra çağrılır. Hedef gerektiren kartta hedef geçerliyse uygulanır; hedef yoksa null kabul edilir. RNG host tarafında enjekte edilir.
## Görünüm
PlayerView yalnız kendi elini, iki açık sahayı, sayıları, puanları, hazır/pas durumunu, sıra ve sonucu içerir. Deste sırası, rakip eli ve mulligan geçici alanı gizlidir. Görünüm derin kopya olmalıdır. DTO'lar değiştirilebilir C# nesneleridir; UI değişikliği yetkili durumu etkilememelidir.
## Başlatma
IGameEngine.StartMatch iki oyuncu hazır olduğunda host tarafından çağrılır. Oyuncu kimlikleri maç içinde 0 ve 1. Seed yalnız hostta saklanır. Coinflip sonucu CurrentPlayerId ile görünür; UI animasyonu sonucu değiştirmez.
## Hedef seçimi
UI açık sahadan geçerli hedefleri gösterir. PlayCard komutunda CardInstanceId ve gerekirse TargetInstanceId birlikte gönderilir. Ayrı hedef RPC yoktur. Core hedefi tekrar doğrular.
## Kapsam
Bu dosyalar sözleşme ve veri modelleridir; çalışan oyun motoru, ağ adaptörü ve UI implementasyonları henüz yoktur.
