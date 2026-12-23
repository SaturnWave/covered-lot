using System.Collections.Generic;
using System.Linq;
using CoveredLot.Client;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Development;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Settings;
using CoveredLot.Core.Sounds;
using CoveredLot.Core.Testing;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using PuzzleCore;
using UnityEngine.UIElements;
using static CoveredLot.Tests.EditMode.DesignDriver;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// What the screens sound, and when (P15 item 3), heard by a speaker that plays nothing. On the Example, whose tarps are
    /// piece 3 (blue) and piece 7 (red): each moment of the lot, the marks, Insight, both ends and the win's stars, with full
    /// and with reduced motion. Then a press on a plate and on printed paper, the music of the pages and of a level, the
    /// switches of the settings, the home's demo lot, which is silent, and a watched try, which sounds as it did.
    /// </summary>
    [HostileCulture]
    public sealed class SoundScreensTests : PaperScreensFixture
    {
        private static readonly int[] WinningLine = { 0, 3, 4, 2, 8, 5, 1, 6, 7 };
        private static readonly int[] FailingLine = { 0, 3, 1, 8 };
        private static readonly string[] ThreeStars = { "won", "star-1", "star-2", "star-3" };

        [Test]
        public void A_piece_sounds_its_slide_armed_its_way_out_and_its_landing_and_a_tarp_as_it_comes_off()
        {
            ScreenHost host = ShowTheExample(Motion.Full);
            HeardSounds heard = HeardSounds.From(host);

            Slide(simulate, host, 0);
            string[] open = heard.Since();
            Slide(simulate, host, 3);

            Assert.That(open, Is.EqualTo(new[] { "armed", "slide", "clack", NoteOf(host, 0) }), "what piece 0 sounds");
            Assert.That(heard.Since(), Is.EqualTo(new[] { "armed", "tarp", "revealed", "slide", "clack", "note-blue" }), "what piece 3 sounds, a tarp over it");
        }

        [Test]
        public void With_reduced_motion_nothing_slides_or_flaps_and_a_piece_sounds_its_colour_and_its_landing()
        {
            ScreenHost host = ShowTheExample(Motion.Reduced);
            HeardSounds heard = HeardSounds.From(host);

            Slide(simulate, host, 0);
            string[] open = heard.Since();
            Slide(simulate, host, 3);

            Assert.That(open, Is.EqualTo(new[] { "armed", "clack", NoteOf(host, 0) }), "what piece 0 sounds");
            Assert.That(heard.Since(), Is.EqualTo(new[] { "armed", "revealed", "clack", "note-blue" }), "what piece 3 sounds, a tarp over it");
        }

        [Test]
        public void A_won_level_sounds_a_rise_for_each_three_and_then_the_win_and_its_stars([Values] Motion motion)
        {
            ScreenHost host = ShowTheExample(motion);
            HeardSounds heard = HeardSounds.From(host);
            List<string> notes = WinningLine.Select(piece => NoteOf(host, piece)).ToList();

            SlideAll(simulate, host, WinningLine);
            string[] sounds = heard.Since();

            Assert.That(sounds.Where(sound => sound.StartsWith("note-", System.StringComparison.Ordinal)), Is.EqualTo(notes), "the notes, one for each piece");
            Assert.That(
                sounds.Where(sound => sound.StartsWith("cleared-", System.StringComparison.Ordinal)),
                Is.EquivalentTo(new[] { "cleared-red", "cleared-blue", "cleared-yellow" }),
                "the rises, one for each colour's three");
            Assert.That(sounds.Skip(sounds.Length - 5), Is.EqualTo(ThreeStars.Prepend("cleared-red")), "the end: the last three, the win and the three stars it earned");
        }

        [Test]
        public void A_lost_level_sounds_its_end_once_and_neither_a_win_nor_a_star()
        {
            ScreenHost host = ShowTheExample(Motion.Full);
            HeardSounds heard = HeardSounds.From(host);

            SlideAll(simulate, host, FailingLine);
            string[] sounds = heard.Since();

            Assert.That(Shows(host.Play, StyleNames.FailCard), Is.True, "the premise: whether the level is lost");
            Assert.That(sounds.Last(), Is.EqualTo("failed"), "the last sound");
            Assert.That(sounds.Count(sound => sound == "failed"), Is.EqualTo(1), "how often the loss sounds");
            Assert.That(sounds.Intersect(ThreeStars), Is.Empty, "the sounds of a win");
        }

        [Test]
        public void A_slide_ticks_as_it_arms_and_not_as_it_goes_back_and_a_blocked_piece_knocks()
        {
            ScreenHost host = ShowTheExample(Motion.Full);
            HeardSounds heard = HeardSounds.From(host);

            host.Play.Scene.ScriptDown(new PieceId(0));
            host.Play.Scene.ScriptMoveBy(NoseOf(host, 0) * 40f);
            string[] armed = heard.Since();
            host.Play.Scene.ScriptMoveBy(NoseOf(host, 0) * -40f);
            host.Play.Scene.ScriptUp();
            Settle(simulate, host);
            string[] wentBack = heard.Since();
            Tap(simulate, host, 0);
            string[] hinted = heard.Since();
            Tap(simulate, host, 5);

            Assert.That(armed, Is.EqualTo(new[] { "armed" }), "the slide that has gone far enough");
            Assert.That(wentBack, Is.Empty, "the same slide taken back and let go");
            Assert.That(hinted, Is.Empty, "a tap on a piece that waits for a slide");
            Assert.That(heard.Since(), Is.EqualTo(new[] { "knock" }), "a tap on a piece that another one blocks");
            Assert.That(Tiles(host).Count, Is.EqualTo(9), "the premise: the pieces in the lot, none of which left");
        }

        [Test]
        public void A_mark_sounds_as_it_is_put_on_and_taken_off_and_its_plate_has_no_click_beside_it()
        {
            ScreenHost host = ShowTheExample(Motion.Full);
            HeardSounds heard = HeardSounds.From(host);

            Hold(simulate, host, 3);
            string[] opened = heard.Since();
            Click(simulate, host, host.Play, StyleNames.SheetColour, 1);
            string[] on = heard.Since();
            Click(simulate, host, host.Play, StyleNames.SheetColour, 1);
            string[] off = heard.Since();
            Click(simulate, host, Plates(host.Play, StyleNames.Sheet)[0], StyleNames.ToneAccent);

            Assert.That(opened, Is.EqualTo(new[] { "pressed" }), "the marks opened");
            Assert.That(on, Is.EqualTo(new[] { "marked" }), "blue marked");
            Assert.That(off, Is.EqualTo(new[] { "marked" }), "blue's mark taken off");
            Assert.That(heard.Since(), Is.EqualTo(new[] { "pressed" }), "the marks closed");
        }

        [Test]
        public void Insight_sounds_the_look_under_a_tarp_and_not_a_tarp_that_comes_off()
        {
            ScreenHost host = ShowTheExample(Motion.Full);
            HeardSounds heard = HeardSounds.From(host);

            Click(simulate, host, host.Play, StyleNames.Booster, 0);
            string[] chosen = heard.Since();
            Tap(simulate, host, 7);

            Assert.That(chosen, Is.EqualTo(new[] { "pressed" }), "INSIGHT pressed");
            Assert.That(heard.Since(), Is.EqualTo(new[] { "peeked" }), "the tarp it is used on");
        }

        [Test]
        public void A_press_on_a_plate_and_on_printed_paper_clicks_and_on_a_dull_plate_it_does_not()
        {
            ScreenHost host = ShowOnAPhone(PlayerWith(DailySample.NotPlayed));
            HeardSounds heard = HeardSounds.From(host);
            int done = 0;
            var plate = new PlateButton(chamfer: 7, depth: 5, () => done++);
            plate.style.position = Position.Absolute;
            plate.style.width = 80f;
            plate.style.height = 52f;
            host.Add(plate);
            Settle(simulate, host);

            Press(host, plate);
            string[] pressed = heard.Since();
            plate.IsDull = true;
            Press(host, plate);
            string[] dull = heard.Since();
            plate.RemoveFromHierarchy();
            Press(host, host.Home.Q<HomeTicket>());

            Assert.That(pressed, Is.EqualTo(new[] { "pressed" }), "a plate");
            Assert.That(dull, Is.Empty, "a dull plate");
            Assert.That(done, Is.EqualTo(1), "how often the plate did what it does");
            Assert.That(heard.Since(), Is.EqualTo(new[] { "pressed" }), "the home's ticket");
            Assert.That(Shows(host, StyleNames.Daily), Is.True, "whether the ticket opened its page");
        }

        [Test]
        public void The_music_plays_on_the_pages_and_steps_back_over_a_lot()
        {
            ScreenHost host = ShowOnAPhone(OwnersHome(Motion.Full));
            HeardSounds heard = HeardSounds.From(host);
            MusicLevel home = heard.Music;

            Click(simulate, host, host.Home, StyleNames.HomeLevels);
            MusicLevel list = heard.Music;
            Click(simulate, host, host, StyleNames.LevelCell);
            MusicLevel level = heard.Music;
            host.Navigator.ShowLevelList();
            host.Repaint();

            Assert.That(new[] { home, list, level }, Is.EqualTo(new[] { MusicLevel.Full, MusicLevel.Full, MusicLevel.Low }), "the music on the home, the level list and a level");
            Assert.That(heard.Music, Is.EqualTo(MusicLevel.Full), "the music back on a page");
        }

        [Test]
        public void SOUND_and_MUSIC_in_the_settings_silence_each_its_own_and_the_effects_answer_as_they_come_back()
        {
            ScreenHost host = ShowOnAPhone(OwnersHome(Motion.Full));
            HeardSounds heard = HeardSounds.From(host);
            Click(simulate, host, host.Home, StyleNames.HomeLevels);
            ClickReading(simulate, host, host.Q(className: StyleNames.LevelList), "SETTINGS");
            _ = heard.Since();

            ClickReading(simulate, host, SettingRow(host, "SOUND"), "OFF");
            string[] turnedOff = heard.Since();
            ClickReading(simulate, host, host.SettingsView, "TAP");
            string[] whileOff = heard.Since();
            MusicLevel musicAlone = heard.Music;
            ClickReading(simulate, host, SettingRow(host, "SOUND"), "ON");
            string[] turnedOn = heard.Since();
            ClickReading(simulate, host, SettingRow(host, "MUSIC"), "OFF");
            MusicLevel off = heard.Music;
            string[] effectsAlone = heard.Since();
            ClickReading(simulate, host, SettingRow(host, "MUSIC"), "ON");

            Assert.That(turnedOff, Is.EqualTo(new[] { "pressed" }), "SOUND's OFF, pressed while the effects are on");
            Assert.That(whileOff, Is.Empty, "a press while the effects are off");
            Assert.That(musicAlone, Is.EqualTo(MusicLevel.Full), "the music without the effects");
            Assert.That(turnedOn, Is.EqualTo(new[] { "pressed" }), "SOUND's ON: the effects answer");
            Assert.That(off, Is.EqualTo(MusicLevel.Silent), "the music once it is off");
            Assert.That(effectsAlone, Is.EqualTo(new[] { "pressed" }), "a press without the music");
            Assert.That(heard.Music, Is.EqualTo(MusicLevel.Full), "the music once it is on again");
        }

        [Test]
        public void A_step_of_the_speed_that_can_go_no_further_is_silent()
        {
            Navigator navigator = OwnersHome(Motion.Full);
            navigator.ChangeSettings(PlaySettings.Default.WithSpeed(MotionSpeed.FromPercent(MotionSpeed.SlowestPercent).Or(MotionSpeed.Normal)));
            ScreenHost host = ShowOnAPhone(navigator);
            HeardSounds heard = HeardSounds.From(host);
            Click(simulate, host, host.Home, StyleNames.HomeLevels);
            ClickReading(simulate, host, host.Q(className: StyleNames.LevelList), "SETTINGS");
            _ = heard.Since();

            ClickReading(simulate, host, host.SettingsView, "SLOWER");
            string[] noFurther = heard.Since();
            ClickReading(simulate, host, host.SettingsView, "FASTER");
            _ = heard.Since();
            ClickReading(simulate, host, host.SettingsView, "SLOWER");

            Assert.That(noFurther, Is.Empty, "SLOWER at the slowest speed");
            Assert.That(heard.Since(), Is.EqualTo(new[] { "pressed" }), "SLOWER one step above it");
        }

        [Test]
        public void The_home_s_demo_lot_plays_in_silence()
        {
            ScreenHost host = ShowOnAPhone(OwnersHome(Motion.Full));
            HeardSounds heard = HeardSounds.From(host);

            for (int wait = 0; wait < 3; wait++)
            {
                Settle(simulate, host);
            }

            Assert.That(heard.Since(), Is.Empty, "what half a minute of the demo sounds");
        }

        [Test]
        public void A_watched_try_sounds_its_pieces_over_the_quiet_music()
        {
            ScreenHost host = ShowOnAPhone(At(DuelSample.Watching));
            HeardSounds heard = HeardSounds.From(host);

            simulate.Click(Plates(host.Replay, StyleNames.ReplayPlate)[1]);
            Settle(simulate, host);
            string[] sounds = heard.Since();

            Assert.That(sounds.First(), Is.EqualTo("pressed"), "the plate that lets it play");
            Assert.That(sounds.Count(sound => sound == "slide"), Is.Positive, "the pieces heard sliding out");
            Assert.That(sounds.Count(sound => sound == "clack"), Is.Positive, "the pieces heard landing");
            Assert.That(sounds, Has.No.Member("armed"), "what sounds: no finger arms a slide");
            Assert.That(heard.Music, Is.EqualTo(MusicLevel.Low), "the music over it");
        }

        /// <summary>The note of the piece's colour, by its file.</summary>
        private static string NoteOf(ScreenHost host, int piece) =>
            host.Navigator.Screen is AppScreen.Playing playing
                ? SoundFile.NoteOf(Palette.SwatchOf(playing.Session.Entry.Level.VehicleOf(new PieceId((byte)piece)).Colour)).Name
                : throw new AssertionException("No level is in play.");

        /// <summary>The home of an owner who has won nothing yet.</summary>
        private static Navigator OwnersHome(Motion motion) => new(
            new MemorySaves(TestSave.Start(new TestPlayer.Owner(TestForm.A)).WithSettings(PlaySettings.Default.WithMotion(motion))), Catalogue, TestOwner);

        private ScreenHost ShowTheExample(Motion motion)
        {
            Navigator navigator = OwnersHome(motion);
            navigator.Open(0);

            return ShowOnAPhone(navigator);
        }
    }
}
