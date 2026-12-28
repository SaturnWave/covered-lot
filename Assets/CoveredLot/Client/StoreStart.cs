using CoveredLot.Core.Ads;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Languages;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Saves;
using CoveredLot.Core.Session;
using CoveredLot.Core.Tags;
using CoveredLot.Core.Testing;
using PuzzleCore;

namespace CoveredLot.Client
{
    /// <summary>
    /// The start of the game as the store's players have it (P15 item 9): the campaign from the phone's own save
    /// of it (<see cref="FileCampaignSave"/>), with no code to type and nothing asked, as this build sends nothing anywhere. An
    /// update over the closed test's release goes on from the save that one kept (<see cref="FileTestSaves"/>, Q235).
    /// <para>
    /// A release build has the levels, the cards that explain their tags (Q234) and the languages (Q117), which need nothing but
    /// the phone. The lives, Insight, the stats, the shop, the Daily Lot, its league, the duels and the ads are the trial build's
    /// (U32) and the development build's until the store, the ad network and the consent are in the game (P15 items 5 to 7).
    /// They open there together, as one speaks of another: the lives' card and the stats of the Daily Lot, which plays on the
    /// server.
    /// </para>
    /// </summary>
    internal static class StoreStart
    {
        /// <summary>A release build's navigator over the save in the folder, on the player's home screen: at Level 1 for a new player, and where the closed test's player was for theirs.</summary>
        /// <param name="languages">The languages the game speaks, which every build has.</param>
        public static Navigator NavigatorIn(string folder, PlayDataKeeper playData, IFailAnalyst analyst, LanguageDesk languages) =>
            NavigatorOver(SavesIn(folder), playData, analyst, Desks.None.With(new TagDesk(new FileTagBooks(folder))).With(languages), Option.None<IRewardedAds>());

        /// <summary>The campaign's saves in the folder. The desk that keeps up the copy of the player's progress works over the same ones as the navigator.</summary>
        public static CampaignSaves SavesIn(string folder) =>
            new(new FileCampaignSave(folder), new ResourcesLevelTexts(), new FileTestSaves(folder).Read);

        /// <summary>The navigator over these saves, with the desks of a build that has more to open.</summary>
        /// <param name="rewardedAds">The ads that a player may choose to watch; None for a build without them.</param>
        public static Navigator NavigatorOver(CampaignSaves saves, PlayDataKeeper playData, IFailAnalyst analyst, Desks desks, Option<IRewardedAds> rewardedAds)
        {
            var texts = new ResourcesLevelTexts();
            return new Navigator(
                saves,
                pack => LevelCatalogue.Load(texts, pack),
                OwnerCode.Shipped,
                playData.Clock,
                playData,
                playData.Offers,
                analyst,
                desks,
                rewardedAds);
        }
    }
}
