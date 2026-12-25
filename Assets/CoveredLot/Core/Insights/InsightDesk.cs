using System;
using CoveredLot.Core.Progress;
using PuzzleCore;
using PuzzleCore.Records;

namespace CoveredLot.Core.Insights
{
    /// <summary>
    /// The player's Insight on the phone (Q105, Q124, Q28, Q42): the charges they earn and spend, and the cover each level's
    /// Insight has lifted. The navigator says when they are taught it, and tells what they win and what they lift.
    /// <list type="bullet">
    /// <item><description>Charges are earned only: by the teaching, by covered levels won and by Daily Lots solved, never by
    /// gold, money or an ad. One earned before the teaching or beside three is lost.</description></item>
    /// <item><description>A charge is spent and its cover kept in one write (<see cref="InsightBook"/>), so a game closed right
    /// after neither gives the charge back nor lets the level be peeked at twice.</description></item>
    /// <item><description>A cover stays open on the board it was lifted on. When an update gives the level another board (Q120),
    /// its covers are all down again, and its Insight is there again for another charge.</description></item>
    /// </list>
    /// </summary>
    public sealed class InsightDesk
    {
        private readonly IInsightBooks _books;

        private InsightBook _book;

        /// <param name="books">Where the book is kept.</param>
        public InsightDesk(IInsightBooks books)
        {
            _books = books;
            _book = books.Read().TryGet(out InsightBook? kept) ? kept : InsightBook.Empty;
        }

        /// <summary>The charges the player holds; None before they are taught Insight.</summary>
        public Option<int> Charges => _book.Stock.TryGet(out InsightStock? stock) ? Option.Some(stock.Charges) : Option.None<int>();

        /// <summary>Whether a fail on a covered level has made the teaching due, in this game or before the player last closed it.</summary>
        public bool IsTeachingDue => _book.IsTeachingDue;

        /// <summary>The player has failed on a covered level: with that they are to be taught Insight. Once they have been, it changes nothing.</summary>
        public void FailedUnderCovers()
        {
            if (!_book.Stock.HasValue && !_book.IsTeachingDue)
            {
                Keep(_book.WithTeachingDue());
            }
        }

        /// <summary>The player has been taught Insight: its first charges are theirs. Told again, it changes nothing.</summary>
        public void Taught()
        {
            if (!_book.Stock.HasValue)
            {
                Keep(_book.WithStock(InsightStock.WhenTaught));
            }
        }

        /// <summary>The cover that the level's Insight has lifted on this board; None while it is unused there.</summary>
        public Option<LiftedCover> CoverOn(LevelRef level) =>
            _book.CoverOn(level.Level).TryGet(out LiftedCover? cover) && cover.Board == level.Fingerprint
                ? Option.Some(cover)
                : Option.None<LiftedCover>();

        /// <summary>Whether Insight lifted a cover on the level, on any board it has had, before the player had won it without, here or on another phone of theirs.</summary>
        public bool HelpedOn(LevelId level) => _book.HelpedOn(level);

        /// <summary>Whether Insight may lift a cover on the level: it has lifted none on this board, and the player holds a charge.</summary>
        public bool MayLiftOn(LevelRef level) => Charges.Or(0) > 0 && !CoverOn(level).HasValue;

        /// <summary>
        /// The level's Insight has lifted the cover of the vehicle: a charge is spent, and the level keeps the cover open. It
        /// may (<see cref="MayLiftOn"/>). <paramref name="afterAWin"/> says whether the player had won the level before; a level
        /// that Insight helped with on an earlier board stays one it helped with (<see cref="HelpedOn"/>).
        /// </summary>
        public void Lifted(LevelRef level, PieceId vehicle, bool afterAWin)
        {
            if (!MayLiftOn(level) || !_book.Stock.TryGet(out InsightStock? stock))
            {
                throw new InvalidOperationException("Insight lifts one cover a level, for a charge the player holds.");
            }

            var cover = new LiftedCover(level.Level, level.Fingerprint, vehicle, afterAWin && !HelpedOn(level.Level));
            Keep(_book.WithStock(stock.WithOneSpent()).WithCover(cover));
        }

        /// <summary>The player has won a covered level they had not won before: every third one earns a charge. Returns whether this one has.</summary>
        public bool CoveredLevelWon()
        {
            if (!_book.Stock.TryGet(out InsightStock? stock))
            {
                return false;
            }

            InsightStock after = stock.WithACoveredWin();
            Keep(_book.WithStock(after));

            return after.Charges > stock.Charges;
        }

        /// <summary>The player has solved a day's Daily Lot: a charge more, unless they hold every one.</summary>
        public void DailySolved()
        {
            if (_book.Stock.TryGet(out InsightStock? stock) && stock.Charges < InsightStock.Most)
            {
                Keep(_book.WithStock(stock.WithOneMore()));
            }
        }

        /// <summary>
        /// What the player's phones have come to together: how each of the levels was won, and whether they have been taught
        /// Insight on one of them. Then they are not taught it again, and its first charges are theirs here too.
        /// </summary>
        internal void TakeIn(LevelsReached levels, bool isTaught)
        {
            InsightBook book = _book.WithTold(levels);
            if (isTaught && !book.Stock.HasValue)
            {
                book = book.WithStock(InsightStock.WhenTaught);
            }

            if (!ReferenceEquals(book, _book))
            {
                Keep(book);
            }
        }

        private void Keep(InsightBook book)
        {
            _book = book;
            _books.Write(book);
        }
    }
}
