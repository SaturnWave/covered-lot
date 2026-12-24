using System.Collections.Generic;
using System.Linq;
using CoveredLot.Client;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Stage;
using CoveredLot.Core;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Core.Settings;
using CoveredLot.Core.Shop;
using CoveredLot.Tests.Support;
using NUnit.Framework;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.UIElements.TestFramework;
using static CoveredLot.Tests.EditMode.DesignDriver;
using LotSize = PuzzleCore.Jam.LotSize;

namespace CoveredLot.Tests.EditMode
{
    /// <summary>
    /// The play screen in the user's design (Covered Lot v2), driven as a player drives it, in a panel of the UI Test
    /// Framework that no window shows: 360 x 800 units, the design's phone, with the game's own theme, under the culture the
    /// run names. Each test builds the screens of a development build over the shipped form A with the Example open (the
    /// owner's flow), slides or taps its pieces, clicks its plates, and lets every motion play out before it reads the
    /// screen. They keep the behaviour the simple UI's play tests checked (the bump and its blocker, the win and fail cards
    /// and their buttons, Next level, Retry, the HUD's lines, the ledger, the tags, the pencil marks, Insight and the
    /// ledger highlight) in the design's look: toasts for the status line, plates for the buttons, the lot's figures for
    /// the tiles, and a slide toward the nose for a tap (U18), with the Tap setting still a tap.
    /// </summary>
    [HostileCulture]
    public sealed class PlayScreenTests : UITestFixture
    {
        private const int ExampleVehicles = 9;
        private static readonly Vector2 PhonePanel = new(360, 800);
        private static readonly int[] WinningLine = { 0, 3, 4, 2, 8, 5, 1, 6, 7 };
        private static readonly int[] FailingLine = { 0, 3, 1, 8 };

        /// <summary>A phone's frame at 60 frames a second, in milliseconds of the panel's simulated time.</summary>
        private const long PhoneFrameMs = 16;

        [OneTimeSetUp]
        public void UseTheGamesTheme() => themeStyleSheet = GameTheme.Load();

        [SetUp]
        public void UseAPhonesPanel() => panelSize = PhonePanel;

        [TearDown]
        public void PutTheSimulatedFrameBack() => simulate.ResetTimePerSimulatedFrameToDefault();

        [Test]
        public void The_Example_opens_with_its_nine_pieces_its_plate_its_HUD_its_ledger_its_tag_and_its_four_bays()
        {
            ScreenHost host = ShowExample();

            Assert.That(Tiles(host), Is.EqualTo(Enumerable.Range(0, ExampleVehicles)), "the pieces in the lot");
            Assert.That(TileOf(host, 3).Colour.HasValue || TileOf(host, 7).Colour.HasValue, Is.False, "whether piece 3 or 7 shows its colour under its tarp");
            Assert.That(Texts(host.Play, StyleNames.PlateName), Is.EqualTo(new[] { "EXAMPLE" }), "the plate's name");
            Assert.That(Texts(host.Play, StyleNames.HudLine), Is.EqualTo(new[] { "MOST BAYS USED 0", "PAR 3" }), "the HUD's line");
            Assert.That(Texts(host.Play, StyleNames.FreeLine), Is.EqualTo(new[] { "4 BAYS FREE" }), "the bays free");
            Assert.That(Texts(host.Play, StyleNames.PillCount), Is.EqualTo(new[] { "1", "1", "0" }), "the ledger's counts, red, blue and yellow");
            Assert.That(TagLines(host.Play), Is.EqualTo(new[] { "not R" }), "the tag row's words");
            Assert.That(Texts(host.Play, StyleNames.BadgeNumber).Contains("1"), Is.True, "whether a badge reads 1");
            Assert.That(host.Play.Scene.Geometry.TryGet(out var lot) ? lot.Cell : 0, Is.EqualTo(55), "the Example's cell on the design's phone");
        }

        [Test]
        public void Tapping_piece_5_rings_piece_4_as_its_blocker_and_toasts_that_something_is_in_its_way_until_the_next_slide()
        {
            ScreenHost host = ShowExample();

            Tap(simulate, host, 5);
            bool ringed = Shows(host.Play.Scene, StyleNames.Blocker);
            string toast = host.Play.Q<Toast>().Text;
            Slide(simulate, host, 0);

            Assert.That(ringed, Is.True, "whether a blocker ring shows after the tap on piece 5");
            Assert.That(toast, Is.EqualTo(Copy.SomethingInTheWay), "the toast after the bump");
            Assert.That(Shows(host.Play.Scene, StyleNames.Blocker), Is.False, "whether a blocker ring shows after the next slide");
            Assert.That(Tiles(host), Has.No.Member(0), "the pieces in the lot after piece 0 slid out");
        }

        [Test]
        public void A_tap_on_a_piece_that_could_leave_teaches_the_slide_and_leaves_it_in_the_lot()
        {
            ScreenHost host = ShowExample();

            Tap(simulate, host, 0);

            Assert.That(host.Play.Q<Toast>().Text, Is.EqualTo(Copy.DragHint), "the toast after a tap on piece 0");
            Assert.That(Tiles(host), Has.Member(0), "the pieces in the lot after the tap");
        }

        [Test]
        public void With_the_Tap_setting_a_tap_sends_the_piece_out()
        {
            ScreenHost host = ShowExample();
            host.Play.SlideBy = SlideBy.Tap;

            Tap(simulate, host, 0);

            Assert.That(Tiles(host), Has.No.Member(0), "the pieces in the lot after a tap on piece 0 in Tap mode");
            Assert.That(Texts(host.Play, StyleNames.FreeLine), Is.EqualTo(new[] { "3 BAYS FREE" }), "the bays free after it");
        }

        [Test]
        public void A_tarp_coming_off_toasts_its_colour_and_three_of_a_colour_toast_their_clear_and_free_their_bays()
        {
            ScreenHost host = ShowExample();

            SlideAll(simulate, host, 0, 3);
            string lifted = host.Play.Q<Toast>().Text;
            List<string> counts = Texts(host.Play, StyleNames.PillCount);
            Slide(simulate, host, 4);

            Assert.That(lifted, Is.EqualTo("Cover lifted: blue."), "the toast after piece 3's tarp came off");
            Assert.That(counts, Is.EqualTo(new[] { "1", "0", "0" }), "the ledger after it");
            Assert.That(host.Play.Q<Toast>().Text, Is.EqualTo("Three blue cleared."), "the toast after the third blue landed");
            Assert.That(Texts(host.Play, StyleNames.FreeLine), Is.EqualTo(new[] { "4 BAYS FREE" }), "the bays free once the three left");
            Assert.That(Texts(host.Play, StyleNames.HudLine), Is.EqualTo(new[] { "MOST BAYS USED 3", "PAR 3" }), "the HUD's line after the clear");
        }

        [Test]
        public void The_winning_line_slides_up_the_win_card_with_Cleared_its_stars_the_peak_Next_level_and_Play_again()
        {
            ScreenHost host = ShowExample();

            SlideAll(simulate, host, WinningLine);

            Assert.That(Shows(host.Play, StyleNames.WinCard), Is.True, "whether the win card shows");
            Assert.That(Texts(host.Play, StyleNames.CardTitle), Does.Contain("CLEARED!"), "the win card's title");
            Assert.That(Texts(host.Play, StyleNames.CardLine), Is.EqualTo(new[] { "3 stars", "Most bays used: 3 (par 3)" }), "the win card's lines");
            Assert.That(Texts(host.Play, StyleNames.ButtonLabel), Is.EqualTo(new[] { "NEXT LEVEL", "PLAY AGAIN" }), "the shown buttons' labels");
            Assert.That(Plates(host.Play, StyleNames.WinCard).Count, Is.EqualTo(1), "the win cards shown");
            Assert.That(Shows(host.Play, StyleNames.FailCard), Is.False, "whether the fail card shows");
            Assert.That(Tiles(host), Is.Empty, "the pieces a player can touch after the win");
        }

