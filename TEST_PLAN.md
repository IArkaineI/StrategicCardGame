# Test planı
## EditMode
- Deste 25; tür/adet eşit, instance kimlikleri benzersiz; shuffle kart kaybetmez.
- Draw sonrası 10 el / 15 deste; boş deste güvenli.
- 0-3 mulligan; dördüncü reddedilir; el 10 kalır; geçici kart tekrar çekilmez; bitince deste 15.
- İki hazır olmadan coinflip yok; coinflip sonucu tek ve tutarlı.
- Sıra dışı, yabancı kart, yanlış hedef, eski revision ve tekrarlı command reddedilir; durum değişmez.
- Hasar, boost, alan etkileri, çekme; hedef yok; sıfır güç mezarlık; skor doğru.
- Pas kalıcı; diğer oyuncu devam eder; son kartın çekme etkisi otomatik pastan önce çözülür; iki pas sonucu; beraberlik.
## PlayMode / ağ
- İki PC oda koduyla bağlanır; üçüncü oyuncu reddedilir.
- Her iki ekran aynı açık saha, skor, sıra ve sonuç gösterir.
- Ağ payload'ında rakip el kimliği, deste sırası veya seed yoktur.
- Geçersiz sürükleme geri döner; sıra dışı butonlar pasif.
- Kopma halinde maç Aborted; uygun mesaj ve menüye dönüş.
- Baştan sona Windows build testi.
Her test için beklenen/gerçek sonuç ve geçti/kaldı kaydedilir. Henüz testler uygulanmadı.
