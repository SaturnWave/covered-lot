using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using CoveredLot.Client;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Stage;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Testing;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using UnityEngine.UIElements.TestFramework;

namespace CoveredLot.Tests.PlayMode
{
    /// <summary>
    /// The Example played by a pointer in the Main scene in Play mode (design section 10.3; Covered Lot v2's play
    /// screen), through the UI Test Framework's RuntimeUITestFixture on the Game object's own UIDocument
    /// (SetUIContent), under the culture the run names: the scene loads in [UnitySetUp] over the owner's save of form A
    /// in a folder of the test's own, GameRoot starts on the owner's home screen (Q179), and each test shows the level
    /// list with the home's LEVELS plate and opens the Example with the list's first cell, as the owner does. A piece
    /// leaves as a player sends it: pressed at its centre, dragged 40 units toward its nose and let go, and the test
    /// waits until the screens' motions have played out. A piece's figure is found by its element name, "piece-3", in
    /// the play screen, as these tests reference no engine. The game's panel settings expand the editor's 640 x 480
    /// batch screen to a panel 800 units high, the design's phone's height, with the 360-unit column in its middle.
    /// </summary>
    [HostileCulture]
    public sealed class PlayScreenInMainTests : RuntimeUITestFixture
    {
        private const string MainScene = "Main";
        private const string GameObjectName = "Game";

        /// <summary>The Example's pieces, ids 0 to 8.</summary>
        private const int ExampleVehicles = 9;

        /// <summary>The Example and the levels engine-sync.txt records for form A; a sync that changes the count changes this.</summary>
        private const int FormAEntries = 92;

        /// <summary>How far a test drags a piece toward its nose: well past the 20 units that arm a slide.</summary>
        private const float DragLength = 40f;

        /// <summary>How long a test waits for the screens' motions to play out, at most, in seconds.</summary>
        private const float LongestWait = 20f;

        /// <summary>
        /// The simulated time each of the fixture's events and panel updates takes: a frame at 60 frames a second. The
        /// framework's own 200 ms would let a press on a tarp outlast the half second of a long press before its drag.
        /// </summary>
        private const long FrameMs = 16;

        /// <summary>The panel updates a click needs: the repaint's styles, the layout, and the layout a geometry change makes.</summary>
        private const int UpdatesToSettle = 3;

        /// <summary>The debug overlay's line for the Example (P12 item 10): no grade, its PeakPar and its slack.</summary>
        private const string ExampleOverlayLine = "no grade | peak par 3 | slack 1";

        private static readonly string[] Title = { "COVERED", "LOT" };

        private static readonly int[] WinningLine = { 0, 3, 4, 2, 8, 5, 1, 6, 7 };

        /// <summary>A losing line of the Example: 0, 3, 1 and 8 fill its four bays with no three of a colour.</summary>
        private static readonly int[] LosingLine = { 0, 3, 1, 8 };

        /// <summary>The empty theme of the fixture's own document, which it makes before Main loads.</summary>
        private ThemeStyleSheet? _fixtureTheme;

        /// <summary>The folder of the test's own save, while a test runs.</summary>
        private string _saveFolder = string.Empty;

        /// <summary>
        /// The fixture's one-time set-up makes a UIDocument of its own before any scene of the test loads, and takes the
        /// first theme it finds loaded, which a run of this fixture alone may not have; SetUIContent puts Main's document
        /// in its place, so an empty theme serves.
        /// </summary>
        public override void FixtureOneTimeSetUp()
        {
            _fixtureTheme = ScriptableObject.CreateInstance<ThemeStyleSheet>();
            themeStyleSheet = _fixtureTheme;
            base.FixtureOneTimeSetUp();
        }

        public override void FixtureOneTimeTearDown()
        {
            base.FixtureOneTimeTearDown();
            if (_fixtureTheme != null)
            {
                Object.Destroy(_fixtureTheme);
            }
        }

