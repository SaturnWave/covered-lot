using System;
using System.Collections.Generic;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Leagues;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Online;
using PuzzleCore;
using SharedClient;

namespace CoveredLot.Core.Development
{
    /// <summary>
    /// The league of the player the picked design is drawn for (docs/design-q198/kit/data.js and pick/states.js, Q199), for
    /// the captures run and the screens' tests, on Thursday 17 December 2026: a week's group of 30, the player 4th with 11
    /// points, and a month's of 100, the player 12th with 38. The members' names are words of the game's own lists; where the
    /// design's word is not among them, one of about its width stands in. A sample's desk keeps its book in memory and asks a
    /// server that never answers, or answers nothing.
    /// </summary>
    public static class LeagueSamples
    {
        private const string ThisWeek = "2026-12-14";
        private const string LastWeek = "2026-12-07";
        private const string ThisMonth = "2026-12";
        private const string FirstOfTheMonth = "2026-12-01";
        private const int SecondsInADay = 86_400;

        /// <summary>The marks of 1 to 17 December, whose points are the design's: 3, 2, 3, 1, 3, 2, 3, 3, 1, 3, 1, 0, 2, 3, 2, 3 and 3.</summary>
        private const string MonthsMarks = "54535455353245455";

        /// <summary>The same days with last week's as the design gives them to a 1st place: 3, 3, 3, 2, 3, 3 and 0.</summary>
        private const string MarksWithABestWeek = "54535455545525455";

        /// <summary>The days before Monday 14 December, when the week of the samples begins.</summary>
        private const int DaysBeforeTheWeek = 13;

        private const int WeekPoints = 11;
        private const int MonthPoints = 38;

        /// <summary>The player's week before today's lot, or when it earned nothing: 10th with 8 points.</summary>
        private const int WeekPointsWithoutToday = 8;

        /// <summary>The week's other 29: a name, points, a sign and the tag of last week, by points.</summary>
        private static readonly ReadOnlyArray<Member> WeekMembers = ReadOnlyArray.Of(
            new Member("Amber Heron", 12, PlayerSign.Cup, LeagueBand.FourthToTenth),
            new Member("Brisk Otter", 12, PlayerSign.Wave, LeagueBand.First),
            new Member("Calm Badger", 12),
            new Member("Copper Finch", 11, PlayerSign.Thumb),
            new Member("Dusty Lynx", 10, LeagueBand.FourthToTenth),
            new Member("Early Kestrel", 10, PlayerSign.Flag),
            new Member("Frosty Mole", 9, PlayerSign.Moon),
            new Member("Gentle Moose", 9, PlayerSign.Heart, LeagueBand.EleventhToTwentieth),
            new Member("Hidden Wren", 9),
            new Member("Epic Magpie", 8, PlayerSign.Hat, LeagueBand.Third),
            new Member("Jolly Plover", 8, PlayerSign.Cup),
            new Member("Keen Falcon", 8),
            new Member("Lucky Newt", 7, PlayerSign.Wave),
            new Member("Mellow Crab", 7, LeagueBand.EleventhToTwentieth),
            new Member("Noble Stork", 6, PlayerSign.Moon),
            new Member("Civil Gecko", 6),
            new Member("Prime Raven", 6, PlayerSign.Hat),
            new Member("Rapid Stoat", 5),
            new Member("Silver Tern", 5, PlayerSign.Heart, LeagueBand.FourthToTenth),
            new Member("Tidy Robin", 5),
            new Member("Upbeat Seal", 4, PlayerSign.Flag),
            new Member("Velvet Hare", 4),
            new Member("Vivid Puffin", 3),
            new Member("Zesty Carp", 3, PlayerSign.Cup),
            new Member("Misty Owl", 3),
            new Member("Sandy Skua", 2, PlayerSign.Snail),
            new Member("Polar Dove", 2),
            new Member("Clever Snail", 1),
            new Member("Patient Elk", 0));

