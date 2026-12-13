# Oyun kuralları
## Kesin gereksinimler
İki oyuncu; tek round; aynı içerikte bağımsız 25 kartlık desteler; başlangıçta 10 kart; en fazla 3 mulligan; coinflip ile ilk oyuncu.
## MVP için önerilen, ekip onayı bekleyen kurallar
- Her tur bir kart veya kalıcı pas. Pas geçen oyuncu tekrar oynayamaz. Diğer oyuncu devam eder. Eli boş oyuncu, yetenek çözümü bittikten sonra otomatik pas geçer. İki oyuncu pas geçtiğinde maç biter.
- Tek savaş alanı/oyuncu; puan, sahadaki canlı kartların güncel güçleri toplamıdır. Yüksek puan kazanır, eşitlik beraberliktir.
- Tur başında kart çekilmez. Coinflip kaybedenine bonus yok. Bonus mulligan ileride eklenirse coinflip sırası yeniden tasarlanmalıdır.
- Mulligan: değiştirilen instance geçici alana alınır, yeni kart çekilir; hazır olunca geçici kartlar desteye döner ve karıştırılır. Aynı instance tekrar çekilemez; aynı tür çekilebilir. Yeni çekilen kart da değiştirilebilir. Hazır olan oyuncu yeniden değiştiremez.
- Kart yetenekleri bir kez, oynandığında çalışır. Hedef yoksa etkisiz oynanır. Hedef varsa geçerli hedef hamleyle birlikte gönderilir; UI seçim bitene kadar hamle göndermez. Güç <=0 ise mezarlığa gider. Boş desteden çekme etkisizdir.
- Hasar/güçlendirme yalnızca mevcut sahadaki kartlara uygulanır. Alan güçlendirmesi oynanan kartı hariç tutar.
## Örnek deste (denge testi gerekli)
| ID | Ad | Güç | Yetenek | Değer | Adet |
|---|---|---:|---|---:|---:|
| infantry | Piyade |4|None|0|4|
| knight | Şövalye |7|None|0|3|
| archer | Okçu |3|Damage|2|3|
| healer | Şifacı |3|Boost|3|2|
| assassin | Suikastçı |2|Damage|4|2|
| commander | Komutan |5|AreaBoost|1|2|
| guard | Muhafız |6|None|0|3|
| mage | Büyücü |4|AreaDamage|1|2|
| spy | Casus |1|DrawCard|1|2|
| giant | Dev |10|None|0|2|
Toplam 25. Görseller özgün veya lisanslı olmalıdır.