        [UnitySetUp]
        public IEnumerator LoadMainOverTheOwnersSave()
        {
            // The owner's save of form A in a folder of the test's own, written as the save's text (the PlayMode tests
            // reference no engine DLL), with the answer "Play without sending" kept beside it, so that GameRoot starts on the
            // owner's home screen, as it does for the owner who has answered, and no test touches a save of the editor's own play.
            _saveFolder = Path.Combine(Path.GetTempPath(), "covered-lot-playmode-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_saveFolder);
            File.WriteAllText(Path.Combine(_saveFolder, FileTestSaves.FileName), TestSaveText.Write(TestSave.Start(new TestPlayer.Owner(TestForm.A))));
            File.WriteAllText(Path.Combine(_saveFolder, PlayDataKeeper.ConsentFileName), "covered-lot-greybox-consent 1\nnot-sending greybox-1 1796000000\n");
            GameRoot.SaveFolderForTests = _saveFolder;
            yield return SceneManager.LoadSceneAsync(MainScene, LoadSceneMode.Single);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator PutTheSaveBack()
        {
            simulate.ResetTimePerSimulatedFrameToDefault();
            GameRoot.SaveFolderForTests = null;
            if (Directory.Exists(_saveFolder))
            {
                Directory.Delete(_saveFolder, recursive: true);
            }

            yield break;
        }

        /// <summary>
        /// The owner's home screen shows alone at the start (Q179); its LEVELS plate shows form A's level list alone, titled
        /// "COVERED LOT", with a cell for the Example and one for each of the form's levels and the form plate naming form A;
        /// the list's way back shows the home again.
        /// </summary>
        [UnityTest]
        public IEnumerator LEVELS_on_the_owner_s_home_shows_form_A_s_level_list_whose_way_back_shows_the_home_again()
        {
            UIDocument document = GameDocument();
            Follow(document);
            VisualElement root = document.rootVisualElement;
            int homesAtStart = ShownElements.WithClass(root, StyleNames.Home).Count;

            yield return ShowTheList(document);
            List<VisualElement> lists = ShownElements.WithClass(root, StyleNames.LevelList);
            Assert.That(lists.Count, Is.EqualTo(1), "the level lists shown after LEVELS");
            List<string> title = LabelsOf(lists[0], StyleNames.CodeTitle);
            int cells = ShownElements.WithClass(lists[0], StyleNames.LevelCell).Count;
            List<string> labels = LabelsOf(root, StyleNames.ButtonLabel);
            int homesWithTheList = ShownElements.WithClass(root, StyleNames.Home).Count;
            List<VisualElement> back = ShownElements.WithClass(root, StyleNames.ListHome);
            Assert.That(back.Count, Is.EqualTo(1), "the list's ways back shown");
            Click(back[0]);
            yield return UntilStill(document);

            Assert.That(homesAtStart, Is.EqualTo(1), "the home screens shown at the start");
            Assert.That(title, Is.EqualTo(Title), "the level list's title");
            Assert.That(cells, Is.EqualTo(FormAEntries), "the entries' cells the level list shows");
            Assert.That(labels, Does.Contain("FORM: A"), "the plates' labels shown with the list, which name the save's form");
            Assert.That(homesWithTheList, Is.EqualTo(0), "the home screens shown with the list");
            Assert.That(ShownElements.WithClass(root, StyleNames.Home).Count, Is.EqualTo(1), "the home screens shown after the way back");
            Assert.That(ShownElements.WithClass(root, StyleNames.LevelList), Is.Empty, "the level lists shown after the way back");
        }

        [UnityTest]
        public IEnumerator From_the_list_the_Example_s_winning_line_shows_the_win_card_and_Play_again_brings_the_tarps_back()
        {
            UIDocument document = GameDocument();
            Follow(document);
            yield return OpenTheExample(document);

            foreach (int piece in WinningLine)
            {
                yield return SlideOut(document, piece);
            }

            VisualElement root = document.rootVisualElement;
            List<VisualElement> cards = ShownElements.WithClass(root, StyleNames.WinCard);
            Assert.That(cards.Count, Is.EqualTo(1), "the win cards shown after the winning line");
            Assert.That(LabelsOf(cards[0], StyleNames.CardTitle), Is.EqualTo(new[] { "CLEARED!" }), "the win card's title");
            Assert.That(LabelsOf(cards[0], StyleNames.CardLine), Is.EqualTo(new[] { "3 stars", "Most bays used: 3 (par 3)" }), "the win card's lines");

            Click(PlateReading(root, "PLAY AGAIN"));
            yield return UntilStill(document);

            Assert.That(ShownElements.WithClass(root, StyleNames.Card), Is.Empty, "the end cards shown after Play again");
            Assert.That(PiecesInTheLot(root), Is.EqualTo(new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8 }), "the pieces in the lot after Play again");
            Assert.That(LabelsOf(root, StyleNames.PillCount), Is.EqualTo(new[] { "1", "1", "0" }), "the ledger after Play again: both tarps on, red and blue");
        }

        /// <summary>
        /// UIDocument makes a new root element each time it is enabled. GameRoot keeps the screens it built once, and puts
        /// them into the new root in its next Update, with the session they showed: the slides of 0 and 3 stay played.
        /// </summary>
        [UnityTest]
        public IEnumerator After_the_document_is_disabled_and_enabled_again_the_play_screen_shows_the_same_session()
        {
            UIDocument document = GameDocument();
            Follow(document);
            yield return OpenTheExample(document);
            yield return SlideOut(document, 0);
            yield return SlideOut(document, 3);
            IReadOnlyList<string> ledgerBefore = LabelsOf(document.rootVisualElement, StyleNames.PillCount);
            VisualElement rootBefore = document.rootVisualElement;

            document.enabled = false;
            yield return null;
            document.enabled = true;
            yield return null;
            Follow(document);

            VisualElement root = document.rootVisualElement;
            Assert.That(ledgerBefore, Is.EqualTo(new[] { "1", "0", "0" }), "the premise: the ledger after the slides of 0 and 3, blue's tarp off");
            Assert.That(root, Is.Not.SameAs(rootBefore), "the premise: the document made a new root element when it was enabled again");
            Assert.That(ShownElements.WithClass(root, StyleNames.Play).Count, Is.EqualTo(1), "the play screens shown in the new root");
            Assert.That(LabelsOf(root, StyleNames.PillCount), Is.EqualTo(new[] { "1", "0", "0" }), "the ledger in the new root");
            Assert.That(PiecesInTheLot(root), Is.EqualTo(new[] { 1, 2, 4, 5, 6, 7, 8 }), "the pieces in the lot: all but 0 and 3");
        }

        /// <summary>
        /// Play mode in the editor is a development build, so the debug overlay (P12 item 10) stands above the development
        /// line: the Example's line as it opens, and once a pointer has lost the Example and GameRoot has taken in the
        /// fail's reading from the worker, the near miss and the rewind reach, then the fail cause.
        /// </summary>
        [UnityTest]
        public IEnumerator The_debug_overlay_shows_the_Example_s_line_and_then_the_reading_of_its_fail()
        {
            UIDocument document = GameDocument();
            Follow(document);
            yield return OpenTheExample(document);
            List<string> opened = LabelsOf(document.rootVisualElement, StyleNames.DevOverlayLine);

            foreach (int piece in LosingLine)
            {
                yield return SlideOut(document, piece);
            }

            float waited = 0f;
            while (LabelsOf(document.rootVisualElement, StyleNames.DevOverlayLine).Count < 3 && waited < LongestWait)
            {
                yield return null;
                Settle();
                waited += Time.unscaledDeltaTime;
            }

            List<string> read = LabelsOf(document.rootVisualElement, StyleNames.DevOverlayLine);
            Assert.That(opened, Is.EqualTo(new[] { ExampleOverlayLine }), "the overlay's lines as the Example opens");
            Assert.That(read.Count, Is.EqualTo(3), "the overlay's lines once the fail is read");
            Assert.That(read[0], Is.EqualTo(ExampleOverlayLine), "the overlay's first line after the fail");
            Assert.That(read[1], Does.StartWith("near miss "), "the overlay's second line after the fail");
            Assert.That(read[2], Does.StartWith("fail cause "), "the overlay's third line after the fail");
        }

        private static UIDocument GameDocument()
        {
            GameObject? game = GameObject.Find(GameObjectName);
            if (game == null)
            {
                throw new AssertionException("The " + MainScene + " scene holds no active object named " + GameObjectName + ".");
            }

            UIDocument? document = game.GetComponent<UIDocument>();
            if (document == null)
            {
                throw new AssertionException("The " + GameObjectName + " object has no UIDocument.");
            }

            return document;
        }

        /// <summary>
        /// The way out of each of the Example's pieces, as its level text has them, in the panel's units, whose y grows down
        /// the screen: up for 0, 5 and 6, down for 3, left for 7, right for the rest.
        /// </summary>
        private static Vector2 Toward(int piece) => piece switch
        {
            0 or 5 or 6 => new Vector2(0f, -1f),
            3 => new Vector2(0f, 1f),
            7 => new Vector2(-1f, 0f),
            _ => new Vector2(1f, 0f),
        };

        /// <summary>The figure of the lot's piece, by its element name, in the play screen.</summary>
        private static VisualElement FigureOf(VisualElement root, int piece) =>
            PlayScreen(root).Q<PieceFigure>(StyleNames.PieceElement(piece)) ?? throw new AssertionException("No figure of piece " + Number(piece) + " stands in the lot.");

        /// <summary>The pieces in the play screen's lot that a player can touch, by their element names' numbers, in order.</summary>
        private static List<int> PiecesInTheLot(VisualElement root)
        {
            VisualElement play = PlayScreen(root);
            var pieces = new List<int>();
            for (int piece = 0; piece < ExampleVehicles; piece++)
            {
                if (play.Q<PieceFigure>(StyleNames.PieceElement(piece)) is { } figure && figure.ClassListContains(StyleNames.Tile) && ShownElements.IsShown(figure))
                {
                    pieces.Add(piece);
                }
            }

            return pieces;
        }

        /// <summary>The one shown plate whose label reads the text.</summary>
        private static PlateButton PlateReading(VisualElement root, string text)
        {
            var plates = new List<PlateButton>();
            foreach (Label label in ShownElements.OfType<Label>(root))
            {
                if (label.ClassListContains(StyleNames.ButtonLabel) && label.text == text && label.GetFirstAncestorOfType<PlateButton>() is { } plate)
                {
                    plates.Add(plate);
                }
            }

            Assert.That(plates.Count, Is.EqualTo(1), "the plates shown that read " + text);
            return plates[0];
        }

        /// <summary>The texts of the shown labels with the class under the root, in the tree's order.</summary>
        private static List<string> LabelsOf(VisualElement root, string className)
        {
            var texts = new List<string>();
            foreach (Label label in ShownElements.OfType<Label>(root))
            {
                if (label.ClassListContains(className))
                {
                    texts.Add(label.text);
                }
            }

            return texts;
        }

        private static string Number(float value) => value.ToString("0.#", CultureInfo.InvariantCulture);

        /// <summary>
        /// The play screen of the document's screen host, where the tests look for the lot's pieces: the home screen's
        /// attract lot, which the owner's home plays since Q179, names its pieces as a level's are named, and stands before
        /// the play screen in the tree.
        /// </summary>
        private static VisualElement PlayScreen(VisualElement root) =>
            root.Q<ScreenHost>()?.Play ?? throw new AssertionException("The document holds no screen host.");

        /// <summary>Shows the level list with the owner's home's LEVELS plate (Q179) and waits for the screens' motions to play out.</summary>
        private IEnumerator ShowTheList(UIDocument document)
        {
            List<VisualElement> plates = ShownElements.WithClass(document.rootVisualElement, StyleNames.HomeLevels);
            Assert.That(plates.Count, Is.EqualTo(1), "the LEVELS plates shown on the owner's home");
            Click(plates[0]);
            yield return UntilStill(document);
        }

        /// <summary>Shows the level list, opens the Example with the list's first cell and waits for its lot to drop in.</summary>
        private IEnumerator OpenTheExample(UIDocument document)
        {
            yield return ShowTheList(document);
            VisualElement list = document.rootVisualElement.Q(className: StyleNames.LevelList) ?? throw new AssertionException("The document holds no level list.");
            List<VisualElement> cells = ShownElements.WithClass(list, StyleNames.LevelCell);
            Assert.That(cells.Count, Is.GreaterThan(0), "the level cells shown on the list");
            Click(cells[0]);
            yield return UntilStill(document);
            Assert.That(PiecesInTheLot(document.rootVisualElement).Count, Is.EqualTo(ExampleVehicles), "the pieces in the Example's lot");
        }

        /// <summary>Presses the piece at its centre, drags it toward its nose, lets it go, and waits for its flight to end.</summary>
        private IEnumerator SlideOut(UIDocument document, int piece)
        {
            VisualElement figure = FigureOf(document.rootVisualElement, piece);
            Vector2 from = figure.worldBound.center;
            Vector2 to = from + (Toward(piece) * DragLength);
            AssertPicks(figure, from);
            simulate.MouseDown(from);
            simulate.MouseMove(to);
            simulate.MouseUp(to);
            Settle();
            yield return UntilStill(document);
        }

        /// <summary>Waits until the play screen's and the screen changes' motions have all played out, a frame at a time.</summary>
        private IEnumerator UntilStill(UIDocument document)
        {
            ScreenHost host = document.rootVisualElement.Q<ScreenHost>() ?? throw new AssertionException("The document holds no screen host.");
            float waited = 0f;
            do
            {
                yield return null;
                Settle();
                waited += Time.unscaledDeltaTime;
            }
            while (!host.IsIdle && waited < LongestWait);

            Assert.That(host.IsIdle, Is.True, "whether the screens' motions ended within " + Number(LongestWait) + " seconds");
        }

        /// <summary>Hooks the fixture to the document's current root, a frame a simulated step, and lets the panel lay it out.</summary>
        private void Follow(UIDocument document)
        {
            SetUIContent(document);
            simulate.timePerSimulatedFrameMs = FrameMs;
            Settle();
        }

        /// <summary>
        /// Clicks the element at its centre, which must lie inside the panel, where the runtime panel delivers a pointer
        /// event, and must pick the element, so no element over it takes the click.
        /// </summary>
        private void Click(VisualElement element)
        {
            Vector2 centre = element.worldBound.center;
            Assert.That(ShownElements.IsShown(element), Is.True, "whether the element to click is shown");
            AssertPicks(element, centre);
            simulate.Click(element);
            Settle();
        }

        /// <summary>Asserts that a pointer at the point, inside the panel, picks the element or one of its children.</summary>
        private void AssertPicks(VisualElement element, Vector2 at)
        {
            Rect panelBounds = panel.visualTree.worldBound;
            VisualElement? picked = panel.Pick(at);
            Assert.That(panelBounds.Contains(at), Is.True,
                "whether the point " + Number(at.x) + ", " + Number(at.y) + " lies inside the panel, " + Number(panelBounds.width) + " x " + Number(panelBounds.height));
            Assert.That(picked is not null && (picked == element || element.Contains(picked)), Is.True,
                "whether a pointer at the element's centre picks it: it picks " + (picked is null ? "nothing" : picked.GetType().Name + " " + string.Join(" ", picked.GetClasses())));
        }

        private void Settle()
        {
            for (int update = 0; update < UpdatesToSettle; update++)
            {
                simulate.FrameUpdate();
            }
        }
    }
}