        [Test]
        public void Next_level_after_the_win_opens_Level_1_a_plain_level_with_five_bays_and_no_ledger_tags_or_boosters()
        {
            ScreenHost host = ShowExample();
            SlideAll(simulate, host, WinningLine);

            Click(simulate, host, host.Play, StyleNames.ToneAccent, PlatesBefore(host, "NEXT LEVEL"));
            Slide(simulate, host, 8);

            Assert.That(Texts(host.Play, StyleNames.PlateNumber), Is.EqualTo(new[] { "1" }), "the plate's number");
            Assert.That(Tiles(host).Count, Is.EqualTo(8), "the pieces in the lot after piece 8 left");
            Assert.That(Texts(host.Play, StyleNames.FreeLine), Is.EqualTo(new[] { "4 BAYS FREE" }), "Level 1's bays free after it: five bays, one used");
            Assert.That(Shows(host.Play, StyleNames.Ledger), Is.False, "whether a ledger shows on a plain level");
            Assert.That(Shows(host.Play, StyleNames.Tags), Is.False, "whether tags show on a plain level");
            Assert.That(Shows(host.Play, StyleNames.Booster), Is.False, "whether Insight or Mark shows on a plain level");
            Assert.That(host.Play.Query(className: StyleNames.Ghost).ToList(), Is.Empty, "the ghosts on a plain level");
            Assert.That(Shows(host.Play, StyleNames.WinCard), Is.False, "whether the win card shows after Next level");
        }

        [Test]
        public void The_failing_line_dims_the_screen_and_drops_the_fail_card_with_its_sentence_the_rule_Retry_and_Levels()
        {
            ScreenHost host = ShowExample();

            SlideAll(simulate, host, FailingLine);

            VisualElement card = Plates(host.Play, StyleNames.FailCard)[0];
            Assert.That(Texts(card, StyleNames.CardTitle), Is.EqualTo(new[] { "All bays are full." }), "the fail card's sentence");
            Assert.That(Texts(card, StyleNames.CardLine), Is.EqualTo(new[] { "Three of one colour leave the bays together." }), "the fail card's rule");
            Assert.That(Texts(card, StyleNames.ButtonLabel), Is.EqualTo(new[] { "RETRY", "LEVELS" }), "the fail card's buttons, for the owner");
            Assert.That(host.Play.Q(className: StyleNames.Dim).resolvedStyle.opacity, Is.EqualTo(1f).Within(0.01f), "the dim's opacity");
            FloorVeil veil = host.Play.Scene.FloorVeilShown;
            Assert.That(veil.Covers, Is.EqualTo(0.7f).Within(0.001f), "the share of the floor laid over the lot under the card, so that 30% of piece 6, still in the lot, shows");
            Assert.That(veil.parent.IndexOf(veil), Is.EqualTo(veil.parent.IndexOf(TileOf(host, 6).parent) + 1), "where the floor's veil lies: right over the pieces' layer, under the links and the marks");
            Assert.That(TileOf(host, 6).resolvedStyle.opacity, Is.EqualTo(1f).Within(0.01f), "piece 6's opacity under the card: the floor laid over it fades it, as one layer");
        }

        /// <summary>
        /// The floor's veil paints the slab's top as the slab draws it, pixel for pixel (here half a unit each, from 4 units
        /// above and left of the lot's corner): the top's colour in a cell, the line's colour on the line between the first
        /// two columns and half of each on its edge, a dash's colour on the lot's border where its first dash runs, and the
        /// top's in the gap after it.
        /// </summary>
        [Test]
        public void The_floor_s_veil_paints_the_slab_s_top_its_lines_and_its_dashes_pixel_for_pixel()
        {
            ScreenHost host = ShowExample();
            LotGeometry lot = host.Play.Scene.Geometry.TryGet(out LotGeometry? fitted) ? fitted : throw new AssertionException("No lot is laid out.");
            float ox = lot.Lot.X.Value;
            float oy = lot.Lot.Y.Value;
            float cell = lot.Cell;
            var topLeft = new Vector2(ox - 4f, oy - 4f);
            var pixels = new Vector2Int(240, 240);

            byte[] picture = host.Play.Scene.FloorVeilShown.Paint(topLeft, new Vector2(0.5f, 0.5f), pixels);
            int[] At(float x, float y)
            {
                int column = Mathf.FloorToInt((x - topLeft.x) / 0.5f);
                int row = Mathf.FloorToInt((y - topLeft.y) / 0.5f);
                int at = (((pixels.y - 1 - row) * pixels.x) + column) * 4;
                return new[] { (int)picture[at], picture[at + 1], picture[at + 2], picture[at + 3] };
            }

            Color32 top = host.Ink.Ground.Top;
            Color32 line = host.Ink.Ground.Line;
            Color32 dash = host.Ink.Ground.Dash;
            int Half(byte under, byte over) => Mathf.RoundToInt(under + ((over - under) * 0.5f));
            Assert.That(At(ox + (cell / 2f), oy + (cell / 2f)), Is.EqualTo(new[] { (int)top.r, top.g, top.b, 255 }), "a pixel in the first cell");
            Assert.That(At(ox + cell - 0.25f, oy + (cell / 2f)), Is.EqualTo(new[] { (int)line.r, line.g, line.b, 255 }), "a pixel on the line between the first two columns");
            Assert.That(At(ox + cell - 0.9f, oy + (cell / 2f)), Is.EqualTo(new[] { Half(top.r, line.r), Half(top.g, line.g), Half(top.b, line.b), 255 }).Within(1), "a pixel half on the line's edge");
            Assert.That(At(ox + 3f, oy - 0.25f), Is.EqualTo(new[] { (int)dash.r, dash.g, dash.b, 255 }), "a pixel on the border's first dash");
            Assert.That(At(ox + 8.5f, oy - 0.25f), Is.EqualTo(new[] { (int)top.r, top.g, top.b, 255 }), "a pixel on the border's first gap");
        }

        /// <summary>
        /// The floor's veil paints its picture ahead of the fade as the level opens, a band of whole rows a frame of about
        /// FloorVeil.PixelsAFrame pixels, so that no frame pays for the whole picture (P12's phone check): with no fade come,
        /// more than one frame holds the picture part painted, no frame paints more than a band, and the whole picture is the
        /// one painted at once, byte for byte.
        /// </summary>
        [Test]
        public void The_floor_s_veil_paints_its_picture_ahead_of_the_fade_a_band_of_rows_a_frame_as_it_paints_it_at_once()
        {
            var navigator = new Navigator(LevelCatalogue.Load(new ResourcesLevelTexts(), TestForm.A));
            navigator.Open(0);
            var host = new ScreenHost(navigator, BuildKind.Development);
            rootVisualElement.Add(host);
            FloorVeil veil = host.Play.Scene.FloorVeilShown;
            var rows = new List<int>();
            for (int frame = 0; frame < 120 && !veil.Whole.HasValue; frame++)
            {
                simulate.FrameUpdate();
                rows.Add(veil.RowsPainted);
            }

            FloorVeil.Framing framing = veil.Whole.TryGet(out FloorVeil.Framing whole) ? whole : throw new AssertionException("The veil's picture is not whole 120 frames after the level opened.");
            int band = Mathf.Max(1, FloorVeil.PixelsAFrame / framing.Size.x);
            Assert.That(veil.Covers, Is.Zero, "the premise: no fade has come");
            Assert.That(rows.Count(painted => painted > 0 && painted < framing.Size.y), Is.GreaterThan(1), "the frames that held the picture part painted");
            Assert.That(rows.Zip(rows.Skip(1), (before, after) => after - before).Prepend(rows[0]).Max(), Is.LessThanOrEqualTo(band), "the most rows one frame painted");
            Assert.That(veil.HeldBytes(), Is.EqualTo(veil.Paint(framing.TopLeft, framing.UnitsPerPixel, framing.Size)), "the picture painted a band of rows a frame, against the picture painted at once");
        }

        /// <summary>
        /// The fail's fade draws the picture the floor's veil painted ahead, painting none in its frames, and Retry, whose lot
        /// is the same, keeps the picture whole.
        /// </summary>
        [Test]
        public void The_fail_s_fade_draws_the_veil_s_picture_painted_ahead_and_Retry_keeps_it()
        {
            ScreenHost host = ShowExample();
            FloorVeil veil = host.Play.Scene.FloorVeilShown;
            bool wholeAhead = veil.Whole.HasValue;
            int painted = veil.PicturesPainted;

            SlideAll(simulate, host, FailingLine);
            float covers = veil.Covers;
            int paintedByTheFade = veil.PicturesPainted - painted;
            Click(simulate, host, Plates(host.Play, StyleNames.FailCard)[0], StyleNames.ToneAccent);

            Assert.That(wholeAhead, Is.True, "whether the picture was whole before the fail");
            Assert.That(covers, Is.EqualTo(0.7f).Within(0.001f), "the premise: the fade has come");
            Assert.That(paintedByTheFade, Is.Zero, "pictures painted by the fail and its fade");
            Assert.That(veil.PicturesPainted, Is.EqualTo(painted), "pictures painted for Retry, whose lot is the same");
            Assert.That(veil.Whole.HasValue, Is.True, "whether the veil holds its whole picture after Retry");
        }

