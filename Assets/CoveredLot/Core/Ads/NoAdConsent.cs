namespace CoveredLot.Core.Ads
{
    /// <summary>The consent of ads that ask nothing of a player, as the test ads.</summary>
    public sealed class NoAdConsent : IAdConsent
    {
        public bool FormIsDue => false;

        public bool HasOptions => false;

        public void Begin()
        {
        }

        public void ShowForm()
        {
        }

        public void ShowOptions()
        {
        }
    }
}