        /// <summary>The month's other 99, whose names, signs and tags follow the design's own rule.</summary>
        private static readonly ReadOnlyArray<string> MonthFirst = ReadOnlyArray.Of("Amber", "Brave", "Cosy", "Dapper", "Eager");

        private static readonly ReadOnlyArray<string> MonthSecond = ReadOnlyArray.Of(
            "Heron", "Otter", "Badger", "Lynx", "Kestrel", "Mole", "Moose", "Wren", "Magpie", "Plover",
            "Falcon", "Newt", "Crab", "Stork", "Gecko", "Raven", "Stoat", "Tern", "Robin", "Seal");

        private static readonly ReadOnlyArray<Option<PlayerSign>> MonthSigns = ReadOnlyArray.Of(
            Option.Some(PlayerSign.Cup), None(), Option.Some(PlayerSign.Wave), None(), Option.Some(PlayerSign.Flag), None(), Option.Some(PlayerSign.Moon),
            None(), None(), Option.Some(PlayerSign.Heart), None(), Option.Some(PlayerSign.Hat), None(), Option.Some(PlayerSign.Thumb));

        /// <summary>The month's points by row, the player's own among them.</summary>
        private static readonly ReadOnlyArray<int> MonthsPoints = ReadOnlyArray.Of(
            48, 46, 46, 45, 44, 43, 42, 42, 41, 40, 39, MonthPoints, 38, 37, 37, 36, 36, 35, 35, 34,
            34, 33, 33, 33, 32, 32, 31, 31, 31, 30, 30, 30, 29, 29, 28, 28, 28, 27, 27, 27,
            26, 26, 26, 25, 25, 25, 24, 24, 24, 23, 23, 23, 22, 22, 22, 21, 21, 21, 20, 20,
            20, 19, 19, 19, 18, 18, 18, 17, 17, 17, 16, 16, 16, 15, 15, 15, 14, 14, 13, 13,
            13, 12, 12, 11, 11, 10, 10, 9, 9, 8, 8, 7, 7, 6, 5, 5, 4, 3, 2, 1);

        private const int MonthsRowOfTheirs = 11;

        /// <summary>The player's Daily Lots in the sample: today's solved at par, or in <see cref="LeagueSample.Waiting"/> the week's first still to be played.</summary>
        /// <param name="texts">Where the shipped levels' texts are read from, one of which is the day's lot.</param>
        public static DailyDesk DailyOf(LeagueSample sample, ILevelTexts texts)
        {
            bool isMonday = sample == LeagueSample.Waiting;
            string marks = isMonday ? MonthsMarks.Substring(0, DaysBeforeTheWeek)
                : sample == LeagueSample.ClosedFirst ? MarksWithABestWeek
                : MonthsMarks;
            var now = new UtcInstant(DailySamples.Noon.UnixSeconds - (isMonday ? 3 * SecondsInADay : 0));
            return DailySamples.DeskOver(DaysFrom(FirstOfTheMonth, marks), now, texts);
        }

        /// <summary>The player's league in the sample, over their Daily Lots.</summary>
        public static LeagueDesk DeskOf(LeagueSample sample, DailyDesk daily) =>
            new(new Books(BookOf(sample)), new Server(answers: sample == LeagueSample.Offline), daily);

        /// <summary>
        /// The player's league beside a sample of their Daily Lot, whose page and home's ticket show it: 10th with 8 points,
        /// 4th with 11 once today's lot is solved at par, and nothing yet on a new player's first day.
        /// </summary>
        public static LeagueDesk DeskBeside(DailySample sample, DailyDesk daily) =>
            new(new Books(sample == DailySample.FirstDay ? LeagueBook.Empty : BookWith(WeekOf(sample == DailySample.Solved ? WeekPoints : WeekPointsWithoutToday))), new Server(answers: false), daily);

