using System;
namespace StrategicCardGame.Shared
{
    [Serializable] public sealed class CardInstance
    {
        public string InstanceId;
        public string CardId;
        public int OwnerId;
        public int CurrentPower;
        public CardZone Zone;
    }
}