        /// <summary>
        /// A fade that comes before the floor's veil has painted its picture whole finishes it as it first draws: a lot shown
        /// with the fade at once, as a lost level laid out anew shows it, has its whole picture after that one frame, the
        /// picture painted at once, though a frame ahead of the fade paints only a band of it.
        /// </summary>
        [Test]
        public void A_fade_that_comes_before_the_veil_s_picture_is_whole_finishes_it_as_it_first_draws()
        {
            ScreenHost host = ShowExample();
            FloorVeil veil = host.Play.Scene.FloorVeilShown;
            var size = BoardPicture.Of(Session(host)).Size;
            var band = new PanelRect(new HorizontalPanelUnits(0), new VerticalPanelUnits(0), new PanelSize(new HorizontalPanelUnits(300), new VerticalPanelUnits(600)));
            LotGeometry smaller = LotGeometry.Fit(band, size, LotStage.Play).TryGet(out LotGeometry? fitted) ? fitted : throw new AssertionException("The Example does not fit a band 300 units wide.");
            int painted = veil.PicturesPainted;

            veil.Show(smaller, size);
            veil.Cover(0.7f);
            simulate.FrameUpdate();

            FloorVeil.Framing framing = veil.Whole.TryGet(out FloorVeil.Framing whole) ? whole : throw new AssertionException("The veil's picture is not whole after the fade's first frame.");
            Assert.That(framing.Size.x * framing.Size.y, Is.GreaterThan(FloorVeil.PixelsAFrame), "the premise: a frame ahead of the fade paints only a band of the picture");
            Assert.That(veil.PicturesPainted, Is.EqualTo(painted + 1), "pictures painted");
            Assert.That(veil.HeldBytes(), Is.EqualTo(veil.Paint(framing.TopLeft, framing.UnitsPerPixel, framing.Size)), "the picture the fade's first frame finished, against the picture painted at once");
        }

        /// <summary>
        /// The floor's veil paints its picture afresh for a lot of another size shown over the same pixels, whose lines are
        /// not the last lot's: the check that paints the picture again when the lot changes holds while its pixels stay.
        /// </summary>
        [Test]
        public void The_floor_s_veil_paints_its_picture_afresh_for_a_lot_of_another_size_over_the_same_pixels()
        {
            ScreenHost host = ShowExample();
            FloorVeil veil = host.Play.Scene.FloorVeilShown;
            LotSize size = BoardPicture.Of(Session(host)).Size;
            int width = size.Width < LotSize.MaxSide ? size.Width + 1 : size.Width - 1;
            LotSize other = LotSize.Of(width, size.Height).TryGet(out LotSize sized) ? sized : throw new AssertionException("No lot of another width.");
            var band = new PanelRect(new HorizontalPanelUnits(0), new VerticalPanelUnits(0), new PanelSize(new HorizontalPanelUnits(300), new VerticalPanelUnits(600)));
            LotGeometry smaller = LotGeometry.Fit(band, size, LotStage.Play).TryGet(out LotGeometry? fitted) ? fitted : throw new AssertionException("The Example does not fit a band 300 units wide.");
            veil.Show(smaller, size);
            Settle(simulate, host);
            FloorVeil.Framing first = veil.Whole.TryGet(out FloorVeil.Framing shown) ? shown : throw new AssertionException("The veil's picture is not whole for the Example's lot.");
            int painted = veil.PicturesPainted;

            veil.Show(smaller, other);
            Settle(simulate, host);

            FloorVeil.Framing framing = veil.Whole.TryGet(out FloorVeil.Framing whole) ? whole : throw new AssertionException("The veil's picture is not whole for the lot of another size.");
            Assert.That(framing.Pixels, Is.EqualTo(first.Pixels), "the premise: the pixels stay");
            Assert.That(veil.PicturesPainted, Is.EqualTo(painted + 1), "pictures painted");
            Assert.That(veil.HeldBytes(), Is.EqualTo(veil.Paint(framing.TopLeft, framing.UnitsPerPixel, framing.Size)), "the picture painted afresh, against the picture painted at once");
        }

        /// <summary>The floor's veil paints its picture afresh once the lots have another skin's ground (Q107), and in that ground's colours.</summary>
        [Test]
        public void The_floor_s_veil_paints_its_picture_afresh_on_another_skin_s_ground()
        {
            ScreenHost host = ShowExample();
            FloorVeil veil = host.Play.Scene.FloorVeilShown;
            byte[] onConcrete = veil.HeldBytes();
            int painted = veil.PicturesPainted;
            LotGeometry lot = host.Play.Scene.Geometry.TryGet(out LotGeometry? fitted) ? fitted : throw new AssertionException("No lot is laid out.");

            host.Ink.Lay(LotSkin.Brick);
            veil.Show(lot, BoardPicture.Of(Session(host)).Size);
            Settle(simulate, host);

            FloorVeil.Framing framing = veil.Whole.TryGet(out FloorVeil.Framing whole) ? whole : throw new AssertionException("The veil's picture is not whole on the other ground.");
            Assert.That(veil.PicturesPainted, Is.EqualTo(painted + 1), "pictures painted");
            Assert.That(veil.HeldBytes(), Is.EqualTo(veil.Paint(framing.TopLeft, framing.UnitsPerPixel, framing.Size)), "the picture painted afresh, against the picture painted at once");
            Assert.That(veil.HeldBytes(), Is.Not.EqualTo(onConcrete), "the picture on brick, against the one on concrete");
        }

        /// <summary>
        /// A ground's pattern (Q222) costs the veil more for each pixel than a flat ground does, so a frame ahead of the fade
        /// paints fewer of them; and the pattern lies in the picture as it does when the picture is painted at once.
        /// </summary>
        [Test]
        public void The_floor_s_veil_paints_a_patterned_ground_in_smaller_bands()
        {
            ScreenHost host = ShowExample();
            FloorVeil veil = host.Play.Scene.FloorVeilShown;
            LotGeometry lot = host.Play.Scene.Geometry.TryGet(out LotGeometry? fitted) ? fitted : throw new AssertionException("No lot is laid out.");

            host.Ink.Lay(LotSkin.Timber);
            veil.Show(lot, BoardPicture.Of(Session(host)).Size);
            int frames = 0;
            while (!veil.Whole.HasValue)
            {
                simulate.FrameUpdate();
                frames++;
                Assert.That(frames, Is.LessThan(10_000), "the frames without a whole picture");
            }

            FloorVeil.Framing framing = veil.Whole.TryGet(out FloorVeil.Framing whole) ? whole : throw new AssertionException("The veil's picture is not whole on the other ground.");
            Assert.That(frames, Is.GreaterThanOrEqualTo(framing.Size.x * framing.Size.y / FloorVeil.PatternedPixelsAFrame), "the frames the picture took");
            Assert.That(veil.HeldBytes(), Is.EqualTo(veil.Paint(framing.TopLeft, framing.UnitsPerPixel, framing.Size)), "the picture painted band by band, against the picture painted at once");
        }

        /// <summary>The floor's veil, whose texture is freed when it leaves its panel, paints its picture ahead again when it is back.</summary>
        [Test]
        public void The_floor_s_veil_paints_its_picture_ahead_again_when_it_comes_back_to_its_panel()
        {
            ScreenHost host = ShowExample();
            FloorVeil veil = host.Play.Scene.FloorVeilShown;
            VisualElement layers = veil.parent;
            int place = layers.IndexOf(veil);
            int painted = veil.PicturesPainted;

            veil.RemoveFromHierarchy();
            layers.Insert(place, veil);
            Settle(simulate, host);

            FloorVeil.Framing framing = veil.Whole.TryGet(out FloorVeil.Framing whole) ? whole : throw new AssertionException("The veil's picture is not whole once it is back in its panel.");
            Assert.That(veil.PicturesPainted, Is.EqualTo(painted + 1), "pictures painted");
            Assert.That(veil.HeldBytes(), Is.EqualTo(veil.Paint(framing.TopLeft, framing.UnitsPerPixel, framing.Size)), "the picture painted again, against the picture painted at once");
        }

