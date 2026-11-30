using System;
using CoveredLot.Core.Catalogue;

namespace CoveredLot.Core.Testing
{
    /// <summary>
    /// Who plays this install (P12): a tester, with the code they typed and the form it picks, or the owner, with the form
    /// the owner plays now. Closed.
    /// </summary>
    public abstract class TestPlayer : IEquatable<TestPlayer>
    {
        private TestPlayer()
        {
        }

        /// <summary>The form this player plays.</summary>
        public abstract TestForm Form { get; }

        public abstract bool Equals(TestPlayer? other);

        public override bool Equals(object? obj) => Equals(obj as TestPlayer);

        public override int GetHashCode() => (int)Form;

        /// <summary>A tester, whose code picks the form.</summary>
        public sealed class Tester : TestPlayer
        {
            public Tester(TesterCode code) => Code = code;

            public TesterCode Code { get; }

            public override TestForm Form => Code.Form;

            public override bool Equals(TestPlayer? other) => other is Tester tester && tester.Code.Equals(Code);
        }

        /// <summary>The owner, who plays either form.</summary>
        public sealed class Owner : TestPlayer
        {
            public Owner(TestForm form) => Form = form;

            public override TestForm Form { get; }

            public override bool Equals(TestPlayer? other) => other is Owner owner && owner.Form == Form;
        }
    }
}
