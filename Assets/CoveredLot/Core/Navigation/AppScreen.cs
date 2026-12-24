using System;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Duels;
using CoveredLot.Core.Leagues;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using CoveredLot.Core.Shop;
using PuzzleCore;
using SharedClient;

namespace CoveredLot.Core.Navigation
{
    /// <summary>
    /// The screen the game shows (design section 7): the first launch's code screen (P12), the problem screen when the
    /// catalogue did not load, the home screen (P12), the level list, a level in play, the Daily Lot's page and a try at its
    /// lot (Q182), the league's pages (Q199), or the duels' and a try in one (Q168). The end card is no screen of its own: the
    /// play screen shows it whenever its session's outcome is not InPlay. Closed; only the navigator makes screens.
    /// </summary>
    public abstract class AppScreen
    {
        private AppScreen()
        {
        }

        /// <summary>The session the play screen plays, a level's or a try's, at the Daily Lot or in a duel; None on a screen with no lot in play.</summary>
        public Option<GameSession> SessionInPlay => this switch
        {
            Playing level => Option.Some(level.Session),
            PlayingDaily daily => Option.Some(daily.Play.Session),
            PlayingDuel duel => Option.Some(duel.Game.Session),
            _ => Option.None<GameSession>(),
        };

        /// <summary>
        /// The first launch's screen (P12): a field for the tester code from the invitation, and Start. After a code that is
        /// not one, it also asks for the code again.
        /// </summary>
        public sealed class FirstLaunch : AppScreen
        {
            internal FirstLaunch(bool afterAWrongCode) => AfterAWrongCode = afterAWrongCode;

            /// <summary>Whether the code typed last was not a code, which the screen says.</summary>
            public bool AfterAWrongCode { get; }
        }

        /// <summary>
        /// The home screen (P12), the owner's too (Q179): the number of the next level of the form's levels, a tester's
        /// next or the first level the owner has not won, and Play, which opens it; once every level is done, the line that
        /// the test is over in their place. Testers have no level list; the owner goes to theirs from here. The level cells
        /// play the levels <see cref="Plays"/> names.
        /// </summary>
        public sealed class Home : AppScreen
        {
            internal Home(
                Option<LevelNumber> next, int levels, Option<CatalogueEntry> attract, LevelStars stars,
                Option<DailyPage> dailyTicket, Option<LeagueInShort> league, Option<DuelsPage> duelTicket, Option<ShopInShort> shop)
            {
                Next = next;
                Levels = levels;
                Attract = attract;
                Stars = stars;
                DailyTicket = dailyTicket;
                LeagueInShort = league;
                DuelTicket = duelTicket;
                ShopPlate = shop;
            }

            /// <summary>The level Play opens; None once every level is done.</summary>
            public Option<LevelNumber> Next { get; }

            /// <summary>How many levels the form holds.</summary>
            public int Levels { get; }

            /// <summary>The level the home screen's attract lot plays (Covered Lot v2): the form's Level 1; None for a form without levels.</summary>
            public Option<CatalogueEntry> Attract { get; }

            /// <summary>The stars of each level the player has won, the most of its wins, which the level cells show (item 5's win screen).</summary>
            public LevelStars Stars { get; }

            /// <summary>Today's Daily Lot, which its ticket shows in short and opens (Q182); None while it is not open to the player.</summary>
            public Option<DailyPage> DailyTicket { get; }

            /// <summary>How the player stands in the league, whose place the ticket shows; None when nothing of it shows.</summary>
            public Option<LeagueInShort> LeagueInShort { get; }

            /// <summary>The player's duels, which their ticket shows in short and opens (Q168); None while they are not open to the player.</summary>
            public Option<DuelsPage> DuelTicket { get; }

            /// <summary>The shop, whose plate shows the player's gold (Q107); None while it is not open to the player.</summary>
            public Option<ShopInShort> ShopPlate { get; }

