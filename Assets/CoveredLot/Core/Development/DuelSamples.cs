using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Duels;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Online;
using CoveredLot.Core.Session;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Records;
using PuzzleCore.Rules;
using PuzzleCore.Search;
using SharedClient;

namespace CoveredLot.Core.Development
{
    /// <summary>
    /// The duels of the player the picked design is drawn for (docs/design-q198/kit/data.js and pick/states.js, Q199), for the
    /// captures run and the screens' tests, on Thursday 17 December 2026 at three in the afternoon where they live: a rating of
    /// 1,586 after 13 duels won, 4 drawn and 7 lost, and the rating board around them. Where a name of the design is not made
    /// of the game's own words, one of about its width stands in. A sample's desk keeps its book in memory and asks a server
    /// that answers what the sample needs, and nothing else.
    /// </summary>
    public static class DuelSamples
    {
        private const int SecondsAheadOfUtc = 3 * 3600;
        private const string Today = "2026-12-17T08:00:00Z";
        private const string Yesterday = "2026-12-16T15:00:00Z";
        private const string Tuesday = "2026-12-15T10:00:00Z";
        private const string LongAgo = "2026-12-01T12:00:00Z";
        private const string TomorrowAtTwentyPastTwo = "2026-12-18T11:20:00Z";
        private const int Rating = 1586;

        /// <summary>The number the ids of the player's own try and of the results that wait begin at, past those of the duels that are over.</summary>
        private const int OwnTry = 100;

        /// <summary>How far the rival's try has been watched in <see cref="DuelSample.Watching"/>: its ninth piece has just left.</summary>
        private const int PieceWatched = 9;

        /// <summary>The duels before the design's ten, the newest first: won, drawn or lost.</summary>
        private const string EarlierOutcomes = "WLWWDLWLWWLWDWL";

        /// <summary>The first word of the names in the parts of the lists that the design does not write out.</summary>
        private static readonly ReadOnlyArray<string> First = ReadOnlyArray.Of("Amber", "Brave", "Cosy", "Dapper", "Eager");

        private static readonly ReadOnlyArray<string> Second = ReadOnlyArray.Of(
            "Heron", "Otter", "Badger", "Lynx", "Kestrel", "Mole", "Moose", "Wren", "Magpie", "Plover", "Falcon", "Newt", "Crab", "Stork", "Gecko", "Raven");

        /// <summary>The rating board's first twenty, by rating.</summary>
        private static readonly ReadOnlyArray<BoardPlayer> TopTwenty = ReadOnlyArray.Of(
            new BoardPlayer("Velvet Hare", 2214, PlayerSign.Moon),
            new BoardPlayer("Noble Stork", 2187, PlayerSign.Cup),
            new BoardPlayer("Brisk Otter", 2187, PlayerSign.Wave),
            new BoardPlayer("Zesty Carp", 2160),
            new BoardPlayer("Silver Tern", 2131, PlayerSign.Heart),
            new BoardPlayer("Amber Heron", 2118, PlayerSign.Cup),
            new BoardPlayer("Rapid Stoat", 2102),
            new BoardPlayer("Civil Gecko", 2095, PlayerSign.Flag),
            new BoardPlayer("Upbeat Seal", 2088),
            new BoardPlayer("Nimble Lamb", 2071, PlayerSign.Hat),
            new BoardPlayer("Clever Snail", 2066, PlayerSign.Snail),
            new BoardPlayer("Frosty Mole", 2059),
            new BoardPlayer("Steady Ibex", 2059, PlayerSign.Thumb),
            new BoardPlayer("Calm Badger", 2047),
            new BoardPlayer("Bright Crane", 2040, PlayerSign.Flag),
            new BoardPlayer("Sunny Tern", 2033),
            new BoardPlayer("Quick Vole", 2031, PlayerSign.Wave),
            new BoardPlayer("Royal Wapiti", 2024, PlayerSign.Moon),
            new BoardPlayer("Patient Crab", 2020),
            new BoardPlayer("Warm Bison", 2011, PlayerSign.Heart));

        /// <summary>The rows of the board's top, counted from 0, where the player stands in <see cref="DuelSample.BoardTop"/> and in <see cref="DuelSample.BoardFarDown"/>.</summary>
        private const int RowInTheTop = 12;
        private const int RowFarDown = 62;

