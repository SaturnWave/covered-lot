namespace CoveredLotCloud
{
    /// <summary>
    /// Why a replay refused a counted attempt (<see cref="AttemptJudgement"/>): the Daily Lot and the duels each answer it with
    /// their own refusal of the same name. Closed set.
    /// </summary>
    public enum AttemptFault
    {
        /// <summary>The replay takes an action that the attempt refuses.</summary>
        InvalidReplay,

        /// <summary>The replay ends with the attempt still in play.</summary>
        NotFinished,
    }
}
