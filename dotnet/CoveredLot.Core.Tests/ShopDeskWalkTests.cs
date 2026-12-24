using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Core.Shop;
using CoveredLot.Core.Tests.Support;
using PuzzleCore;
using PuzzleCore.Randomness;
using SharedClient;
using Xunit;

namespace CoveredLot.Core.Tests
{
    /// <summary>
    /// Whatever happens between a player, their phone and a store that behaves as Google Play does (MemoryGoogle), the phone
    /// ends up with what the store has: walks of random steps, in which the player buys, pays now, later or never, gets money
    /// back, loses the connection, closes the game at any moment and comes back, while the store's answers overtake each other
    /// and the phone stops with a payment half handed out. Every payment brings its gold, once more only for each such stop;
    /// none is left unsettled; what lasts is on the phone while it is at the store; and what the player has spent is what they
    /// paid for and still have. Half of the walks ask the store itself, and half go through the game's own way to Google Play
    /// (GooglePlayStore), whose window now and then closes without a word.
    /// </summary>
    public sealed class ShopDeskWalkTests
    {
        private const int Steps = 80;
        private const long Hour = 60 * 60;

        private static readonly IReadOnlyList<Walk> Walks = Enumerable.Range(0, 800).Select(Walk.Gone).ToList();

        [Fact]
        public void However_a_player_and_their_phone_go_about_it_the_phone_ends_up_with_what_the_store_has()
        {
            Assert.Empty(Walks.SelectMany(walk => walk.Faults()));
        }

        /// <summary>Walks without these would show little.</summary>
        [Fact]
        public void The_walks_have_every_product_paid_for_both_that_last_refunded_late_payments_and_phones_that_stop_at_one()
        {
            Assert.Equal(StoreProducts.All, Walks.SelectMany(walk => walk.Store.PaidFor).Distinct().Order());
            Assert.Equal(StoreProducts.Lasting, Walks.SelectMany(walk => walk.Refunded).Distinct().Order());
            Assert.InRange(Walks.Count(walk => walk.HasPaidLate), 150, Walks.Count);
            Assert.InRange(Walks.Count(walk => walk.GoldOfHalfHandedOut > 0), 150, Walks.Count);
            Assert.InRange(Walks.Count(walk => walk.HasSilentWindow), 100, Walks.Count);
        }

        /// <summary>One walk, whose steps follow from its number alone.</summary>
        private sealed class Walk
        {
            private readonly int _number;
            private readonly Pcg32 _random;
            private readonly MemoryShopBooks _books = new();

            private ShopDesk _desk;
            private long _now = 1_798_027_200;
            private long _gold;

            private Walk(int number)
            {
                _number = number;
                _random = Pcg32.Seeded((ulong)number, 0);
                Store = number % 2 == 0 ? new MemoryPlayStore() : new MemoryGooglePlay();
                _desk = Started();
            }

            public MemoryGoogle Store { get; }

            public HashSet<StoreProduct> Refunded { get; } = new();

            public bool HasPaidLate { get; private set; }

            /// <summary>Whether the player has been at a window of Google's that did not say how it closed.</summary>
            public bool HasSilentWindow { get; private set; }

            /// <summary>What the player got of payments the phone stopped at before it had noted them, and handed out once more.</summary>
            public long GoldOfHalfHandedOut { get; private set; }

            public static Walk Gone(int number)
            {
                var walk = new Walk(number);
                for (int step = 0; step < Steps; step++)
                {
                    walk.TakeAStep();
                    walk._now += walk.Draw(12) * Hour;
                }

                walk.ComeToRest();
                return walk;
            }

