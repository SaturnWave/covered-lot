using System;
using CoveredLot.Core.Duels;
using CoveredLot.Core.Leagues;
using CoveredLot.Core.Online;
using PuzzleCore;
using SharedClient.Analytics;

namespace CoveredLot.Core.Navigation
{
    /// <summary>
    /// The navigator's duels (Q168, docs/duel-server.md, drawn as Q199 picked). Home's ticket opens their page
    /// (<see cref="ShowDuels"/>), which leads to a rated duel, to a duel with a friend, whose code the player sends once they
    /// have played (<see cref="PlayAFriend"/>), to the page where a friend's code is typed (<see cref="EnterFriendCode"/>), to
    /// the rating board and to each duel's own page (<see cref="ShowDuel"/>). A page with a duel to play asks the server for
    /// it itself (<see cref="StartDuel"/>), says so while it waits, and says why when none comes. The try is the player's one
    /// try: left, it stays open for a day, and ended, it leads to what came of the duel. Both tries of a duel that is over can
    /// be watched from its page (<see cref="Watch"/>). The desk knows the duels (<see cref="DuelDesk"/>). A duel pays no gold
    /// and is no attempt at a level: the attempts' log hears nothing of it.
    /// </summary>
    public sealed partial class Navigator
    {
        /// <summary>The player's duels; None for a navigator made without them.</summary>
        private readonly Option<DuelDesk> _duels;

        /// <summary>
        /// The player's duels once they are open to them, with the Daily Lot: from level 20's win on, and for good once they know
        /// them. A tester has none.
        /// </summary>
        private Option<DuelDesk> OpenDuels =>
            HasMoreThanLevels && _duels.TryGet(out DuelDesk? desk) && (desk.IsKnown || IsPastLevel20) ? _duels : Option.None<DuelDesk>();

        /// <summary>On the home screen, shows the duels' page. Elsewhere, or before the duels are open to the player, it changes nothing.</summary>
        public void ShowDuels()
        {
            if (Screen is AppScreen.Home && OpenDuels.TryGet(out DuelDesk? desk))
            {
                ShowDuelsPage(desk);
            }
        }

        /// <summary>
        /// Plays a duel from the page that shows: the try the player has open, from where it was left; else the server is asked
        /// for the duel the page offers, which is the friend's whose code is typed, a new one for a friend, or a rated one, and
        /// the try begins with the answer (<see cref="DuelNotice.Asking"/>). The page says so when no answer comes or there is
        /// no duel, and the same press asks again. While it asks, with a code that is not whole, and on a page that offers no
        /// duel, it changes nothing.
        /// </summary>
        public void StartDuel()
        {
            if (!NoticeOn(Screen).TryGet(out DuelNotice notice) || notice == DuelNotice.Asking || !_duels.TryGet(out DuelDesk? desk))
            {
                return;
            }

            switch (Screen)
            {
                case AppScreen.TypingCode typing:
                    if (typing.Code.Whole.TryGet(out FriendCode? code))
                    {
                        Ask(desk, answered => desk.AskFor(code, answered));
                    }

                    break;
                case AppScreen.FriendDuel:
                    Ask(desk, desk.AskForAFriendDuel);
                    break;
                default:
                    if (!BeginsTheTry(desk))
                    {
                        Ask(desk, desk.AskForADuel);
                    }

                    break;
            }
        }

        /// <summary>Puts away what a page of the duels says over itself. While it says nothing, or asks the server, it changes nothing.</summary>
        public void CloseDuelNotice()
        {
            if (NoticeOn(Screen).TryGet(out DuelNotice notice) && notice is not (DuelNotice.None or DuelNotice.Asking) && _duels.TryGet(out DuelDesk? desk))
            {
                Say(desk, DuelNotice.None);
            }
        }

        /// <summary>
        /// On the duels' page, shows a duel of the player's on its own page: what came of one that is over, the code of a friend
        /// duel that waits for the friend, or the result that waits for a rival. Elsewhere it changes nothing.
        /// </summary>
        public void ShowDuel(DuelId duel)
        {
            if (Screen is AppScreen.Duels && _duels.TryGet(out DuelDesk? desk))
            {
                ShowWhatCame(desk, duel);
            }
        }

