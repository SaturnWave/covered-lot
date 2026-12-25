using System;
using CoveredLot.Core.Online;
using CoveredLot.Core.Progress;
using CoveredLotCloud;
using PuzzleCore;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>
    /// The game's module on Unity Cloud as one phone sends it the copy of its player's progress, run in memory: each call goes
    /// through the module's own code (<see cref="ProgressCopies"/>) with the copy in its own text, and its answer comes back
    /// through the reply's JSON, as the phone reads it. Phones that share the Cloud Save are one player's.
    /// </summary>
    internal sealed class ModuleProgressServer : IProgressServer
    {
        /// <summary>The player whose phones they are.</summary>
        public const string Player = ModuleDailyServer.Player;

        private readonly MemoryProgressCloud _cloud;

        public ModuleProgressServer(MemoryProgressCloud cloud) => _cloud = cloud;

        /// <summary>This phone's line to the server.</summary>
        public PhoneLine Line { get; } = new();

        public void GetProgress(Action<Option<ProgressAnswer>> answered) =>
            Line.Ask(ModuleCall.GetProgressFunction, () => Read(Module().GetAsync().GetAwaiter().GetResult()), answered);

        public void KeepProgress(ProgressCopy copy, Action<Option<ProgressAnswer>> answered)
        {
            string text = ProgressCopyJson.Write(copy);
            Line.Ask(ModuleCall.KeepProgressFunction, () => Read(Module().KeepAsync(text).GetAwaiter().GetResult()), answered);
        }

        private ProgressCopies Module() => new(_cloud, Player);

        private static ProgressAnswer Read(ProgressCopyAnswer answer) => PhoneLine.Read(ProgressAnswerJson.Read(PhoneLine.Reply(answer)));
    }
}
