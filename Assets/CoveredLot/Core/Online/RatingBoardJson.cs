using System.Collections.Generic;
using System.Linq;
using PuzzleCore;
using PuzzleCore.Json;

namespace CoveredLot.Core.Online
{
    /// <summary>
    /// The rating board on the wire (Q194, docs/duel-server.md), spelt here once for both ends: the module writes
    /// GetRatingBoard's answer with these names, and the phone reads Cloud Code's reply with <see cref="ReadBoard"/>. The
    /// answer is
    /// <c>{"rating":1840,"provisional":false,"standing":"below","top":[{"name":[12,345],"rating":2214,"place":1},…],"around":[…]}</c>:
    /// the player's own rating, as GetDuels shows it; where they stand, "top", "below", "unsettled" or "inactive"; the
    /// board's top; and, only when they stand below it, the rows around their own. The player's own row alone holds "you",
    /// true, and a row holds "sign" when its player stands one beside their name. A row around the player's holds a place
    /// only when a row of the top has its rating, and then that row's.
    /// </summary>
    public static class RatingBoardJson
    {
        /// <summary>Where the player stands on the board (<see cref="RatingBoardStanding"/>).</summary>
        public const string StandingMember = "standing";

        public const string InTopStanding = "top";

        public const string BelowStanding = "below";

        public const string UnsettledStanding = "unsettled";

        public const string InactiveStanding = "inactive";

        /// <summary>The rows of the board's top, from the highest rating down.</summary>
        public const string TopMember = "top";

        /// <summary>The rows around the player's own, from the highest rating down, there only when they stand below the top.</summary>
        public const string AroundMember = "around";

        /// <summary>
        /// GetRatingBoard's answer in Cloud Code's reply, or every problem found, each with its path. The answer, the module's
        /// own, is read strictly: at most 100 rows in the top, from the highest rating down, each at the place its rating gives;
        /// around the player's own row at most 5 with a higher rating and at most 5 others; and the player's own row, with
        /// their rating, once where they stand and nowhere else.
        /// </summary>
        public static FileLoadResult<RatingBoardAnswer> ReadBoard(string reply) => ModuleReply.Read(reply, BoardOf);

        private static RatingBoardAnswer? BoardOf(JsonFields answer, List<FileProblem> problems)
        {
            long? rating = answer.RequiredInteger(DuelAnswerJson.RatingMember, 0, int.MaxValue);
            bool? isProvisional = AnswerFields.BooleanIn(answer, DuelAnswerJson.ProvisionalMember);
            RatingBoardStanding? standing = StandingOf(answer, problems);
            List<RatingRow>? top = AnswerFields.ObjectsOf(answer, TopMember, problems, RowOf);
            answer.RejectUnknownFields();
            if (rating == null || isProvisional == null || standing == null || top == null)
            {
                return null;
            }

            var read = new RatingBoardAnswer((int)rating.Value, isProvisional.Value, standing, ReadOnlyArray.CopyOf(top));
            if (FaultOfTop(read) is string topFault)
            {
                answer.Report(TopMember, topFault);
                return null;
            }

            if (standing is RatingBoardStanding.Below below && FaultAround(below.Around, read) is string aroundFault)
            {
                answer.Report(AroundMember, aroundFault);
                return null;
            }

            return read;
        }

        /// <summary>The standing the answer names, with the rows around the player's own when it is below the top; null after reporting each problem.</summary>
        private static RatingBoardStanding? StandingOf(JsonFields answer, List<FileProblem> problems)
        {
            switch (answer.RequiredString(StandingMember))
            {
                case InTopStanding:
                    return new RatingBoardStanding.InTop();
                case BelowStanding:
                    return AnswerFields.ObjectsOf(answer, AroundMember, problems, RowOf) is List<RatingRow> around
                        ? new RatingBoardStanding.Below(ReadOnlyArray.CopyOf(around))
                        : null;
                case UnsettledStanding:
                    return new RatingBoardStanding.Unsettled();
                case InactiveStanding:
                    return new RatingBoardStanding.Inactive();
                case null:
                    return null;
                default:
                    answer.Report(StandingMember, "names no standing on the rating board");
                    return null;
            }
        }

