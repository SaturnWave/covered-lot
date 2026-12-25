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
    /// through the reply's JSON, as the phone reads it. Phones that share the Cloud Save are one player's, unless each is signed
    /// in to an account.
    /// </summary>
    internal sealed class ModuleProgressServer : IProgressServer
    {
        /// <summary>The player whose phones they are.</summary>
        public const string Player = ModuleDailyServer.Player;

        private readonly MemoryProgressCloud _cloud;

        /// <summary>The account the phone is signed in to as a call goes out; None when it has none, and the call no answer.</summary>
        private readonly Func<Option<string>> _account;

        public ModuleProgressServer(MemoryProgressCloud cloud)
            : this(cloud, () => Option.Some(Player))
        {
        }

        public ModuleProgressServer(MemoryProgressCloud cloud, Func<Option<string>> account)
        {
            _cloud = cloud;
            _account = account;
        }

        /// <summary>This phone's line to the server.</summary>
        public PhoneLine Line { get; } = new();

        /// <summary>What the module answers this player's phone.</summary>
        public static ProgressAnswer Get(MemoryProgressCloud cloud, string player) =>
            Read(new ProgressCopies(cloud, player).GetAsync().GetAwaiter().GetResult());

        /// <summary>The same once it has kept the copy.</summary>
        public static ProgressAnswer Keep(MemoryProgressCloud cloud, string player, ProgressCopy copy) =>
            Read(new ProgressCopies(cloud, player).KeepAsync(ProgressCopyJson.Write(copy)).GetAwaiter().GetResult());

        public void GetProgress(Action<Option<ProgressAnswer>> answered) =>
            Ask(ModuleCall.GetProgressFunction, player => Get(_cloud, player), answered);

        public void KeepProgress(ProgressCopy copy, Action<Option<ProgressAnswer>> answered) =>
            Ask(ModuleCall.KeepProgressFunction, player => Keep(_cloud, player, copy), answered);

        private void Ask(string function, Func<string, ProgressAnswer> call, Action<Option<ProgressAnswer>> answered) => Line.Ask(
            function,
            () => _account().TryGet(out string? player) ? Option.Some(call(player)) : Option.None<ProgressAnswer>(),
            answer => answered(answer.TryGet(out Option<ProgressAnswer> given) ? given : Option.None<ProgressAnswer>()));

        private static ProgressAnswer Read(ProgressCopyAnswer answer) => PhoneLine.Read(ProgressAnswerJson.Read(PhoneLine.Reply(answer)));
    }
}