        /// <summary>On the page of a duel whose record had no answer, sends it once more. Elsewhere it changes nothing.</summary>
        public void SendTheTryAgain()
        {
            if (Screen is AppScreen.DuelEnded { Standing: DuelStanding.Unsent } ended && _duels.TryGet(out DuelDesk? desk))
            {
                desk.SendAgain();
                ShowWhatCame(desk, ended.Duel);
            }
        }

        /// <summary>
        /// On the duels' page, goes to the page a friend duel starts from. While the player has a try open, which comes first
        /// (Q193), and elsewhere, it changes nothing.
        /// </summary>
        public void PlayAFriend()
        {
            if (Screen is AppScreen.Duels { Notice: not DuelNotice.Asking } page && !page.Page.Open.HasValue)
            {
                Show(new AppScreen.FriendDuel(DuelNotice.None), EndedBy.Quit);
            }
        }

        /// <summary>
        /// Goes to the page where a friend's code is typed: from the duels' page, and from any page that says three of the
        /// player's results wait, since a friend's duel can still be played then. While the player has a try open, and
        /// elsewhere, it changes nothing.
        /// </summary>
        public void EnterFriendCode()
        {
            bool canGo = Screen switch
            {
                AppScreen.Duels page => page.Notice != DuelNotice.Asking && !page.Page.Open.HasValue,
                _ => NoticeOn(Screen).TryGet(out DuelNotice notice) && notice == DuelNotice.Full,
            };
            if (canGo)
            {
                Show(new AppScreen.TypingCode(CodeSoFar.Empty, Option.None<DuelJoinRefusal>(), DuelNotice.None), EndedBy.Quit);
            }
        }

        /// <summary>Types a character of a friend's code after the others. One that no code holds, one too many, and any on another screen change nothing.</summary>
        public void TypeLetter(char letter) => Type(code => code.With(letter));

        /// <summary>Takes the last character typed away.</summary>
        public void DeleteLetter() => Type(code => code.WithoutTheLast());

        /// <summary>Takes the code in the text the player copied, in place of what is typed; a text with no code in it changes nothing.</summary>
        public void PasteCode(string copied) => Type(code => CodeSoFar.In(copied).TryGet(out CodeSoFar? found) ? found : code);

        /// <summary>
        /// On the duels' page, shows the rating board, which the server is asked for; on the board's page that had no answer,
        /// asks once more. Elsewhere it changes nothing.
        /// </summary>
        public void ShowRatingBoard()
        {
            bool canShow = Screen is AppScreen.Duels { Notice: not DuelNotice.Asking } or AppScreen.RatingBoard { State: RatingBoardState.NoAnswer };
            if (!canShow || !_duels.TryGet(out DuelDesk? desk))
            {
                return;
            }

            var asking = new AppScreen.RatingBoard(new RatingBoardState.Asked(), DuelNotice.None);
            Show(asking, EndedBy.Quit);
            desk.AskForTheBoard(answer => Answered(asking, answer));
        }

        /// <summary>Whether the page of a duel's result offers never to meet its opponent again: there is one, who has not left the game, and it has not been done.</summary>
        public bool CanBlock =>
            Screen is AppScreen.DuelEnded { Standing: DuelStanding.Over { Result: DuelResult.Played played } } && played.Opponent.HasValue && !played.Talk.IsBlocked;

        /// <summary>On such a page, asks the player whether they are sure. Elsewhere, and while something else is over the page, it changes nothing.</summary>
        public void AskToBlock()
        {
            if (CanBlock && Screen is AppScreen.DuelEnded { HasNothingOver: true } ended)
            {
                Show(ended.At(OpponentBlock.Asks), EndedBy.Quit);
            }
        }

        /// <summary>The player keeps the opponent: the page is as it was before it asked. While it does not ask it changes nothing.</summary>
        public void KeepOpponent()
        {
            if (Screen is AppScreen.DuelEnded { Block: OpponentBlock.Asks or OpponentBlock.NoConnection } ended && _duels.TryGet(out DuelDesk? desk))
            {
                ShowWhatCame(desk, ended.Duel);
            }
        }

        /// <summary>The player is sure: the server is told that the two are never paired again. While the page does not ask it changes nothing.</summary>
        public void BlockOpponent()
        {
            if (!(Screen is AppScreen.DuelEnded { Block: OpponentBlock.Asks or OpponentBlock.NoConnection } ended) || !_duels.TryGet(out DuelDesk? desk))
            {
                return;
            }

            AppScreen.DuelEnded sending = ended.At(OpponentBlock.Sending);
            Show(sending, EndedBy.Quit);
            desk.Block(ended.Duel, isKept => BlockAnswered(desk, sending, isKept));
        }

