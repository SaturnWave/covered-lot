using System.Globalization;
using System.Linq;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>What the duels' pictures say, each part in one line, as the tests compare them with the design's.</summary>
    internal static class DuelWords
    {
        /// <summary>"4 BAYS", or "NOT SOLVED".</summary>
        public static string Of(TryPicture outcome) => outcome switch
        {
            TryPicture.Bays bays => bays.Figure + " " + bays.Word,
            TryPicture.Words words => words.Top + " " + words.Bottom,
            _ => throw new XunitException("Not a try's picture."),
        };

        /// <summary>"3 BAYS TODAY", "5 BAYS FRIEND R9BD H2WX", or "free".</summary>
        public static string Of(WaitingPlacePicture place) => place switch
        {
            WaitingPlacePicture.Half half => Of(half.Try) + " " + half.Under,
            WaitingPlacePicture.WithCode whole => Of(whole.Try) + " " + whole.Under + " " + whole.CodeTop + " " + whole.CodeBottom,
            WaitingPlacePicture.Free => "free",
            _ => throw new XunitException("Not a place for a result that waits."),
        };

        /// <summary>"WON +12 3 BAYS TO 4 BAYS Copper Finch Thumb NEW", or "NO RIVAL Nobody took it in 7 days."</summary>
        public static string Of(DuelRowPicture row) => row switch
        {
            DuelRowPicture.Played played => Join(
                played.Word, Or(played.Friend), Or(played.Change), Of(played.Mine), played.To, Of(played.Theirs), played.Opponent.First, played.Opponent.Second, Of(played.Opponent.Sign),
                Or(row.Badge)),
            DuelRowPicture.WithoutResult without => Join(without.Word, without.Sentence, Or(row.Badge)),
            _ => throw new XunitException("Not a row of the results."),
        };

        /// <summary>"COPPER FINCH Thumb 4 BAYS"</summary>
        public static string Of(DuelHalfPicture half) => Join(half.Name, Of(half.Sign), Of(half.Try));

        public static string Of(OtherHalfPicture other) => other switch
        {
            OtherHalfPicture.Theirs theirs => Of(theirs.Half),
            OtherHalfPicture.Asked asked => asked.Word,
            OtherHalfPicture.Free free => "free: " + Join(free.Heading, string.Join(" ", free.Sentence), string.Join(" ", free.After)),
            OtherHalfPicture.TornOff torn => "torn: " + Join(string.Join(" ", torn.Why), string.Join(" ", torn.RatingStays)),
            _ => throw new XunitException("Not the other half of a duel's ticket."),
        };

        public static string Of(DuelFootPicture foot) => foot switch
        {
            DuelFootPicture.RatingChanged rating => Join(rating.Heading, rating.Before, rating.After, rating.Change),
            DuelFootPicture.RatingKept kept => kept.Sentence,
            DuelFootPicture.Headline headline => headline.Start + "/" + headline.End,
            DuelFootPicture.Bare => "bare",
            _ => throw new XunitException("Not the foot of a duel's ticket."),
        };

        /// <summary>The player's line and the opponent's, each as its stamp breaks it: "free: SAY IT | WELL/PLAYED"; "none" for a ticket with no place for them.</summary>
        public static string Of(Option<DuelLinesPicture> lines) => lines.TryGet(out DuelLinesPicture? shown)
            ? (shown.Mine.TryGet(out LinePicture? mine) ? Of(mine) : "free: " + shown.SayIt) + " | " + (shown.Theirs.TryGet(out LinePicture? theirs) ? Of(theirs) : "-")
            : "none";

        /// <summary>"THAT WAS/TIGHT"</summary>
        public static string Of(LinePicture line) => string.Join("/", line.Words);

        /// <summary>"COPPER FINCH Thumb 4 BAYS PAR 3"</summary>
        public static string Of(ReplayTitlePicture title) => Join(title.Name, Of(title.Sign), title.Try, Or(title.Par));

        /// <summary>The plates under a replay's sheet, those that take no press in brackets and the one that is lit with a mark: "OneBack Bars OneOn 2X", "(OneBack) Play OneOn 2X!".</summary>
        public static string PlatesOf(ReplayBodyPicture.Shown body) => Join(
            body.CanStepBack ? "OneBack" : "(OneBack)",
            body.CanPlay ? body.Play.ToString() : "(" + body.Play + ")",
            body.CanStepOn ? "OneOn" : "(OneOn)",
            body.IsFast ? body.Fast + "!" : body.Fast);

        /// <summary>A row of the sheet, as its pieces are written, with a line for each place that is empty: "xxX..", "xX___".</summary>
        public static string Of(ReadOnlyArray<Option<ReplayMovePicture>> row) => string.Concat(row.Select(place =>
            place.TryGet(out ReplayMovePicture? move) ? Of(ReadOnlyArray.Of(move)) : "_"));

        /// <summary>The sheet's pieces: a letter for each that has left, a capital for the one that left last, and a dot for each that is to come.</summary>
        public static string Of(ReadOnlyArray<ReplayMovePicture> moves) => string.Concat(moves.Select(move => move.State switch
        {
            ReplayMoveState.Left => "x",
            ReplayMoveState.Latest => "X",
            ReplayMoveState.ToCome => ".",
            _ => throw new XunitException("Not a state of a move."),
        }));

        /// <summary>"12 Snail YOU 2,059"</summary>
        public static string Of(RatingYouPicture you) => Join(Or(you.Place), Of(you.Sign), you.You, you.Rating);

        /// <summary>"1 Moon Velvet Hare 2,214"</summary>
        public static string Of(RatingRowPicture row) => Join(Or(row.Place), Of(row.Sign), row.Name, row.Rating);

        /// <summary>The places on a part of the rating board, first and last, and the player's own in brackets where their plate lies: "12 [12] 14-20".</summary>
        public static string PlacesOf(RatingListPicture part) =>
            Join(SpanOf(part.Above), part.You.TryGet(out RatingYouPicture? you) ? "[" + Or(you.Place) + "]" : string.Empty, SpanOf(part.Below));

        /// <summary>A slip's heading, its sentence and its lines: "DUEL/No lot is ready+right now./Try again later."</summary>
        public static string Of(SlipPicture slip) => slip.Heading + "/" + string.Join("+", slip.Sentence) + "/" + string.Join("+", slip.Lines);

        /// <summary>Its plates: "EnterCode Main Key ENTER A CODE, Back Plain BACK".</summary>
        public static string PlatesOf(SlipPicture slip) => PlatesOf(slip.Plates);

        public static string PlatesOf(ReadOnlyArray<SlipPlate> plates) => string.Join(", ", plates.Select(plate =>
            Join(plate.Act.ToString(), plate.Look.ToString(), Of(plate.Icon), plate.Text, plate.Under.TryGet(out string? under) ? "(" + under + ")" : string.Empty)));

        public static string Of(Option<Icon> sign) => sign.TryGet(out Icon icon) ? icon.ToString() : string.Empty;

        public static string Or(Option<string> text) => text.Or(string.Empty);

        public static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

        private static string SpanOf(ReadOnlyArray<RatingRowPicture> rows) => rows.Count switch
        {
            0 => string.Empty,
            1 => Or(rows[0].Place),
            _ => Or(rows[0].Place) + "-" + Or(rows[rows.Count - 1].Place),
        };

        private static string Join(params string[] words) => string.Join(" ", words.Where(word => word.Length > 0));
    }
}
