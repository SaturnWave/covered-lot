using System;
using System.Globalization;
using System.Linq;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Progress;
using CoveredLot.Core.Shop;
using CoveredLot.Core.Tags;
using CoveredLot.Core.Tests.Support;
using PuzzleClient;
using PuzzleCore;
using PuzzleCore.Json;
using PuzzleCore.Play;
using PuzzleCore.Randomness;
using SharedClient;
using Xunit;
using WonStars = PuzzleCore.Packs.LevelStars;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The copy of a player's progress as it is sent and kept (ProgressCopyJson), format 1: a copy of every kind is read and
    /// written back to the same text, holds what the text says, and a text with anything else in it is no copy, at the path of
    /// its fault, however long it is.
    /// </summary>
    public sealed class ProgressCopyJsonTests
    {
        private static readonly string Midway = SampleCopies.Text(
            next: 5,
            stars: "33021",
            unaided: "11001",
            isFirstGameOver: true,
            freeSpares: 1,
            tags: "\"not\"",
            isTaughtInsight: true,
            days: SampleCopies.Days("2026-12-17", "5013"),
            skins: "\"brick\",\"cobble\"",
            phones: SampleCopies.Share('1', turn: 4, gold: -350, spentCents: 597, isFreeOfAds: true) + "," + SampleCopies.Share('2', turn: 1, gold: 0));

        [Fact]
        public void A_new_player_s_copy_and_one_midway_are_written_back_to_their_text()
        {
            Assert.All(new[] { SampleCopies.Text(), Midway }, text => Assert.Equal(text, ProgressCopyJson.Write(SampleCopies.Read(text))));
        }

        [Fact]
        public void Every_drawn_copy_is_written_back_to_its_text()
        {
            Pcg32 random = Pcg32.Seeded(1, 0);
            for (int number = 0; number < 300; number++)
            {
                string text = ProgressCopyJson.Write(SampleCopies.Drawn(random));

                Assert.Equal(text, ProgressCopyJson.Write(SampleCopies.Read(text)));
            }
        }

        [Fact]
        public void A_copy_holds_what_its_text_says()
        {
            ProgressCopy copy = SampleCopies.Read(Midway);

            Assert.Equal(new LevelIndex(5), copy.Levels.Next);
            Assert.Equal(
                new[] { Option.Some(WonStars.Three), Option.Some(WonStars.Three), Option.None<WonStars>(), Option.Some(WonStars.Two), Option.Some(WonStars.One), Option.None<WonStars>() },
                Enumerable.Range(0, 6).Select(slot => copy.Levels.StarsOf(new LevelIndex(slot))));
            Assert.Equal(new[] { true, true, false, false, true, false }, Enumerable.Range(0, 6).Select(slot => copy.Levels.WasWonUnaided(new LevelIndex(slot))));
            Assert.Equal((FirstGame.Completed, 1, true), (copy.FirstSteps.FirstGame, copy.FirstSteps.FreeSpares, copy.FirstSteps.IsTaughtInsight));
            Assert.Equal(TagKind.NotAColour, Assert.Single(copy.FirstSteps.Tags.Explained));
            Assert.Equal(("5013", DailyMark.SolvedForOnePoint), (copy.Days.Digits, copy.Days.Of(copy.Days.Last.Or(new UtcDay(0)))));
            Assert.Equal(new[] { LotSkin.Brick, LotSkin.Cobble }, copy.Skins);
        }

        [Fact]
        public void A_copy_holds_the_share_of_each_phone()
        {
            PhoneShares phones = SampleCopies.Read(Midway).Phones;

            PhoneShare first = phones.All[0];
            Assert.Equal((SampleCopies.Phone('1'), 4, -350L, 597L, AdEntitlement.AdsRemovedBySpend), (first.Phone.Text, first.Turn, first.Gold.Value, first.Spent.MinorUnits, first.Ads));
            PhoneShare second = phones.All[1];
            Assert.Equal((SampleCopies.Phone('2'), 1, 0L, 0L, AdEntitlement.Standard), (second.Phone.Text, second.Turn, second.Gold.Value, second.Spent.MinorUnits, second.Ads));
            Assert.Same(second, phones.Of(second.Phone).Or(first));
        }

        [Theory]
        [InlineData("\"format\":\"covered-lot-progress\"", "\"format\":\"covered-lot-save\"", "$.format")]
        [InlineData("\"formatVersion\":1", "\"formatVersion\":2", "$.formatVersion")]
        [InlineData("\"pack\":\"campaign-jam\"", "\"pack\":\"greybox-jam-1-a\"", "$.pack")]
        [InlineData("\"pack\":\"campaign-jam\",", "", "$.pack")]
        [InlineData("\"next\":5", "\"next\":4", "$.next")]
        [InlineData("\"next\":5", "\"next\":-1", "$.next")]
        [InlineData("\"next\":5", "\"next\":20001", "$.next")]
        [InlineData("\"stars\":\"33021\"", "\"stars\":\"33024\"", "$.stars")]
        [InlineData("\"stars\":\"33021\"", "\"stars\":\"33020\"", "$.stars")]
        [InlineData("\"stars\":\"33021\"", "\"stars\":\"3 021\"", "$.stars")]
        [InlineData("\"stars\":\"33021\"", "\"stars\":33021", "$.stars")]
        [InlineData("\"unaided\":\"11001\"", "\"unaided\":\"11002\"", "$.unaided")]
        [InlineData("\"unaided\":\"11001\"", "\"unaided\":\"11101\"", "$.unaided")]
        [InlineData("\"unaided\":\"11001\"", "\"unaided\":\"110011\"", "$.unaided")]
        [InlineData("\"unaided\":\"11001\"", "\"helped\":\"11001\"", "$.unaided")]
        [InlineData("\"firstGameOver\":true", "\"firstGameOver\":false", "$.firstGameOver")]
        [InlineData("\"freeSpares\":1", "\"freeSpares\":3", "$.freeSpares")]
        [InlineData("\"insightTaught\":true", "\"insightTaught\":1", "$.insightTaught")]
        [InlineData("[\"not\"]", "[\"not\",\"not\"]", "$.tags")]
        [InlineData("\"marks\":\"5013\"", "\"marks\":\"5010\"", "$.days.marks")]
        [InlineData("\"first\":\"2026-12-17\"", "\"first\":\"2026-11-30\"", "$.days")]
        [InlineData("\"first\":\"2026-12-17\"", "\"first\":\"2099-12-30\"", "$.days")]
        [InlineData("[\"brick\",\"cobble\"]", "[\"cobble\",\"brick\"]", "$.skins")]
        [InlineData("[\"brick\",\"cobble\"]", "[\"brick\",\"brick\"]", "$.skins")]
        [InlineData("[\"brick\",\"cobble\"]", "[\"slate\"]", "$.skins")]
        [InlineData("[\"brick\",\"cobble\"]", "[\"concrete\"]", "$.skins")]
        [InlineData("\"turn\":4", "\"turn\":0", "$.phones[0].turn")]
        [InlineData("\"gold\":-350", "\"gold\":-2000000001", "$.phones[0].gold")]
        [InlineData("\"gold\":-350", "\"gold\":\"-350\"", "$.phones[0].gold")]
        [InlineData("\"spentCents\":597", "\"spentCents\":0", "$.phones[0].spentCents")]
        [InlineData("\"adsRemovedBySpend\":true", "\"adsRemovedBySpend\":false", "$.phones[0].adsRemovedBySpend")]
        [InlineData("\"adsRemovedBySpend\":true", "\"adsRemoved\":true", "$.phones[0].adsRemoved")]
        [InlineData("11111111111111111111111111111111", "1111111111111111111111111111111", "$.phones[0].id")]
        [InlineData("11111111111111111111111111111111", "1111111111111111111111111111111A", "$.phones[0].id")]
        [InlineData("11111111111111111111111111111111", "22222222222222222222222222222222", "$.phones")]
        [InlineData("11111111111111111111111111111111", "33333333333333333333333333333333", "$.phones")]
        [InlineData("\"skins\":", "\"name\":\"Copper Finch\",\"skins\":", "$.name")]
        public void A_text_with_a_fault_is_no_copy_and_names_its_place(string part, string instead, string path)
        {
            Assert.Contains(part, Midway, StringComparison.Ordinal);

            Assert.Contains(path, PathsOfFaults(Midway.Replace(part, instead, StringComparison.Ordinal)));
        }

        [Fact]
        public void A_copy_of_a_hundred_phones_reads_and_one_of_more_does_not()
        {
            string[] shares = Enumerable.Range(0, 101)
                .Select(number => number.ToString("x32", CultureInfo.InvariantCulture))
                .Select(name => SampleCopies.Share('0', turn: 1, gold: 5).Replace(SampleCopies.Phone('0'), name, StringComparison.Ordinal))
                .ToArray();

            Assert.Equal(500L, SampleCopies.Read(SampleCopies.Text(phones: string.Join(",", shares.Take(100)))).Phones.Gold.Value);
            Assert.Equal(new[] { "$.phones" }, PathsOfFaults(SampleCopies.Text(phones: string.Join(",", shares))));
        }

        [Fact]
        public void The_longest_copy_reads_and_a_longer_text_is_not_even_looked_at()
        {
            string longest = SampleCopies.Text(
                next: LevelsReached.MostSlots,
                stars: new string('3', LevelsReached.MostSlots),
                unaided: new string('1', LevelsReached.MostSlots),
                days: SampleCopies.Days("2026-12-01", new string('5', 26_694)));

            Assert.Equal(longest, ProgressCopyJson.Write(SampleCopies.Read(longest)));
            Assert.Equal(new[] { "$.stars" }, PathsOfFaults(longest.Replace("\"stars\":\"", "\"stars\":\"3", StringComparison.Ordinal)));
            Assert.Equal(new[] { "$" }, PathsOfFaults(new string(' ', ProgressCopyJson.MostCharacters + 1)));
            Assert.True(longest.Length + (PhoneShares.Most * 160) < ProgressCopyJson.MostCharacters, "A copy with every slot, day and phone is longer than a text may be.");
        }

        [Theory]
        [InlineData("?")]
        [InlineData("[]")]
        [InlineData("")]
        public void A_text_that_is_no_object_is_no_copy(string text) => Assert.Equal(new[] { "$" }, PathsOfFaults(text));

        private static string[] PathsOfFaults(string text) =>
            Assert.IsType<FileLoadResult<ProgressCopy>.Invalid>(ProgressCopyJson.Read(text)).Problems.Select(problem => problem.Path).ToArray();
    }
}
