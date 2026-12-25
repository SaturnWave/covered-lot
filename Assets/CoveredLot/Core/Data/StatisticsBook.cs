using System;
using System.Linq;
using PuzzleCore;
using SharedClient.Analytics;

namespace CoveredLot.Core.Data
{
    /// <summary>
    /// What the phone notes of the play data it sends to Unity's statistics (Q112): whose it is, by the id made for them as
    /// they chose to share, and how many events of each game session have arrived, so that each goes once. The player is noted
    /// before the first event leaves, and until all of theirs is deleted: while the book names nobody, the statistics hold
    /// nothing from this phone. Immutable.
    /// </summary>
    public sealed class StatisticsBook
    {
        /// <summary>The most game sessions noted, of which the oldest leave first. All of one has arrived before the next one's events go.</summary>
        public const int MostSessions = 16;

        public StatisticsBook(Option<TesterId> player, ReadOnlyArray<SentEvents> sent)
        {
            if (sent.Count > MostSessions || (sent.Count > 0 && !player.HasValue))
            {
                throw new ArgumentException("The events that have arrived are of a player's last sessions.", nameof(sent));
            }

            Player = player;
            Sent = sent;
        }

        /// <summary>The book that names nobody.</summary>
        public static StatisticsBook Empty { get; } = new StatisticsBook(Option.None<TesterId>(), ReadOnlyArray.Empty<SentEvents>());

        /// <summary>The player whose play data goes there, or went and is not all deleted.</summary>
        public Option<TesterId> Player { get; }

        /// <summary>What has arrived of each session, the latest to have sent anything last.</summary>
        public ReadOnlyArray<SentEvents> Sent { get; }

        /// <summary>The book of a player whose first event is about to leave.</summary>
        public static StatisticsBook Of(TesterId player) => new StatisticsBook(Option.Some(player), ReadOnlyArray.Empty<SentEvents>());

        /// <summary>How many events of the batch have arrived.</summary>
        public int CountOf(string batch) => Sent.Where(sent => sent.Batch == batch).Select(sent => sent.Count).FirstOrDefault();

        /// <summary>The book once this much of one of the player's sessions has arrived.</summary>
        public StatisticsBook With(SentEvents arrived)
        {
            SentEvents[] all = Sent.Where(sent => sent.Batch != arrived.Batch).Append(arrived).ToArray();
            return new StatisticsBook(Player, ReadOnlyArray.CopyOf(all.Skip(all.Length - MostSessions).ToArray()));
        }
    }
}