        private static readonly ReadOnlyArray<BoardPlayer> Neighbours = ReadOnlyArray.Of(
            new BoardPlayer("Keen Falcon", 1604),
            new BoardPlayer("Sandy Skua", 1599, PlayerSign.Snail),
            new BoardPlayer("Tidy Robin", 1597),
            new BoardPlayer("Lucky Newt", 1591, PlayerSign.Wave),
            new BoardPlayer("Dusty Lynx", 1588),
            BoardPlayer.You(Rating),
            new BoardPlayer("Polar Dove", 1583),
            new BoardPlayer("Misty Owl", 1580, PlayerSign.Cup),
            new BoardPlayer("Mellow Crab", 1574),
            new BoardPlayer("Vivid Puffin", 1571, PlayerSign.Flag),
            new BoardPlayer("Prime Raven", 1566, PlayerSign.Hat));

        /// <summary>The player's duels in the sample.</summary>
        /// <param name="texts">Where the shipped levels' texts are read from, one of which is the lot of the player's own try.</param>
        public static DuelDesk DeskOf(DuelSample sample, ILevelTexts texts) =>
            new(new Books(BookOf(sample, texts)), new Server(sample, texts), () => DailySamples.Noon, moment => new LocalMoment(moment, SecondsAheadOfUtc), StoppedClock.Instance);

        /// <summary>Presses the way from the owner's home to the sample's page.</summary>
        public static void Open(DuelSample sample, Navigator navigator)
        {
            navigator.ShowDuels();
            switch (sample)
            {
                case DuelSample.Full or DuelSample.NoLot or DuelSample.Offline:
                    navigator.StartDuel();
                    break;
                case DuelSample.FriendStart:
                    navigator.PlayAFriend();
                    break;
                case DuelSample.Typing:
                    navigator.EnterFriendCode();
                    foreach (char letter in "7KQ")
                    {
                        navigator.TypeLetter(letter);
                    }

                    break;
                case DuelSample.CodeRefused:
                    navigator.EnterFriendCode();
                    navigator.PasteCode("7KQ4 MXT8");
                    navigator.StartDuel();
                    break;
                case DuelSample.Board or DuelSample.BoardTop or DuelSample.BoardFarDown or DuelSample.BoardSettling or DuelSample.BoardInactive or DuelSample.BoardEmpty
                    or DuelSample.BoardOffline:
                    navigator.ShowRatingBoard();
                    break;
                case DuelSample.Blocking:
                    navigator.ShowDuel(IdOf(0));
                    navigator.AskToBlock();
                    break;
                case DuelSample.ChoosingALine:
                    navigator.ShowDuel(IdOf(0));
                    navigator.ChooseALine();
                    break;
                case DuelSample.Watching or DuelSample.ReplayOffline or DuelSample.ReplayGone:
                    navigator.ShowDuel(IdOf(0));
                    navigator.Watch(DuelSide.Theirs);
                    StepOn(PieceWatched, navigator.Screen);
                    break;
                default:
                    if (PageOf(sample).TryGet(out DuelId? duel))
                    {
                        navigator.ShowDuel(duel);
                    }

                    break;
            }
        }

        /// <summary>Watches this many pieces leave, when the page has a try to watch, and stops there.</summary>
        private static void StepOn(int pieces, AppScreen page)
        {
            if (page is AppScreen.Replay { State: ReplayState.Given { Watching: var watching } })
            {
                for (int piece = 0; piece < pieces; piece++)
                {
                    _ = watching.StepOn();
                }
            }
        }

        /// <summary>The duel whose own page the sample shows; None for a sample of another page.</summary>
        private static Option<DuelId> PageOf(DuelSample sample) => sample switch
        {
            DuelSample.Won or DuelSample.FirstWin or DuelSample.NeitherSolved or DuelSample.FriendWon or DuelSample.CalledOff or DuelSample.LinesSaid
                or DuelSample.LinesOff => Option.Some(IdOf(0)),
            DuelSample.Drawn => Option.Some(IdOf(1)),
            DuelSample.Lost => Option.Some(IdOf(2)),
            DuelSample.NoRival => Option.Some(IdOf(4)),
            DuelSample.OpponentLeft => Option.Some(IdOf(7)),
            DuelSample.RivalNotSent => Option.Some(IdOf(8)),
            DuelSample.Sending or DuelSample.NotSent => Option.Some(IdOf(OwnTry)),
            DuelSample.Waiting or DuelSample.WaitingNotSolved or DuelSample.CodeToSend or DuelSample.FriendPlays => Option.Some(IdOf(OwnTry + 1)),
            _ => Option.None<DuelId>(),
        };

