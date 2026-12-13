using System;

namespace Core
{
    /// <summary>
    /// Kart instance'ı - Runtime'da oluşturulur, her kart kopyası için benzersizdir
    /// </summary>
    [Serializable]
    public class CardInstance
    {
        public string instanceId;
        public string cardId;
        public int currentPower;
        public CardZone currentZone;
        public bool isDestroyed;

        public CardInstance(string cardId, int basePower)
        {
            this.instanceId = Guid.NewGuid().ToString();
            this.cardId = cardId;
            this.currentPower = basePower;
            this.currentZone = CardZone.Deck;
            this.isDestroyed = false;
        }

        public void ChangeZone(CardZone newZone)
        {
            currentZone = newZone;
        }

        public void ModifyPower(int amount)
        {
            currentPower += amount;
            if (currentPower < 0) currentPower = 0;
        }

        public void Destroy()
        {
            isDestroyed = true;
            currentZone = CardZone.Graveyard;
        }
    }
}