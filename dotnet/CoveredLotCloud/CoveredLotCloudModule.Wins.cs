using System;
using System.Threading.Tasks;
using CoveredLot.Core.Online;
using Unity.Services.CloudCode.Core;

namespace CoveredLotCloud
{
    /// <summary>
    /// The endpoint that only the tests' module has: SubmitWin judges a won level's record and keeps what it earned (Q171). The
    /// game never calls it, so the players' module is built without this file and what only it needs.
    /// </summary>
    public sealed partial class CoveredLotCloudModule
    {
        /// <summary>The levels both forms list, loaded once per module host, at the first record.</summary>
        private static readonly Lazy<WinCheck> Check = new(() => new WinCheck(ServerLevels.Load(new EmbeddedLevelTexts())));

        /// <summary>
        /// Judges the record, a pc-record as the phone's GameSession writes it. A refused record changes nothing; an accepted
        /// one raises the level's best and writes the total to the test board.
        /// </summary>
        [CloudCodeFunction(ModuleCall.SubmitWinFunction)]
        public async Task<SubmitWinAnswer> SubmitWin(IExecutionContext context, string record)
        {
            switch (Check.Value.Judge(record))
            {
                case WinVerdict.Refused refused:
                    return SubmitWinAnswer.Refused(refused.Reason);
                case WinVerdict.Accepted accepted:
                    BestStars best = await new ProgressStore(_client).RecordWinAsync(PlayerCall.Of(context), accepted.Level.Level, accepted.Stars);
                    return SubmitWinAnswer.Accepted(accepted, best);
                case var other:
                    throw new ArgumentOutOfRangeException(nameof(record), other, "The module has no answer for this verdict.");
            }
        }
    }
}
