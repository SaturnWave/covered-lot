using System;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Duels;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine.UIElements;

namespace CoveredLot.Client
{
    /// <summary>
    /// A duel's own page once the player's try in it has ended (Q191 to Q197; docs/design-q198/pick/result.html): its ticket as
    /// large as the window, the plates that watch the two tries or lead to the duels' page, the red one that goes on, and in
    /// the bar's corner the way never to meet the opponent again. Over it, the slip with the ready-made lines (Q232).
    /// </summary>
    public sealed class DuelEndedView : DuelView<AppScreen.DuelEnded>
    {
        private readonly BlockCorner _block;
        private readonly LinesSlipView _lines;

        /// <summary>The page's red plate, made anew with it; None while the server is asked to count the try.</summary>
        private Option<WordPlate> _main;

        private Option<DuelEndedTicket> _ticket;

        public DuelEndedView(Navigator navigator, Ink ink, Action screenChanged)
            : base(navigator, ink, screenChanged, StyleNames.DuelEnded)
        {
            _block = new BlockCorner(() => Do(navigator.AskToBlock));
            AddToTheBar(_block);
            _lines = new LinesSlipView(ink, line => Do(() => navigator.SayLine(line)), act => Do(() => Press(act)));
            Add(_lines);
        }

        private bool IsLarge => Window.Ticket is TicketForm.Square or TicketForm.Wide;

        /// <summary>
        /// The page asks and answers without its ticket changing: while the next duel is looked for, while the opponent is
        /// blocked, and while the player chooses a line. A new answer from the server brings a new result.
        /// </summary>
        protected override bool IsPrintedAlike(AppScreen.DuelEnded before, AppScreen.DuelEnded now) =>
            before.Sign == now.Sign && (before.Standing, now.Standing) switch
            {
                (DuelStanding.Over one, DuelStanding.Over other) => ReferenceEquals(one.Result, other.Result),
                (DuelStanding.Waiting one, DuelStanding.Waiting other) => ReferenceEquals(one.Result, other.Result),
                _ => ReferenceEquals(before.Standing, now.Standing),
            };

        protected override void Print(AppScreen.DuelEnded screen)
        {
            DuelEndedPicture duel = DuelEndedPicture.Of(screen);
            var ticket = new DuelEndedTicket(Ink, duel, Window.Ticket, () => Do(Navigator.ChooseALine));
            _ticket = Option.Some(ticket);
            Body.Clear();
            Body.Add(ticket);
            Body.Add(PlatesOf(duel));
        }

        protected override void Update(AppScreen.DuelEnded screen)
        {
            DuelEndedPicture duel = DuelEndedPicture.Of(screen);
            _block.Show(duel.Block);
            if (_main.TryGet(out WordPlate? plate) && duel.Main.TryGet(out DuelEndedPlatePicture? main))
            {
                plate.Word = main.Text;
                HoldWhileAsking(plate, word => plate.Word = word, duel.IsAsking, duel.AskingPlate);
            }

            if (_ticket.TryGet(out DuelEndedTicket? ticket) && duel.Other is OtherHalfPicture.Asked asked)
            {
                SayOnceItTakesAWhile(() => ticket.SayOverTheFreePlace(asked.Word));
            }

            ShowSlip(duel.Slip);
            _lines.Show(duel.LinesSlip);
        }

        protected override void Fit() => _lines.Shape(Window);

        protected override void Close() => _lines.Show(Option.None<LinesSlipPicture>());

        protected override void Press(SlipAct act)
        {
            switch (act)
            {
                case SlipAct.BlockOpponent:
                    Navigator.BlockOpponent();
                    break;
                case SlipAct.KeepOpponent:
                    Navigator.KeepOpponent();
                    break;
                case SlipAct.SayTheLine:
                    Navigator.SayTheLineAgain();
                    break;
                case SlipAct.SayNothing:
                    Navigator.SayNothing();
                    break;
                default:
                    base.Press(act);
                    break;
            }
        }

        /// <summary>
        /// The plates under the ticket. While there is no red one its place stays free, so that the other stands where it will
        /// once the server has answered.
        /// </summary>
        private VisualElement PlatesOf(DuelEndedPicture duel)
        {
            VisualElement plates = Classed.Box(StyleNames.EndedPlates);
            if (!duel.Replays.IsEmpty)
            {
                plates.Add(ReplaysOf(duel));
            }

            if (duel.Duels.TryGet(out string? duels))
            {
                plates.Add(PlateToTheDuels(duels));
            }

            _main = duel.Main.TryGet(out DuelEndedPlatePicture? main) ? Option.Some(MainPlate(main.Act)) : Option.None<WordPlate>();
            plates.Add(_main.TryGet(out WordPlate? plate) ? plate : Classed.Box(StyleNames.EndedNoMain));
            plates.EnableInClassList(StyleNames.EndedPlatesWaiting, duel.Duels.HasValue);
            return plates;
        }

        /// <summary>A plate for each try that can be watched, over how long they stay; one alone is as wide as two, its word larger.</summary>
        private VisualElement ReplaysOf(DuelEndedPicture duel)
        {
            bool isAlone = duel.Replays.Count == 1;
            VisualElement plates = Classed.Box(StyleNames.EndedWatchPlates);
            foreach (WatchPlatePicture watch in duel.Replays)
            {
                WordPlate plate = WordPlate.SlimToWatch(isAlone ? 16f : 15f, () => Do(() => Navigator.Watch(watch.Side)));
                plate.SetTone(PlateTone.Dark);
                plate.Word = watch.Text;
                plates.Add(plate);
            }

            VisualElement replays = Classed.Box(StyleNames.EndedWatch, plates);
            replays.EnableInClassList(StyleNames.EndedWatchAlone, isAlone);
            if (duel.ReplaysStay.TryGet(out string? stay))
            {
                replays.Add(PaperText.Print(StyleNames.EndedStay, stay));
            }

            return replays;
        }

        private WordPlate PlateToTheDuels(string duels)
        {
            Action leave = () => Do(Navigator.LeaveDuels);
            WordPlate plate = IsLarge ? WordPlate.High(leave) : WordPlate.Slim(leave);
            plate.AddToClassList(StyleNames.EndedDuels);
            plate.SetTone(PlateTone.Dark);
            plate.Word = duels;
            return plate;
        }

        private WordPlate MainPlate(DuelEndedAct act)
        {
            WordPlate plate = WordPlate.High(() => Do(StepOf(act)));
            plate.SetTone(PlateTone.Accent);
            return plate;
        }

        private Action StepOf(DuelEndedAct act) => act switch
        {
            DuelEndedAct.StartADuel => Navigator.StartDuel,
            DuelEndedAct.SendAgain => Navigator.SendTheTryAgain,
            _ => throw new ArgumentOutOfRangeException(nameof(act), act, "The page's red plate does no such thing."),
        };
    }
}
