using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CoveredLot.Client;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Core;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Settings;
using CoveredLot.Core.Testing;
using PuzzleCore;

namespace CoveredLot.Bot
{
    /// <summary>
    /// The settings leg (P12 item 11): the owner goes from their home to the level list (Q179) and presses SETTINGS
    /// there, and the settings show the ones the leg began with: the sound and the music on, the run's control mode, 100%
    /// and full motion. The owner turns the sound and the music off, picks the other control mode, slows the motion by two
    /// steps and reduces it, and each press must show at once: the settings tick the choice or show the speed, the save
    /// keeps it (Q169), and the play screen and both clocks take it. Back returns to the list, and the owner wins Level 1
    /// sending pieces out the other way. After the app starts again, the launch must have applied the saved settings, which
    /// the settings then show; the owner puts back the ones the leg began with, press by press, and the save keeps them. On a
    /// phone whose animations are removed the leg begins with reduced motion instead, as the owner has chosen none yet.
    /// </summary>
    internal static class SettingsLeg
    {
        private static readonly LevelNumber LevelOne = new(1);

        private static readonly string SoundRow = Copy.Caps(Copy.SoundHeading);

        private static readonly string MusicRow = Copy.Caps(Copy.MusicHeading);

        private static readonly string SlideByRow = Copy.Caps(Copy.SlideByHeading);

        private static readonly string SpeedRow = Copy.Caps(Copy.MotionSpeedHeading);

        private static readonly string MotionRow = Copy.Caps(Copy.ReduceMotionHeading);

        private static readonly string Slower = Copy.Caps(Copy.Slower);

        private static readonly string Faster = Copy.Caps(Copy.Faster);

        public static IEnumerator Play(BotPlayer bot, string folder)
        {
            yield return bot.BeginLeg(BotLeg.Settings, folder, BotStart.Owner);
            yield return bot.FromTheOwnersHomeToTheList();
            if (bot.Stopped)
            {
                yield break;
            }

            PlaySettings began = bot.Game.Navigator.Settings;
            if (!began.WithoutThePhone().Equals(PlaySettings.Default.WithSlideBy(began.SlideBy)))
            {
                bot.Fail("settings", "the owner's new save holds " + Described(began) + ", not the sound and the music on, 100% and no choice of motion");
                yield break;
            }

            yield return Open(bot);
            TheSettingsAre(bot, began, "as the leg began");

            PlaySettings noSound = began.WithSound(SoundSwitch.Off);
            PlaySettings noMusic = noSound.WithMusic(MusicSwitch.Off);
            PlaySettings otherWay = noMusic.WithSlideBy(began.SlideBy == SlideBy.Drag ? SlideBy.Tap : SlideBy.Drag);
            PlaySettings oneSlower = otherWay.WithSpeed(otherWay.Speed.Slower());
            PlaySettings twoSlower = oneSlower.WithSpeed(oneSlower.Speed.Slower());
            PlaySettings changed = twoSlower.WithMotion(Motion.Reduced);
            yield return Presses(
                bot,
                (SoundRow, WordsOf(noSound.Sound), noSound),
                (MusicRow, WordsOf(noMusic.Music), noMusic),
                (SlideByRow, WordsOf(otherWay.SlideBy), otherWay),
                (SpeedRow, Slower, oneSlower),
                (SpeedRow, Slower, twoSlower),
                (MotionRow, WordsOf(changed.Motion), changed));
            yield return Close(bot);

            yield return bot.Press(Copy.LevelNumberText(LevelOne));
            yield return LevelPlay.UntilWon(bot);

            yield return bot.Restart();
            yield return bot.FromTheOwnersHomeToTheList();
            if (bot.Stopped)
            {
                yield break;
            }

            TheGameTakes(bot, changed, "after the app started again");
            yield return Open(bot);
            TheSettingsAre(bot, changed, "after the app started again");

            PlaySettings sound = changed.WithSound(began.Sound);
            PlaySettings music = sound.WithMusic(began.Music);
            PlaySettings sameWay = music.WithSlideBy(began.SlideBy);
            PlaySettings oneFaster = sameWay.WithSpeed(sameWay.Speed.Faster());
            PlaySettings twoFaster = oneFaster.WithSpeed(oneFaster.Speed.Faster());
            PlaySettings asBefore = twoFaster.WithMotion(began.Motion);
            yield return Presses(
                bot,
                (SoundRow, WordsOf(began.Sound), sound),
                (MusicRow, WordsOf(began.Music), music),
                (SlideByRow, WordsOf(began.SlideBy), sameWay),
                (SpeedRow, Faster, oneFaster),
                (SpeedRow, Faster, twoFaster),
                (MotionRow, WordsOf(asBefore.Motion), asBefore));
            yield return Close(bot);
        }

        /// <summary>Presses SETTINGS on the level list, which the settings must cover.</summary>
        private static IEnumerator Open(BotPlayer bot)
        {
            yield return bot.Press(Copy.Caps(Copy.SettingsHeading));
            bot.Expect(ShownScreen.Settings);
        }

        /// <summary>Presses the settings' Back, after which the level list must show.</summary>
        private static IEnumerator Close(BotPlayer bot)
        {
            if (bot.Stopped)
            {
                yield break;
            }

            if (!bot.Game.SettingsBack().TryGet(out PlateButton? back))
            {
                bot.Fail("press", "the settings show no Back");
                yield break;
            }

            yield return bot.PressAtItsCentre(back);
            bot.Expect(ShownScreen.LevelList);
        }