            /// <summary>
            /// How the strip shows the level's cell (Q181): the next level's cream; passed, with its stars, for a level before
            /// the next one, which a tester has passed in order, and for one won, as the owner wins levels from their list too;
            /// locked for the rest. Once every level is done, none is locked.
            /// </summary>
            public HomeCell CellOf(LevelNumber level)
            {
                if (!Next.TryGet(out LevelNumber next))
                {
                    return HomeCell.Passed;
                }

                return level.Value == next.Value ? HomeCell.Next
                    : level.Value < next.Value || Stars.Of(level).HasValue ? HomeCell.Passed
                    : HomeCell.Locked;
            }

            /// <summary>
            /// Whether the level's cell plays it (Q181): the next level's, as Play does, and a passed level's once more (Q212);
            /// a locked level's never.
            /// </summary>
            public bool Plays(LevelNumber level)
            {
                HomeCell cell = CellOf(level);
                return cell switch
                {
                    HomeCell.Next or HomeCell.Passed => true,
                    HomeCell.Locked => false,
                    _ => throw new ArgumentOutOfRangeException(nameof(level), cell, "A level's cell is one of three kinds: the set is closed."),
                };
            }
        }

        /// <summary>The problem screen of a catalogue that did not load: one sentence, and a line for each problem in development builds.</summary>
        public sealed class Problems : AppScreen
        {
            internal Problems(ReadOnlyArray<CatalogueProblem> list) => List = list;

            /// <summary>The catalogue's problems, in its order; never empty.</summary>
            public ReadOnlyArray<CatalogueProblem> List { get; }
        }

        /// <summary>The level list: the Example first, then Level 1 to N.</summary>
        public sealed class LevelList : AppScreen
        {
            internal LevelList(LevelEntries entries) => Entries = entries;

            /// <summary>Every entry of the catalogue, by its place in the list.</summary>
            public LevelEntries Entries { get; }
        }

        /// <summary>A level in play: its entry's index in the level list, and the session that plays it.</summary>
        public sealed class Playing : AppScreen
        {
            internal Playing(int index, GameSession session)
            {
                Index = index;
                Session = session;
            }

            /// <summary>The entry's index in the level list: 0 for the Example, n for Level n.</summary>
            public int Index { get; }

            public GameSession Session { get; }
        }

        /// <summary>The Daily Lot's page (Q182): a day as the player stands with it, and what the page says over it.</summary>
        public sealed class Daily : AppScreen
        {
            internal Daily(DailyPage page, DailyNotice notice, Option<LeagueInShort> league)
            {
                Page = page;
                Notice = notice;
                LeagueInShort = league;
            }

            public DailyPage Page { get; }

            public DailyNotice Notice { get; }

            /// <summary>How the player stands in the league, which the page's plate shows in short and opens (Q199); None when nothing of it shows.</summary>
            public Option<LeagueInShort> LeagueInShort { get; }
        }

        /// <summary>A try at a day's lot in play (Q182): the first, which counts, or a later one.</summary>
        public sealed class PlayingDaily : AppScreen
        {
            internal PlayingDaily(DailyPlay play) => Play = play;

            public DailyPlay Play { get; }
        }

        /// <summary>
        /// The page that tells how the league works, once, and asks whether the player is in (Q190). It has no plate but its two
        /// answers; Android's Back leaves it without one, and it is told another time.
        /// </summary>
        public sealed class LeagueIntro : AppScreen
        {
            internal LeagueIntro(LeagueWayBack back) => Back = back;

            /// <summary>Where the player goes on to when they stay out, and where the league's page leads back to when they are in.</summary>
            public LeagueWayBack Back { get; }
        }

        /// <summary>The league's page (Q184 to Q190): the present week or month as the player stands in it, and over it, while they choose one, their sign.</summary>
        public sealed class League : AppScreen
        {
            internal League(LeaguePage page, LeagueWayBack back)
                : this(page, back, Option.None<SignChoice>())
            {
            }

            internal League(LeaguePage page, LeagueWayBack back, SignChoice choice)
                : this(page, back, Option.Some(choice))
            {
            }

            private League(LeaguePage page, LeagueWayBack back, Option<SignChoice> choice)
            {
                Page = page;
                Back = back;
                Choice = choice;
            }

