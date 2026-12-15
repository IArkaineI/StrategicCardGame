using System.Collections.Generic;

namespace StrategicCardGame.UI
{
    public interface ICardCatalog
    {
        bool TryGetCard(string cardId, out CardVisualInfo info);
        IReadOnlyList<CardVisualInfo> GetAllCards();
    }
}
