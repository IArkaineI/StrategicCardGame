using System;
namespace StrategicCardGame.Shared
{
    [Serializable] public sealed class GameCommand
    {
        public string CommandId;
        public long ExpectedRevision;
        public CommandType Type;
        public string CardInstanceId;
        public string TargetInstanceId;
    }
    [Serializable] public sealed class CommandResult
    {
        public string CommandId;
        public bool Accepted;
        public string Error;
        public long Revision;
    }
}
