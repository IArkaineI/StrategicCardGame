using System.Linq;

namespace Core
{
    /// <summary>
    /// Core.CardInstance (domain) → StrategicCardGame.Shared.CardInstance (DTO) dönüşümü
    /// </summary>
    public static class CardInstanceMapper
    {
        public static StrategicCardGame.Shared.CardInstance ToDto(CardInstance core, int ownerId)
        {
            if (core == null) return null;

            return new StrategicCardGame.Shared.CardInstance
            {
                InstanceId = core.instanceId,
                CardId = core.cardId,
                OwnerId = ownerId,
                CurrentPower = core.currentPower,
                Zone = (StrategicCardGame.Shared.CardZone)(int)core.currentZone
            };
        }

        public static StrategicCardGame.Shared.CardInstance[] ToDtoArray(
            System.Collections.Generic.IEnumerable<CardInstance> coreCards, int ownerId)
        {
            return coreCards.Select<CardInstance, StrategicCardGame.Shared.CardInstance>(c => ToDto(c, ownerId)).ToArray();
        }
    }
}