        /// <summary>Presses the way from the owner's home to the sample's page.</summary>
        public static void Open(LeagueSample sample, Navigator navigator)
        {
            navigator.ShowDaily();
            navigator.ShowLeague();
            switch (sample)
            {
                case LeagueSample.Month:
                    navigator.ShowLeague(LeagueKind.Monthly);
                    break;
                case LeagueSample.Sign:
                    navigator.ChooseSign();
                    break;
            }
        }

        private static LeagueBook BookOf(LeagueSample sample) => sample switch
        {
            LeagueSample.Week or LeagueSample.Month or LeagueSample.Sign => BookWith(WeekOf(WeekPoints), MonthOf()),
            LeagueSample.Intro => LeagueBook.Empty,
            LeagueSample.Closed => BookWith(WeekOf(WeekPoints), new LeagueResult(LeagueKind.Weekly, LastWeek, new LeaguePlace(14), 30, new LeaguePoints(12), LeagueBand.EleventhToTwentieth)),
            LeagueSample.ClosedFirst => BookWith(WeekOf(WeekPoints), new LeagueResult(LeagueKind.Weekly, LastWeek, new LeaguePlace(1), 30, new LeaguePoints(15), LeagueBand.First)),
            LeagueSample.Waiting or LeagueSample.Asking or LeagueSample.Offline => LeagueBook.Empty.WithPlayerIn(),
            _ => throw new ArgumentOutOfRangeException(nameof(sample), sample, "Not a sample of the league."),
        };

        private static LeagueBook BookWith(LeagueTable week, params LeagueResult[] results) =>
            LeagueBook.Empty.WithPlayerIn().With(new LeagueAnswer(week, Option.None<LeagueTable>(), ReadOnlyArray.CopyOf(results)));

        private static LeagueBook BookWith(LeagueTable week, LeagueTable month) =>
            LeagueBook.Empty.WithPlayerIn().With(new LeagueAnswer(week, Option.Some(month), ReadOnlyArray.Empty<LeagueResult>()));

        private static LeagueTable WeekOf(int points)
        {
            var members = new List<Member>();
            bool isPlaced = false;
            foreach (Member member in WeekMembers)
            {
                if (!isPlaced && member.Points <= points)
                {
                    members.Add(You(points, LeagueBand.EleventhToTwentieth));
                    isPlaced = true;
                }

                members.Add(member);
            }

            return Table(ThisWeek, daysLeft: 4, members);
        }

        private static LeagueTable MonthOf()
        {
            var members = new List<Member>(MonthsPoints.Count);
            for (int row = 0; row < MonthsPoints.Count; row++)
            {
                string name = MonthFirst[((row * 3) + (row / 20)) % MonthFirst.Count] + " " + MonthSecond[row * 7 % MonthSecond.Count];
                members.Add(row == MonthsRowOfTheirs
                    ? You(MonthPoints, LeagueBand.TwentyFirstOn)
                    : new Member(name, MonthsPoints[row], MonthSigns[row % MonthSigns.Count], LastMonthsBandOf(row), isYou: false));
            }

            return Table(ThisMonth, daysLeft: 15, members);
        }

        /// <summary>Last month's bands, as they fall on this month's order.</summary>
        private static Option<LeagueBand> LastMonthsBandOf(int row) => row switch
        {
            0 or 9 or 22 => Option.Some(LeagueBand.FourthToTenth),
            1 => Option.Some(LeagueBand.First),
            4 => Option.Some(LeagueBand.Third),
            16 => Option.Some(LeagueBand.Second),
            3 or 13 or 33 => Option.Some(LeagueBand.EleventhToTwentieth),
            7 or 18 or 27 or 41 => Option.Some(LeagueBand.TwentyFirstOn),
            _ => Option.None<LeagueBand>(),
        };

        private static Member You(int points, LeagueBand tag) => new("Quiet Marten", points, Option.Some(PlayerSign.Snail), Option.Some(tag), isYou: true);