            public LeaguePage Page { get; }

            public LeagueWayBack Back { get; }

            /// <summary>The sign the player is choosing; None while they are not.</summary>
            public Option<SignChoice> Choice { get; }

            internal bool IsChoosingSign => Choice.HasValue;
        }

        /// <summary>What a closed league period came to for the player, shown once.</summary>
        public sealed class LeagueClosed : AppScreen
        {
            internal LeagueClosed(ClosedPeriod closed, LeagueWayBack back)
            {
                Closed = closed;
                Back = back;
            }

            public ClosedPeriod Closed { get; }

            /// <summary>Where the present period's page, which comes next, leads back to.</summary>
            public LeagueWayBack Back { get; }
        }

        /// <summary>The duels' page (Q168): the player's rating, their results that wait and the duels that are over, the ways to a new duel, and what it says over them.</summary>
        public sealed class Duels : AppScreen
        {
            internal Duels(DuelsPage page, DuelNotice notice)
            {
                Page = page;
                Notice = notice;
            }

            public DuelsPage Page { get; }

            public DuelNotice Notice { get; }
        }

        /// <summary>The player's one try in a duel, in play.</summary>
        public sealed class PlayingDuel : AppScreen
        {
            internal PlayingDuel(DuelGame game) => Game = game;

            public DuelGame Game { get; }
        }

        /// <summary>What came of a duel once the player's own try in it has ended.</summary>
        public sealed class DuelEnded : AppScreen
        {
            internal DuelEnded(DuelId duel, DuelStanding standing, Option<PlayerSign> sign, DuelNotice notice)
                : this(duel, standing, sign, notice, OpponentBlock.None, Option.None<LineStep>())
            {
            }

            private DuelEnded(DuelId duel, DuelStanding standing, Option<PlayerSign> sign, DuelNotice notice, OpponentBlock block, Option<LineStep> line)
            {
                Duel = duel;
                Standing = standing;
                Sign = sign;
                Notice = notice;
                Block = block;
                Line = line;
            }

            public DuelId Duel { get; }

            public DuelStanding Standing { get; }

            /// <summary>The sign the player stands beside their name, as far as the phone knows.</summary>
            public Option<PlayerSign> Sign { get; }

            /// <summary>What the page says about the next duel the player asked for from it.</summary>
            public DuelNotice Notice { get; }

            public OpponentBlock Block { get; }

            /// <summary>How far the player is with saying a line to the opponent; None while they are not at it.</summary>
            public Option<LineStep> Line { get; }

            /// <summary>Whether the page shows what came of the duel and no more: it asks nothing, says nothing about the next duel, and is not waiting for the server.</summary>
            public bool HasNothingOver => Notice == DuelNotice.None && Block == OpponentBlock.None && !Line.HasValue;

            /// <summary>Whether a slip about the lines is over the page that waits for the player: it offers them, or says that no answer came to the one they chose.</summary>
            internal bool IsOfferingLines => Line.TryGet(out LineStep? step) && step is not LineStep.Sending;

            /// <summary>The same page at this step of blocking the opponent, with nothing else over it.</summary>
            internal DuelEnded At(OpponentBlock block) => new(Duel, Standing, Sign, DuelNotice.None, block, Option.None<LineStep>());

            /// <summary>The same page at this step of saying a line to the opponent, with nothing else over it.</summary>
            internal DuelEnded At(LineStep line) => new(Duel, Standing, Sign, DuelNotice.None, OpponentBlock.None, Option.Some(line));
        }

        /// <summary>A try of a duel that is over, to watch: the player's own or the opponent's.</summary>
        public sealed class Replay : AppScreen
        {
            internal Replay(DuelEnded from, DuelSide side, ReplayState state)
            {
                From = from;
                Side = side;
                State = state;
            }

            /// <summary>The duel's own page, which the way back leads to.</summary>
            public DuelEnded From { get; }

            public DuelSide Side { get; }

            public ReplayState State { get; }
        }

