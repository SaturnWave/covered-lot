namespace CoveredLot.Client
{
    /// <summary>
    /// What a pressed plate or a pressed piece of paper tells of its press, so that it sounds: the nearest one it stands in,
    /// which is the screens' host. An element that stands in none is pressed in silence.
    /// </summary>
    internal interface IHearsPresses
    {
        void Pressed();
    }
}