        private static DuelBook BookOf(DuelSample sample, ILevelTexts texts) => sample switch
        {
            DuelSample.FirstVisit => DuelBook.Empty.With(Answer(new ShownRating(1500, isProvisional: true), Array.Empty<DuelWaiting>(), Array.Empty<DuelResult>())),
            DuelSample.TryOpen => Settled(WithACode("R9BDH2WX", Yesterday, peak: 5, par: 4), Rated(2, Today, peak: 3, par: 3)).WithTry(OpenTry(texts)),
            DuelSample.TryNotSent or DuelSample.Sending or DuelSample.NotSent => Settled(Rated(2, Yesterday, peak: 4, par: 3)).WithTry(EndedTry(texts)),
            DuelSample.Full => Settled(Rated(3, Tuesday, peak: 4, par: 4), Rated(2, Yesterday, peak: 4, par: 3), Rated(1, Today, peak: 3, par: 3)),
            DuelSample.CodeToSend => Settled(WithACode("7KQ4MXT9", Today, peak: 3, par: 3)),
            DuelSample.FriendPlays => Settled(new DuelWaiting(IdOf(OwnTry + 1), DuelKind.Friend, Solved(3, 3), Today, Option.None<FriendCode>())),
            DuelSample.WaitingNotSolved => Settled(new DuelWaiting(IdOf(OwnTry + 1), DuelKind.Rated, Failed(3), Today, Option.None<FriendCode>())),
            DuelSample.FirstWin => WithNewest(Rated(0, "Copper Finch", PlayerSign.Thumb, Solved(3, 3), Solved(4, 3), before: 1500, after: 1741)),
            DuelSample.NeitherSolved => WithNewest(Rated(0, "Copper Finch", PlayerSign.Thumb, Failed(3), Failed(3), before: 1585, after: 1586)),
            DuelSample.FriendWon => WithNewest(FriendDuel(0, "Hidden Wren", Solved(4, 3), Solved(5, 3), isNew: false)),
            DuelSample.CalledOff => WithNewest(new DuelResult.Withdrawn(IdOf(0), DuelKind.Rated, Solved(3, 3), Today, isNew: false)),
            DuelSample.LinesSaid => WithBothLines(),
            DuelSample.LinesOff => WithBothLines().WithLines(LinesSwitch.Off),
            _ => Settled(Rated(2, Yesterday, peak: 4, par: 3), Rated(1, Today, peak: 3, par: 3)),
        };

        /// <summary>The book of the design's player with these results that wait, the oldest first.</summary>
        private static DuelBook Settled(params DuelWaiting[] waiting) =>
            DuelBook.Empty.WithPageSeen().With(Answer(new ShownRating(Rating, isProvisional: false), waiting, PastDuels().ToArray()));

        /// <summary>The same with another duel in place of the newest.</summary>
        private static DuelBook WithNewest(DuelResult newest) => DuelBook.Empty.WithPageSeen().With(
            Answer(new ShownRating(Rating, isProvisional: false), Array.Empty<DuelWaiting>(), PastDuels().Skip(1).Prepend(newest).ToArray()));

        /// <summary>The same with the design's two lines after the newest: "GOOD DUEL" is the player's and "WELL PLAYED" the rival's.</summary>
        private static DuelBook WithBothLines()
        {
            DuelResult.Played newest = Rated(0, "Copper Finch", PlayerSign.Thumb, Solved(3, 3), Solved(4, 3), before: 1574, after: 1586);
            return WithNewest(newest.With(new DuelTalk(Option.Some(DuelLine.GoodDuel), Option.Some(DuelLine.WellPlayed), isBlocked: false)));
        }

        private static DuelsAnswer Answer(ShownRating rating, DuelWaiting[] waiting, DuelResult[] results) =>
            new(rating.Points, rating.IsProvisional, Option.None<DuelAttempt>(), ReadOnlyArray.CopyOf(waiting), ReadOnlyArray.CopyOf(results));

        private static DuelWaiting Rated(int number, string since, int peak, int par) =>
            new(IdOf(OwnTry + number), DuelKind.Rated, Solved(peak, par), since, Option.None<FriendCode>());

