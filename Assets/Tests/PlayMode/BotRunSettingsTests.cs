using CoveredLot.Bot;
using CoveredLot.Client.Stage;
using CoveredLot.Tests.Support;
using NUnit.Framework;

namespace CoveredLot.Tests.PlayMode
{
    /// <summary>
    /// The bot run's settings line, the one a PlayMode test and a development build's launch both read: each part once, in
    /// any order, each optional with its default; any other part, a repeated one, or a value that names nothing makes the
    /// line invalid, with a reason that shows the line's form.
    /// </summary>
    [HostileCulture]
    public sealed class BotRunSettingsTests
    {
        [Test]
        public void An_empty_line_asks_for_every_leg_with_planner3_seed_one_drags_and_a_long_run_of_twenty_levels()
        {
            BotRunSettings settings = ValidSettingsOf(string.Empty);

            Assert.That(settings.Seed, Is.EqualTo(1));
            Assert.That(settings.Legs, Is.EqualTo(BotLegs.All));
            Assert.That(settings.Slide, Is.EqualTo(SlideBy.Drag));
            Assert.That(settings.Levels, Is.EqualTo(20));
            Assert.That(settings.Line(), Is.EqualTo("seed=1,bot=planner3,legs=first-launch+level-one+fails+concede+offers+stars+long-run,slide=drag,levels=20"));
        }

        [Test]
        public void Each_part_sets_its_setting_in_any_order()
        {
            BotRunSettings settings = ValidSettingsOf("levels=3,slide=tap,legs=offers+long-run+level-one,bot=expert,seed=42");

            Assert.That(settings.Seed, Is.EqualTo(42));
            Assert.That(settings.Legs, Is.EqualTo(new[] { BotLeg.Offers, BotLeg.LongRun, BotLeg.LevelOne }));
            Assert.That(settings.Slide, Is.EqualTo(SlideBy.Tap));
            Assert.That(settings.Levels, Is.EqualTo(3));
            Assert.That(settings.Line(), Is.EqualTo("seed=42,bot=expert,legs=offers+long-run+level-one,slide=tap,levels=3"));
        }

        [Test]
        public void The_line_a_run_gives_reads_back_as_the_same_run()
        {
            BotRunSettings settings = ValidSettingsOf("seed=7,bot=greedy,legs=fails+stars,slide=tap,levels=91");

            Assert.That(settings.Line(), Is.EqualTo("seed=7,bot=greedy,legs=fails+stars,slide=tap,levels=91"));
            Assert.That(ValidSettingsOf(settings.Line()).Line(), Is.EqualTo(settings.Line()));
        }

        [TestCase("seed=1,seed=2")]
        [TestCase("seed=-1")]
        [TestCase("seed= 1")]
        [TestCase("bot=planner2")]
        [TestCase("legs=level-one+nowhere")]
        [TestCase("legs=")]
        [TestCase("slide=swipe")]
        [TestCase("levels=0")]
        [TestCase("levels=-3")]
        [TestCase("levels=ten")]
        [TestCase("levels=5,levels=6")]
        [TestCase("speed=fast")]
        [TestCase("seed")]
        public void A_part_that_is_no_setting_or_repeats_one_makes_the_line_invalid(string line)
        {
            Assert.That(BotRunSettings.Read(line), Is.InstanceOf<BotRunRequest.Invalid>());
            Assert.That(((BotRunRequest.Invalid)BotRunSettings.Read(line)).Reason, Does.Contain("seed=<number>,bot=<greedy|planner1|planner3|expert>,legs=<leg>+<leg>,slide=<drag|tap>,levels=<number from 1>"));
        }

        private static BotRunSettings ValidSettingsOf(string line) =>
            BotRunSettings.Read(line) is BotRunRequest.Valid valid ? valid.Settings : throw new AssertionException("\"" + line + "\" should be a valid settings line");
    }
}
