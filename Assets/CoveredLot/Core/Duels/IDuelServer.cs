using System;
using CoveredLot.Core.Online;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Records;

namespace CoveredLot.Core.Duels
{
    /// <summary>
    /// The game's module on Unity Cloud, as the duels' desk asks it (docs/duel-server.md). Each call answers once, on the
    /// game's thread, and may take seconds; None is no answer, when the phone is offline, the sign-in failed or a service did.
    /// </summary>
    public interface IDuelServer
    {
        /// <summary>
        /// Asks for a rated duel to play: the attempt the player has open, a waiting result of another player's, or a new duel.
        /// Its answer opens the player's attempt, which must be sent within a day (Q193).
        /// </summary>
        void StartDuel(Action<Option<DuelStartAnswer>> answered);

        /// <summary>Asks for a new friend duel, which the player plays first (Q196): the attempt they have open comes before it.</summary>
        void CreateFriendDuel(Action<Option<DuelStartAnswer>> answered);

        /// <summary>Takes the friend's duel that the code leads to, which the player plays second.</summary>
        void JoinFriendDuel(FriendCode code, Action<Option<DuelJoinAnswer>> answered);

        /// <summary>Sends the record of the player's attempt, for the server to count.</summary>
        void SubmitDuel(ActionRecord<Exit> record, Action<Option<DuelRecordAnswer>> answered);

        /// <summary>Asks for the player's duels: their rating, the attempt they have open, the results that wait and the past ones.</summary>
        void GetDuels(Action<Option<DuelsAnswer>> answered);

        /// <summary>Asks for the two tries of a duel of the player's that is over, to watch them.</summary>
        void GetDuel(DuelId duel, Action<Option<DuelReplaysAnswer>> answered);

        /// <summary>Asks that the player is never paired again with the opponent of the duel.</summary>
        void BlockOpponent(DuelId duel, Action<Option<DuelBlockAnswer>> answered);

        /// <summary>Says a ready-made line to the opponent of the duel (Q232), the one line the player has there.</summary>
        void SayLine(DuelId duel, DuelLine line, Action<Option<DuelSayAnswer>> answered);

        /// <summary>Asks for the rating board's top, and the players around this one.</summary>
        void GetRatingBoard(Action<Option<RatingBoardAnswer>> answered);
    }
}