        private static DuelWaiting WithACode(string code, string since, int peak, int par) =>
            new(IdOf(OwnTry + 1), DuelKind.Friend, Solved(peak, par), since, FriendCode.Parse(code));

        /// <summary>The player's duels that are over, the newest first: the design's ten, and as many before them as its counts need.</summary>
        private static IEnumerable<DuelResult> PastDuels()
        {
            yield return Rated(0, "Copper Finch", PlayerSign.Thumb, Solved(3, 3), Solved(4, 3), before: 1574, after: 1586, isNew: true);
            yield return Rated(1, "Early Kestrel", PlayerSign.Flag, Solved(4, 3), Solved(4, 3), before: 1573, after: 1574);
            yield return Rated(2, "Epic Magpie", PlayerSign.Hat, Solved(5, 4), Solved(4, 4), before: 1582, after: 1573);
            yield return FriendDuel(3, "Hidden Wren", Solved(4, 3), Failed(3), isNew: false);
            yield return new DuelResult.Voided(IdOf(4), DuelKind.Rated, Solved(3, 3), Tuesday, isNew: false);
            yield return Rated(5, "Lucky Newt", PlayerSign.Wave, Solved(3, 3), Solved(5, 3), before: 1570, after: 1582);
            yield return Rated(6, "Jolly Plover", PlayerSign.Cup, Failed(3), Solved(4, 3), before: 1581, after: 1570);
            yield return new DuelResult.Played(
                IdOf(7), DuelKind.Rated, Solved(4, 4), LongAgo, isNew: false, Solved(4, 4), Option.None<PlayerBadge>(), Option.Some(new DuelRatingChange(1580, 1581)),
                DuelTalk.Silence);
            yield return Rated(8, "Gentle Moose", PlayerSign.Heart, Solved(4, 3), new DuelPlay.Unsent(), before: 1569, after: 1580);
            yield return Rated(9, "Prime Raven", PlayerSign.Hat, Solved(3, 3), Solved(4, 3), before: 1557, after: 1569);
            int rating = 1557;
            for (int index = 0; index < EarlierOutcomes.Length; index++)
            {
                (int theirs, int change) = EarlierOutcomes[index] switch
                {
                    'W' => (5, 11),
                    'D' => (4, 1),
                    _ => (3, -10),
                };
                yield return Rated(10 + index, NameOf(index), PlayerSign.Moon, Solved(4, 3), Solved(theirs, 3), rating - change, rating);
                rating -= change;
            }
        }

        private static DuelResult.Played Rated(int number, string opponent, PlayerSign sign, DuelPlay mine, DuelPlay theirs, int before, int after, bool isNew = false) =>
            new(
                IdOf(number), DuelKind.Rated, mine, LongAgo, isNew, theirs, Option.Some(new PlayerBadge(SampleNames.Of(opponent), Option.Some(sign))),
                Option.Some(new DuelRatingChange(before, after)), DuelTalk.Silence);

        private static DuelResult.Played FriendDuel(int number, string opponent, DuelPlay mine, DuelPlay theirs, bool isNew) => new(
            IdOf(number), DuelKind.Friend, mine, LongAgo, isNew, theirs,
            Option.Some(new PlayerBadge(SampleNames.Of(opponent), Option.None<PlayerSign>())), Option.None<DuelRatingChange>(), DuelTalk.Silence);

        private static DuelPlay Solved(int peak, int par) => new DuelPlay.Counted(Result(DailyEnd.Won, peak, par));

        private static DuelPlay Failed(int par) => new DuelPlay.Counted(Result(DailyEnd.Failed, 6, par));

        private static DailyResult Result(DailyEnd end, int peak, int par) => new(end, new Peak(new CapacityCount(peak)), new PeakPar(new CapacityCount(par)));

        private static DuelTry OpenTry(ILevelTexts texts)
        {
            DuelLot lot = LotFrom(texts);
            return new DuelTry.Open(lot, KeptAttempt.NotBegun(lot.Entry.Level));
        }

        private static DuelTry EndedTry(ILevelTexts texts)
        {
            DuelLot lot = LotFrom(texts);
            return new DuelTry.Ended(lot, lot.RecordOf(ReadOnlyArray.Empty<RecordAction<Exit>>()), Result(DailyEnd.Won, 3, 3));
        }