        /// <summary>Presses each plate in turn: after each press the settings must be the ones it leaves, everywhere.</summary>
        private static IEnumerator Presses(BotPlayer bot, params (string Heading, string Words, PlaySettings Leaves)[] presses)
        {
            foreach ((string heading, string words, PlaySettings leaves) in presses)
            {
                yield return bot.PressInTheSettings(heading, words);
                TheSettingsAre(bot, leaves, "after " + heading + ", " + words);
            }
        }

        /// <summary>The settings tick the choices of <paramref name="expected"/> and show its speed, and the game takes it.</summary>
        private static void TheSettingsAre(BotPlayer bot, PlaySettings expected, string when)
        {
            if (bot.Stopped)
            {
                return;
            }

            var ticked = new List<string> { WordsOf(expected.Sound), WordsOf(expected.Music), WordsOf(expected.SlideBy), WordsOf(expected.Motion) };
            List<string> picked = bot.Game.PickedSettings();
            string speed = Copy.SpeedText(expected.Speed);
            Option<string> shown = bot.Game.TextShown(StyleNames.SettingValue);
            if (!picked.SequenceEqual(ticked) || !shown.TryGet(out string? speedShown) || speedShown != speed)
            {
                bot.Fail("settings", when + " the settings tick " + Listed(picked) + " and show " + shown.Or("no speed") + ", not " + Listed(ticked) + " and " + speed);
                return;
            }

            TheGameTakes(bot, expected, when);
        }

        /// <summary>The save keeps <paramref name="expected"/>, and the play screen sends pieces out and both clocks run as it says.</summary>
        private static void TheGameTakes(BotPlayer bot, PlaySettings expected, string when)
        {
            if (bot.Stopped)
            {
                return;
            }

            if (!BotSaves.Read(bot.Folder).TryGet(out TestSave? save))
            {
                bot.Fail("save", when + " the leg's folder holds no save the game can read");
                return;
            }

            if (!save.Settings.Equals(expected.WithoutThePhone()))
            {
                bot.Fail("save", when + " the save keeps " + Described(save.Settings) + ", not " + Described(expected));
                return;
            }

            ScreenHost host = bot.Game.Host;
            if (host.Play.SlideBy != expected.SlideBy || !RunsAsSaid(host.SceneClock, expected) || !RunsAsSaid(host.AttractClock, expected))
            {
                bot.Fail("settings", when + " the play screen sends pieces out by " + host.Play.SlideBy + ", the level's clock runs " + Described(host.SceneClock) + " and the home screen's demo's " + Described(host.AttractClock) + ", not as " + Described(expected) + " say");
            }
        }

        /// <summary>Whether the clock runs at the speed the settings keep in percent of the design's, and reduces motion as they say.</summary>
        private static bool RunsAsSaid(MotionClock clock, PlaySettings settings) =>
            Math.Abs((clock.Speed * 100f) - settings.Speed.Percent) < 0.01f && clock.Reduced == (settings.Motion == Motion.Reduced);

        /// <summary>The words of the effects' choice in the settings.</summary>
        private static string WordsOf(SoundSwitch sound) => Copy.Caps(sound switch
        {
            SoundSwitch.Off => Copy.SoundOff,
            SoundSwitch.On => Copy.SoundOn,
            _ => throw new ArgumentOutOfRangeException(nameof(sound), sound, "The effects are off or on."),
        });

        /// <summary>The words of the music's choice in the settings.</summary>
        private static string WordsOf(MusicSwitch music) => Copy.Caps(music switch
        {
            MusicSwitch.Off => Copy.MusicOff,
            MusicSwitch.On => Copy.MusicOn,
            _ => throw new ArgumentOutOfRangeException(nameof(music), music, "The music is off or on."),
        });

        /// <summary>The words of the control mode's choice in the settings.</summary>
        private static string WordsOf(SlideBy slideBy) => Copy.Caps(slideBy switch
        {
            SlideBy.Drag => Copy.SlideByDrag,
            SlideBy.Tap => Copy.SlideByTap,
            _ => throw new ArgumentOutOfRangeException(nameof(slideBy), slideBy, "A piece is sent out in no other way."),
        });

        /// <summary>The words of reduce motion's choice in the settings: OFF for full motion, ON for reduced.</summary>
        private static string WordsOf(Motion motion) => Copy.Caps(motion switch
        {
            Motion.Full => Copy.ReduceMotionOff,
            Motion.Reduced => Copy.ReduceMotionOn,
            _ => throw new ArgumentOutOfRangeException(nameof(motion), motion, "Motion is full or reduced."),
        });

        private static string Described(PlaySettings settings) =>
            "sound " + settings.Sound + ", music " + settings.Music + ", " + settings.SlideBy + ", " + Copy.SpeedText(settings.Speed) + " and "
            + (settings.Motion == Motion.Reduced ? "reduced" : "full") + " motion";

        private static string Described(MotionClock clock) =>
            "at " + (clock.Speed * 100f).ToString("0.##", CultureInfo.InvariantCulture) + "% with " + (clock.Reduced ? "reduced" : "full") + " motion";

        private static string Listed(List<string> words) => "[" + string.Join(", ", words) + "]";
    }
}