        /// <summary>
        /// The floor's veil paints its picture for the screen's pixels and for where their corners lie on the stage, to the
        /// last bit: a picture painted while the play screen stood a little larger, over the same pixels, is painted afresh
        /// for the screen at rest when the fade comes, which draws the picture painted at once for it.
        /// </summary>
        [Test]
        public void The_fade_paints_the_veil_s_picture_afresh_for_the_same_pixels_with_their_corners_elsewhere()
        {
            var navigator = new Navigator(LevelCatalogue.Load(new ResourcesLevelTexts(), TestForm.A));
            navigator.Open(0);
            var host = new ScreenHost(navigator, BuildKind.Development);
            host.Play.style.scale = new Scale(Vector2.one * 1.002f);
            rootVisualElement.Add(host);
            Settle(simulate, host);
            FloorVeil veil = host.Play.Scene.FloorVeilShown;
            FloorVeil.Framing larger = veil.Whole.TryGet(out FloorVeil.Framing grown) ? grown : throw new AssertionException("The veil's picture is not whole with the play screen a little larger.");
            int painted = veil.PicturesPainted;

            host.Play.style.scale = new Scale(Vector2.one);
            simulate.FrameUpdate();
            bool wholeAtRest = veil.Whole.HasValue;
            veil.Cover(0.7f);
            simulate.FrameUpdate();

            FloorVeil.Framing framing = veil.Whole.TryGet(out FloorVeil.Framing whole) ? whole : throw new AssertionException("The veil's picture is not whole after the fade's first frame.");
            Assert.That(framing.Pixels, Is.EqualTo(larger.Pixels), "the premise: the pixels stay");
            Assert.That(framing.TopLeft, Is.Not.EqualTo(larger.TopLeft), "the premise: the first pixel's corner lies elsewhere on the stage");
            Assert.That(wholeAtRest, Is.False, "whether the picture painted for the corners elsewhere is whole for the screen at rest");
            Assert.That(veil.PicturesPainted, Is.EqualTo(painted + 1), "pictures painted");
            Assert.That(veil.HeldBytes(), Is.EqualTo(veil.Paint(framing.TopLeft, framing.UnitsPerPixel, framing.Size)), "the picture the fade drew, against the picture painted at once for the screen at rest");
        }

        /// <summary>
        /// The floor's veil keeps its picture over the rules and Back: it paints none while the play screen is hidden or
        /// grows back in, and holds the whole picture for the screen at rest again.
        /// </summary>
        [Test]
        public void The_floor_s_veil_keeps_its_picture_over_the_rules_and_Back()
        {
            ScreenHost host = ShowExample();
            FloorVeil veil = host.Play.Scene.FloorVeilShown;
            FloorVeil.Framing before = veil.Whole.TryGet(out FloorVeil.Framing shown) ? shown : throw new AssertionException("The veil's picture is not whole as the level opens.");
            int painted = veil.PicturesPainted;

            host.ScriptShowRules();
            Settle(simulate, host);
            bool rules = Shows(host, StyleNames.Rules);
            int paintedOverTheRules = veil.PicturesPainted - painted;
            int rowsOverTheRules = veil.RowsPainted;
            host.ScriptHideRules();
            Settle(simulate, host);

            FloorVeil.Framing after = veil.Whole.TryGet(out FloorVeil.Framing whole) ? whole : throw new AssertionException("The veil's picture is not whole after Back.");
            Assert.That(rules, Is.True, "the premise: whether the rules showed");
            Assert.That(paintedOverTheRules, Is.Zero, "pictures painted while the rules showed");
            Assert.That(rowsOverTheRules, Is.EqualTo(before.Size.y), "the rows of the picture in hand while the rules showed");
            Assert.That(veil.PicturesPainted, Is.EqualTo(painted), "pictures painted over the rules and Back");
            Assert.That(after, Is.EqualTo(before), "the pixels the veil holds the whole picture for after Back");
        }

        /// <summary>
        /// The floor's veil paints its picture ahead for the play screen at rest, not while it grows in: the Example opened
        /// from the list, a phone's frame of 16 ms at a time, has no row painted while the screen grows in, and one
        /// picture, the picture painted at once for its pixels at rest.
        /// </summary>
        [Test]
        public void The_Example_opened_from_the_list_has_the_veil_s_picture_painted_for_the_screen_at_rest()
        {
            var host = new ScreenHost(new Navigator(LevelCatalogue.Load(new ResourcesLevelTexts(), TestForm.A)), BuildKind.Development);
            rootVisualElement.Add(host);
            Settle(simulate, host);

            simulate.timePerSimulatedFrameMs = PhoneFrameMs;
            simulate.Click(Plates(host.Q(className: StyleNames.LevelList), StyleNames.LevelCell)[0]);
            FloorVeil veil = host.Play.Scene.FloorVeilShown;
            int framesGrowing = 0;
            int rowsWhileGrowing = 0;
            for (int frame = 0; frame < 120; frame++)
            {
                simulate.FrameUpdate();
                if (!host.Play.resolvedStyle.scale.value.Equals(Vector3.one))
                {
                    framesGrowing++;
                    rowsWhileGrowing = Mathf.Max(rowsWhileGrowing, veil.RowsPainted);
                }
            }

            FloorVeil.Framing framing = veil.Whole.TryGet(out FloorVeil.Framing whole) ? whole : throw new AssertionException("The veil's picture is not whole two seconds after the Example opened.");
            Assert.That(Shows(host, StyleNames.Play), Is.True, "the premise: whether the play screen shows");
            Assert.That(framesGrowing, Is.AtLeast(20), "the premise: phone frames the play screen grew in over");
            Assert.That(host.Play.resolvedStyle.scale.value, Is.EqualTo(Vector3.one), "the premise: the play screen has grown in");
            Assert.That(rowsWhileGrowing, Is.Zero, "the most rows of a picture painted while the play screen grew in");
            Assert.That(veil.PicturesPainted, Is.EqualTo(1), "pictures painted as the play screen grew in and came to rest");
            Assert.That(veil.HeldBytes(), Is.EqualTo(veil.Paint(framing.TopLeft, framing.UnitsPerPixel, framing.Size)), "the picture painted ahead, against the picture painted at once for the screen at rest");
        }

        /// <summary>
        /// A fail's rules and Back grow the faded level back in, the fade drawing the floor's veil's picture for the pixels
        /// it first shows on, and Retry, whose lot is the same, has it painted ahead again for the screen at rest: the picture
        /// painted at once for it.
        /// </summary>
        [Test]
        public void Retry_after_a_fail_s_rules_and_Back_has_the_veil_s_picture_painted_ahead_for_the_screen_at_rest()
        {
            ScreenHost host = ShowExample();
            FloorVeil veil = host.Play.Scene.FloorVeilShown;
            FloorVeil.Framing atRest = veil.Whole.TryGet(out FloorVeil.Framing shown) ? shown : throw new AssertionException("The veil's picture is not whole as the level opens.");
            SlideAll(simulate, host, FailingLine);
            host.ScriptShowRules();
            Settle(simulate, host);
            host.ScriptHideRules();
            Settle(simulate, host);
            bool wholeAfterBack = veil.Whole.HasValue;

            Click(simulate, host, Plates(host.Play, StyleNames.FailCard)[0], StyleNames.ToneAccent);

            FloorVeil.Framing framing = veil.Whole.TryGet(out FloorVeil.Framing whole) ? whole : throw new AssertionException("The veil's picture is not whole after Retry.");
            Assert.That(wholeAfterBack, Is.False, "the premise: whether the picture the fade drew as the level grew back in was whole for the screen at rest");
            Assert.That(framing, Is.EqualTo(atRest), "the pixels the veil holds the whole picture for after Retry");
            Assert.That(veil.HeldBytes(), Is.EqualTo(veil.Paint(framing.TopLeft, framing.UnitsPerPixel, framing.Size)), "the picture painted ahead after Retry, against the picture painted at once");
        }