        private static DuelLot LotFrom(ILevelTexts texts)
        {
            ServedBoard board = DailySamples.BoardFrom(texts);
            var attempt = new DuelAttempt(new DuelBoard(IdOf(OwnTry), board.Text, board.Par), DuelKind.Rated, DuelSeat.First, TomorrowAtTwentyPastTwo);
            return DuelLot.Of(attempt).TryGet(out DuelLot? lot) ? lot : throw new InvalidOperationException("The samples' lot does not load.");
        }

        /// <summary>The two tries of the newest duel, as its result has them: both solved the samples' lot, the player with three bays and the rival with four.</summary>
        private static DuelReplaysAnswer TriesFrom(ILevelTexts texts)
        {
            DuelLot lot = LotFrom(texts);
            return new DuelReplaysAnswer.Replays(
                lot.Attempt.Board.Text, lot.Attempt.Board.Par, Option.Some(RecordOf(lot, bays: 3)), Option.Some(RecordOf(lot, bays: 4)));
        }

        /// <summary>The record of a try that solves the lot with this many bays, its pieces at once one after the other.</summary>
        private static string RecordOf(DuelLot lot, int bays)
        {
            if (!(LotSolver.Solve(lot.Entry.Level, new CapacityCount(bays), LotBudgets.PeakPar) is SolveResult<Exit>.Solved solved))
            {
                throw new InvalidOperationException("The samples' lot cannot be solved with so few bays.");
            }

            var moves = solved.Path.Select(exit => (RecordAction<Exit>)new RecordAction<Exit>.Move(exit, new ElapsedMs(0)));
            return RecordJson.Write(lot.RecordOf(ReadOnlyArray.CopyOf(moves)), ExitJson.Instance);
        }

        private static DuelId IdOf(int number) =>
            DuelId.Parse(number.ToString("x32", System.Globalization.CultureInfo.InvariantCulture)).TryGet(out DuelId? id) ? id : throw new InvalidOperationException("The samples' duel has no such id.");

        private static string NameOf(int row) => First[((row * 3) + (row / 20)) % First.Count] + " " + Second[row * 7 % Second.Count];

        /// <summary>The rating board's answer in the sample; None when the server gives none.</summary>
        private static Option<RatingBoardAnswer> BoardOf(DuelSample sample) => sample switch
        {
            DuelSample.Board => Option.Some(new RatingBoardAnswer(Rating, isProvisional: false, new RatingBoardStanding.Below(RowsOf(Neighbours, ratingsWithAPlace: 0)), Top(Hundred()))),
            DuelSample.BoardTop => Option.Some(InTheTop(RowInTheTop)),
            DuelSample.BoardFarDown => Option.Some(InTheTop(RowFarDown)),
            DuelSample.BoardSettling => Option.Some(new RatingBoardAnswer(1662, isProvisional: true, new RatingBoardStanding.Unsettled(), Top(Hundred()))),
            DuelSample.BoardInactive => Option.Some(new RatingBoardAnswer(Rating, isProvisional: false, new RatingBoardStanding.Inactive(), Top(Hundred()))),
            DuelSample.BoardEmpty => Option.Some(new RatingBoardAnswer(1662, isProvisional: true, new RatingBoardStanding.Unsettled(), ReadOnlyArray.Empty<RatingRow>())),
            _ => Option.None<RatingBoardAnswer>(),
        };

        /// <summary>The board with the design's player in this row of its top, in place of the one who stands there.</summary>
        private static RatingBoardAnswer InTheTop(int row)
        {
            List<BoardPlayer> players = Hundred().ToList();
            players[row] = BoardPlayer.You(players[row].Rating);
            return new RatingBoardAnswer(players[row].Rating, isProvisional: false, new RatingBoardStanding.InTop(), Top(players));
        }

        /// <summary>The design's first twenty, and eighty more under them.</summary>
        private static IEnumerable<BoardPlayer> Hundred()
        {
            foreach (BoardPlayer player in TopTwenty)
            {
                yield return player;
            }

            for (int row = TopTwenty.Count; row < DuelRules.BoardTop; row++)
            {
                yield return new BoardPlayer(NameOf(row), 2050 - (row * 2));
            }
        }

        private static ReadOnlyArray<RatingRow> Top(IEnumerable<BoardPlayer> players)
        {
            ReadOnlyArray<BoardPlayer> all = ReadOnlyArray.CopyOf(players);
            return RowsOf(all, all.Count);
        }

