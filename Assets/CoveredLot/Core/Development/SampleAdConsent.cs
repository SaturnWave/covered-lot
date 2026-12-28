using CoveredLot.Core.Ads;

namespace CoveredLot.Core.Development
{
    /// <summary>An ad network whose form is due, and which has options, whenever it is told so, for the captures run and the tests. It counts what the game asks of it.</summary>
    public sealed class SampleAdConsent : IAdConsent
    {
        public bool FormIsDue { get; set; }

        public bool HasOptions { get; set; }

        public bool HasBegun { get; private set; }

        public int FormsShown { get; private set; }

        public int OptionsShown { get; private set; }

        public void Begin() => HasBegun = true;

        public void ShowForm() => FormsShown++;

        public void ShowOptions() => OptionsShown++;
    }
}
