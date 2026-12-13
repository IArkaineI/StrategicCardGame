// Dosya: Assets/Scripts/Cards/StarterDeckData.cs
// Başlangıç destesinin tablosu (25 mitolojik kart, her birinden 1 adet). Kart asset'lerini oluşturan editör aracı ve testler bunu kullanır.
// Denge değişirse ÖNCE asset'leri Inspector'dan düzenleyin; bu tablo sadece ilk kurulum ve testler içindir.

using StrategicCardGame.Shared;

namespace StrategicCardGame.Cards
{
    public static class StarterDeckData
    {
        public struct CardSpec
        {
            public string Id;
            public string Name;
            public string Description;
            public int Power;
            public AbilityType Ability;
            public int Value;
            public TargetType Target;
            public int Count;

            public CardSpec(string id, string name, string description, int power,
                            AbilityType ability, int value, TargetType target, int count)
            {
                Id = id; Name = name; Description = description; Power = power;
                Ability = ability; Value = value; Target = target; Count = count;
            }
        }

        // Kart adları ekipten geldi. Güç ve yetenekler GEÇİCİ: GAME_RULES'taki örnek destenin değerleri.
        // Ekip karar verince asset'leri Inspector'dan değiştirin.
        public static readonly CardSpec[] Cards =
        {
            // Yeteneksiz kartlar (8)
            new CardSpec("herakles",   "Herakles",   "Özel yeteneği yok.", 10, AbilityType.None, 0, TargetType.None, 1),
            new CardSpec("akhilleus",  "Akhilleus",  "Özel yeteneği yok.",  7, AbilityType.None, 0, TargetType.None, 1),
            new CardSpec("minotauros", "Minotauros", "Özel yeteneği yok.",  7, AbilityType.None, 0, TargetType.None, 1),
            new CardSpec("kerberos",   "Kerberos",   "Özel yeteneği yok.",  6, AbilityType.None, 0, TargetType.None, 1),
            new CardSpec("khimaira",   "Khimaira",   "Özel yeteneği yok.",  6, AbilityType.None, 0, TargetType.None, 1),
            new CardSpec("pegasus",    "Pegasus",    "Özel yeteneği yok.",  4, AbilityType.None, 0, TargetType.None, 1),
            new CardSpec("nyx",        "Nyx",        "Özel yeteneği yok.",  4, AbilityType.None, 0, TargetType.None, 1),
            new CardSpec("eos",        "Eos",        "Özel yeteneği yok.",  4, AbilityType.None, 0, TargetType.None, 1),

            // Tek hedefe hasar
            new CardSpec("zeus",       "Zeus",       "Yıldırımıyla seçilen rakip karta 5 hasar verir.", 4, AbilityType.Damage, 5, TargetType.EnemyCard, 1),
            new CardSpec("ares",       "Ares",       "Seçilen rakip karta 3 hasar verir.",              4, AbilityType.Damage, 3, TargetType.EnemyCard, 1),
            new CardSpec("helios",     "Helios",     "Seçilen rakip karta 2 hasar verir.", 3, AbilityType.Damage, 2, TargetType.EnemyCard, 1),
            new CardSpec("odysseus",   "Odysseus",   "Seçilen rakip karta 2 hasar verir.", 3, AbilityType.Damage, 2, TargetType.EnemyCard, 1),
            new CardSpec("siren",      "Siren",      "Seçilen rakip karta 2 hasar verir.", 3, AbilityType.Damage, 2, TargetType.EnemyCard, 1),
            new CardSpec("medusa",     "Medusa",     "Seçilen rakip karta 4 hasar verir.", 2, AbilityType.Damage, 4, TargetType.EnemyCard, 1),
            new CardSpec("perseus",    "Perseus",    "Seçilen rakip karta 4 hasar verir.", 2, AbilityType.Damage, 4, TargetType.EnemyCard, 1),

            // Tek dosta güç
            new CardSpec("selene",     "Selene",     "Ay ışığıyla seçilen dost karta 2 güç ekler.", 3, AbilityType.Boost, 2, TargetType.FriendlyCard, 1),
            new CardSpec("athena",     "Athena",     "Seçilen diğer dost karta 3 güç ekler.", 3, AbilityType.Boost, 3, TargetType.FriendlyCard, 1),
            new CardSpec("orpheus",    "Orpheus",    "Seçilen diğer dost karta 3 güç ekler.", 3, AbilityType.Boost, 3, TargetType.FriendlyCard, 1),

            // Alan etkileri
            new CardSpec("poseidon",   "Poseidon",   "Diğer tüm dost kartlara 1 güç ekler.",        5, AbilityType.AreaBoost,  1, TargetType.AllFriendlyCards, 1),
            new CardSpec("hades",      "Hades",      "Diğer tüm dost kartlara 1 güç ekler.",        5, AbilityType.AreaBoost,  1, TargetType.AllFriendlyCards, 1),
            new CardSpec("hydra",      "Hydra",      "Rakip sahadaki tüm kartlara 1 hasar verir.",  4, AbilityType.AreaDamage, 1, TargetType.AllEnemyCards,    1),
            new CardSpec("hekate",     "Hekate",     "Rakip sahadaki tüm kartlara 1 hasar verir.",  4, AbilityType.AreaDamage, 1, TargetType.AllEnemyCards,    1),

            // Kart çekme
            new CardSpec("sfenks",     "Sfenks",     "Bilmecesiyle desteden 1 kart çeker.", 2, AbilityType.DrawCard, 1, TargetType.None, 1),
            new CardSpec("kirke",      "Kirke",      "Kendi destesinden 1 kart çeker.", 1, AbilityType.DrawCard, 1, TargetType.None, 1),
            new CardSpec("asteria",    "Asteria",    "Kendi destesinden 1 kart çeker.", 1, AbilityType.DrawCard, 1, TargetType.None, 1),
        };

        public static int TotalCount
        {
            get { int total = 0; foreach (var c in Cards) total += c.Count; return total; }
        }

        /// <summary>Spec'teki değerleri bir CardData'ya yazar.</summary>
        public static void Apply(CardSpec spec, CardData target)
        {
            target.CardId = spec.Id;
            target.CardName = spec.Name;
            target.Description = spec.Description;
            target.BasePower = spec.Power;
            target.Ability = spec.Ability;
            target.AbilityValue = spec.Value;
            target.Target = spec.Target;
        }
    }
}
