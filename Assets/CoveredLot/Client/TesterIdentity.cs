namespace CoveredLot.Client
{
    /// <summary>
    /// Whether the screens show who tests: the tester's tag over the settings (Q170), or nothing of a tester code, as in
    /// the release build of Play's closed test, whose players Play invites and who never see a code (Q200). Closed.
    /// </summary>
    public enum TesterIdentity
    {
        Shown,
        Hidden,
    }
}
