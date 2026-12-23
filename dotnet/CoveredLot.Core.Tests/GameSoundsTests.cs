using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Development;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Core.Settings;
using CoveredLot.Core.Sounds;
using CoveredLot.Core.Testing;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// What the game sounds and when (P15 item 3): each event its own sound, one with several takes never the same take twice
    /// running; nothing with the effects off, which leave the music alone, as the music leaves them; the music soft over a
    /// lot, to play or to watch, and full on every other page; and nothing at all until there is a speaker.
    /// </summary>
    public sealed class GameSoundsTests
    {
        private static readonly DateTimeOffset Noon = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);

        private readonly GameSounds _sounds = new();
        private readonly RecordingSpeaker _speaker = new();
        private readonly AppScreen _home = PlayerWith(DuelSample.Page).Screen;

        [Fact]
        public void Each_event_has_a_sound_of_its_own()
        {
            _sounds.GiveSpeaker(_speaker);

            Assert.Equal(new[] { "pressed" }, SoundsOf(_sounds.Pressed));
            Assert.Equal(new[] { "armed" }, SoundsOf(_sounds.Armed));
            Assert.Equal(new[] { "revealed" }, SoundsOf(_sounds.Revealed));
            Assert.Equal(new[] { "peeked" }, SoundsOf(_sounds.Peeked));
            Assert.Equal(new[] { "failed" }, SoundsOf(_sounds.Failed));
            Assert.Equal(new[] { "won" }, SoundsOf(_sounds.Won));
            Assert.Equal(new[] { "cleared-green" }, SoundsOf(() => _sounds.Cleared(Swatch.Green)));
            Assert.Equal(new[] { "star-1", "star-2", "star-3" }, SoundsOf(() =>
            {
                _sounds.StarCame(StarRating.One);
                _sounds.StarCame(StarRating.Two);
                _sounds.StarCame(StarRating.Three);
            }));
            Assert.StartsWith("knock-", Assert.Single(SoundsOf(_sounds.Knocked)), StringComparison.Ordinal);
            Assert.StartsWith("slide-", Assert.Single(SoundsOf(_sounds.SlidOut)), StringComparison.Ordinal);
            Assert.StartsWith("tarp-", Assert.Single(SoundsOf(_sounds.TarpPulled)), StringComparison.Ordinal);
            Assert.StartsWith("marked-", Assert.Single(SoundsOf(_sounds.Marked)), StringComparison.Ordinal);
        }

        [Fact]
        public void A_piece_lands_with_a_clack_and_its_colour_s_note()
        {
            _sounds.GiveSpeaker(_speaker);

            string[] landed = SoundsOf(() => _sounds.Landed(Swatch.Pink));

            Assert.Equal(2, landed.Length);
            Assert.StartsWith("clack-", landed[0], StringComparison.Ordinal);
            Assert.Equal("note-pink", landed[1]);
        }

        [Fact]
        public void An_event_with_several_takes_plays_all_of_them_in_no_fixed_round_and_never_one_twice_running()
        {
            _sounds.GiveSpeaker(_speaker);

            AssertTakes(_sounds.SlidOut, "slide-1", "slide-2", "slide-3");
            AssertTakes(_sounds.TarpPulled, "tarp-1", "tarp-2");
            AssertTakes(_sounds.Knocked, "knock-1", "knock-2");
            AssertTakes(_sounds.Marked, "marked-1", "marked-2");
        }

        [Fact]
        public void The_same_play_sounds_the_same_each_time()
        {
            var again = new GameSounds();
            var other = new RecordingSpeaker();
            _sounds.GiveSpeaker(_speaker);
            again.GiveSpeaker(other);

            Play(_sounds);
            Play(again);

            Assert.Equal(_speaker.Played, other.Played);
            Assert.NotEqual(_speaker.Played.Take(12), _speaker.Played.Skip(12).Take(12));

            static void Play(GameSounds sounds)
            {
                for (int move = 0; move < 12; move++)
                {
                    sounds.SlidOut();
                    sounds.Landed(Swatch.Blue);
                }
            }
        }

        [Fact]
        public void With_the_effects_off_nothing_sounds_and_the_music_plays_on()
        {
            _sounds.GiveSpeaker(_speaker);
            _sounds.Follow(_home, PlaySettings.Default.WithSound(SoundSwitch.Off));

            TellEverything(_sounds);

            Assert.Empty(_speaker.Played);
            Assert.Equal(MusicLevel.Full, _speaker.Music[^1]);
        }

        [Fact]
        public void With_the_music_off_it_is_silent_on_every_page_and_the_effects_sound_on()
        {
            _sounds.GiveSpeaker(_speaker);
            PlaySettings withoutMusic = PlaySettings.Default.WithMusic(MusicSwitch.Off);

            _sounds.Follow(_home, withoutMusic);
            _sounds.Follow(InALevel(), withoutMusic);
            _sounds.Knocked();

            Assert.All(_speaker.Music, level => Assert.Equal(MusicLevel.Silent, level));
            Assert.Single(_speaker.Played);
        }

        [Fact]
        public void Effects_turned_back_on_answer_with_a_press_and_nothing_else_that_changes_does()
        {
            _sounds.GiveSpeaker(_speaker);
            _sounds.Follow(_home, PlaySettings.Default);
            _sounds.Follow(_home, PlaySettings.Default.WithMotion(Motion.Reduced));
            _sounds.Follow(_home, PlaySettings.Default.WithMusic(MusicSwitch.Off));
            _sounds.Follow(_home, PlaySettings.Default.WithSound(SoundSwitch.Off));
            Assert.Empty(_speaker.Played);

            _sounds.Follow(_home, PlaySettings.Default);

            Assert.Equal(new[] { "pressed" }, _speaker.Played);
        }

        [Fact]
        public void The_music_is_soft_over_a_lot_to_play_or_to_watch_and_full_on_every_other_page()
        {
            Assert.Equal(MusicLevel.Low, LevelOn(InALevel()));
            Assert.Equal(MusicLevel.Low, LevelOn(InTheDailyLot()));
            Assert.Equal(MusicLevel.Low, LevelOn(InADuel()));
            Assert.Equal(MusicLevel.Low, LevelOn(On(DuelSample.Watching)));
            Assert.Equal(MusicLevel.Full, LevelOn(_home));
            Assert.Equal(MusicLevel.Full, LevelOn(On(DuelSample.Page)));
            Assert.All(Enum.GetValues<ShopSample>(), sample => Assert.Equal(MusicLevel.Full, LevelOn(InTheShop(sample))));
        }

        [Fact]
        public void A_speaker_that_comes_later_plays_the_music_as_it_should_be_playing_and_nothing_that_came_before()
        {
            _sounds.Follow(InALevel(), PlaySettings.Default);
            TellEverything(_sounds);

            _sounds.GiveSpeaker(_speaker);

            Assert.Equal(new[] { MusicLevel.Low }, _speaker.Music);
            Assert.Empty(_speaker.Played);
        }

        private static void TellEverything(GameSounds sounds)
        {
            sounds.Pressed();
            sounds.Armed();
            sounds.Knocked();
            sounds.SlidOut();
            sounds.TarpPulled();
            sounds.Revealed();
            sounds.Landed(Swatch.Red);
            sounds.Cleared(Swatch.Red);
            sounds.Peeked();
            sounds.Marked();
            sounds.Failed();
            sounds.Won();
            sounds.StarCame(StarRating.One);
        }

        private static Navigator PlayerWith(DuelSample duels) => SamplePlayers.With(DailySample.TryOpen, duels);

        private static AppScreen InALevel()
        {
            var navigator = new Navigator(new MemorySaves(TestSave.Start(new TestPlayer.Owner(TestForm.A))), new RecordingCatalogues().Load, OwnerCode.Shipped);
            navigator.Play();

            return Assert.IsType<AppScreen.Playing>(navigator.Screen);
        }

        private static AppScreen InTheDailyLot()
        {
            Navigator navigator = PlayerWith(DuelSample.Page);
            navigator.ShowDaily();
            navigator.PlayDaily();

            return Assert.IsType<AppScreen.PlayingDaily>(navigator.Screen);
        }

        private static AppScreen InADuel()
        {
            TestSave save = TestSave.Start(new TestPlayer.Owner(TestForm.A)).WithLevelWon(new LevelNumber(20), StarRating.Three);
            Navigator navigator = DuelNavigators.Started(new ModuleDuelServer(Noon, PoolBoards.Boards(6)), Option.Some(new MemoryDuelBooks()), new MemorySaves(save), () => { });
            navigator.ShowDuels();
            navigator.StartDuel();

            return Assert.IsType<AppScreen.PlayingDuel>(navigator.Screen);
        }

        private static AppScreen On(DuelSample sample)
        {
            Navigator navigator = PlayerWith(sample);
            DuelSamples.Open(sample, navigator);

            return navigator.Screen;
        }

        private static AppScreen InTheShop(ShopSample sample)
        {
            Navigator navigator = SamplePlayers.InTheShop(sample);
            ShopSamples.Open(sample, navigator);

            return navigator.Screen;
        }

        private MusicLevel LevelOn(AppScreen screen)
        {
            _sounds.Follow(screen, PlaySettings.Default);
            var speaker = new RecordingSpeaker();
            _sounds.GiveSpeaker(speaker);

            return Assert.Single(speaker.Music);
        }

        private string[] SoundsOf(Action happens)
        {
            _speaker.Played.Clear();
            happens();

            return _speaker.Played.ToArray();
        }

        private void AssertTakes(Action happens, params string[] takes)
        {
            string[] played = SoundsOf(() =>
            {
                for (int time = 0; time < 60; time++)
                {
                    happens();
                }
            });

            Assert.Equal(takes, played.Distinct().OrderBy(name => name, StringComparer.Ordinal));
            Assert.All(played.Zip(played.Skip(1)), pair => Assert.NotEqual(pair.First, pair.Second));

            // Each take comes after each of the others at some time, which a fixed round of three would not do.
            Assert.Equal(takes.Length * (takes.Length - 1), played.Zip(played.Skip(1)).Distinct().Count());
        }
    }
}
