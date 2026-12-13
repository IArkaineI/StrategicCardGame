# Görev dağılımı
| Kişi | Branch | Sahiplik | Teslim kriteri |
|---|---|---|---|
| 1 | feature/card-system | Cards, Deck, CardData assetleri, ICardSystem | 25 kart, shuffle, draw, mulligan, yetenek testleri |
| 2 | feature/game-mechanics | Core, IGameEngine | Durum geçişleri, doğrulama, sıra, pas, skor, sonuç, yerel maç |
| 3 | feature/ui-design | UI, Prefabs/UI, Game sahnesi | Mock gateway ile çalışan el, hedef, mulligan, pas, sonuç ekranı |
| 4 | feature/multiplayer | Network, Lobby sahnesi | İki PC bağlantısı, yetkili hamle, özel görünüm, kopma yönetimi |
## Paralel çalışma
Ortak Shared dosyalarını önce develop'a ekleyin. Kişi 1 ve 2 ortak ICardSystem ile çalışır; kişi 2 geçici mock kullanabilir. Kişi 3 mock ICommandGateway kullanır. Kişi 4 sahte IGameEngine ile bağlantıyı doğrular. Mock dosyaları test klasöründe kalır.
## Takvim
Gün 1: ortak sözleşme onayı, yerel temel oyun, mock UI, ağ bağlantısı.
Gün 2: yetenekler, mulligan, UI ve ağ entegrasyonu.
Gün 3: iki PC testi, hata düzeltme, build. Gerekirse animasyon/rematch ertelenir.
## Git
Her kişi kendi branch'inde çalışır. Küçük commit ve PR; develop entegrasyon, main kararlı sürüm. Shared değişikliği ekip onayı gerektirir. Aynı sahneyi iki kişi düzenlemez.