        private static LeagueTable Table(string period, int daysLeft, List<Member> members)
        {
            var points = new List<LeaguePoints>(members.Count);
            foreach (Member member in members)
            {
                points.Add(new LeaguePoints(member.Points));
            }

            IReadOnlyList<LeaguePlace> places = LeagueRules.PlacesOf(points);
            var rows = new List<LeagueRow>(members.Count);
            for (int index = 0; index < members.Count; index++)
            {
                Member member = members[index];
                rows.Add(new LeagueRow(new PlayerBadge(NameOf(member.Name), member.Sign), member.Tag, points[index], places[index], member.IsYou));
            }

            return new LeagueTable.Standings(period, daysLeft, ReadOnlyArray.CopyOf(rows));
        }

        private static LeagueName NameOf(string words)
        {
            int gap = words.IndexOf(' ', StringComparison.Ordinal);
            return new LeagueName(PlaceIn(NameWords.First, words.Substring(0, gap)), PlaceIn(NameWords.Second, words.Substring(gap + 1)));
        }

        private static int PlaceIn(ReadOnlyArray<string> list, string word)
        {
            for (int index = 0; index < list.Count; index++)
            {
                if (string.Equals(list[index], word, StringComparison.Ordinal))
                {
                    return index;
                }
            }

            throw new InvalidOperationException("The game's names have no word " + word + ".");
        }

        private static DailyDays DaysFrom(string first, string marks) =>
            DailyLevel.DayOf(first).TryGet(out UtcDay day) && DailyDays.Kept(day, marks).TryGet(out DailyDays? days)
                ? days
                : throw new InvalidOperationException("The samples' marks are none.");

        private static Option<PlayerSign> None() => Option.None<PlayerSign>();

        /// <summary>A member of a sample's group.</summary>
        private sealed class Member
        {
            public Member(string name, int points)
                : this(name, points, None(), Option.None<LeagueBand>(), isYou: false)
            {
            }

            public Member(string name, int points, PlayerSign sign)
                : this(name, points, Option.Some(sign), Option.None<LeagueBand>(), isYou: false)
            {
            }

            public Member(string name, int points, LeagueBand tag)
                : this(name, points, None(), Option.Some(tag), isYou: false)
            {
            }

            public Member(string name, int points, PlayerSign sign, LeagueBand tag)
                : this(name, points, Option.Some(sign), Option.Some(tag), isYou: false)
            {
            }

            public Member(string name, int points, Option<PlayerSign> sign, Option<LeagueBand> tag, bool isYou)
            {
                Name = name;
                Points = points;
                Sign = sign;
                Tag = tag;
                IsYou = isYou;
            }

            public string Name { get; }

            public int Points { get; }

            public Option<PlayerSign> Sign { get; }

            public Option<LeagueBand> Tag { get; }

            public bool IsYou { get; }
        }

        /// <summary>A book kept in memory, gone with the sample.</summary>
        private sealed class Books : ILeagueBooks
        {
            private LeagueBook _book;

            public Books(LeagueBook book) => _book = book;

            public Option<LeagueBook> Read() => Option.Some(_book);

            public void Write(LeagueBook book) => _book = book;
        }

        /// <summary>A server that answers no call, or answers each at once with nothing, as without a connection.</summary>
        private sealed class Server : ILeagueServer
        {
            private readonly bool _answers;

            public Server(bool answers) => _answers = answers;

            public void GetLeague(bool withMonth, Action<Option<LeagueAnswer>> answered)
            {
                if (_answers)
                {
                    answered(Option.None<LeagueAnswer>());
                }
            }

            public void LeaveLeague(Action<bool> answered)
            {
                if (_answers)
                {
                    answered(false);
                }
            }

            public void ChooseSign(Option<PlayerSign> sign, Action<bool> answered)
            {
                if (_answers)
                {
                    answered(false);
                }
            }
        }
    }
}
