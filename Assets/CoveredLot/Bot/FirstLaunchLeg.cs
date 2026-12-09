using System.Collections;
using System.Globalization;
using System.IO;
using CoveredLot.Client;
using CoveredLot.Client.Chrome;
using CoveredLot.Core;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Data;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Testing;
using PuzzleCore;
using UnityEngine.UIElements;

namespace CoveredLot.Bot
{
    /// <summary>
    /// The first-launch leg: a fresh install, as a tester first opens it. The code screen takes a slip of the finger, the
    /// tester's code with a wrong last character, and says it is no code; then it takes the code. Home opens under the play
    /// data's question, which the bot answers Play without sending, and the folder keeps the answer and the tester's save at
    /// Level 1. The rules open from home's plate and close with their Back. Level 1 then fails as the fail planner plans,
    /// and a tester who plays without sending is asked nothing (the Skip's phone check 8): RETRY on the fail's card leads
    /// straight back to play, with no survey, and the folder keeps no answer and logs nothing. Then the bot plays Levels 1
    /// to 3, each until it wins, with RETRY on each fail's card and NEXT LEVEL on each win's, and leaves Level 4 before a
    /// move with the top bar's Home and the leave card's HOME: home offers Level 4, before and after the app starts again.
    /// </summary>
    internal static class FirstLaunchLeg
    {
        private const int LevelsPlayed = 3;

        public static IEnumerator Play(BotPlayer bot, string folder)
        {
            yield return bot.BeginLeg(BotLeg.FirstLaunch, folder, BotStart.FreshInstall);
            yield return TheCodeIsTaken(bot);
            yield return TheConsentIsAnswered(bot);
            yield return TheRulesOpenAndClose(bot);
            if (bot.Stopped)
            {
                yield break;
            }

            yield return bot.Press(Copy.Caps(Copy.Play));
            yield return AFailAsksNothing(bot);
            for (int level = 1; level <= LevelsPlayed && !bot.Stopped; level++)
            {
                if (!IsInPlay(bot, new LevelNumber(level)))
                {
                    yield break;
                }

                yield return LevelPlay.UntilWon(bot);
                yield return bot.Press(Copy.Caps(Copy.NextLevel));
            }

            var next = new LevelNumber(LevelsPlayed + 1);
            if (!IsInPlay(bot, next))
            {
                yield break;
            }

            yield return bot.PressTheTopBarsHome();
            if (!bot.Expect(ShownScreen.LeaveCard))
            {
                yield break;
            }

            yield return bot.Press(Copy.Caps(Copy.Home));
            yield return HomeCheck.OffersKept(bot, next, "after Level " + Number(next.Value) + " was left by home before a move,");
        }

        /// <summary>The code screen refuses the slip and says so, then takes the tester's code.</summary>
        private static IEnumerator TheCodeIsTaken(BotPlayer bot)
        {
            if (!bot.Expect(ShownScreen.FirstLaunch))
            {
                yield break;
            }

            if (!bot.Game.CodeField().TryGet(out TextField? field))
            {
                bot.Fail("code", "the first launch shows no field for the tester's code");
                yield break;
            }

            string slip = SlipOf(bot.Tester);
            yield return bot.TypeInto(field, slip);
            yield return bot.Press(Copy.Caps(Copy.Start));
            if (!bot.Expect(ShownScreen.FirstLaunch))
            {
                yield break;
            }

            if (!(bot.Game.Navigator.Screen is AppScreen.FirstLaunch { AfterAWrongCode: true }) || !bot.Game.WordsShown(StyleNames.CodeError).TryGet(out string? said) || said != Copy.NotATesterCode)
            {
                bot.Fail("code", "after the code " + slip + " the code screen does not say \"" + Copy.NotATesterCode + "\"");
                yield break;
            }

            yield return bot.TypeInto(field, bot.Tester.Text);
            yield return bot.Press(Copy.Caps(Copy.Start));
        }

