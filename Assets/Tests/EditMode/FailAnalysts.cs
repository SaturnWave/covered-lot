using System;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Session;
using NUnit.Framework;
using PuzzleCore;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>An analyst that hands back the same facts at once, for every fail.</summary>
    internal sealed class FixedAnalyst : IFailAnalyst
    {
        private readonly OfferFacts _facts;

        public FixedAnalyst(OfferFacts facts) => _facts = facts;

        public void Analyse(FailedAttempt failed, Action<Option<OfferFacts>> done) => done(Option.Some(_facts));
    }

    /// <summary>An analyst that holds the fail until the test hands its facts back, or breaks it, as the game's worker does on a slow phone.</summary>
    internal sealed class LaterAnalyst : IFailAnalyst
    {
        private Action<Option<OfferFacts>>? _done;

        public void Analyse(FailedAttempt failed, Action<Option<OfferFacts>> done) => _done = done;

        public void Finish(OfferFacts facts) => Done(Option.Some(facts));

        /// <summary>The analysis broke: no facts come back.</summary>
        public void Break() => Done(Option.None<OfferFacts>());

        private void Done(Option<OfferFacts> facts) => (_done ?? throw new AssertionException("No fail was analysed."))(facts);
    }
}
