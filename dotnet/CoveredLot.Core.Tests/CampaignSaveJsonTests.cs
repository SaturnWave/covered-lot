using System.Linq;
using CoveredLot.Core.Saves;
using CoveredLot.Core.Settings;
using PuzzleCore;
using PuzzleCore.Json;
using PuzzleCore.Packs;
using PuzzleCore.Play;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// The save of a player of the campaign as text (CampaignSaveJson), format 1: a save of each kind is written and read back
    /// to the same text, its levels by their slots; and a text with anything else in it is no save, at the path of its fault.
    /// </summary>
    public sealed class CampaignSaveJsonTests
    {
        private const string Head = "{\"format\":\"covered-lot-save\",\"formatVersion\":1,\"pack\":\"campaign-jam\",";
        private const string Settings = "\"settings\":{\"slideBy\":\"drag\",\"speed\":100,\"sound\":true,\"music\":true}}";
        private const string NewPlayers = "\"gold\":0,\"freeSpares\":0," + Settings;
        private const string OnePhone = "{\"gold\":-350,\"id\":\"0123456789abcdef0123456789abcdef\",\"turn\":4}";
        private const string AnotherPhone = "{\"adsRemovedBySpend\":true,\"gold\":600,\"id\":\"abcdef0123456789abcdef0123456789\",\"spentCents\":499,\"turn\":1}";

        [Theory]
        [InlineData("\"packVersion\":1,\"next\":0,\"stars\":\"\"," + NewPlayers)]
        [InlineData("\"packVersion\":3,\"next\":146,\"stars\":\"3203\",\"offTheMap\":\"0010000002\",\"gold\":2147483647,\"firstGameOver\":true,\"freeSpares\":2," + Settings)]
        [InlineData("\"packVersion\":1,\"stars\":\"1\",\"gold\":10,\"firstGameOver\":true,\"freeSpares\":1,\"settings\":{\"slideBy\":\"tap\",\"speed\":25,\"motion\":\"reduced\",\"sound\":false,\"music\":true}}")]
        [InlineData("\"packVersion\":1,\"stars\":\"1\",\"gold\":10,\"firstGameOver\":true,\"freeSpares\":1,\"settings\":{\"slideBy\":\"tap\",\"speed\":150,\"motion\":\"full\",\"sound\":true,\"music\":false}}")]
        [InlineData("\"packVersion\":1,\"next\":2,\"stars\":\"33\",\"phones\":[" + OnePhone + "]," + NewPlayers)]
        [InlineData("\"packVersion\":1,\"next\":2,\"stars\":\"33\",\"phones\":[" + OnePhone + "," + AnotherPhone + "]," + NewPlayers)]
        public void A_kept_save_reads_back_to_the_same_text(string members)
        {
            CampaignSave save = Assert.IsType<FileLoadResult<CampaignSave>.Loaded>(CampaignSaveJson.Read(Head + members)).Value;

            string text = CampaignSaveJson.Write(save);

            Assert.Equal(Sorted(Head + members), Sorted(text));
            Assert.Equal(text, CampaignSaveJson.Write(Assert.IsType<FileLoadResult<CampaignSave>.Loaded>(CampaignSaveJson.Read(text)).Value));
        }

        [Fact]
        public void A_read_save_holds_what_its_text_says()
        {
            const string Text = Head + "\"packVersion\":3,\"next\":146,\"stars\":\"3201\",\"offTheMap\":\"0020000002\",\"gold\":730,\"firstGameOver\":true,\"freeSpares\":1," +
                "\"settings\":{\"slideBy\":\"tap\",\"speed\":50,\"motion\":\"reduced\",\"sound\":false,\"music\":true}}";

            CampaignSave save = Assert.IsType<FileLoadResult<CampaignSave>.Loaded>(CampaignSaveJson.Read(Text)).Value;

            Assert.Equal(("campaign-jam", 3), (save.Progress.Pack.Value, save.Progress.Version.Value));
            Assert.Equal("campaign-jam-0146", Assert.IsType<PackPlace.At>(save.Progress.Place).Level.Value);
            Assert.Equal(new[] { "campaign-jam-0000 3", "campaign-jam-0001 2", "campaign-jam-0003 1" }, WinsOf(save.Progress.Won));
            Assert.Equal(new[] { "campaign-jam-0002 2", "campaign-jam-0009 2" }, WinsOf(save.Progress.LeftTheMap));
            Assert.Equal((730, FirstGame.Completed, 1), (save.Gold.Value, save.FirstGame, save.FreeSpares));
            Assert.Equal((SlideBy.Tap, 50, SoundSwitch.Off, MusicSwitch.On), (save.Settings.SlideBy, save.Settings.Speed.Percent, save.Settings.Sound, save.Settings.Music));
            Assert.Equal(Option.Some(Motion.Reduced), save.Settings.ChosenMotion);
        }

        [Fact]
        public void A_save_without_a_next_level_is_of_a_player_past_the_last()
        {
            CampaignSave save = Assert.IsType<FileLoadResult<CampaignSave>.Loaded>(
                CampaignSaveJson.Read(Head + "\"packVersion\":1,\"stars\":\"31\"," + NewPlayers)).Value;

            Assert.IsType<PackPlace.Finished>(save.Progress.Place);
            Assert.False(save.Settings.ChosenMotion.HasValue);
        }

        [Theory]
        [InlineData("?", "$")]
        [InlineData("[]", "$")]
        [InlineData("{\"format\":\"covered-lot-shop\",\"formatVersion\":1}", "$.format")]
        [InlineData("{\"format\":\"covered-lot-save\",\"formatVersion\":2}", "$.formatVersion")]
        [InlineData("{\"format\":\"covered-lot-save\",\"formatVersion\":1,\"packVersion\":1,\"stars\":\"\"," + NewPlayers, "$.pack")]
        [InlineData("{\"format\":\"covered-lot-save\",\"formatVersion\":1,\"pack\":\"Campaign Jam\",\"packVersion\":1,\"stars\":\"\"," + NewPlayers, "$.pack")]
        [InlineData("{\"format\":\"covered-lot-save\",\"formatVersion\":1,\"pack\":\"a-pack-id-that-leaves-no-room-for-the-number-of-each-of-its-slots\",\"packVersion\":1,\"stars\":\"\"," + NewPlayers, "$.pack")]
        [InlineData(Head + "\"next\":0,\"stars\":\"\"," + NewPlayers, "$.packVersion")]
        [InlineData(Head + "\"packVersion\":0,\"next\":0,\"stars\":\"\"," + NewPlayers, "$.packVersion")]
        [InlineData(Head + "\"packVersion\":1,\"next\":-1,\"stars\":\"\"," + NewPlayers, "$.next")]
        [InlineData(Head + "\"packVersion\":1,\"next\":\"5\",\"stars\":\"\"," + NewPlayers, "$.next")]
        [InlineData(Head + "\"packVersion\":1,\"next\":1,\"stars\":\"33\"," + NewPlayers, "$.next")]
        [InlineData(Head + "\"packVersion\":2,\"next\":1,\"stars\":\"3\",\"offTheMap\":\"01\"," + NewPlayers, "$.next")]
        [InlineData(Head + "\"packVersion\":1,\"next\":0," + NewPlayers, "$.stars")]
        [InlineData(Head + "\"packVersion\":1,\"next\":5,\"stars\":33," + NewPlayers, "$.stars")]
        [InlineData(Head + "\"packVersion\":1,\"next\":5,\"stars\":\"34\"," + NewPlayers, "$.stars")]
        [InlineData(Head + "\"packVersion\":1,\"next\":5,\"stars\":\"3 3\"," + NewPlayers, "$.stars")]
        [InlineData(Head + "\"packVersion\":1,\"next\":5,\"stars\":\"30\"," + NewPlayers, "$.stars")]
        [InlineData(Head + "\"packVersion\":2,\"next\":5,\"stars\":\"3\",\"offTheMap\":\"0\"," + NewPlayers, "$.offTheMap")]
        [InlineData(Head + "\"packVersion\":2,\"next\":5,\"stars\":\"33\",\"offTheMap\":\"02\"," + NewPlayers, "$.offTheMap")]
        [InlineData(Head + "\"packVersion\":1,\"next\":0,\"stars\":\"\",\"freeSpares\":0," + Settings, "$.gold")]
        [InlineData(Head + "\"packVersion\":1,\"next\":0,\"stars\":\"\",\"gold\":-1,\"freeSpares\":0," + Settings, "$.gold")]
        [InlineData(Head + "\"packVersion\":1,\"next\":0,\"stars\":\"\",\"gold\":2147483648,\"freeSpares\":0," + Settings, "$.gold")]
        [InlineData(Head + "\"packVersion\":1,\"next\":0,\"stars\":\"\",\"gold\":0,\"firstGameOver\":false,\"freeSpares\":0," + Settings, "$.firstGameOver")]
        [InlineData(Head + "\"packVersion\":1,\"next\":0,\"stars\":\"\",\"gold\":0," + Settings, "$.freeSpares")]
        [InlineData(Head + "\"packVersion\":1,\"next\":0,\"stars\":\"\",\"gold\":0,\"freeSpares\":3," + Settings, "$.freeSpares")]
        [InlineData(Head + "\"packVersion\":1,\"next\":0,\"stars\":\"\",\"gold\":0,\"freeSpares\":0}", "$.settings")]
        [InlineData(Head + "\"packVersion\":1,\"next\":0,\"stars\":\"\",\"player\":\"K7Q2MU\"," + NewPlayers, "$.player")]
        [InlineData(Head + "\"packVersion\":1,\"next\":0,\"stars\":\"\",\"phones\":3," + NewPlayers, "$.phones")]
        [InlineData(Head + "\"packVersion\":1,\"next\":0,\"stars\":\"\",\"phones\":[3]," + NewPlayers, "$.phones[0]")]
        [InlineData(Head + "\"packVersion\":1,\"next\":0,\"stars\":\"\",\"phones\":[" + AnotherPhone + "," + OnePhone + "]," + NewPlayers, "$.phones")]
        [InlineData(Head + "\"packVersion\":1,\"next\":0,\"stars\":\"\",\"phones\":[" + OnePhone + "," + OnePhone + "]," + NewPlayers, "$.phones")]
        [InlineData(Head + "\"packVersion\":1,\"next\":0,\"stars\":\"\",\"phones\":[{\"gold\":0,\"id\":\"0123456789abcdef0123456789abcdef\"}]," + NewPlayers, "$.phones[0].turn")]
        [InlineData(Head + "\"packVersion\":1,\"next\":0,\"stars\":\"\",\"phones\":[{\"gold\":0,\"id\":\"my phone\",\"turn\":1}]," + NewPlayers, "$.phones[0].id")]
        public void A_text_with_a_fault_is_no_save_and_names_its_place(string text, string path)
        {
            FileLoadResult<CampaignSave>.Invalid invalid = Assert.IsType<FileLoadResult<CampaignSave>.Invalid>(CampaignSaveJson.Read(text));

            Assert.Contains(path, invalid.Problems.Select(problem => problem.Path));
        }

        [Theory]
        [InlineData("\"speed\":100,\"sound\":true,\"music\":true", "$.settings.slideBy")]
        [InlineData("\"slideBy\":\"swipe\",\"speed\":100,\"sound\":true,\"music\":true", "$.settings.slideBy")]
        [InlineData("\"slideBy\":\"drag\",\"sound\":true,\"music\":true", "$.settings.speed")]
        [InlineData("\"slideBy\":\"drag\",\"speed\":101,\"sound\":true,\"music\":true", "$.settings.speed")]
        [InlineData("\"slideBy\":\"drag\",\"speed\":100,\"motion\":\"phone\",\"sound\":true,\"music\":true", "$.settings.motion")]
        [InlineData("\"slideBy\":\"drag\",\"speed\":100,\"music\":true", "$.settings.sound")]
        [InlineData("\"slideBy\":\"drag\",\"speed\":100,\"sound\":true,\"music\":1", "$.settings.music")]
        [InlineData("\"slideBy\":\"drag\",\"speed\":100,\"sound\":true,\"music\":true,\"buzz\":true", "$.settings.buzz")]
        public void Settings_with_a_fault_make_no_save(string settings, string path)
        {
            FileLoadResult<CampaignSave>.Invalid invalid = Assert.IsType<FileLoadResult<CampaignSave>.Invalid>(CampaignSaveJson.Read(
                Head + "\"packVersion\":1,\"next\":0,\"stars\":\"\",\"gold\":0,\"freeSpares\":0,\"settings\":{" + settings + "}}"));

            Assert.Contains(path, invalid.Problems.Select(problem => problem.Path));
        }

        private static string[] WinsOf(ReadOnlyArray<WonLevel> levels) =>
            levels.Select(level => level.Level.Value + " " + ((int)level.Stars).ToString(System.Globalization.CultureInfo.InvariantCulture)).ToArray();

        /// <summary>The text's characters in order, which two texts of the same members in another order share.</summary>
        private static string Sorted(string text) => string.Concat(text.Order());
    }
}
