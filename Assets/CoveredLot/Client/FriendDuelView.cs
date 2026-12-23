using System;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine.UIElements;

namespace CoveredLot.Client
{
    /// <summary>
    /// The page a friend duel starts from (Q196; docs/design-q198/pick/friend.html, "start"): a ticket as large as the window
    /// with the wells of the code to come, a tarp over them that says who plays first, and the plate that plays.
    /// </summary>
    public sealed class FriendDuelView : DuelView<AppScreen.FriendDuel>
    {
        /// <summary>The plate that plays, made anew with the page.</summary>
        private Option<WordPlate> _play;

        public FriendDuelView(Navigator navigator, Ink ink, Action screenChanged)
            : base(navigator, ink, screenChanged, StyleNames.FriendDuel)
        {
        }

        /// <summary>The page always says the same; only its plate and its slip change.</summary>
        protected override bool IsPrintedAlike(AppScreen.FriendDuel before, AppScreen.FriendDuel now) => true;

        protected override void Print(AppScreen.FriendDuel screen)
        {
            FriendDuelPicture duel = FriendDuelPicture.Of(screen);
            WordPlate play = WordPlate.HighToPlay(() => Do(Navigator.StartDuel));
            play.SetTone(PlateTone.Accent);
            _play = Option.Some(play);
            SetTitle(duel.Title);
            Body.Clear();
            Body.Add(TicketOf(duel));
            Body.Add(Classed.Box(StyleNames.FriendPlates, play));
        }

        protected override void Update(AppScreen.FriendDuel screen)
        {
            FriendDuelPicture duel = FriendDuelPicture.Of(screen);
            if (_play.TryGet(out WordPlate? play))
            {
                play.Word = duel.Plate;
                HoldWhileAsking(play, word => play.Word = word, duel.IsAsking, duel.AskingPlate);
            }

            ShowSlip(duel.Slip);
        }

        private TicketPaper TicketOf(FriendDuelPicture duel)
        {
            var wells = new CodeWells(duel.Letters.Count);
            wells.Show(duel.Letters, Option.None<int>());
            VisualElement send = Classed.Box(
                StyleNames.FriendSend,
                Classed.Box(StyleNames.FriendCovered, wells, CodeTarp.In(Ink, Window, duel.Tarp)),
                Classed.Box(
                    StyleNames.FriendSays,
                    PaperText.Balanced(StyleNames.FriendSay, duel.ThenACode),
                    PaperText.Sentence(StyleNames.FriendSmall, duel.SameLot)));
            VisualElement keep = Classed.Box(
                StyleNames.FriendKeep,
                PaperText.Lines(StyleNames.FriendRule, duel.Rule),
                PaperText.Balanced(StyleNames.FriendStays, duel.RatingStays));
            var ticket = new TicketPaper(Ink, PaperCut.Large, StyleNames.FriendTicket);
            ticket.Add(send);
            ticket.Add(keep);
            ticket.MakeOf(send, keep);
            return ticket;
        }
    }
}