        /// <summary>
        /// The tester's code with its check character changed to the alphabet's next, which the code screen must refuse:
        /// K7Q2MV for form B's tester, 23456C for form A's.
        /// </summary>
        private static string SlipOf(TesterCode tester)
        {
            string text = tester.Text;
            int check = TesterCode.Alphabet.IndexOf(text[text.Length - 1]);
            return text.Substring(0, text.Length - 1) + TesterCode.Alphabet[(check + 1) % TesterCode.Alphabet.Length];
        }

        /// <summary>
        /// The play data's question covers home until it is answered; Play without sending keeps that answer in the folder,
        /// and home offers Level 1 from the tester's new save.
        /// </summary>
        private static IEnumerator TheConsentIsAnswered(BotPlayer bot)
        {
            if (!bot.Expect(ShownScreen.PlayData))
            {
                yield break;
            }

            yield return bot.Press(Copy.Caps(Copy.PlayWithoutSending));
            if (!HomeCheck.Offers(bot, new LevelNumber(1), "after the code and the play data's answer"))
            {
                yield break;
            }

            if (!BotSaves.AnswerIn(bot.Folder).TryGet(out PlayDataConsent? answer) || !(answer is PlayDataConsent.NotSending))
            {
                bot.Fail("consent", "the folder does not keep the answer Play without sending");
                yield break;
            }

            if (!BotSaves.Read(bot.Folder).TryGet(out TestSave? save) || !save.Player.Equals(new TestPlayer.Tester(bot.Tester)) || save.Next.Value != 1)
            {
                bot.Fail("save", "after the code the folder holds no save of tester " + bot.Tester.Text + " at Level 1");
            }
        }

        /// <summary>
        /// A fail of a tester who plays without sending asks nothing: Level 1 fails as the fail planner plans, RETRY on its
        /// card leads straight back to play with no survey card, and the folder holds neither an outbox, which would keep
        /// the survey's answer and the play's events, nor the attempts the play data count.
        /// </summary>
        private static IEnumerator AFailAsksNothing(BotPlayer bot)
        {
            if (!IsInPlay(bot, new LevelNumber(1)))
            {
                yield break;
            }

            yield return LevelPlay.ToAFail(bot, 1, WantedFail.Any);
            yield return bot.Press(Copy.Caps(Copy.Retry));
            if (bot.Stopped || !bot.Expect(ShownScreen.InPlay))
            {
                yield break;
            }

            foreach (string logged in new[] { PlayDataKeeper.OutboxFileName, PlayDataKeeper.AttemptsFileName })
            {
                if (File.Exists(Path.Combine(bot.Folder, logged)))
                {
                    bot.Fail("play data", "a fail of a tester who plays without sending left " + logged + " in the folder");
                }
            }
        }

        /// <summary>Home's rules plate opens the rules, and their Back closes them on home.</summary>
        private static IEnumerator TheRulesOpenAndClose(BotPlayer bot)
        {
            if (bot.Stopped)
            {
                yield break;
            }

            if (!bot.Game.HomesRulesPlate().TryGet(out PlateButton? rules))
            {
                bot.Fail("rules", "home shows no rules plate");
                yield break;
            }

            yield return bot.PressAtItsCentre(rules);
            if (!bot.Expect(ShownScreen.Rules))
            {
                yield break;
            }

            if (!bot.Game.RulesBack().TryGet(out PlateButton? back))
            {
                bot.Fail("rules", "the rules show no Back");
                yield break;
            }

            yield return bot.PressAtItsCentre(back);
            bot.Expect(ShownScreen.Home);
        }

        /// <summary>Whether the level is in play with no card over the lot; when not, the leg fails.</summary>
        private static bool IsInPlay(BotPlayer bot, LevelNumber level)
        {
            if (!bot.Expect(ShownScreen.InPlay))
            {
                return false;
            }

            if (!(bot.Game.Navigator.Screen is AppScreen.Playing playing) || !(playing.Session.Entry.Title is EntryTitle.Numbered numbered) || numbered.Number.Value != level.Value)
            {
                bot.Fail("level", LevelPlay.LevelNamed(bot) + " is in play, not level " + Number(level.Value));
                return false;
            }

            return true;
        }

        private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
    }
}