        private static RatingRow? RowOf(JsonFields row)
        {
            Option<PlayerBadge> badge = AnswerFields.BadgeIn(row, LeagueAnswerJson.NameMember, LeagueAnswerJson.SignMember);
            long? rating = row.RequiredInteger(DuelAnswerJson.RatingMember, 0, int.MaxValue);
            bool hasPlace = row.Optional(LeagueAnswerJson.PlaceMember) != null;
            long? place = hasPlace ? row.RequiredInteger(LeagueAnswerJson.PlaceMember, 1, int.MaxValue) : null;
            bool? isYou = AnswerFields.MarkIn(row, LeagueAnswerJson.YouMember, "is not true, which only the player's own row holds");
            row.RejectUnknownFields();
            return badge.TryGet(out PlayerBadge shown) && rating != null && (place != null || !hasPlace) && isYou != null
                ? new RatingRow(
                    shown, (int)rating.Value, place == null ? Option.None<LeaguePlace>() : Option.Some(new LeaguePlace((int)place.Value)), isYou.Value)
                : null;
        }

        /// <summary>What is wrong across the top's rows; null when nothing is.</summary>
        private static string? FaultOfTop(RatingBoardAnswer read)
        {
            if (read.Top.Count > DuelRules.BoardTop)
            {
                return "holds more rows than the board's top";
            }

            if (!IsFromHighestDown(read.Top))
            {
                return "is not from the highest rating down";
            }

            IReadOnlyList<LeaguePlace> places = DuelRules.PlacesOf(read.Top.Select(row => row.Rating).ToList());
            if (!read.Top.Select(row => row.Place).SequenceEqual(places.Select(place => Option.Some(place))))
            {
                return "holds a place that is not the one its rating gives";
            }

            bool holdsOwnRight = read.Standing is RatingBoardStanding.InTop ? HoldsOwnRowOnce(read.Top, read.Rating) : !read.Top.Any(row => row.IsYou);
            return holdsOwnRight ? null : "does not hold the player's own row as their standing says";
        }

        /// <summary>What is wrong across the rows around the player's own; null when nothing is.</summary>
        private static string? FaultAround(ReadOnlyArray<RatingRow> around, RatingBoardAnswer read)
        {
            if (read.Top.IsEmpty)
            {
                return "is there though nobody is in the top";
            }

            if (!HoldsOwnRowOnce(around, read.Rating))
            {
                return "does not hold the player's own row once, with their rating";
            }

            if (!IsFromHighestDown(around))
            {
                return "is not from the highest rating down";
            }

            List<RatingRow> above = around.TakeWhile(row => !row.IsYou).ToList();
            int below = around.Count - above.Count - 1;
            if (above.Count > DuelRules.BoardNeighbours || below > DuelRules.BoardNeighbours || above.Any(row => row.Rating == read.Rating))
            {
                return "holds other rows than at most 5 with a higher rating, the player's own and at most 5 below it";
            }

            return around.All(row => row.Place == PlaceInTop(read.Top, row.Rating))
                ? null
                : "holds a place that is not the one the top gives its rating";
        }

        /// <summary>The place of the top's rows with the rating, which they share; None when the top has no such row.</summary>
        private static Option<LeaguePlace> PlaceInTop(ReadOnlyArray<RatingRow> top, int rating) =>
            top.Where(row => row.Rating == rating).Select(row => row.Place).FirstOrDefault();

        private static bool HoldsOwnRowOnce(ReadOnlyArray<RatingRow> rows, int rating)
        {
            List<RatingRow> own = rows.Where(row => row.IsYou).ToList();
            return own.Count == 1 && own[0].Rating == rating;
        }

        private static bool IsFromHighestDown(ReadOnlyArray<RatingRow> rows) =>
            rows.Zip(rows.Skip(1), (above, below) => above.Rating >= below.Rating).All(inOrder => inOrder);
    }
}