        /// <summary>
        /// The floor's veil paints its picture ahead once its screen shows again: rules opened as the level is laid out,
        /// before the picture is whole, then Back, leave the picture whole for the screen at rest, the picture painted at
        /// once for it.
        /// </summary>
        [Test]
        public void Rules_opened_as_the_level_is_laid_out_then_Back_leave_the_veil_s_picture_whole_for_the_screen_at_rest()
        {
            var navigator = new Navigator(LevelCatalogue.Load(new ResourcesLevelTexts(), TestForm.A));
            navigator.Open(0);
            var host = new ScreenHost(navigator, BuildKind.Development);
            rootVisualElement.Add(host);
            for (int frame = 0; frame < 20 && !host.Play.Scene.Geometry.HasValue; frame++)
            {
                simulate.FrameUpdate();
            }

            bool laidOut = host.Play.Scene.Geometry.HasValue;
            host.ScriptShowRules();
            Settle(simulate, host);
            FloorVeil veil = host.Play.Scene.FloorVeilShown;
            int paintedBeforeBack = veil.PicturesPainted;
            host.ScriptHideRules();
            Settle(simulate, host);

            FloorVeil.Framing framing = veil.Whole.TryGet(out FloorVeil.Framing whole) ? whole : throw new AssertionException("The veil's picture is not whole after Back.");
            Assert.That(laidOut, Is.True, "the premise: whether the lot was laid out as the rules opened");
            Assert.That(paintedBeforeBack, Is.Zero, "the premise: pictures painted before Back");
            Assert.That(veil.HeldBytes(), Is.EqualTo(veil.Paint(framing.TopLeft, framing.UnitsPerPixel, framing.Size)), "the picture painted ahead after Back, against the picture painted at once");
        }

        [Test]
        public void Retry_plays_the_Example_again_with_every_piece_back_and_both_tarps_on()
        {
            ScreenHost host = ShowExample();
            SlideAll(simulate, host, FailingLine);

            Click(simulate, host, Plates(host.Play, StyleNames.FailCard)[0], StyleNames.ToneAccent);

            Assert.That(Tiles(host), Is.EqualTo(Enumerable.Range(0, ExampleVehicles)), "the pieces after Retry");
            Assert.That(TileOf(host, 3).Colour.HasValue || TileOf(host, 7).Colour.HasValue, Is.False, "whether a tarp is off after Retry");
            Assert.That(Shows(host.Play, StyleNames.FailCard), Is.False, "whether the fail card shows after Retry");
            Assert.That(Texts(host.Play, StyleNames.HudLine), Is.EqualTo(new[] { "MOST BAYS USED 0", "PAR 3" }), "the HUD's line after Retry");
        }

        [Test]
        public void Rules_from_the_play_screen_and_Back_bring_the_level_back_as_it_was()
        {
            ScreenHost host = ShowExample();
            Slide(simulate, host, 0);

            host.ScriptShowRules();
            Settle(simulate, host);
            bool rules = Shows(host, StyleNames.Rules);
            Click(simulate, host, host.Q(className: StyleNames.Rules), StyleNames.Press4);

            Assert.That(rules, Is.True, "whether the rules showed");
            Assert.That(Shows(host, StyleNames.Rules), Is.False, "whether the rules show after Back");
            Assert.That(Tiles(host), Has.No.Member(0), "the pieces after Back: piece 0 is still out");
        }

        [Test]
        public void A_long_press_on_a_tarp_opens_the_mark_sheet_whose_colours_mark_it_and_Done_closes_it()
        {
            ScreenHost host = ShowExample();

            Hold(simulate, host, 3);
            bool open = Shows(host.Play, StyleNames.Sheet);
            List<string> cells = Texts(host.Play, StyleNames.SheetChip);
            Click(simulate, host, host.Play, StyleNames.SheetColour, 1);
            bool marked = Plates(host.Play, StyleNames.SheetColour)[1].ClassListContains(StyleNames.ToneOn);
            Click(simulate, host, Plates(host.Play, StyleNames.Sheet)[0], StyleNames.ToneAccent);

            Assert.That(open, Is.True, "whether the sheet opened");
            Assert.That(cells, Is.EqualTo(new[] { "C3", "C4" }), "the sheet's cells for piece 3");
            Assert.That(marked, Is.True, "whether blue shows marked");
            Assert.That(host.Play.Navigator().Screen is AppScreen.Playing playing && playing.Session.MarksOn(new PieceId(3)).Contains(new ColourId(2)), Is.True, "whether the session holds blue on piece 3");
            Assert.That(host.Play.Q(className: StyleNames.Sheet).resolvedStyle.display, Is.EqualTo(DisplayStyle.None), "the sheet after Done");
        }

        [Test]
        public void Mark_turns_a_tap_on_a_tarp_into_its_mark_sheet()
        {
            ScreenHost host = ShowExample();

            Click(simulate, host, host.Play, StyleNames.Booster, 1);
            string prompt = host.Play.Q<Toast>().Text;
            Tap(simulate, host, 7);

            Assert.That(prompt, Is.EqualTo(Copy.PickACoverToMark), "the prompt while Mark is on");
            Assert.That(Texts(host.Play, StyleNames.SheetChip), Is.EqualTo(new[] { "D5", "E5" }), "the sheet's cells for piece 7");
        }

        [Test]
        public void The_owner_s_Insight_picks_a_tarp_that_then_shows_its_colour_and_the_Insight_is_spent()
        {
            ScreenHost host = ShowExample();

            Click(simulate, host, host.Play, StyleNames.Booster, 0);
            string prompt = host.Play.Q<Toast>().Text;
            Tap(simulate, host, 7);

            Assert.That(prompt, Is.EqualTo(Copy.PickACover), "the prompt while Insight picks");
            Assert.That(TileOf(host, 7).Colour.HasValue, Is.True, "whether piece 7 shows its colour");
            Assert.That(Tiles(host), Has.Member(7), "the pieces after the peek: piece 7 stays");
            Assert.That(Texts(host.Play, StyleNames.BoosterCount), Is.EqualTo(new[] { "0" }), "the Insight's count once spent");
            VisualElement column = Plates(host.Play, StyleNames.Booster)[0].parent;
            Assert.That(ShownElements.IsShown(column.Q(className: StyleNames.Veil)), Is.True, "whether the spent Insight's column shows its veil, which fades it as one layer");
        }

        [Test]
        public void STILL_COVERED_keeps_the_prototype_s_box_and_moves_left_only_as_far_as_COVERED_needs_to_end_at_the_first_pill()
        {
            ScreenHost host = ShowExample();

            Paragraph caption = host.Play.Q<Paragraph>(className: StyleNames.LedgerCaption);
            PlateButton first = Plates(host.Play, StyleNames.Pill)[0];
            float wordEnds = caption.layout.x + caption.resolvedStyle.translate.x + caption.WidestLine;

            Assert.That(caption.layout.width, Is.EqualTo(50f).Within(0.01f), "the caption's box, the prototype's");
            Assert.That(caption.WidestLine, Is.GreaterThan(first.layout.x - caption.layout.x), "COVERED's width against the room before the first pill: wider, so the caption moves");
            Assert.That(wordEnds, Is.EqualTo(first.layout.x).Within(0.01f), "where COVERED ends, against where the first pill starts");
            Assert.That(ShownElements.IsShown(Plates(host.Play, StyleNames.Pill)[2].Q(className: StyleNames.Veil)), Is.True, "whether the yellow pill, at none, shows its veil");
            Assert.That(ShownElements.IsShown(first.Q(className: StyleNames.Veil)), Is.False, "whether the red pill, at one, shows a veil");
        }

        [Test]
        public void Cancel_stops_Insight_s_picking_and_so_does_Restart()
        {
            ScreenHost host = ShowExample();

            Click(simulate, host, host.Play, StyleNames.Booster, 0);
            List<string> picking = Texts(host.Play, StyleNames.BoosterCaption);
            Click(simulate, host, host.Play, StyleNames.Booster, 0);
            List<string> cancelled = Texts(host.Play, StyleNames.BoosterCaption);
            Tap(simulate, host, 7);
            bool peekedAfterCancel = TileOf(host, 7).Colour.HasValue;
            Click(simulate, host, host.Play, StyleNames.Booster, 0);
            Click(simulate, host, TopBar(host), StyleNames.Press4, 2);

            Assert.That(picking, Is.EqualTo(new[] { "CANCEL", "MARK" }), "the boosters' captions while Insight picks");
            Assert.That(cancelled, Is.EqualTo(new[] { "INSIGHT", "MARK" }), "the boosters' captions after Cancel");
            Assert.That(peekedAfterCancel, Is.False, "whether piece 7 shows its colour after a tap once picking was cancelled");
            Assert.That(Texts(host.Play, StyleNames.BoosterCaption), Is.EqualTo(new[] { "INSIGHT", "MARK" }), "the boosters' captions after Restart while picking");
            Assert.That(Texts(host.Play, StyleNames.BoosterCount), Is.EqualTo(new[] { "1" }), "the Insight's count, still unspent");
        }

