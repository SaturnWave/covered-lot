using System;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine.UIElements;

namespace CoveredLot.Client
{
    /// <summary>
    /// The code of a friend duel that waits for the friend (Q196; docs/design-q198/pick/friend.html): on one ticket the part
    /// to send, with the code in its wells, and under or beside the tear line the stub the player keeps, with their own try;
    /// and the plates that share the code and copy it.
    /// </summary>
    public sealed class CodeToSendView : DuelView<AppScreen.CodeToSend>
    {
        private const float IconSize = 24f;
        private const float SecondIconSize = 20f;

        private readonly IPhoneSharing _phone;
        private readonly PageTimer _copied;

        // The page's plate COPY, while a page is printed.
        private Option<WordPlate> _copyPlate = Option.None<WordPlate>();

        /// <param name="phone">Where the code goes when it is copied or shared.</param>
        public CodeToSendView(Navigator navigator, Ink ink, Action screenChanged, IPhoneSharing phone)
            : base(navigator, ink, screenChanged, StyleNames.CodeToSend)
        {
            _phone = phone;
            _copied = PageTimer.ForTheWordCopied(this);
        }

        protected override bool IsPrintedAlike(AppScreen.CodeToSend before, AppScreen.CodeToSend now) => false;

        protected override void Print(AppScreen.CodeToSend screen)
        {
            CodeToSendPicture code = CodeToSendPicture.Of(screen);
            SetTitle(code.Title);
            Body.Clear();
            Body.Add(TicketOf(code));
            Body.Add(PlatesOf(code));
        }

        /// <summary>Nothing on the page changes while it shows but what a press on COPY changes.</summary>
        protected override void Update(AppScreen.CodeToSend screen)
        {
        }

        private TicketPaper TicketOf(CodeToSendPicture code)
        {
            var wells = new CodeWells(code.Letters.Count);
            wells.Show(code.Letters, Option.None<int>());
            VisualElement send = Classed.Box(
                StyleNames.FriendSend,
                PaperText.Print(StyleNames.FriendHeading, code.Heading),
                wells,
                Classed.Box(
                    StyleNames.FriendSays,
                    PaperText.Sentence(StyleNames.FriendSay, code.GoodFor),
                    PaperText.Sentence(StyleNames.FriendSmall, code.WhatTheyDo)));
            VisualElement keep = Classed.Box(
                StyleNames.FriendKeep,
                Classed.Box(StyleNames.FriendTry, PaperText.Print(StyleNames.FriendHeading, code.TryHeading), TryOf(code.Try)),
                PaperText.Lines(StyleNames.FriendNotes, new[] { code.FriendSeesIt, code.RatingStays }));
            var ticket = new TicketPaper(Ink, PaperCut.Large, StyleNames.FriendTicket);
            ticket.Add(send);
            ticket.Add(keep);
            ticket.MakeOf(send, keep);
            return ticket;
        }

        /// <summary>What the player's own try came to: the bays it used, or that it was not solved.</summary>
        private static VisualElement TryOf(TryPicture mine) => mine switch
        {
            TryPicture.Bays bays => Classed.Box(
                StyleNames.FriendTryBays,
                PaperText.Print(StyleNames.FriendTryFigure, bays.Figure),
                PaperText.Print(StyleNames.FriendTryWord, bays.Word)),
            TryPicture.Words words => PaperText.Lines(StyleNames.FriendTryWords, new[] { words.Top, words.Bottom }),
            _ => throw new ArgumentOutOfRangeException(nameof(mine), "A try is printed in one of these ways."),
        };

        private VisualElement PlatesOf(CodeToSendPicture code)
        {
            WordPlate share = WordPlate.High(() => _phone.Share(code.SharePlate, code.ToShare));
            share.SetTone(PlateTone.Accent);
            share.Word = code.SharePlate;
            share.SetIcon(Icon.Share, IconSize);
            return Classed.Box(StyleNames.FriendPlates, share, CopyPlateOf(code));
        }

        /// <summary>COPY, which says COPIED for a while once it has: as high as SHARE beside it, and lower where it stands under it.</summary>
        private WordPlate CopyPlateOf(CodeToSendPicture code)
        {
            bool isBeside = Window.Ticket is TicketForm.Square or TicketForm.Wide;
            WordPlate copy = isBeside ? WordPlate.High(() => CopyIt(code)) : WordPlate.Second(() => CopyIt(code));
            copy.SetTone(PlateTone.Dark);
            copy.Word = code.CopyPlate;
            copy.SetIcon(Icon.Copy, isBeside ? IconSize : SecondIconSize);
            _copyPlate = Option.Some(copy);

            return copy;
        }

        private void CopyIt(CodeToSendPicture code)
        {
            _phone.Copy(code.ToCopy);
            SayOnTheCopyPlate(code.CopiedPlate);
            _copied.SayLater(() => SayOnTheCopyPlate(code.CopyPlate));
        }

        private void SayOnTheCopyPlate(string word)
        {
            if (_copyPlate.TryGet(out WordPlate? plate))
            {
                plate.Word = word;
            }
        }
    }
}
