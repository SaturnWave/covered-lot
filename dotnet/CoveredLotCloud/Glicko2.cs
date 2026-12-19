using System;
using System.Collections.Generic;
using CoveredLot.Core.Online;

namespace CoveredLotCloud
{
    /// <summary>
    /// The Glicko-2 rating system, step by step as Mark Glickman's "Example of the Glicko-2 system" sets it out
    /// (http://www.glicko.net/glicko/glicko2.pdf, revised 22 March 2022); the system is in the public domain. A rating
    /// period's games change a player's rating: the value moves by how far the scores beat what the ratings expected, the
    /// deviation shrinks with what the games tell and grows with the time the period spans, and the volatility follows how
    /// surprising the results were. A duel is a period of its own (<see cref="DuelRatings"/>); <see cref="Rate"/> takes any
    /// number of games, so that the paper's worked example checks it.
    /// </summary>
    public sealed class Glicko2
    {
        /// <summary>Step 2: a rating's points per unit of Glicko-2's own scale.</summary>
        private const double Scale = 173.7178;

        /// <summary>Step 2: the rating value at the centre of Glicko-2's own scale.</summary>
        private const double Centre = 1500;

        /// <summary>Step 5.1: the tolerance ε at which the volatility's search stops.</summary>
        private const double Convergence = 0.000001;

        /// <summary>
        /// The most steps step 5 takes before it gives up. The paper saw at most 19 in 10,000 simulated periods; running out
        /// means the inputs are no rating's, and the change is refused rather than guessed.
        /// </summary>
        private const int MostSteps = 100;

        /// <param name="tau">τ, which limits how far the volatility moves in one period: the paper finds 0.3 to 1.2 reasonable.</param>
        public Glicko2(double tau)
        {
            if (!(double.IsFinite(tau) && tau > 0))
            {
                throw new ArgumentOutOfRangeException(nameof(tau), tau, "τ is a finite number above zero.");
            }

            Tau = tau;
        }

        public double Tau { get; }

        /// <summary>
        /// The player's rating after a rating period with these games, a period that spans <paramref name="periods"/> rating
        /// periods of time: 1 in the paper, and any number from 0 up when a period's length is the time since the player's last
        /// change (<see cref="DuelRatings"/>). With no games, only the deviation changes (<see cref="Aged"/>).
        /// </summary>
        public DuelRating Rate(DuelRating player, IReadOnlyList<Glicko2Game> games, double periods)
        {
            RequireRating(player);
            RequirePeriods(periods);
            if (games.Count == 0)
            {
                return player with { Deviation = Aged(player, periods) };
            }

            // Step 2: the player's rating on Glicko-2's own scale.
            double mu = ToScale(player.Value);
            double phi = ToScale(player.Deviation);

            // Steps 3 and 4: v, the variance of the player's rating as the games alone tell it, and the sum, weighted by how
            // sure each opponent's rating is, of how far each score beat its expected score; Δ is v times that sum.
            double information = 0;
            double surprise = 0;
            foreach (Glicko2Game game in games)
            {
                RequireDeviation(game);
                double weight = Weight(ToScale(game.OpponentDeviation));
                double expected = Expected(mu, ToScale(game.OpponentValue), weight);
                information += weight * weight * expected * (1 - expected);
                surprise += weight * (ScoreOf(game.Outcome) - expected);
            }

            if (!(information > 0 && double.IsFinite(information)))
            {
                throw new InvalidOperationException("The games tell nothing of the player's rating: an expected score is 0 or 1.");
            }

            double v = 1 / information;
            double delta = v * surprise;

            // Step 5: the new volatility.
            double sigma = NewVolatility(phi, player.Volatility.Value, v, delta);

            // Step 6: the deviation grows with the new volatility over the period's time.
            double phiStar = Math.Sqrt(phi * phi + periods * sigma * sigma);

            // Step 7: what the games tell narrows it, and the value moves.
            double newPhi = 1 / Math.Sqrt(1 / (phiStar * phiStar) + 1 / v);
            double newMu = mu + newPhi * newPhi * surprise;

            // Step 8: back to the rating's scale.
            return new DuelRating(
                new RatingValue(Scale * newMu + Centre), new RatingDeviation(Scale * newPhi), new RatingVolatility(sigma));
        }

