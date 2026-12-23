using System;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Online;
using CoveredLot.Core.Pictures;
using UnityEngine.UIElements;

namespace CoveredLot.Client
{
    /// <summary>
    /// The page where a friend's code is typed (Q196; docs/design-q198/pick/friend.html, "enter" and "refused"): a ticket with
    /// the code's wells, the game's own keys, and PLAY, which takes no press before the code is whole. A code that opens no
    /// duel has a stamp across its dull wells that says so. On a phone or a tall window they stand under each other; on a
    /// square or a wide one the keys stand at the right.
    /// </summary>
    public sealed class TypingCodeView : DuelView<AppScreen.TypingCode>
    {
        private readonly IPhoneSharing _phone;
        private readonly Paragraph _sentence = PaperText.Balanced(StyleNames.TypingSentence, string.Empty);
        private readonly CodeWells _wells = new(FriendCode.Length);

        /// <summary>The place of the stamp, across the middle of the wells.</summary>
        private readonly VisualElement _mark = Classed.Element(StyleNames.TypingMark, PickingMode.Ignore);
        private readonly WordPlate _play;

        /// <param name="phone">Where the code that PASTE types comes from.</param>
        public TypingCodeView(Navigator navigator, Ink ink, Action screenChanged, IPhoneSharing phone)
            : base(navigator, ink, screenChanged, StyleNames.TypingCode)
        {
            _phone = phone;
            _play = WordPlate.HighToPlay(() => Do(navigator.StartDuel));
        }

        /// <summary>The page's parts stay as they are while the player types; what is on them changes.</summary>
        protected override bool IsPrintedAlike(AppScreen.TypingCode before, AppScreen.TypingCode now) => true;

        protected override void Print(AppScreen.TypingCode screen)
        {
            TypingCodePicture typing = TypingCodePicture.Of(screen);
            SetTitle(typing.Title);
            CodeKeys keys = CodeKeys.In(
                Window,
                typing,
                letter => Do(() => Navigator.TypeLetter(letter)),
                () => Do(() => Navigator.PasteCode(_phone.Copied)),
                () => Do(Navigator.DeleteLetter));
            Body.Clear();
            if (Window.Ticket is TicketForm.Square or TicketForm.Wide)
            {
                Body.Add(Classed.Box(StyleNames.TypingLeft, Ticket(), _play));
                Body.Add(keys);
                return;
            }

            Body.Add(Ticket());
            Body.Add(keys);
            Body.Add(_play);
        }

        protected override void Update(AppScreen.TypingCode screen)
        {
            TypingCodePicture typing = TypingCodePicture.Of(screen);
            _sentence.Text = typing.Sentence;
            _wells.Show(typing.Letters, typing.Next);
            _wells.IsDull = typing.Stamp.HasValue;
            _mark.Clear();
            if (typing.Stamp.TryGet(out string? why))
            {
                _mark.Add(StampFigure.Quiet(why));
            }

            _play.IsDull = !typing.CanPlay;
            _play.SetTone(typing.CanPlay ? PlateTone.Accent : PlateTone.Panel);
            _play.Word = typing.Plate;
            HoldWhileAsking(_play, word => _play.Word = word, typing.IsAsking, typing.AskingPlate);
            ShowSlip(typing.Slip);
        }

        /// <summary>
        /// The ticket: what to type over the wells it goes into, and under them where the fold runs across the window, so that
        /// the wells stand whole over the fold and the tear line along it.
        /// </summary>
        private TicketPaper Ticket()
        {
            VisualElement say = Classed.Box(StyleNames.TypingSay, _sentence);
            VisualElement wells = Classed.Box(StyleNames.TypingWells, Classed.Box(StyleNames.TypingBox, _wells, _mark));
            var ticket = new TicketPaper(Ink, PaperCut.Large, StyleNames.TypingTicket);
            ticket.Add(Window.FoldsAcrossTheMiddle ? wells : say);
            ticket.Add(Window.FoldsAcrossTheMiddle ? say : wells);
            ticket.MakeOf(say, wells);
            return ticket;
        }
    }
}
