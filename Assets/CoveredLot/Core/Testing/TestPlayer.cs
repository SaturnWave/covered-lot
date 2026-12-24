using System;
using CoveredLot.Core.Catalogue;

namespace CoveredLot.Core.Testing
{
    /// <summary>
    /// Who plays this install: a tester (P12), with the code they typed and the form it picks; the owner, with the pack the
    /// owner plays now; or, in the version the store gives everyone, a player of the campaign (P15 item 9). Closed.
    /// </summary>
    public abstract class TestPlayer : IEquatable<TestPlayer>
    {
        private TestPlayer()
        {
        }

        /// <summary>The pack whose levels this player plays.</summary>
        public abstract ShippedPack Pack { get; }

        public abstract bool Equals(TestPlayer? other);

        public override bool Equals(object? obj) => Equals(obj as TestPlayer);

        public override int GetHashCode() => (int)Pack;

        /// <summary>A tester, whose code picks the form.</summary>
        public sealed class Tester : TestPlayer
        {
            public Tester(TesterCode code) => Code = code;

            public TesterCode Code { get; }

            public TestForm Form => Code.Form;

            public override ShippedPack Pack => ShippedPacks.Of(Form);

            public override bool Equals(TestPlayer? other) => other is Tester tester && tester.Code.Equals(Code);
        }

        /// <summary>The owner, who plays any pack the game ships.</summary>
        public sealed class Owner : TestPlayer
        {
            public Owner(ShippedPack pack) => Pack = pack;

            /// <summary>The owner on a form of the greybox test.</summary>
            public Owner(TestForm form)
                : this(ShippedPacks.Of(form))
            {
            }

            public override ShippedPack Pack { get; }

            public override bool Equals(TestPlayer? other) => other is Owner owner && owner.Pack == Pack;
        }

        /// <summary>A player of the version the store gives everyone: they play the campaign in order, and have no code.</summary>
        public sealed class StorePlayer : TestPlayer
        {
            public override ShippedPack Pack => ShippedPack.Campaign;

            public override bool Equals(TestPlayer? other) => other is StorePlayer;
        }
    }
}