        /// <summary>
        /// The player's deviation after a rating period without games, one that spans this many rating periods of time: the
        /// value and the volatility stay, and the deviation grows as √(φ² + periods·σ²), the paper's rule for a player who does
        /// not compete, over any length of time.
        /// </summary>
        public static RatingDeviation Aged(DuelRating player, double periods)
        {
            RequireRating(player);
            RequirePeriods(periods);
            double phi = ToScale(player.Deviation);
            double sigma = player.Volatility.Value;
            return new RatingDeviation(Scale * Math.Sqrt(phi * phi + periods * sigma * sigma));
        }

        /// <summary>
        /// Step 5: the new volatility σ′, from the root x = ln σ′² of the paper's function f, which the Illinois algorithm
        /// finds. Named as in the paper: a is ln σ², and A and B bracket the root, B the newest point. Each step moves B to C,
        /// where the line through A and B crosses zero; A takes B's place when f(C) and f(B) differ in sign or f(C) is zero,
        /// and otherwise keeps its place with f(A) halved.
        /// </summary>
        private double NewVolatility(double phi, double sigma, double v, double delta)
        {
            double a = Math.Log(sigma * sigma);

            double F(double x)
            {
                double ex = Math.Exp(x);
                double spread = phi * phi + v + ex;
                return ex * (delta * delta - phi * phi - v - ex) / (2 * spread * spread) - (x - a) / (Tau * Tau);
            }

            double pointA = a;
            double pointB;
            if (delta * delta > phi * phi + v)
            {
                pointB = Math.Log(delta * delta - phi * phi - v);
            }
            else
            {
                int k = 1;
                while (F(a - k * Tau) < 0)
                {
                    k++;
                    RequireStep(k);
                }

                pointB = a - k * Tau;
            }

            double fA = F(pointA);
            double fB = F(pointB);
            int steps = 0;
            while (Math.Abs(pointB - pointA) > Convergence)
            {
                steps++;
                RequireStep(steps);
                double pointC = pointA + (pointA - pointB) * fA / (fB - fA);
                double fC = F(pointC);
                if (fC * fB <= 0)
                {
                    pointA = pointB;
                    fA = fB;
                }
                else
                {
                    fA /= 2;
                }

                pointB = pointC;
                fB = fC;
            }

            return Math.Exp(pointA / 2);
        }

        /// <summary>The paper's g(φ): how much a game counts, less the less sure the opponent's rating is.</summary>
        private static double Weight(double opponentPhi) => 1 / Math.Sqrt(1 + 3 * opponentPhi * opponentPhi / (Math.PI * Math.PI));

        /// <summary>The paper's E: the player's expected score against the opponent.</summary>
        private static double Expected(double mu, double opponentMu, double weight) => 1 / (1 + Math.Exp(-weight * (mu - opponentMu)));

        /// <summary>A game's score: 1 for a win, a half for a draw and 0 for a loss.</summary>
        private static double ScoreOf(DuelOutcome outcome) => outcome switch
        {
            DuelOutcome.Won => 1,
            DuelOutcome.Drawn => 0.5,
            DuelOutcome.Lost => 0,
            _ => throw new ArgumentOutOfRangeException(nameof(outcome), outcome, "Not an outcome of a game."),
        };

        private static double ToScale(RatingValue value) => (value.Points - Centre) / Scale;

        private static double ToScale(RatingDeviation deviation) => deviation.Points / Scale;

        private static void RequireRating(DuelRating player)
        {
            if (!(player.Deviation.Points > 0 && player.Volatility.Value > 0))
            {
                throw new ArgumentException("No rating: it has no deviation or no volatility, as default(DuelRating) has neither.", nameof(player));
            }
        }

        private static void RequireDeviation(Glicko2Game game)
        {
            if (!(game.OpponentDeviation.Points > 0))
            {
                throw new ArgumentException("A game's opponent has no deviation, as default(RatingDeviation) has none.", nameof(game));
            }
        }

        private static void RequirePeriods(double periods)
        {
            if (!(double.IsFinite(periods) && periods >= 0))
            {
                throw new ArgumentOutOfRangeException(nameof(periods), periods, "A period spans a finite number of rating periods, from 0 up.");
            }
        }

        private static void RequireStep(int steps)
        {
            if (steps > MostSteps)
            {
                throw new InvalidOperationException("Glicko-2's volatility search ran out of steps: the inputs are no rating's.");
            }
        }
    }
}