        /// <summary>The page a friend duel starts from: the player's own try comes first, then the code for the friend.</summary>
        public sealed class FriendDuel : AppScreen
        {
            internal FriendDuel(DuelNotice notice) => Notice = notice;

            public DuelNotice Notice { get; }
        }

        /// <summary>The code of a friend duel that waits for the friend, to send them.</summary>
        public sealed class CodeToSend : AppScreen
        {
            internal CodeToSend(DuelWaiting result, FriendCode code)
            {
                Result = result;
                Code = code;
            }

            /// <summary>The player's own try, which waits.</summary>
            public DuelWaiting Result { get; }

            public FriendCode Code { get; }
        }

        /// <summary>The page where the player types a friend's code.</summary>
        public sealed class TypingCode : AppScreen
        {
            internal TypingCode(CodeSoFar code, Option<DuelJoinRefusal> refusal, DuelNotice notice)
            {
                Code = code;
                Refusal = refusal;
                Notice = notice;
            }

            public CodeSoFar Code { get; }

            /// <summary>Why the code typed opens no duel; None while it has not been tried, and once it is changed.</summary>
            public Option<DuelJoinRefusal> Refusal { get; }

            public DuelNotice Notice { get; }
        }

        /// <summary>The rating board: the players with the highest ratings, and the player's place among them or their neighbours.</summary>
        public sealed class RatingBoard : AppScreen
        {
            internal RatingBoard(RatingBoardState state, DuelNotice notice)
            {
                State = state;
                Notice = notice;
            }

            public RatingBoardState State { get; }

            /// <summary>What the page says about the duel the player asked for from it.</summary>
            public DuelNotice Notice { get; }
        }

        /// <summary>The shop (Q107 to Q110): the player's gold, what costs money, and the skins.</summary>
        public sealed class Shop : AppScreen
        {
            internal Shop(ShopPage page, ShopNotice notice)
            {
                Page = page;
                Notice = notice;
            }

            public ShopPage Page { get; }

            public ShopNotice Notice { get; }
        }

        /// <summary>One skin of the shop, looked at on its own ground, with its price or, once the player has got it here, in use.</summary>
        public sealed class SkinInShop : AppScreen
        {
            internal SkinInShop(ShopPage page, LotSkin skin)
            {
                Page = page;
                Skin = skin;
            }

            /// <summary>The shop it is looked at in, which the way back leads to.</summary>
            public ShopPage Page { get; }

            public LotSkin Skin { get; }

            /// <summary>Whether the player can still get it, which takes gold.</summary>
            public bool IsForSale => Page.HoldOf(Skin) == Option.Some(SkinHold.ForGold);
        }

        /// <summary>One of the Daily Lot's grounds, looked at in the shop (Q103): the days solved that give it, and how many of them the player has.</summary>
        public sealed class GroundInShop : AppScreen
        {
            private readonly ShopGrounds _grounds;

            internal GroundInShop(ShopPage page, ShopGrounds grounds, DailyReward reward)
            {
                Page = page;
                Reward = reward;
                _grounds = grounds;
            }

            /// <summary>The shop it is looked at in, which the way back leads to.</summary>
            public ShopPage Page { get; }

            /// <summary>What gives the ground.</summary>
            public DailyReward Reward { get; }

            /// <summary>How many days the player has solved.</summary>
            public int DaysSolved => _grounds.DaysSolved;

            /// <summary>Whether it is the player's.</summary>
            public SkinHold Hold => _grounds.HoldOf(Reward.Ground);
        }

        /// <summary>The card of a ground the Daily Lot has just given the player (Q103), before the day's page.</summary>
        public sealed class DailyPrize : AppScreen
        {
            internal DailyPrize(UtcDay day, DailyReward reward, LotSkin inUse)
            {
                Day = day;
                Reward = reward;
                InUse = inUse;
            }

            /// <summary>The day whose page follows.</summary>
            public UtcDay Day { get; }

            public DailyReward Reward { get; }

            /// <summary>The skin the player's lots have, and keep unless the player says otherwise.</summary>
            public LotSkin InUse { get; }
        }
    }
}
