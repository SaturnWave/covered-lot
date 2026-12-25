using System;
using PuzzleCore;
using SharedClient;
using SharedClient.Analytics;

namespace CoveredLot.Core.Data
{
    /// <summary>
    /// Unity's statistics as the place that the play data of a player who shares it goes to (Q112). Of a game session's batch
    /// it sends the events that have not arrived yet, in their order and a few hundred at a time, and calls the write done once
    /// all of them have arrived; an attempt's record never goes there. What has arrived the phone notes
    /// (<see cref="StatisticsBook"/>). Events that the statistics can't read count as arrived: they never could, and would hold
    /// back all that come after them. A phone sends one player's play data at a time: while the statistics hold somebody
    /// else's (<see cref="HoldsAnyoneBut"/>), it takes no write before that is deleted.
    /// </summary>
    public sealed class StatisticsSink : IAnalyticsSink
    {
        /// <summary>The most events of one request: at some hundred bytes each, far below the 5 MB that Unity takes.</summary>
        public const int MostEventsAtOnce = 500;

        private readonly IStatisticsServer _server;
        private readonly IStatisticsBooks _books;
        private readonly string _build;
        private readonly Func<UtcInstant> _now;
        private StatisticsBook _book;

        /// <param name="server">The statistics themselves.</param>
        /// <param name="books">Where the phone keeps what it noted.</param>
        /// <param name="build">The build that asks for a deletion.</param>
        /// <param name="now">Reads the phone's clock.</param>
        public StatisticsSink(IStatisticsServer server, IStatisticsBooks books, string build, Func<UtcInstant> now)
        {
            _server = server;
            _books = books;
            _build = build;
            _now = now;
            _book = books.Read().Or(StatisticsBook.Empty);
        }

        /// <summary>
        /// Whether the statistics hold, or may hold, play data of somebody other than the player who shares it now, None when
        /// nobody does: it is still to be deleted then.
        /// </summary>
        public bool HoldsAnyoneBut(Option<TesterId> sharing) => _book.Player.HasValue && _book.Player != sharing;

        /// <summary>Sends the events of the write's batch that have not arrived yet.</summary>
        public void Write(PendingWrite write, Action<SinkResult> reported)
        {
            StatisticsBatch batch = StatisticsBatch.Of(write);
            if (HoldsAnyoneBut(Option.Some(batch.Player)))
            {
                reported(SinkResult.Refused);
                return;
            }

            if (!_book.Player.HasValue)
            {
                Note(StatisticsBook.Of(batch.Player));
            }

            SendFrom(batch, _book.CountOf(batch.Key), reported);
        }

        /// <summary>
        /// Asks the statistics to delete all they hold of the player the phone noted, and forgets them once they took that in.
        /// Without one there is nothing to delete.
        /// </summary>
        public void DeleteEverything(Action<SinkResult> reported)
        {
            if (!_book.Player.TryGet(out TesterId player))
            {
                reported(SinkResult.Done);
                return;
            }

            _server.Post(UnityEvents.Forget(player, _build, _now()), answer =>
            {
                if (answer == StatisticsAnswer.Taken)
                {
                    Note(StatisticsBook.Empty);
                    reported(SinkResult.Done);
                }
                else
                {
                    reported(answer == StatisticsAnswer.NoAnswer ? SinkResult.Unreachable : SinkResult.Refused);
                }
            });
        }

        /// <summary>Sends the batch's events from this place on, one request after the other.</summary>
        private void SendFrom(StatisticsBatch batch, int from, Action<SinkResult> reported)
        {
            int to = Math.Min(batch.Events.Count, from + MostEventsAtOnce);
            if (from >= to)
            {
                reported(SinkResult.Done);
                return;
            }

            _server.Post(UnityEvents.Of(batch, from, to, isPlayersFirst: _book.Sent.Count == 0), answer =>
            {
                switch (answer)
                {
                    case StatisticsAnswer.Taken:
                    case StatisticsAnswer.NotUnderstood:
                        Note(_book.With(new SentEvents(batch.Key, to)));
                        SendFrom(batch, to, reported);
                        break;
                    case StatisticsAnswer.Refused:
                        reported(SinkResult.Refused);
                        break;
                    case StatisticsAnswer.NoAnswer:
                        reported(SinkResult.Unreachable);
                        break;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(answer), answer, "Unknown answer: the set is closed.");
                }
            });
        }

        private void Note(StatisticsBook book)
        {
            _book = book;
            _books.Write(book);
        }
    }
}