        [Test]
        public void Rules_and_Back_keep_the_ledger_highlight_and_Restart_clears_it()
        {
            ScreenHost host = ShowExample();
            Click(simulate, host, host.Play, StyleNames.Pill, 1);

            host.ScriptShowRules();
            Settle(simulate, host);
            Click(simulate, host, host.Q(className: StyleNames.Rules), StyleNames.Press4);
            bool keptAfterBack = Plates(host.Play, StyleNames.Pill)[1].ClassListContains(StyleNames.ToneOn);
            Click(simulate, host, TopBar(host), StyleNames.Press4, 2);

            Assert.That(keptAfterBack, Is.True, "whether the blue pill shows picked after Rules and Back");
            Assert.That(Plates(host.Play, StyleNames.Pill)[1].ClassListContains(StyleNames.ToneOn), Is.False, "whether the blue pill shows picked after Restart");
            Assert.That(TileOf(host, 7).Faded, Is.False, "whether piece 7 is faded after Restart");
        }

        [Test]
        public void A_tarp_whose_marks_held_its_colour_leaves_a_ghost_with_the_tick_and_one_whose_marks_missed_leaves_none()
        {
            ScreenHost host = ShowExample();
            MarkPieceThree(host, place: 0);
            SlideAll(simulate, host, 0, 3);
            int tickedAfterRed = Ghosts(host).Count(ghost => ghost.Confirmed);
            int ghostsAfterRed = Ghosts(host).Count;

            Click(simulate, host, TopBar(host), StyleNames.Press4, 2);
            MarkPieceThree(host, place: 1);
            SlideAll(simulate, host, 0, 3);

            Assert.That(ghostsAfterRed, Is.GreaterThan(0), "the premise: the ghosts after the slides of 0 and 3");
            Assert.That(tickedAfterRed, Is.EqualTo(0), "the ghosts with a tick after the blue 3 left marked red alone");
            Assert.That(Ghosts(host).Count(ghost => ghost.Confirmed), Is.EqualTo(1), "the ghosts with a tick after the blue 3 left marked blue");
        }

        /// <summary>
        /// Both bands report the first layout; a relayout for the second would stop the drop before it began. The pieces
        /// drop from the top left, as the prototype's intro sorts them, by their top-left cell's row plus column, a tie in
        /// the order of their ids: a few frames and 120 ms in, each piece shows at least as much as every piece after it.
        /// </summary>
        [Test]
        public void Opening_the_Example_drops_its_pieces_in_from_the_top_left()
        {
            var navigator = new Navigator(LevelCatalogue.Load(new ResourcesLevelTexts(), TestForm.A));
            navigator.Open(0);
            var host = new ScreenHost(navigator, BuildKind.Development);
            rootVisualElement.Add(host);

            for (int frame = 0; frame < 3; frame++)
            {
                simulate.FrameUpdate();
            }

            host.Advance(120f);
            List<int> pieces = Tiles(host);
            List<int> order = BoardPicture.Of(Session(host)).Tiles
                .OrderBy(tile => tile.Box.Row.Value + tile.Box.Column.Value)
                .Select(tile => (int)tile.Piece.Value)
                .ToList();
            List<float> shown = order.Select(piece => TileOf(host, piece).Opacity).ToList();
            Assert.That(pieces.Count, Is.EqualTo(ExampleVehicles), "the pieces in the lot once it is laid out");
            Assert.That(pieces.Any(piece => TileOf(host, piece).Lift > 0f), Is.True, "whether a piece is still dropping in, a few frames into the level");
            Assert.That(shown[0], Is.GreaterThan(shown[shown.Count - 1]), "the premise: how much the first piece of the sweep shows, against the last");
            for (int place = 1; place < shown.Count; place++)
            {
                Assert.That(shown[place], Is.LessThanOrEqualTo(shown[place - 1] + 0.0001f), "how much piece " + order[place].ToString(System.Globalization.CultureInfo.InvariantCulture) + " shows, against piece "
                    + order[place - 1].ToString(System.Globalization.CultureInfo.InvariantCulture) + " before it in the sweep");
            }
        }

        /// <summary>On the Fold's inner screen the panel is 772 units wide: the dim of a lost level covers all of it, as the prototype's covers its screen.</summary>
        [Test]
        public void On_a_panel_wider_than_the_column_the_fail_dim_covers_the_whole_width()
        {
            panelSize = new Vector2(772, 800);
            ScreenHost host = ShowExample();

            SlideAll(simulate, host, FailingLine);

            Rect dim = host.Play.Q(className: StyleNames.Dim).worldBound;
            Assert.That(dim.xMin, Is.EqualTo(host.worldBound.xMin).Within(0.5f), "the dim's left edge, against the panel's");
            Assert.That(dim.xMax, Is.EqualTo(host.worldBound.xMax).Within(0.5f), "the dim's right edge, against the panel's");
        }

        /// <summary>The win card offers Next level only while another entry follows: in a catalogue of the Example alone its first plate reads LEVELS, with no arrow, and leaves to the list.</summary>
        [Test]
        public void The_win_card_of_the_last_entry_offers_no_next_level_and_its_Levels_plate_leaves_to_the_list()
        {
            ScreenHost host = Show(LevelCatalogue.Load(new ExampleAloneTexts(), TestForm.A));

            SlideAll(simulate, host, WinningLine);
            List<string> labels = Texts(Plates(host.Play, StyleNames.WinCard)[0], StyleNames.ButtonLabel);
            bool arrow = Plates(host.Play, StyleNames.WinCard)[0].Query<IconFigure>().ToList().Any(ShownElements.IsShown);
            ClickReading(simulate, host, host.Play, "LEVELS");

            Assert.That(labels, Is.EqualTo(new[] { "LEVELS", "PLAY AGAIN" }), "the win card's plates when no entry follows");
            Assert.That(arrow, Is.False, "whether the win card's first plate shows its arrow");
            Assert.That(Shows(host, StyleNames.LevelList), Is.True, "whether the level list shows after LEVELS");
            Assert.That(Shows(host, StyleNames.Play), Is.False, "whether the play screen shows after LEVELS");
        }

        [Test]
        public void Levels_on_the_fail_card_then_on_the_leave_card_returns_to_the_list()
        {
            ScreenHost host = ShowExample();
            SlideAll(simulate, host, FailingLine);

            ClickReading(simulate, host, Plates(host.Play, StyleNames.FailCard)[0], "LEVELS");
            ClickReading(simulate, host, LeaveCard(host), "LEVELS");

            Assert.That(Shows(host, StyleNames.LevelList), Is.True, "whether the level list shows after the leave card's LEVELS");
            Assert.That(Shows(host, StyleNames.Play), Is.False, "whether the play screen shows after it");
        }

        /// <summary>The play screen keeps its bays from one session to the next and lays them out again: a fail's full bays must not outlive it (a real stale-bays bug of the simple UI).</summary>
        [Test]
        public void Retry_empties_the_bays_and_the_free_line()
        {
            ScreenHost host = ShowExample();
            SlideAll(simulate, host, FailingLine);
            List<Swatch> before = host.Play.Scene.BayColours();
            List<string> freeBefore = Texts(host.Play, StyleNames.FreeLine);

            Click(simulate, host, Plates(host.Play, StyleNames.FailCard)[0], StyleNames.ToneAccent);

            Assert.That(before, Is.EqualTo(new[] { Swatch.Blue, Swatch.Blue, Swatch.Red, Swatch.Yellow }), "the bays' tokens before Retry");
            Assert.That(freeBefore, Is.EqualTo(new[] { "0 BAYS FREE" }), "the bays free before Retry");
            Assert.That(host.Play.Scene.BayColours(), Is.Empty, "the bays' tokens after Retry");
            Assert.That(Texts(host.Play, StyleNames.FreeLine), Is.EqualTo(new[] { "4 BAYS FREE" }), "the bays free after Retry");
        }

        /// <summary>The ring stands on what blocks the slide, piece 4, round its top and side, not on piece 5, which was tapped.</summary>
        [Test]
        public void The_bump_s_ring_stands_round_the_blocker_not_round_the_tapped_piece()
        {
            ScreenHost host = ShowExample();
            PieceFigure four = TileOf(host, 4);
            PieceFigure five = TileOf(host, 5);
            int depth = host.Play.Scene.Geometry.TryGet(out LotGeometry? lot) ? lot.Depth : 0;

            Tap(simulate, host, 5);

            Rect ring = host.Play.Scene.Q(className: StyleNames.Blocker).layout;
            Assert.That(ring.center.x, Is.EqualTo(four.X).Within(0.01f), "the ring's centre across, against piece 4's");
            Assert.That(ring.xMin, Is.EqualTo(four.X - (four.W / 2f) - 4f).Within(0.01f), "the ring's left, 4 units outside piece 4's");
            Assert.That(ring.yMin, Is.EqualTo(four.Y - (four.H / 2f) - 4f).Within(0.01f), "the ring's top, 4 units over piece 4's");
            Assert.That(ring.height, Is.EqualTo(four.H + depth + 8f).Within(0.01f), "the ring's height: piece 4's top and side, and 4 units each way");
            Assert.That(Mathf.Abs(ring.center.x - five.X), Is.GreaterThan(1f), "how far the ring's centre lies from piece 5's");
        }