        /// <summary>
        /// On the page of a duel that is over, watches the player's own try or the opponent's, which the server is asked for
        /// unless the phone still has it. For a try that cannot be watched (<see cref="DuelStanding.Over.CanWatch"/>), while the
        /// page asks or says something, and elsewhere, it changes nothing.
        /// </summary>
        public void Watch(DuelSide side)
        {
            if (Screen is AppScreen.DuelEnded { HasNothingOver: true, Standing: DuelStanding.Over over } ended && over.CanWatch(side))
            {
                AskForTheReplay(ended, side);
            }
        }

        /// <summary>On the page of a replay that had no answer, asks the server once more. Elsewhere it changes nothing.</summary>
        public void AskForTheReplayAgain()
        {
            if (Screen is AppScreen.Replay { State: ReplayState.NoAnswer } replay)
            {
                AskForTheReplay(replay.From, replay.Side);
            }
        }

        /// <summary>
        /// The way back from a page of the duels: from their own page to the home screen, from a replay to its duel's page, from
        /// any other to theirs. The question whether to block an opponent and the lines to say to them are put away first. On any
        /// other screen it changes nothing.
        /// </summary>
        public void LeaveDuels()
        {
            if (!_duels.TryGet(out DuelDesk? desk))
            {
                return;
            }

            switch (Screen)
            {
                case AppScreen.DuelEnded { Block: OpponentBlock.Asks or OpponentBlock.NoConnection }:
                    KeepOpponent();
                    break;
                case AppScreen.DuelEnded { IsOfferingLines: true }:
                    SayNothing();
                    break;
                case AppScreen.Duels:
                    // The page's results are seen before home's ticket counts the new ones.
                    desk.PageLeft();
                    Show(HomeScreen(), EndedBy.Quit);
                    break;
                case AppScreen.Replay replay:
                    Show(replay.From, EndedBy.Quit);
                    break;
                case AppScreen.DuelEnded or AppScreen.FriendDuel or AppScreen.CodeToSend or AppScreen.TypingCode or AppScreen.RatingBoard:
                    ShowDuelsPage(desk);
                    break;
            }
        }

        /// <summary>The player's duels, as home's ticket shows them in short; None while they are not open to the player.</summary>
        private Option<DuelsPage> DuelsNow => OpenDuels.TryGet(out DuelDesk? desk) ? Option.Some(desk.Page) : Option.None<DuelsPage>();

        /// <summary>The sign beside the player's name, which the league's tables show; None when none stands there, or the phone has seen no table.</summary>
        private Option<PlayerSign> OwnSign => _league.TryGet(out LeagueDesk? desk) ? desk.Sign : Option.None<PlayerSign>();

        /// <summary>What a page that offers a duel says over itself; None for every other screen.</summary>
        private static Option<DuelNotice> NoticeOn(AppScreen screen) => screen switch
        {
            AppScreen.Duels duels => Option.Some(duels.Notice),
            AppScreen.DuelEnded ended => Option.Some(ended.Notice),
            AppScreen.FriendDuel friend => Option.Some(friend.Notice),
            AppScreen.TypingCode typing => Option.Some(typing.Notice),
            AppScreen.RatingBoard board => Option.Some(board.Notice),
            _ => Option.None<DuelNotice>(),
        };

        /// <summary>The page that offers a duel says this over itself from now on, as the phone knows the duels now.</summary>
        private void Say(DuelDesk desk, DuelNotice notice)
        {
            switch (Screen)
            {
                case AppScreen.DuelEnded ended:
                    ShowWhatCame(desk, ended.Duel, notice);
                    break;
                case AppScreen.Duels:
                    Show(new AppScreen.Duels(desk.Page, notice), EndedBy.Quit);
                    break;
                case AppScreen.FriendDuel:
                    Show(new AppScreen.FriendDuel(notice), EndedBy.Quit);
                    break;
                case AppScreen.TypingCode typing:
                    Show(new AppScreen.TypingCode(typing.Code, Option.None<DuelJoinRefusal>(), notice), EndedBy.Quit);
                    break;
                case AppScreen.RatingBoard board:
                    Show(new AppScreen.RatingBoard(board.State, notice), EndedBy.Quit);
                    break;
                default:
                    throw new InvalidOperationException("The screen that shows offers no duel.");
            }
        }

