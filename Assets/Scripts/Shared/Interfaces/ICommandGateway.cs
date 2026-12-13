using System;
namespace StrategicCardGame.Shared
{
    public interface ICommandGateway
    {
        event Action<PlayerView> ViewChanged;
        event Action<CommandResult> CommandCompleted;
        PlayerView CurrentView { get; }
        void Send(GameCommand command);
    }
}
