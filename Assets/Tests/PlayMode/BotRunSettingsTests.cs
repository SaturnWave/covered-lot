using CoveredLot.Bot;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Settings;
using CoveredLot.Core.Testing;
using CoveredLot.Tests.Support;
using NUnit.Framework;

namespace CoveredLot.Tests.PlayMode
{
    /// <summary>
    /// The bot run's settings line, the one a PlayMode test and a development build's launch both read: each part once, in
    /// any order, each optional with its default; any other part, a repeated one, or a value that names nothing makes the
    /// line invalid, with a reason that shows the line's form. The form names the tester the bot plays, whose code picks
    /// that form.
    /// </summary>
    [HostileCulture]
    public sealed class BotRunSettingsTests
    {
        [Test]
        public void An_empty_line_asks_for_every_leg_with_planner3_seed_one_drags_form_bs_tester_and_a_long_run_of_the_whole_form()
        {
            BotRunSettings settings = ValidSettingsOf(string.Empty);

            Assert.That(settings.Seed, Is.EqualTo(1));
            Assert.That(settings.Legs, Is.EqualTo(BotLegs.All));
            Assert.That(settings.Slide, Is.EqualTo(SlideBy.Drag));
            Assert.That(settings.From.Value, Is.EqualTo(1));
            Assert.That(settings.Form, Is.EqualTo(TestForm.B));
            Assert.That(settings.Line(), Is.EqualTo("seed=1,bot=planner3,legs=first-launch+level-one+fails+survey+concede+offers+stars+settings+lives+long-run,slide=drag,from=1,form=b"));
        }

        [Test]
        public void Each_part_sets_its_setting_in_any_order()
        {
            BotRunSettings settings = ValidSettingsOf("form=a,from=3,slide=tap,legs=offers+long-run+level-one,bot=expert,seed=42");

            Assert.That(settings.Seed, Is.EqualTo(42));
            Assert.That(settings.Legs, Is.EqualTo(new[] { BotLeg.Offers, BotLeg.LongRun, BotLeg.LevelOne }));
            Assert.That(settings.Slide, Is.EqualTo(SlideBy.Tap));
            Assert.That(settings.From.Value, Is.EqualTo(3));
            Assert.That(settings.Form, Is.EqualTo(TestForm.A));
            Assert.That(settings.Line(), Is.EqualTo("seed=42,bot=expert,legs=offers+long-run+level-one,slide=tap,from=3,form=a"));
        }

        [Test]
        public void The_line_a_run_gives_reads_back_as_the_same_run()
        {
            BotRunSettings settings = ValidSettingsOf("seed=7,bot=greedy,legs=fails+stars,slide=tap,from=91,form=a");

            Assert.That(settings.Line(), Is.EqualTo("seed=7,bot=greedy,legs=fails+stars,slide=tap,from=91,form=a"));
            Assert.That(ValidSettingsOf(settings.Line()).Line(), Is.EqualTo(settings.Line()));
        }

        [TestCase("form=a", TestForm.A, "23456B")]
        [TestCase("form=b", TestForm.B, "K7Q2MU")]
        [TestCase("", TestForm.B, "K7Q2MU")]
        public void The_form_names_the_tester_the_bot_plays_whose_code_picks_that_form(string line, TestForm form, string code)
        {
            TesterCode tester = BotSaves.TesterOf(ValidSettingsOf(line).Form);

            Assert.That(tester.Text, Is.EqualTo(code));
            Assert.That(tester.Form, Is.EqualTo(form));
        }

        [TestCase("seed=1,seed=2")]
        [TestCase("seed=-1")]
        [TestCase("seed= 1")]
        [TestCase("bot=planner2")]
        [TestCase("legs=level-one+nowhere")]
        [TestCase("legs=")]
        [TestCase("slide=swipe")]
        [TestCase("from=0")]
        [TestCase("from=-3")]
        [TestCase("from=ten")]
        [TestCase("from=5,from=6")]
        [TestCase("form=c")]
        [TestCase("form=")]
        [TestCase("form=a,form=b")]
        [TestCase("levels=20")]
        [TestCase("speed=fast")]
        [TestCase("seed")]
        public void A_part_that_is_no_setting_or_repeats_one_makes_the_line_invalid(string line)
        {
            Assert.That(BotRunSettings.Read(line), Is.InstanceOf<BotRunRequest.Invalid>());
            Assert.That(((BotRunRequest.Invalid)BotRunSettings.Read(line)).Reason, Does.Contain("seed=<number>,bot=<greedy|planner1|planner3|expert>,legs=<leg>+<leg>,slide=<drag|tap>,from=<level from 1>,form=<a|b>"));
        }

        private static BotRunSettings ValidSettingsOf(string line) =>
            BotRunSettings.Read(line) is BotRunRequest.Valid valid ? valid.Settings : throw new AssertionException("\"" + line + "\" should be a valid settings line");
    }
}
