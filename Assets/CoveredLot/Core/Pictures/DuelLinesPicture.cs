using System;
using System.Linq;
using CoveredLot.Core.Duels;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLot.Core.Pictures
{
    /// <summary>A ready-made line as a stamp prints it (Q232).</summary>
    public sealed class LinePicture
    {
        /// <summary>All of them, in the order the game offers them in.</summary>
        internal static ReadOnlyArray<LinePicture> All { get; } = ReadOnlyArray.CopyOf(DuelAnswerJson.Lines.Select(line => new LinePicture(line)));

        private LinePicture(DuelLine line)
        {
            Line = line;
            Words = Copy.WordsOf(line);
        }

        public DuelLine Line { get; }

        /// <summary>"THAT WAS" "TIGHT", one under the other; a line of one word is printed a little larger.</summary>
        public ReadOnlyArray<string> Words { get; }

        internal static LinePicture Of(DuelLine line) => All.First(picture => picture.Line == line);
    }

    /// <summary>
    /// What the two have said to each other, at the feet of their halves of a duel's ticket (Q232, docs/design-q198/pick/result.html,
    /// the states "line" and "said"): one stamp each, or the free place for the player's.
    /// </summary>
    public sealed class DuelLinesPicture
    {
        private DuelLinesPicture(DuelTalk talk)
        {
            Mine = PictureOf(talk.Said);
            Theirs = PictureOf(talk.Heard);
        }

        /// <summary>The player's own; None while they have said none, when its place is free and a press on it offers the lines.</summary>
        public Option<LinePicture> Mine { get; }

        /// <summary>"SAY IT", in the free place.</summary>
        public string SayIt { get; } = Copy.SayIt;

        /// <summary>The opponent's; None while they have said none, and once the player has blocked them.</summary>
        public Option<LinePicture> Theirs { get; }

        /// <summary>None for a duel whose page has no place for lines (<see cref="DuelStanding.Over.Talk"/>).</summary>
        internal static Option<DuelLinesPicture> Of(DuelStanding standing) =>
            standing is DuelStanding.Over over && over.Talk.TryGet(out DuelTalk talk) ? Option.Some(new DuelLinesPicture(talk)) : Option.None<DuelLinesPicture>();

        private static Option<LinePicture> PictureOf(Option<DuelLine> said) =>
            said.TryGet(out DuelLine line) ? Option.Some(LinePicture.Of(line)) : Option.None<LinePicture>();
    }

    /// <summary>The slip that offers the lines, each a rubber stamp to press (the state "lines"). One press sends the line.</summary>
    public sealed class LinesSlipPicture
    {
        private LinesSlipPicture(string opponent, Option<DuelLine> sending)
        {
            Heading = Copy.LineFor(opponent);
            Sending = sending;
        }

        /// <summary>"FOR COPPER FINCH"</summary>
        public string Heading { get; }

        /// <summary>"One line."</summary>
        public string Sentence { get; } = Copy.OneLine;

        public ReadOnlyArray<LinePicture> Lines { get; } = LinePicture.All;

        /// <summary>The line the server is being told: its stamp stays down, and nothing on the slip takes a press until the answer comes. None before the press.</summary>
        public Option<DuelLine> Sending { get; }

        /// <summary>What that stamp says once the answer takes a while: "ONE" "MOMENT".</summary>
        public ReadOnlyArray<string> AskingWords { get; } = Copy.OneMomentLines;

        /// <summary>"BACK"</summary>
        public SlipPlate WayBack { get; } = new(SlipAct.SayNothing, SlipPlateLook.Plain, Copy.Caps(Copy.Back));

        /// <summary>None while the page does not offer the lines.</summary>
        internal static Option<LinesSlipPicture> Of(AppScreen.DuelEnded screen)
        {
            if (!screen.Line.TryGet(out LineStep? step) || !(screen.Standing is DuelStanding.Over { Result: DuelResult.Played played }))
            {
                return Option.None<LinesSlipPicture>();
            }

            string opponent = OpponentPicture.Of(played).Whole;
            return step switch
            {
                LineStep.Choosing => Option.Some(new LinesSlipPicture(opponent, Option.None<DuelLine>())),
                LineStep.Sending sending => Option.Some(new LinesSlipPicture(opponent, Option.Some(sending.Line))),
                LineStep.NoConnection => Option.None<LinesSlipPicture>(),
                _ => throw new ArgumentOutOfRangeException(nameof(screen), "There is no slip for this step."),
            };
        }
    }
}