        private void ShowDuelsPage(DuelDesk desk)
        {
            desk.PageShown();
            Show(new AppScreen.Duels(desk.Page, DuelNotice.None), EndedBy.Quit);
        }

        /// <summary>
        /// Shows what has come of a duel once the player's own try in it has ended: the code to send while a friend has not taken
        /// the duel, or the duel's page. One the server knows nothing of has none: the duels' page says so.
        /// </summary>
        private void ShowWhatCame(DuelDesk desk, DuelId duel, DuelNotice notice = DuelNotice.None)
        {
            DuelStanding standing = desk.StandingOf(duel);
            switch (standing)
            {
                case DuelStanding.Unknown:
                    Show(new AppScreen.Duels(desk.Page, DuelNotice.NotCounted), EndedBy.Quit);
                    break;
                case DuelStanding.Waiting waiting when waiting.Result.Code.TryGet(out FriendCode? code):
                    Show(new AppScreen.CodeToSend(waiting.Result, code), EndedBy.Quit);
                    break;
                default:
                    Show(new AppScreen.DuelEnded(duel, standing, OwnSign, notice), EndedBy.Quit);
                    if (standing is DuelStanding.Over)
                    {
                        desk.ResultShown(duel);
                    }

                    break;
            }
        }

        /// <summary>Plays the try the phone has open; returns whether it has one.</summary>
        private bool BeginsTheTry(DuelDesk desk)
        {
            if (!desk.Begin().TryGet(out DuelGame? game))
            {
                return false;
            }

            Show(new AppScreen.PlayingDuel(game), EndedBy.Quit);
            return true;
        }

        /// <summary>The page that shows asks the server for a duel, and says so until the answer comes.</summary>
        private void Ask(DuelDesk desk, Action<Action<DuelAsk>> ask)
        {
            Say(desk, DuelNotice.Asking);
            AppScreen asking = Screen;
            ask(answer => Answered(desk, asking, answer));
        }

        /// <summary>
        /// The server's answer to the page that asked, while the player is still on it: the try begins, or the page says what
        /// came. Once they have left it, a duel that has opened only changes what the ticket and the duels' page show.
        /// </summary>
        private void Answered(DuelDesk desk, AppScreen asking, DuelAsk ask)
        {
            if (!ReferenceEquals(Screen, asking))
            {
                if (ask is DuelAsk.Open)
                {
                    ShowWhatChanged(desk);
                }

                return;
            }

            switch (ask)
            {
                case DuelAsk.Open:
                    // The desk has just kept the duel, so its try begins.
                    _ = BeginsTheTry(desk);
                    break;
                case DuelAsk.Full:
                    Say(desk, DuelNotice.Full);
                    break;
                case DuelAsk.NoLot:
                    Say(desk, DuelNotice.NoLot);
                    break;
                case DuelAsk.NoAnswer:
                    Say(desk, DuelNotice.NoConnection);
                    break;
                case DuelAsk.CodeRefused { Reason: DuelJoinRefusal.AttemptOpen }:
                    // The try that is open comes with the list, and the duels' page has it.
                    ShowDuelsPage(desk);
                    break;
                case DuelAsk.CodeRefused refused when asking is AppScreen.TypingCode typing:
                    Show(new AppScreen.TypingCode(typing.Code, Option.Some(refused.Reason), DuelNotice.None), EndedBy.Quit);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(ask), "The navigator has no step for this answer.");
            }

            ScreenUpdated();
        }

        /// <summary>The board's answer, or none, while the player is still on the page that asked.</summary>
        private void Answered(AppScreen.RatingBoard asking, Option<RatingBoardAnswer> answer)
        {
            if (!ReferenceEquals(Screen, asking))
            {
                return;
            }

            RatingBoardState state = answer.TryGet(out RatingBoardAnswer? given) ? new RatingBoardState.Given(given) : new RatingBoardState.NoAnswer();
            Show(new AppScreen.RatingBoard(state, DuelNotice.None), EndedBy.Quit);
            ScreenUpdated();
        }

