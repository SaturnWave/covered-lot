using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Languages;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Saves;
using CoveredLot.Core.Session;
using CoveredLot.Core.Tags;
using CoveredLot.Core.Testing;

namespace CoveredLot.Client
{
    /// <summary>
    /// The start of a release build, the version the store gives everyone (P15 item 9): the campaign from the phone's own save
    /// of it (<see cref="FileCampaignSave"/>), with no code to type and nothing asked, as this build sends nothing anywhere. An
    /// update over the closed test's release goes on from the save that one kept (<see cref="FileTestSaves"/>, Q235).
    /// <para>
    /// It has the levels, the cards that explain their tags (Q234) and the languages (Q117), which need nothing but the phone.
    /// The lives, Insight, the stats, the shop, the Daily Lot, its league, the duels and the ads are the development build's
    /// until the store, the ad network and the consent are in the game (P15 items 5 to 7). They open here together, as one
    /// speaks of another: the lives' card and the stats of the Daily Lot, which plays on the server.
    /// </para>
    /// </summary>
    internal static class StoreStart
    {
        /// <summary>The game's navigator over the save in the folder, on the player's home screen: at Level 1 for a new player, and where the closed test's player was for theirs.</summary>
        /// <param name="languages">The languages the game speaks, which every build has.</param>
        public static Navigator NavigatorIn(string folder, PlayDataKeeper playData, IFailAnalyst analyst, LanguageDesk languages)
        {
            var texts = new ResourcesLevelTexts();
            return new Navigator(
                new CampaignSaves(new FileCampaignSave(folder), texts, new FileTestSaves(folder).Read),
                pack => LevelCatalogue.Load(texts, pack),
                OwnerCode.Shipped,
                playData.Clock,
                playData,
                playData.Offers,
                analyst,
                Desks.None.With(new TagDesk(new FileTagBooks(folder))).With(languages),
                RewardedAds.None);
        }
    }
}