        /// <summary>
        /// The Example's pillar, in cell 4 of its level text (row 0, column 4), stands centred in its cell, its side the
        /// geometry's, as the simple UI's geometry tests pinned it. (A pillar never stands on a piece's way out in a level
        /// that can be won, as the piece could never leave, so no shipped level bumps a piece into one.)
        /// </summary>
        [Test]
        public void The_Example_s_pillar_stands_centred_in_its_cell()
        {
            ScreenHost host = ShowExample();
            LotGeometry lot = host.Play.Scene.Geometry.TryGet(out LotGeometry? fitted) ? fitted : throw new AssertionException("No lot is laid out.");

            GridCell cell = BoardPicture.Of(Session(host)).Pillars.Single().Cell;
            PillarsFigure pillars = host.Play.Scene.PillarsShown;

            Assert.That(((int)cell.Row.Value, (int)cell.Column.Value), Is.EqualTo((0, 4)), "the premise: the pillar's cell, row and column");
            Assert.That(pillars.Centres, Is.EqualTo(new[] { CentreOf(lot, cell) }), "the centres of the pillars drawn");
            Assert.That(pillars.Side, Is.EqualTo((float)lot.PillarSide), "the side of the pillar drawn");
        }

        /// <summary>Piece 3 carries the Example's tag: once it has left, its ghost wears the tag's badge, and the tags still read "not R" under badge 1.</summary>
        [Test]
        public void After_the_tagged_tarp_leaves_its_ghost_wears_the_badge_and_the_tag_row_still_reads()
        {
            ScreenHost host = ShowExample();

            SlideAll(simulate, host, 0, 3);

            List<List<string>> badges = Ghosts(host).Select(ghost => ghost.Query<Label>().ToList().Select(label => label.text).ToList()).ToList();
            Assert.That(badges.Count, Is.EqualTo(2), "the ghosts: pieces 0 and 3 have left");
            Assert.That(badges.Count(labels => labels.SequenceEqual(new[] { "1" })), Is.EqualTo(1), "the ghosts whose tag reads 1");
            Assert.That(badges.Count(labels => labels.Count == 0), Is.EqualTo(1), "the ghosts with no tag");
            Assert.That(TagLines(host.Play), Is.EqualTo(new[] { "not R" }), "the tag row's words");
            Assert.That(Texts(host.Play.Q(className: StyleNames.Tags), StyleNames.BadgeNumber), Is.EqualTo(new[] { "1" }), "the tag row's badge");
        }

        /// <summary>
        /// Form A's Level 16 has an Ahead tag that says the colour is the same as ahead, Level 20 one that says it differs:
        /// the lot draws each link from the centre of the tagged piece's front cell to the centre of the cell ahead, with
        /// the equals sign, struck through on Level 20's.
        /// </summary>
        [TestCase(16, true)]
        [TestCase(20, false)]
        public void The_lot_draws_an_Ahead_tag_s_link_between_the_cells_centres_with_its_sign(int level, bool same)
        {
            ScreenHost host = ShowEntry(level);
            LotGeometry lot = host.Play.Scene.Geometry.TryGet(out LotGeometry? fitted) ? fitted : throw new AssertionException("No lot is laid out.");
            AheadLinkPicture picture = BoardPicture.Of(Session(host)).AheadLinks.Single();

            (Vector2 from, Vector2 to, bool drawnSame) = host.Play.Scene.LinksShown.Single();

            Assert.That(drawnSame, Is.EqualTo(same), "whether the link's sign says the same colour");
            Assert.That(from, Is.EqualTo(CentreOf(lot, picture.From)), "where the link starts: the centre of the tagged piece's front cell");
            Assert.That(to, Is.EqualTo(CentreOf(lot, picture.To)), "where the link ends: the centre of the cell ahead");
            Assert.That(ShownElements.IsShown(host.Play.Scene), Is.True, "whether the lot shows");
        }

        /// <summary>The yellow pill counts no tarp on the Example: tapped, it lights no tarp and dims none, as the ledger highlight's rule says.</summary>
        [Test]
        public void A_pill_at_none_lights_no_tarp()
        {
            ScreenHost host = ShowExample();

            Click(simulate, host, host.Play, StyleNames.Pill, 2);

            Assert.That(Texts(host.Play, StyleNames.PillCount)[2], Is.EqualTo("0"), "the premise: the yellow pill's count");
            Assert.That(Plates(host.Play, StyleNames.Pill)[2].ClassListContains(StyleNames.ToneOn), Is.True, "whether the yellow pill shows picked");
            Assert.That(TileOf(host, 3).Faded && TileOf(host, 7).Faded, Is.True, "whether both tarps are dimmed: neither could be yellow");
            Assert.That(host.Play.Scene.Query<BracketsFigure>().ToList().Sum(brackets => brackets.Boxes), Is.EqualTo(0), "the tarps the highlight outlines");
        }

        /// <summary>
        /// A change of the display (the Fold unfolding, a new safe area: here 100 units taken off the top) lays the lot out
        /// again, with what the player has turned on still on.
        /// </summary>
        [Test]
        public void A_new_safe_area_lays_the_lot_out_again_and_keeps_the_ledger_highlight()
        {
            ScreenHost host = ShowExample();
            MarkPieceThree(host, place: 1);
            Click(simulate, host, host.Play, StyleNames.Pill, 0);
            int cellBefore = host.Play.Scene.Geometry.TryGet(out var before) ? before.Cell : 0;

            host.Pad(SafeInsets.ToPanel(
                new PixelSize(new HorizontalPixels(360), new VerticalPixels(800)),
                new PixelRect(new HorizontalPixels(0), new VerticalPixels(0), new PixelSize(new HorizontalPixels(360), new VerticalPixels(700))),
                new PanelSize(new HorizontalPanelUnits(360), new VerticalPanelUnits(800))));
            Settle(simulate, host);

            Assert.That(host.Play.Scene.Geometry.TryGet(out var after) ? after.Cell : 0, Is.LessThan(cellBefore), "the cell once the top took 100 units: the lot was laid out again");
            Assert.That(Plates(host.Play, StyleNames.Pill)[0].ClassListContains(StyleNames.ToneOn), Is.True, "whether the red pill still shows picked");
            Assert.That(TileOf(host, 3).Faded, Is.True, "whether piece 3 is faded: marked blue only, so still not red");
            Assert.That(TileOf(host, 7).Faded, Is.False, "whether piece 7 is faded: unmarked, so still lit for red");
        }

        /// <summary>
        /// Unfolding the Fold mid-level turns the cover screen's column into design B's square (Q174): the lot is fitted
        /// again, larger, with the pencil mark, the ledger's highlight and Insight's pick still on.
        /// </summary>
        [Test]
        public void Unfolding_mid_level_lays_the_screen_out_as_B_s_square_and_keeps_the_mark_the_highlight_and_the_pick()
        {
            ScreenHost host = ShowExample();
            MarkPieceThree(host, place: 1);
            Click(simulate, host, host.Play, StyleNames.Pill, 0);
            Click(simulate, host, host.Play, StyleNames.Booster, 0);
            int cellBefore = host.Play.Scene.Geometry.TryGet(out var before) ? before.Cell : 0;

            panelSize = new Vector2(772, 800);
            Settle(simulate, host);

            Assert.That(host.ClassListContains(StyleNames.LayoutSquare), Is.True, "whether the screens show design B's square once unfolded");
            Assert.That(host.Play.Scene.Geometry.TryGet(out var after) ? after.Cell : 0, Is.GreaterThan(cellBefore), "the cell once unfolded: the lot was fitted again");
            Assert.That(Plates(host.Play, StyleNames.Pill)[0].ClassListContains(StyleNames.ToneOn), Is.True, "whether the red pill still shows picked");
            Assert.That(TileOf(host, 3).Faded, Is.True, "whether piece 3 is faded: marked blue only, so still not red");
            Assert.That(TileOf(host, 7).Faded, Is.False, "whether piece 7 is faded: unmarked, so still lit for red");
            Assert.That(Texts(host.Play, StyleNames.BoosterCaption), Is.EqualTo(new[] { "CANCEL", "MARK" }), "the boosters' captions: Insight still picks");
        }

