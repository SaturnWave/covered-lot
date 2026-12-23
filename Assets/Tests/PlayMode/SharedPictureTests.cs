using System.Collections;
using System.IO;
using CoveredLot.Client;
using CoveredLot.Client.Paper;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace CoveredLot.Tests.PlayMode
{
    /// <summary>
    /// The picture SHARE sends of a solved Daily Lot, printed in Play mode as the game prints it (CardPrinter): the page's
    /// SHARE is pressed, a panel that is on no screen draws the card, and what comes out is a PNG three pixels to the unit,
    /// the way up it was drawn, with the design's dark ground, light paper and red. The captures run's own player presses it
    /// (TicketCaptureRun), as these tests reference no engine DLL and so can make no player of their own.
    /// </summary>
    [HostileCulture]
    public sealed class SharedPictureTests
    {
        private const int PixelsPerUnit = 3;

        private string _folder = string.Empty;

        [SetUp]
        public void MakeAFolderOfItsOwn()
        {
            _folder = Path.Combine(Path.GetTempPath(), "covered-lot-playmode-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_folder);
            GameRoot.SaveFolderForTests = _folder;
        }

        [TearDown]
        public void DeleteTheFolder()
        {
            GameRoot.SaveFolderForTests = null;
            Directory.Delete(_folder, recursive: true);
        }

        [UnityTest]
        public IEnumerator SHARE_s_picture_is_a_PNG_of_the_card_the_way_up_it_was_drawn()
        {
            yield return SceneManager.LoadSceneAsync("Main", LoadSceneMode.Single);
            yield return null;
            UIDocument game = Object.FindFirstObjectByType<UIDocument>();
            CaptureRun.Window window = CaptureRun.FormWindows[0];

            yield return TicketCaptureRun.SharedPicture(game, _folder, window);
            var picture = new Texture2D(2, 2);
            bool isAPicture = picture.LoadImage(File.ReadAllBytes(Path.Combine(_folder, window.Name + TicketCaptureRun.SharedPictureName)));

            Assert.That(isAPicture, Is.True, "whether the file is a picture");
            Assert.That((picture.width, picture.height), Is.EqualTo((SharedDayCard.Width * PixelsPerUnit, SharedDayCard.Height * PixelsPerUnit)), "the picture's size");
            Assert.That(ColourAt(picture, 8f, 8f).grayscale, Is.LessThan(0.35f), "how light the ground is in the corner over the name");
            Assert.That(ColourAt(picture, 8f, 442f).grayscale, Is.LessThan(0.35f), "how light the ground is in the corner under the ticket");
            Assert.That(ColourAt(picture, 300f, 110f).grayscale, Is.GreaterThan(0.7f), "how light the ticket is at the top of its day");
            Assert.That(ColourAt(picture, 180f, 420f).grayscale, Is.GreaterThan(0.7f), "how light the ticket is between BAYS and PAR");
            Object.Destroy(picture);
        }

        /// <summary>The colour at a place of the card, in its units from the top left; a texture's rows go from the foot up.</summary>
        private static Color ColourAt(Texture2D picture, float x, float y) =>
            picture.GetPixel(Mathf.RoundToInt(x * PixelsPerUnit), picture.height - 1 - Mathf.RoundToInt(y * PixelsPerUnit));
    }
}
