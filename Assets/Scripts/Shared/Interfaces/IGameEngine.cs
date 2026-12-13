using System;
namespace StrategicCardGame.Shared
{
    public interface IGameEngine
    {
        event Action StateChanged;
        void StartMatch(GameConfig config, int seed);
        CommandResult Execute(int authenticatedPlayerId, GameCommand command);
        PlayerView CreateView(int viewerId);
        void AbortMatch();
    }
}
