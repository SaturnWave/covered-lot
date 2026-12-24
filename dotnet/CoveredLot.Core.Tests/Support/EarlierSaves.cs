namespace CoveredLot.Core.Tests.Support
{
    /// <summary>Saves of the campaign as earlier builds of the game wrote them, which every later build goes on from (P15 item 9). They never change.</summary>
    internal static class EarlierSaves
    {
        /// <summary>Levels 1 to 12 won on version 1 of the campaign, and Level 13 next, by the first build that shipped it.</summary>
        public const string OnVersionOne =
            "{\"firstGameOver\":true,\"format\":\"covered-lot-save\",\"formatVersion\":1,\"freeSpares\":2,\"gold\":415,\"next\":12,\"pack\":\"campaign-jam\",\"packVersion\":1," +
            "\"settings\":{\"motion\":\"reduced\",\"music\":true,\"slideBy\":\"tap\",\"sound\":false,\"speed\":50},\"stars\":\"321313212313\"}";
    }
}
