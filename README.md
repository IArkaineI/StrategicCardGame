# Strategic Card Game
Unity/C# ile iki kişilik, tek round stratejik kart oyunu. Gwent yalnızca mekanik referansıdır.
## Başlangıç
1. Ekipçe aynı Unity LTS sürümünü ve uyumlu Netcode/Multiplayer Services paketlerini seçin; sürümleri kaydedin.
2. Unity Hub ile 2D proje oluşturun. Bu paketin dosyalarını proje köküne kopyalayın. Bu paket tek başına açılabilir Unity projesi değildir.
3. Assets, Packages, ProjectSettings ve .meta dosyalarını Git'e ekleyin. Force Text ve Visible Meta Files kullanın.
4. main ve develop branch'lerini oluşturun. Ortak sözleşmeleri develop üzerinde birleştirin; sonra feature branch'lerini açın.
5. GAME_RULES, ARCHITECTURE, API_CONTRACT, TASKS ve AI_INSTRUCTIONS dosyalarını her geliştiriciye verin.
## Hedef
İki ayrı PC'de oda koduyla bağlanıp tam bir maç oynayabilmek. Önce yerel test, paralel olarak ağ prototipi. Üç gün hedef, garanti değil.
