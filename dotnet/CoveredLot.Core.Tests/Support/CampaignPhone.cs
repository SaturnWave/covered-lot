using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Accounts;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Insights;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Progress;
using CoveredLot.Core.Saves;
using CoveredLot.Core.Shop;
using CoveredLot.Core.Tags;
using CoveredLot.Core.Testing;
using PuzzleCore;
using SharedClient;
using Xunit;
using Xunit.Sdk;

namespace CoveredLot.Core.Tests.Support
{
    /// <summary>
    /// A phone of a player of the campaign: the game, over the phone's files (<see cref="PhoneFolder"/>), with the desks that a
    /// copy of the player's progress is made of and the one that keeps it up. The Daily Lot's server never answers it. The test
    /// can stop the game and start it again over what the phone has kept.
    /// </summary>
    internal sealed class CampaignPhone
    {
        private static readonly OwnerCode TestOwner = new(OwnerCode.Sha256Of("TESTOWNER2345678"));

        private readonly Func<UtcInstant> _now;
        private readonly Queue<PhoneId> _names;
        private readonly MemoryAccountBooks _accountBooks = new();

        /// <summary>The phone's accounts online; None for a phone whose link the test makes itself (<see cref="Link"/>).</summary>
        private readonly Option<PhoneAccounts> _accounts;

        /// <summary>A phone of the one player that the server knows.</summary>
        /// <param name="cloud">What the server keeps, which the player's phones share.</param>
        /// <param name="now">The phone's clock.</param>
        /// <param name="names">The names the phone draws, one after another, a digit for each (<see cref="SampleCopies.Phone"/>).</param>
        /// <param name="files">What the phone has kept before its first start.</param>
        public CampaignPhone(MemoryProgressCloud cloud, Func<UtcInstant> now, string names, params (string File, string Text)[] files)
            : this(new ModuleProgressServer(cloud), Option.None<PhoneAccounts>(), now, names, files)
        {
        }

        /// <summary>A phone with accounts of its own, whose player can connect Google Play Games.</summary>
        public CampaignPhone(
            MemoryProgressCloud cloud, PhoneAccounts accounts, Func<UtcInstant> now, string names, params (string File, string Text)[] files)
            : this(new ModuleProgressServer(cloud, accounts.ForACall), Option.Some(accounts), now, names, files)
        {
        }

        private CampaignPhone(
            ModuleProgressServer server, Option<PhoneAccounts> accounts, Func<UtcInstant> now, string names, (string File, string Text)[] files)
        {
            Server = server;
            _accounts = accounts;
            _now = now;
            _names = new Queue<PhoneId>(names.Select(IdOf));
            foreach ((string file, string text) in files)
            {
                Folder.Put(file, text);
            }

            (Game, Progress) = Started();
            Game.ComesToTheFront();
        }

        public PhoneFolder Folder { get; } = new();

        public ScriptedStore Store { get; } = new();

        public ModuleProgressServer Server { get; }

        /// <summary>How often the game said that its screen had changed by itself.</summary>
        public int Changes { get; private set; }

        /// <summary>The functions the phone has called at the server, in order.</summary>
        public List<string> Calls => Server.Line.Calls;

        public Navigator Game { get; private set; }

        public ProgressDesk Progress { get; private set; }

        public AppScreen.Home Home => Assert.IsType<AppScreen.Home>(Game.Screen);

        /// <summary>The number of the level the player plays on from.</summary>
        public int Next => Home.Next.TryGet(out LevelNumber next) ? next.Value : throw new XunitException("The player is past the last level.");

        /// <summary>The name with this digit.</summary>
        public static PhoneId IdOf(char digit) =>
            PhoneId.Parse(SampleCopies.Phone(digit)).TryGet(out PhoneId? id) ? id : throw new XunitException("The digit makes no phone's name.");

        /// <summary>The save's text of a player of the campaign who has won as many levels as the stars have digits, all in order.</summary>
        public static (string File, string Text) SaveOf(string stars, int gold) => ("save",
            "{\"firstGameOver\":true,\"format\":\"covered-lot-save\",\"formatVersion\":1,\"freeSpares\":2,\"gold\":" + SampleCopies.Number(gold)
            + ",\"next\":" + SampleCopies.Number(stars.Length) + ",\"pack\":\"campaign-jam\",\"packVersion\":1,"
            + "\"settings\":{\"music\":true,\"slideBy\":\"drag\",\"sound\":true,\"speed\":100},\"stars\":\"" + stars + "\"}");

        /// <summary>The player connects Google Play Games on the phone.</summary>
        public void Link() => Progress.Linked(new CampaignSaves(Folder.Save, FakeLevelTexts.Shipped()).Read().TryGet(out TestSave? save)
            ? save
            : throw new XunitException("The phone has no save to play on from."));

        /// <summary>The player wins their next level with three stars and goes home.</summary>
        public void WinTheNext()
        {
            Game.Play();
            LotPlays.WinAtPar(Assert.IsType<AppScreen.Playing>(Game.Screen).Session);
            Game.BackToList();
        }

        /// <summary>The player gets the skin for gold in the shop and goes home.</summary>
        public void GetSkin(LotSkin skin)
        {
            Game.ShowShop();
            Game.ChooseSkin(skin);
            Game.GetSkin();
            Game.LeaveShop();
            Game.LeaveShop();
        }

        /// <summary>The game was stopped, and starts again over what the phone has kept.</summary>
        public void StartAgain()
        {
            Folder.IsOnAgain();
            (Game, Progress) = Started();
            Game.ComesToTheFront();
        }

        private (Navigator Game, ProgressDesk Progress) Started()
        {
            FakeLevelTexts texts = FakeLevelTexts.Shipped();
            var saves = new CampaignSaves(Folder.Save, texts);
            var daily = new DailyDesk(Folder.Daily, new ModuleDailyServer(DateTimeOffset.UnixEpoch) { IsOffline = true }, _now, new ManualClock(0));
            var shop = new ShopDesk(Folder.Shop, Store, _now);
            var insight = new InsightDesk(Folder.Insight);
            var tags = new TagDesk(Folder.Tags);
            var progress = new ProgressDesk(Folder.Link, Server, new ProgressHere(saves, daily, shop, insight, tags), _now, _names.Dequeue);
            Desks desks = WithTheAccount(Desks.None.With(daily).With(shop).With(insight).With(tags).With(progress));
            var game = new Navigator(
                saves,
                pack => LevelCatalogue.Load(texts, pack),
                TestOwner,
                new ManualClock(0),
                new RecordingAttemptLog(),
                new RecordingOfferBook(),
                new LaterAnalyst(),
                desks)
            {
                ScreenUpdated = () => Changes++,
            };

            return (game, progress);
        }

        private Desks WithTheAccount(Desks desks)
        {
            var gate = new CallGate();
            if (!_accounts.TryGet(out PhoneAccounts? accounts))
            {
                return desks.With(new AccountDesk(_accountBooks, new ScriptedAccountServer(new List<string>()), gate));
            }

            var account = new AccountDesk(_accountBooks, accounts, gate);
            accounts.Game = (gate, account);
            Server.Line.Gate = Option.Some(gate);
            return desks.With(account).With(new ConnectDesk(accounts, accounts, account, gate));
        }
    }
}