        /// <summary>The players' rows, the first of them with the places their ratings give, the others without one.</summary>
        private static ReadOnlyArray<RatingRow> RowsOf(ReadOnlyArray<BoardPlayer> players, int ratingsWithAPlace)
        {
            IReadOnlyList<LeaguePlace> places = DuelRules.PlacesOf(players.Select(player => player.Rating).ToList());
            return ReadOnlyArray.CopyOf(players.Select((player, row) => new RatingRow(
                new PlayerBadge(SampleNames.Of(player.Name), player.Sign),
                player.Rating,
                row < ratingsWithAPlace ? Option.Some(places[row]) : Option.None<LeaguePlace>(),
                player.IsYou)));
        }

        /// <summary>A player on the samples' rating board.</summary>
        private sealed class BoardPlayer
        {
            public BoardPlayer(string name, int rating)
                : this(name, rating, Option.None<PlayerSign>(), isYou: false)
            {
            }

            public BoardPlayer(string name, int rating, PlayerSign sign)
                : this(name, rating, Option.Some(sign), isYou: false)
            {
            }

            private BoardPlayer(string name, int rating, Option<PlayerSign> sign, bool isYou)
            {
                Name = name;
                Rating = rating;
                Sign = sign;
                IsYou = isYou;
            }

            public string Name { get; }

            public int Rating { get; }

            public Option<PlayerSign> Sign { get; }

            public bool IsYou { get; }

            /// <summary>The design's player.</summary>
            public static BoardPlayer You(int rating) => new("Quiet Marten", rating, Option.Some(PlayerSign.Snail), isYou: true);
        }

        /// <summary>A book kept in memory, gone with the sample.</summary>
        private sealed class Books : IDuelBooks
        {
            private DuelBook _book;

            public Books(DuelBook book) => _book = book;

            public Option<DuelBook> Read() => Option.Some(_book);

            public void Write(DuelBook book) => _book = book;
        }

        /// <summary>
        /// A server that answers each call at once, with what the sample shows or with nothing, as without a connection; but in
        /// <see cref="DuelSample.Sending"/> it never answers a record, and in <see cref="DuelSample.ChoosingALine"/> no line.
        /// </summary>
        private sealed class Server : IDuelServer
        {
            private readonly DuelSample _sample;
            private readonly ILevelTexts _texts;

            public Server(DuelSample sample, ILevelTexts texts)
            {
                _sample = sample;
                _texts = texts;
            }

            public void StartDuel(Action<Option<DuelStartAnswer>> answered) => answered(_sample switch
            {
                DuelSample.Full => Option.Some<DuelStartAnswer>(new DuelStartAnswer.Full()),
                DuelSample.NoLot => Option.Some<DuelStartAnswer>(new DuelStartAnswer.NoBoard()),
                _ => Option.None<DuelStartAnswer>(),
            });

            public void CreateFriendDuel(Action<Option<DuelStartAnswer>> answered) => answered(Option.None<DuelStartAnswer>());

            public void JoinFriendDuel(FriendCode code, Action<Option<DuelJoinAnswer>> answered) =>
                answered(Option.Some<DuelJoinAnswer>(new DuelJoinAnswer.Refused(DuelJoinRefusal.Taken)));

            public void SubmitDuel(ActionRecord<Exit> record, Action<Option<DuelRecordAnswer>> answered)
            {
                if (_sample != DuelSample.Sending)
                {
                    answered(Option.None<DuelRecordAnswer>());
                }
            }

            public void GetDuels(Action<Option<DuelsAnswer>> answered) => answered(Option.None<DuelsAnswer>());

            public void GetDuel(DuelId duel, Action<Option<DuelReplaysAnswer>> answered) => answered(_sample switch
            {
                DuelSample.ReplayOffline => Option.None<DuelReplaysAnswer>(),
                DuelSample.ReplayGone => Option.Some<DuelReplaysAnswer>(new DuelReplaysAnswer.Unknown()),
                _ => Option.Some(TriesFrom(_texts)),
            });

            public void BlockOpponent(DuelId duel, Action<Option<DuelBlockAnswer>> answered) => answered(Option.None<DuelBlockAnswer>());

            public void SayLine(DuelId duel, DuelLine line, Action<Option<DuelSayAnswer>> answered)
            {
                if (_sample != DuelSample.ChoosingALine)
                {
                    answered(Option.None<DuelSayAnswer>());
                }
            }

            public void GetRatingBoard(Action<Option<RatingBoardAnswer>> answered) => answered(BoardOf(_sample));
        }
    }
}
