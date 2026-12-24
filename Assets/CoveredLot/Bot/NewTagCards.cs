using System.Collections;
using System.Collections.Generic;
using CoveredLot.Client;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Tags;
using PuzzleCore;

namespace CoveredLot.Bot
{
    /// <summary>
    /// The cards that explain the kinds of tags on the level in play that the player does not know (Q234): the bot reads each as
    /// it comes, and none may come twice.
    /// </summary>
    internal static class NewTagCards
    {
        /// <summary>
        /// Presses GOT IT on every card the navigator has for the level in play, each of which must show with that card's heading;
        /// then the book on the phone must have those kinds. A level whose kinds the player knows shows none.
        /// </summary>
        public static IEnumerator Read(BotPlayer bot)
        {
            var read = new List<TagKind>();
            while (!bot.Stopped && bot.Game.Navigator.NewTag.TryGet(out NewTagPicture? tag))
            {
                if (read.Contains(tag.Kind))
                {
                    bot.Fail("tags", "the card of " + tag.Kind + " comes again after its " + tag.Plate);
                    yield break;
                }

                yield return bot.UntilShown("the card of " + tag.Kind, () => bot.Game.Shown() == ShownScreen.NewTagCard && bot.Game.TextShown(StyleNames.SlipHeading) == Option.Some(tag.Heading));
                yield return bot.Press(tag.Plate);
                read.Add(tag.Kind);
            }

            if (!bot.Stopped && read.Count > 0 && !IsKept(bot.Folder, read))
            {
                bot.Fail("tags", "the book on the phone lacks a kind of tag whose card has been read: " + string.Join(", ", read.ConvertAll(kind => kind.ToString())));
            }
        }

        private static bool IsKept(string folder, List<TagKind> read) =>
            new FileTagBooks(folder).Read().TryGet(out TagBook? book) && read.TrueForAll(book.Has);
    }
}