        private void AskForTheReplay(AppScreen.DuelEnded from, DuelSide side)
        {
            if (_duels.TryGet(out DuelDesk? desk))
            {
                var asking = new AppScreen.Replay(from, side, new ReplayState.Asked());
                Show(asking, EndedBy.Quit);
                desk.AskForTheReplays(from.Duel, answer => Answered(asking, answer));
            }
        }

        /// <summary>The duel's tries, or no answer, while the player is still on the page that asked: the try begins to play.</summary>
        private void Answered(AppScreen.Replay asking, Option<DuelReplays> answer)
        {
            if (!ReferenceEquals(Screen, asking))
            {
                return;
            }

            ReplayState state = !answer.TryGet(out DuelReplays? replays) ? new ReplayState.NoAnswer()
                : replays.Of(asking.Side).TryGet(out WatchedTry? watched) ? new ReplayState.Given(new Watching(watched))
                : new ReplayState.Gone();
            Show(new AppScreen.Replay(asking.From, asking.Side, state), EndedBy.Quit);
            ScreenUpdated();
        }

        /// <summary>The server's answer to the block, or none, while the player is still on the page that sent it.</summary>
        private void BlockAnswered(DuelDesk desk, AppScreen.DuelEnded sending, bool isKept)
        {
            if (!ReferenceEquals(Screen, sending))
            {
                return;
            }

            if (isKept)
            {
                ShowWhatCame(desk, sending.Duel);
            }
            else
            {
                Show(sending.At(OpponentBlock.NoConnection), EndedBy.Quit);
            }

            ScreenUpdated();
        }

        /// <summary>Changes the code that is typed, unless the server is being asked for its duel; a refusal of the code before goes.</summary>
        private void Type(Func<CodeSoFar, CodeSoFar> change)
        {
            if (Screen is AppScreen.TypingCode { Notice: not DuelNotice.Asking } typing)
            {
                CodeSoFar changed = change(typing.Code);
                if (!ReferenceEquals(changed, typing.Code))
                {
                    Show(new AppScreen.TypingCode(changed, Option.None<DuelJoinRefusal>(), DuelNotice.None), EndedBy.Quit);
                }
            }
        }

        /// <summary>Whether a friend can still take the duel by its code.</summary>
        private static bool CanBeSent(DuelDesk desk, DuelId duel) => desk.StandingOf(duel) is DuelStanding.Waiting waiting && waiting.Result.Code.HasValue;

        private void Follow(DuelDesk desk) => desk.Changed = () => ShowWhatChanged(desk);

        /// <summary>
        /// An answer changed the player's duels: home's ticket, the duels' page or the page of a duel that was not over is made
        /// anew, and so is the page of one that was when its opponent has said something or has left the game; the page of a code
        /// that no friend can use any more turns to what has come of the duel. A page that is asking for a duel stays, as its own
        /// answer makes it anew (<see cref="Answered(DuelDesk, AppScreen, DuelAsk)"/>), and so does a result's with something over
        /// it, which is made anew when that goes.
        /// </summary>
        private void ShowWhatChanged(DuelDesk desk)
        {
            switch (Screen)
            {
                case AppScreen.Home { DuelTicket: var ticket } when ticket.HasValue:
                    Show(HomeScreen(), EndedBy.Quit);
                    ScreenUpdated();
                    break;
                case AppScreen.Duels { Notice: not DuelNotice.Asking } duels:
                    Show(new AppScreen.Duels(desk.Page, duels.Notice), EndedBy.Quit);
                    ScreenUpdated();
                    break;
                case AppScreen.DuelEnded { Notice: not DuelNotice.Asking, Standing: not DuelStanding.Over } ended:
                    ShowWhatCame(desk, ended.Duel, ended.Notice);
                    ScreenUpdated();
                    break;
                case AppScreen.DuelEnded { HasNothingOver: true, Standing: DuelStanding.Over shown } ended
                    when desk.StandingOf(ended.Duel) is DuelStanding.Over now && !now.ShowsTheSameAs(shown):
                    ShowWhatCame(desk, ended.Duel);
                    ScreenUpdated();
                    break;
                case AppScreen.CodeToSend toSend when !CanBeSent(desk, toSend.Result.Duel):
                    ShowWhatCame(desk, toSend.Result.Duel);
                    ScreenUpdated();
                    break;
            }
        }
    }
}
