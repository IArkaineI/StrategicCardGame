# Oyun kuralları
## Kesin gereksinimler
İki oyuncu; tek round; aynı içerikte bağımsız 25 kartlık desteler; başlangıçta 10 kart; en fazla 3 mulligan; coinflip ile ilk oyuncu.
## MVP için önerilen, ekip onayı bekleyen kurallar
- Her tur bir kart veya kalıcı pas. Pas geçen oyuncu tekrar oynayamaz. Diğer oyuncu devam eder. Eli boş oyuncu, yetenek çözümü bittikten sonra otomatik pas geçer. İki oyuncu pas geçtiğinde maç biter.
- Tek savaş alanı/oyuncu; puan, sahadaki canlı kartların güncel güçleri toplamıdır. Yüksek puan kazanır, eşitlik beraberliktir.
- Tur başında kart çekilmez. Coinflip kaybedenine bonus yok. Bonus mulligan ileride eklenirse coinflip sırası yeniden tasarlanmalıdır.
- Mulligan: değiştirilen instance geçici alana alınır, yeni kart çekilir; hazır olunca geçici kartlar desteye döner ve karıştırılır. Aynı instance tekrar çekilemez; aynı tür çekilebilir. Yeni çekilen kart da değiştirilebilir. Hazır olan oyuncu yeniden değiştiremez.
- Kart yetenekleri bir kez, oynandığında çalışır. Hedef yoksa etkisiz oynanır. Hedef varsa geçerli hedef hamleyle birlikte gönderilir; UI seçim bitene kadar hamle göndermez. Güç <=0 ise mezarlığa gider. Boş desteden çekme etkisizdir.
- Hasar/güçlendirme yalnızca mevcut sahadaki kartlara uygulanır. Tek hedefli güçlendirme (Boost) oynanan kartın kendisini hedef alamaz. Alan güçlendirmesi oynanan kartı hariç tutar.
## Başlangıç destesi (25 mitolojik kart, değerler geçici, denge testi gerekli)
Her karttan 1 adet. Kartın görünen adı (Card Name) değişebilir; ID (cardId) sabit kalmalıdır.

| ID | Ad | Güç | Yetenek | Değer | Hedef | Açıklama |
|---|---|---:|---|---:|---|---|
| herakles | Herakles | 10 | None | 0 | None | Özel yeteneği yok. |
| akhilleus | Akhilleus | 7 | None | 0 | None | Özel yeteneği yok. |
| minotauros | Minotauros | 7 | None | 0 | None | Özel yeteneği yok. |
| kerberos | Kerberos | 6 | None | 0 | None | Özel yeteneği yok. |
| khimaira | Khimaira | 6 | None | 0 | None | Özel yeteneği yok. |
| pegasus | Pegasus | 4 | None | 0 | None | Özel yeteneği yok. |
| nyx | Nyx | 4 | None | 0 | None | Özel yeteneği yok. |
| eos | Eos | 4 | None | 0 | None | Özel yeteneği yok. |
| zeus | Zeus | 4 | Damage | 5 | EnemyCard | Yıldırımıyla seçilen rakip karta 5 hasar verir. |
| ares | Ares | 4 | Damage | 3 | EnemyCard | Seçilen rakip karta 3 hasar verir. |
| helios | Helios | 3 | Damage | 2 | EnemyCard | Seçilen rakip karta 2 hasar verir. |
| odysseus | Odysseus | 3 | Damage | 2 | EnemyCard | Seçilen rakip karta 2 hasar verir. |
| siren | Siren | 3 | Damage | 2 | EnemyCard | Seçilen rakip karta 2 hasar verir. |
| medusa | Medusa | 2 | Damage | 4 | EnemyCard | Seçilen rakip karta 4 hasar verir. |
| perseus | Perseus | 2 | Damage | 4 | EnemyCard | Seçilen rakip karta 4 hasar verir. |
| selene | Selene | 3 | Boost | 2 | FriendlyCard | Ay ışığıyla seçilen dost karta 2 güç ekler. |
| athena | Athena | 3 | Boost | 3 | FriendlyCard | Seçilen diğer dost karta 3 güç ekler. |
| orpheus | Orpheus | 3 | Boost | 3 | FriendlyCard | Seçilen diğer dost karta 3 güç ekler. |
| poseidon | Poseidon | 5 | AreaBoost | 1 | AllFriendlyCards | Diğer tüm dost kartlara 1 güç ekler. |
| hades | Hades | 5 | AreaBoost | 1 | AllFriendlyCards | Diğer tüm dost kartlara 1 güç ekler. |
| hydra | Hydra | 4 | AreaDamage | 1 | AllEnemyCards | Rakip sahadaki tüm kartlara 1 hasar verir. |
| hekate | Hekate | 4 | AreaDamage | 1 | AllEnemyCards | Rakip sahadaki tüm kartlara 1 hasar verir. |
| sfenks | Sfenks | 2 | DrawCard | 1 | None | Bilmecesiyle desteden 1 kart çeker. |
| kirke | Kirke | 1 | DrawCard | 1 | None | Kendi destesinden 1 kart çeker. |
| asteria | Asteria | 1 | DrawCard | 1 | None | Kendi destesinden 1 kart çeker. |

Toplam 25 kart: 8 yeteneksiz, 17 yetenekli. Görseller özgün veya lisanslı olmalıdır.