        /// <summary>
        /// Upright on the inner screen the fold runs down the middle (Q174): the fail card stands in the lane on the lot's
        /// side of the fold's band, its buttons with it, where a lane centred over the lot would have crossed the band.
        /// </summary>
        [Test]
        public void Upright_on_the_inner_screen_the_fail_card_stands_on_the_lot_s_side_of_the_fold()
        {
            ScreenHost host = ShowExample();
            panelSize = new Vector2(772, 800);
            Settle(simulate, host);

            SlideAll(simulate, host, FailingLine);

            Rect card = Plates(host.Play, StyleNames.FailCard)[0].worldBound;
            float band = (772 / 2f) - (WindowShape.FoldBand / 2f);
            Assert.That(host.ClassListContains(StyleNames.LayoutSquare), Is.True, "whether the screens show design B's square");
            Assert.That(card.xMax, Is.LessThanOrEqualTo(band + 0.5f), "the fail card's right edge, short of the fold's band at " + band);
            Assert.That(card.xMin, Is.GreaterThan(0f), "the fail card's left edge, on the screen");
        }

        /// <summary>A finger drifts a few units, under the move threshold, before the long press fires; the tarp goes back to rest.</summary>
        [Test]
        public void A_long_press_that_drifts_a_little_leaves_the_tarp_at_rest()
        {
            ScreenHost host = ShowExample();
            PieceFigure tarp = TileOf(host, 3);
            var rest = new Vector2(tarp.X, tarp.Y);

            host.Play.Scene.ScriptDown(new PieceId(3));
            host.Play.Scene.ScriptMoveBy(new Vector2(0f, 4f));
            for (int step = 0; step < 12; step++)
            {
                simulate.FrameUpdate(0.05);
            }

            host.Play.Scene.ScriptUp();
            Settle(simulate, host);

            Assert.That(Shows(host.Play, StyleNames.Sheet), Is.True, "whether the long press opened the sheet");
            Assert.That(new Vector2(tarp.X, tarp.Y), Is.EqualTo(rest), "piece 3's place after the long press, against its rest");
        }

        [Test]
        public void A_long_press_on_a_piece_without_a_tarp_opens_no_sheet()
        {
            ScreenHost host = ShowExample();

            Hold(simulate, host, 4);

            Assert.That(Shows(host.Play, StyleNames.Sheet), Is.False, "whether the sheet opened for piece 4, which wears no tarp");
            Assert.That(Tiles(host), Is.EqualTo(Enumerable.Range(0, ExampleVehicles)), "the pieces after the press: none left");
        }

        [Test]
        public void A_ledger_pill_outlines_the_tarps_that_could_be_its_colour_by_their_marks_and_a_second_tap_clears_it()
        {
            ScreenHost host = ShowExample();
            Hold(simulate, host, 3);
            Click(simulate, host, host.Play, StyleNames.SheetColour, 1);
            Click(simulate, host, Plates(host.Play, StyleNames.Sheet)[0], StyleNames.ToneAccent);

            Click(simulate, host, host.Play, StyleNames.Pill, 0);
            bool redOn = Plates(host.Play, StyleNames.Pill)[0].ClassListContains(StyleNames.ToneOn);
            bool three = TileOf(host, 3).Faded;
            bool seven = TileOf(host, 7).Faded;
            Click(simulate, host, host.Play, StyleNames.Pill, 0);

            Assert.That(redOn, Is.True, "whether the red pill shows picked");
            Assert.That(three, Is.True, "whether piece 3 is faded, as one layer: marked blue only, so not red");
            Assert.That(seven, Is.False, "whether piece 7 is faded: unmarked, so it could be red");
            Assert.That(Plates(host.Play, StyleNames.Pill)[0].ClassListContains(StyleNames.ToneOn), Is.False, "whether the red pill shows picked after a second tap");
            Assert.That(TileOf(host, 3).Faded, Is.False, "whether piece 3 is faded once the highlight is off");
            Assert.That(TileOf(host, 3).resolvedStyle.opacity, Is.EqualTo(1f).Within(0.01f), "piece 3's opacity once the highlight is off");
        }

        [Test]
        public void The_development_line_names_the_Example_its_par_and_its_cell()
        {
            ScreenHost host = ShowExample();

            List<string> line = Texts(host, StyleNames.DevLine);

            Assert.That(line.Count, Is.EqualTo(1), "the development lines");
            Assert.That(line[0], Does.StartWith("example | par 3 | "), "the development line's start");
            Assert.That(line[0], Does.EndWith(" | cell 55"), "the development line's end");
        }

        /// <summary>The ghosts in the lot: what each piece that has left a covered level leaves behind.</summary>
        private static List<GhostFigure> Ghosts(ScreenHost host) => host.Play.Scene.Query<GhostFigure>().ToList();

        /// <summary>The session in play.</summary>
        private static GameSession Session(ScreenHost host) =>
            host.Navigator.Screen is AppScreen.Playing playing ? playing.Session : throw new AssertionException("No level is in play.");

        /// <summary>The centre of the cell in the laid-out lot.</summary>
        private static Vector2 CentreOf(LotGeometry lot, GridCell cell)
        {
            PanelRect rect = lot.CellRect(cell);
            return new Vector2(rect.X.Value + (lot.Cell / 2f), rect.Y.Value + (lot.Cell / 2f));
        }

        /// <summary>Marks piece 3's tarp with the sheet's colour at this place alone (0 red, 1 blue, 2 yellow) and closes the sheet.</summary>
        private void MarkPieceThree(ScreenHost host, int place)
        {
            Hold(simulate, host, 3);
            Click(simulate, host, host.Play, StyleNames.SheetColour, place);
            Click(simulate, host, Plates(host.Play, StyleNames.Sheet)[0], StyleNames.ToneAccent);
        }

        /// <summary>The play screen's top bar: Home, the plate, Rules and Restart.</summary>
        private static VisualElement TopBar(ScreenHost host) => host.Play.Q(className: StyleNames.TopBar) ?? throw new AssertionException("The play screen has no top bar.");

        /// <summary>The place, among the shown accent plates, of the one that reads the label.</summary>
        private static int PlatesBefore(ScreenHost host, string label)
        {
            List<PlateButton> plates = Plates(host.Play, StyleNames.ToneAccent);
            for (int index = 0; index < plates.Count; index++)
            {
                if (Texts(plates[index], StyleNames.ButtonLabel).Contains(label))
                {
                    return index;
                }
            }

            throw new AssertionException("No shown plate reads " + label + ".");
        }

        private ScreenHost ShowExample() => ShowEntry(0);

        /// <summary>The screens over form A's shipped catalogue with its entry at this place open: the Example at 0, Level n at n.</summary>
        private ScreenHost ShowEntry(int index) => Show(LevelCatalogue.Load(new ResourcesLevelTexts(), TestForm.A), index);

        /// <summary>The screens of a development build over the catalogue, with its entry at this place open, every motion played out.</summary>
        private ScreenHost Show(CatalogueResult catalogue, int index = 0)
        {
            var navigator = new Navigator(catalogue);
            navigator.Open(index);
            var host = new ScreenHost(navigator, BuildKind.Development);
            rootVisualElement.Add(host);
            Settle(simulate, host);
            return host;
        }

        /// <summary>The shipped Example alone: the presentation file lists no level, so the catalogue's one entry is the Example.</summary>
        private sealed class ExampleAloneTexts : ILevelTexts
        {
            private const string NoLevels = "{\"format\":\"pc-presentation\",\"formatVersion\":1,\"game\":\"Jam\",\"levels\":[],\"packId\":\"greybox-jam-1-a\"}";

            public Option<string> Read(LevelTextName name) => name switch
            {
                LevelTextName.Presentation => Option.Some(NoLevels),
                LevelTextName.Example => new ResourcesLevelTexts().Read(name),
                _ => Option.None<string>(),
            };
        }
    }

    /// <summary>The navigator a play view's screen host drives, for the tests' reads of the session.</summary>
    internal static class PlayViewNavigator
    {
        public static Navigator Navigator(this PlayView play) =>
            play.GetFirstAncestorOfType<ScreenHost>() is { } host ? host.Navigator : throw new AssertionException("The play view is in no screen host.");
    }
}