            public IEnumerable<string> Faults()
            {
                string walk = "walk " + _number + ": ";
                long goldPaidFor = Store.PaidFor.Sum(product => (long)ShopGold.In(product).Value);
                if (_gold != goldPaidFor + GoldOfHalfHandedOut)
                {
                    yield return walk + _gold + " gold came of " + goldPaidFor + " paid for, " + GoldOfHalfHandedOut + " of it twice";
                }

                if (Store.HasUnsettled)
                {
                    yield return walk + "the store has not heard of a payment that was handed out";
                }

                if (!_desk.BoughtForGood.SequenceEqual(Store.Lasting))
                {
                    yield return walk + "the phone has " + string.Join(", ", _desk.BoughtForGood) + " and the store " + string.Join(", ", Store.Lasting);
                }

                long cents = Store.PaidFor.Where(product => !StoreProducts.Lasting.Contains(product)).Concat(Store.Lasting).Sum(product => BasePrice.Of(product).MinorUnits);
                if (_desk.Spending.Sum.MinorUnits != cents)
                {
                    yield return walk + _desk.Spending.Sum.MinorUnits + " cents were spent instead of " + cents;
                }
            }

            private void TakeAStep()
            {
                switch (Draw(11))
                {
                    case 0 or 1 or 2:
                        BuySomething();
                        break;
                    case 3 or 4 or 5:
                        LetAnAnswerCome();
                        break;
                    case 6:
                        _desk.LookAtTheStore();
                        break;
                    case 7:
                        RestoreThePurchases();
                        break;
                    case 8:
                        PayLateOrGetMoneyBack();
                        break;
                    case 9:
                        Store.IsReachable = !Store.IsReachable;
                        break;
                    default:
                        CloseTheGameAndComeBack();
                        break;
                }
            }

            private void BuySomething()
            {
                if (!_desk.IsAtTheStore)
                {
                    Store.Pays = (MemoryGoogle.Payment)Draw(3);
                    if (Store is MemoryGooglePlay google)
                    {
                        google.KeepsTheWindowToItself = Draw(5) == 0;
                        HasSilentWindow |= google.KeepsTheWindowToItself;
                    }

                    _desk.Buy(StoreProducts.All[Draw(StoreProducts.All.Count)], _ => { });
                }
            }

            private void RestoreThePurchases()
            {
                if (!_desk.IsAtTheStore)
                {
                    _desk.Restore(_ => { });
                }
            }

            /// <summary>One of the store's answers comes, whichever was asked for first. One time in four the phone stops as it notes down what the answer brought.</summary>
            private void LetAnAnswerCome()
            {
                if (Store.AnswersOnTheirWay == 0)
                {
                    return;
                }

                long gold = _gold;
                bool stops = Draw(4) == 0;
                _books.Writing = () => _ = stops ? throw new PhoneStoppedException() : true;
                try
                {
                    Store.LetAnswerCome(Draw(Store.AnswersOnTheirWay));
                }
                catch (PhoneStoppedException)
                {
                    GoldOfHalfHandedOut += _gold - gold;
                    CloseTheGameAndComeBack();
                }
            }

            private void PayLateOrGetMoneyBack()
            {
                if (Draw(2) == 0)
                {
                    HasPaidLate |= Store.PayWhatIsOpen();
                    return;
                }

                StoreProduct product = StoreProducts.Lasting[Draw(StoreProducts.Lasting.Count)];
                if (Store.Refund(product))
                {
                    Refunded.Add(product);
                }
            }

            private void CloseTheGameAndComeBack()
            {
                _books.Writing = () => { };
                Store.PhoneStops();
                _desk = Started();
                _desk.LookAtTheStore();
            }

            /// <summary>The player comes to the game with a connection, and again after the days a refund takes to show.</summary>
            private void ComeToRest()
            {
                Store.IsReachable = true;
                for (int visit = 0; visit < 3; visit++)
                {
                    CloseTheGameAndComeBack();
                    while (Store.AnswersOnTheirWay > 0)
                    {
                        Store.LetAnswerCome();
                    }

                    _now += 72 * Hour;
                }
            }

            private int Draw(int below) => _random.NextIndex(below);

            private ShopDesk Started() => new(_books, Store.ForAStartedGame(), () => new UtcInstant(_now)) { GoldBought = gold => _gold += gold.Value };

            private sealed class PhoneStoppedException : Exception
            {
            }
        }
    }
}
