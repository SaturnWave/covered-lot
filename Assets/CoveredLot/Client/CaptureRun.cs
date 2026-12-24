using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CoveredLot.Client.Chrome;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Core.Settings;
using CoveredLot.Core.Testing;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client
{
    /// <summary>
    /// The design's captures, a development run (DevRun.Captures, Covered Lot v2): the screens are driven through the
    /// states the prototype's captures show, and each is rendered to a texture of the Pixel 9 Pro Fold's cover screen
    /// (1080 x 2424) and saved as a PNG in the app's data folder, under captures: the first launch, typed; a tester's
    /// home and Level 1; the owner's home with its LEVELS plate and the level list that plate shows (Q179), the
    /// Example, Levels 2, 14 and 32 of form A (the prototype's Levels 1, 3 and 4); on the Example, the slide's hint, a
    /// bump, a slide armed, a flight, a landing, a tarp yanked, a clear, a fail with its card, the mark sheet, marks on
    /// a tarp, the ledger highlight, Insight's pick and peek, Mark, and a win with its card; and the rules. Each host
    /// it shows plays from a save in a folder of its own, so the install's save is never touched. Then the forms'
    /// captures (Q174): at each window the game lays out for, from the cover screen to a tablet held sideways, a
    /// tester's home, the owner's home and list, Levels 76 and 83, the Example and its fail card, each PNG named after
    /// its window. Last, the store's phone screenshots, at 1080 x 1920 (Q200). A release build never runs it.
    /// </summary>
    public static class CaptureRun
    {
        /// <summary>The cover screen with the insets the prototype draws: a 30-unit status bar and 22 units for the home indicator.</summary>
        private static readonly Window Prototype = new("prototype", 1080, 2424, top: 90, bottom: 66);

        /// <summary>
        /// The windows of the forms' captures, with the sizes and insets of the designs Q173 showed (docs/design-q173/tools/
        /// jobs.mjs): the cover screen and the letterboxed inner screen as the Fold measured them; the inner screen upright and
        /// sideways with the taskbar measured sideways; the split's handle and the tablets' taskbars estimated.
        /// </summary>
        internal static readonly Window[] FormWindows =
        {
            new("cover", 1080, 2424, top: 153, bottom: 0),
            new("split", 1065, 2152, top: 65, bottom: 140),
            new("inner-up", 2076, 2152, top: 0, bottom: 140),
            new("inner-side", 2152, 2076, top: 0, bottom: 135),
            new("letterboxed", 2076, 2076, top: 0, bottom: 136),
            new("tablet-up", 1600, 2560, top: 0, bottom: 128),
            new("tablet-side", 2560, 1600, top: 0, bottom: 80),
        };

        /// <summary>
        /// Three real windows that no design was drawn in, for the pages printed on paper: an older foldable's inner screen held
        /// upright and a 4:3 tablet held sideways, both narrower for their height than the drawn ones, and a 16:10 tablet whose
        /// bars take more.
        /// </summary>
        private static readonly Window[] OtherWindows =
        {
            new("narrow-inner", 1812, 2176, top: 65, bottom: 131),
            new("tablet-4-3", 2048, 1536, top: 46, bottom: 92),
            new("tablet-with-bars", 1920, 1200, top: 36, bottom: 90),
        };

        /// <summary>
        /// The window of the store's phone screenshots (Q200): 1080 x 1920, the 9:16 Play asks of a game's screenshots, with
        /// no insets, as the game shows full screen.
        /// </summary>
        private static readonly Window Store = new("store", 1080, 1920, top: 0, bottom: 0);

        /// <summary>The store's screenshots' tester: a code of form A, whose first character's place in the alphabet is even.</summary>
        private const string StoreTester = "A7Q2MJ";

        /// <summary>
        /// The names of Level 76's store shots after two, four and six taps, written out: the Client formats no number
        /// (UnityChecks).
        /// </summary>
        private static readonly ReadOnlyArray<string> AfterTaps = ReadOnlyArray.Of("store-4-level-76-tap-2", "store-4-level-76-tap-4", "store-4-level-76-tap-6");

        public static IEnumerator Run(UIDocument document, string folder)
        {
            Directory.CreateDirectory(folder);
            PanelSettings panel = PanelOf(document);
            RenderTexture texture = ShowIn(panel, Prototype);
            var shot = new Shooter(texture, folder);
            yield return null;

            ScreenHost tester = Host(document, Saves(Path.Combine(folder, "save-tester"), Option.None<TestSave>()), Prototype);
            yield return Wait(0.8f);
            yield return shot.Take("01-first-launch");
            tester.FirstLaunch.Code.value = "K7Q2M";
            yield return Wait(0.3f);
            yield return shot.Take("01b-first-launch-typing");
            tester.FirstLaunch.Code.value = "K7Q2MU";
            Press(tester.FirstLaunch, StyleNames.PlayButton);
            yield return Wait(1.6f);
            yield return AtRest(tester.Home, StyleNames.PlayButton);
            yield return shot.Take("02-home");
            Press(tester.Home, StyleNames.PlayButton);
            yield return Wait(1.8f);
            yield return shot.Take("03b-tester-level-1");

            ScreenHost owner = Host(document, Saves(Path.Combine(folder, "save-owner"), Option.Some(TestSave.Start(new TestPlayer.Owner(TestForm.A)))), Prototype);
            yield return OwnersHomeThenList(owner, shot, "08-owner-home", "08-owner-list");
            foreach ((int entry, string name) in new[] { (2, "03-level-2"), (0, "04-example"), (14, "05-level-14"), (32, "06-level-32") })
            {
                OpenEntry(owner, entry);
                yield return Wait(1.8f);
                yield return Still(owner);
                yield return shot.Take(name);
            }

            owner.ScriptShowRules();
            yield return Wait(0.8f);
            yield return shot.Take("07-rules");
            owner.ScriptHideRules();

            OpenEntry(owner, 0);
            yield return Wait(1.8f);
            Stage.LotScene scene = owner.Play.Scene;
            Tap(scene, 0);
            yield return Wait(0.25f);
            yield return shot.Take("10-hint-toast");
            yield return Wait(1.6f);
            Tap(scene, 5);
            yield return Wait(0.32f);
            yield return shot.Take("11-bump");
            yield return Wait(1.6f);
            yield return Slide(scene, 0, new Vector2(0f, -45f), hold: 0.12f, shot, "12-drag-armed");
            yield return Wait(0.16f);
            yield return shot.Take("13-exit-flight");
            yield return Wait(1.4f);
            yield return Still(owner);
            yield return shot.Take("14-landed");
            yield return Slide(scene, 3, new Vector2(0f, 45f), hold: 0.06f, null, string.Empty);
            yield return Wait(0.42f);
            yield return shot.Take("15-tarp-yank");
            yield return Wait(0.9f);
            yield return Slide(scene, 4, new Vector2(45f, 0f), hold: 0.06f, null, string.Empty);
            yield return Wait(0.7f);
            yield return shot.Take("17-clear-burst");
            yield return Wait(1.5f);
            yield return Still(owner);
            yield return shot.Take("18-after-clear");

            OpenEntry(owner, 0);
            yield return Wait(1.8f);
            foreach (int piece in new[] { 0, 3, 1 })
            {
                yield return Slide(scene, piece, Away(piece), hold: 0.04f, null, string.Empty);
                yield return Wait(1.4f);
            }

            yield return Slide(scene, 8, Away(8), hold: 0.04f, null, string.Empty);
            yield return Wait(0.9f);
            yield return shot.Take("20-fail-flash");
            yield return Wait(1.6f);
            yield return Still(owner);
            yield return shot.Take("21-fail-card");

            OpenEntry(owner, 0);
            yield return Wait(1.8f);
            scene.ScriptDown(new PieceId(3));
            yield return Wait(0.7f);
            scene.ScriptUp();
            yield return Wait(0.6f);
            yield return Still(owner);
            yield return shot.Take("30-mark-sheet");
            PressAll(owner.Play, StyleNames.SheetColour, 0, 2);
            yield return Wait(0.3f);
            yield return shot.Take("31-mark-sheet-marked");
            PressDone(owner.Play);
            yield return Wait(0.6f);
            yield return Still(owner);
            yield return shot.Take("32-marks-on-tarp");
            PressAll(owner.Play, StyleNames.Pill, 1);
            yield return Wait(0.4f);
            yield return shot.Take("33-ledger-highlight");
            PressAll(owner.Play, StyleNames.Pill, 1);
            yield return Wait(0.3f);
            PressAll(owner.Play, StyleNames.Booster, 0);
            yield return Wait(0.5f);
            yield return shot.Take("34-insight-pick");
            Tap(scene, 7);
            yield return Wait(0.7f);
            yield return shot.Take("35-insight-peek");
            PressAll(owner.Play, StyleNames.Booster, 1);
            yield return Wait(0.4f);
            yield return shot.Take("36-mark-mode");
            PressAll(owner.Play, StyleNames.Booster, 1);

            OpenEntry(owner, 0);
            yield return Wait(1.8f);
            foreach (int piece in new[] { 0, 3, 4, 2, 8, 5, 1, 6, 7 })
            {
                yield return Slide(scene, piece, Away(piece), hold: 0.04f, null, string.Empty);
                yield return Wait(0.45f);
            }

            yield return Told(scene);
            yield return Wait(0.3f);
            yield return shot.Take("40-win-sequence");
            yield return Wait(2.5f);
            yield return Still(owner);
            yield return shot.Take("41-win-card");

            foreach (Window window in FormWindows)
            {
                RenderTexture shown = ShowIn(panel, window);
                texture.Release();
                texture = shown;
                yield return null;
                yield return null;
                yield return Forms(document, new Shooter(shown, folder), folder, window);
            }

            RenderTexture storeTexture = ShowIn(panel, Store);
            texture.Release();
            texture = storeTexture;
            yield return null;
            yield return null;
            yield return StoreShots(document, new Shooter(storeTexture, folder), folder);

            Debug.Log("CaptureRun: saved the design's captures in " + folder);
            Finished = true;
        }

        /// <summary>
        /// One window's captures of the forms (Q174): a tester's home with Level 5 next, the owner's home and the level list
        /// its LEVELS plate shows (Q179), Level 76 (covered), Level 83 (no covers) and the Example, settled, and the Example's
        /// fail card, reached as shots 20 and 21 reach it.
        /// </summary>
        private static IEnumerator Forms(UIDocument document, Shooter shot, string folder, Window window)
        {
            if (TesterCode.Parse("K7Q2MU").TryGet(out TesterCode? code))
            {
                TestSave playing = TestSave.Of(new TestPlayer.Tester(code), new LevelNumber(5));
                ScreenHost tester = Host(document, Saves(Path.Combine(folder, "save-tester-" + window.Name), Option.Some(playing)), window);
                yield return Wait(1.2f);
                yield return AtRest(tester.Home, StyleNames.PlayButton);
                yield return shot.Take(window.Name + "-home");
            }

            ScreenHost owner = Host(document, Saves(Path.Combine(folder, "save-owner-" + window.Name), Option.Some(TestSave.Start(new TestPlayer.Owner(TestForm.A)))), window);
            yield return OwnersHomeThenList(owner, shot, window.Name + "-owner-home", window.Name + "-owner-list");
            foreach ((int entry, string name) in new[] { (76, "level-76"), (83, "level-83"), (0, "example") })
            {
                OpenEntry(owner, entry);
                yield return Wait(1.8f);
                yield return Still(owner);
                yield return shot.Take(window.Name + "-" + name);
            }

            Stage.LotScene scene = owner.Play.Scene;
            foreach (int piece in new[] { 0, 3, 1 })
            {
                yield return Slide(scene, piece, Away(piece), hold: 0.04f, null, string.Empty);
                yield return Wait(1.4f);
            }

            yield return Slide(scene, 8, Away(8), hold: 0.04f, null, string.Empty);
            yield return Wait(2.5f);
            yield return Still(owner);
            yield return shot.Take(window.Name + "-example-fail-card");
        }

        /// <summary>
        /// The owner's home (Q179), where their save starts, PLAY at rest, then the level list its LEVELS plate shows, settled:
        /// the list's capture shows the home again if no LEVELS shows.
        /// </summary>
        private static IEnumerator OwnersHomeThenList(ScreenHost owner, Shooter shot, string home, string list)
        {
            yield return Wait(1.2f);
            yield return AtRest(owner.Home, StyleNames.PlayButton);
            yield return shot.Take(home);
            Press(owner.Home, StyleNames.HomeLevels);
            yield return Wait(0.8f);
            yield return Still(owner);
            yield return shot.Take(list);
        }

        /// <summary>
        /// Whether a command line asks for a captures run: these (`-covered-lot-run captures`), the tickets'
        /// (`-covered-lot-run ticket-captures`), the league's (`-covered-lot-run league-captures`), the duels'
        /// (`-covered-lot-run duel-captures`), the shop's (`-covered-lot-run shop-captures`) or those of what stands around the
        /// levels (`-covered-lot-run meta-captures`).
        /// </summary>
        public static bool RequestedOn(IReadOnlyList<string> arguments) =>
            Core.Development.DevRuns.OnCommandLine(arguments).TryGet(out Core.Development.DevRun run)
            && run is Core.Development.DevRun.Captures or Core.Development.DevRun.TicketCaptures or Core.Development.DevRun.LeagueCaptures
                or Core.Development.DevRun.DuelCaptures or Core.Development.DevRun.ShopCaptures or Core.Development.DevRun.MetaCaptures;

        /// <summary>Whether the captures run has saved its last capture: the editor's launcher then ends Play mode and the editor.</summary>
        public static bool Finished { get; internal set; }

        /// <summary>
        /// Takes a run's captures in each window of the forms' captures and in the three others, the panel rendering to a texture
        /// of the window's own size.
        /// </summary>
        internal static IEnumerator InEachWindow(UIDocument document, string folder, System.Func<Shooter, Window, IEnumerator> captures)
        {
            Directory.CreateDirectory(folder);
            PanelSettings panel = PanelOf(document);
            foreach (Window window in FormWindows.Concat(OtherWindows))
            {
                RenderTexture before = panel.targetTexture;
                RenderTexture shown = ShowIn(panel, window);
                if (before != null)
                {
                    before.Release();
                }

                yield return null;
                yield return null;
                yield return captures(new Shooter(shown, folder), window);
            }

            Debug.Log("The captures are saved in " + folder);
            Finished = true;
        }

        /// <summary>The document's panel from now on, made for the captures: it renders to the texture it is given next, cleared each frame.</summary>
        internal static PanelSettings PanelOf(UIDocument document)
        {
            PanelSettings panel = Object.Instantiate(document.panelSettings);
            panel.clearColor = true;
            document.panelSettings = panel;
            return panel;
        }

        /// <summary>Has the panel render to a new texture of this window's size, in the units the game has in such a window. The caller releases the texture.</summary>
        private static RenderTexture ShowIn(PanelSettings panel, Window window)
        {
            RenderTexture shown = window.NewTexture();
            panel.targetTexture = shown;
            PanelFit.To(panel, window.Scale);

            return shown;
        }

        /// <summary>The way out for each of the Example's pieces: up for the ones facing north, and so on (its level text).</summary>
        private static Vector2 Away(int piece) => piece switch
        {
            0 or 5 or 6 => new Vector2(0f, -45f),
            3 => new Vector2(0f, 45f),
            7 => new Vector2(-45f, 0f),
            _ => new Vector2(45f, 0f),
        };

        /// <summary>
        /// A host for the navigator on the document, padded for the window's safe area as the game pads it.
        /// </summary>
        internal static ScreenHost Host(UIDocument document, Navigator navigator, Window window) =>
            Host(document, ScreenHost.ForCaptures(navigator), window);

        /// <summary>
        /// A host as a release build makes it, padded as <see cref="Host(UIDocument, Navigator, Window)"/> pads it: no
        /// development line, no tester code, and the settings' privacy policy plate, whose link opens nothing here.
        /// </summary>
        internal static ScreenHost ReleaseHost(UIDocument document, Navigator navigator, Window window) =>
            Host(document, new ScreenHost(navigator, BuildKind.Release, TesterIdentity.Hidden, Option.Some("https://example.com/privacy"), _ => { }), window);

        /// <summary>Puts these screens on the document, alone, and pads them for the window.</summary>
        internal static ScreenHost Host(UIDocument document, ScreenHost host, Window window)
        {
            VisualElement root = document.rootVisualElement;
            root.Clear();
            root.Add(host);
            host.Pad(window.Scale.InsetsOf(window.Size, window.SafeArea));
            return host;
        }

        /// <summary>
        /// The store's screenshots (Q200), as a tester of form A sees the game in the closed test's release build
        /// (<see cref="ReleaseHost"/>), sliding by tap, with every level before the next one won (<see cref="Cleared"/>):
        /// the home with Level 24 next and Level 24 in play, covered; Level 76, covered, as it opens and after two, four and
        /// six taps, of which the ones on blocked pieces bump; the rules over it; and the settings, with the privacy policy's
        /// plate, for the user to see where it sits. Form A covers the first board of each couple and form B the second, so
        /// both levels show their tarps only in form A.
        /// </summary>
        private static IEnumerator StoreShots(UIDocument document, Shooter shot, string folder)
        {
            if (!(TesterCode.Parse(StoreTester).TryGet(out TesterCode? code) && code.Form == TestForm.A))
            {
                Debug.LogError("CaptureRun: the store's tester code " + StoreTester + " is not a code of form A, so the store's screenshots were not taken.");
                yield break;
            }

            PlaySettings byTap = PlaySettings.Default.WithSlideBy(SlideBy.Tap);
            TestSave AtLevel(int next) => Cleared(TestSave.Of(new TestPlayer.Tester(code), new LevelNumber(next)), next).WithSettings(byTap);

            ScreenHost early = ReleaseHost(document, Saves(Path.Combine(folder, "save-store-24"), Option.Some(AtLevel(24))), Store);
            yield return Wait(1.2f);
            yield return AtRest(early.Home, StyleNames.PlayButton);
            yield return shot.Take("store-1-home");
            Press(early.Home, StyleNames.PlayButton);
            yield return Wait(1.8f);
            yield return Still(early);
            yield return shot.Take("store-2-level-24");

            ScreenHost late = ReleaseHost(document, Saves(Path.Combine(folder, "save-store-76"), Option.Some(AtLevel(76))), Store);
            yield return Wait(1.2f);
            Press(late.Home, StyleNames.PlayButton);
            yield return Wait(1.8f);
            yield return Still(late);
            yield return shot.Take("store-3-level-76");
            Stage.LotScene scene = late.Play.Scene;
            for (int piece = 0; piece < 6; piece++)
            {
                Tap(scene, piece);
                yield return Wait(1.0f);
                if (piece % 2 == 1)
                {
                    yield return Still(late);
                    yield return shot.Take(AfterTaps[piece / 2]);
                }
            }

            late.ScriptShowRules();
            yield return Wait(0.8f);
            yield return shot.Take("store-5-rules");
            late.ScriptHideRules();

            ScreenHost release = ReleaseHost(document, Saves(Path.Combine(folder, "save-store-settings"), Option.Some(AtLevel(24))), Store);
            yield return Wait(1.2f);
            Press(release.Home, StyleNames.HomeSettings);
            yield return Wait(1.0f);
            yield return Still(release);
            yield return shot.Take("store-6-settings");
        }

        /// <summary>
        /// The save with each level before <paramref name="next"/> won, so the home's cells show their stars as a player who
        /// reached it has them: three, and two on Level 2 and every fifth level after it.
        /// </summary>
        private static TestSave Cleared(TestSave save, int next)
        {
            for (int level = 1; level < next; level++)
            {
                save = save.WithLevelWon(new LevelNumber(level), level % 5 == 2 ? StarRating.Two : StarRating.Three);
            }

            return save;
        }

        private static Navigator Saves(string folder, Option<TestSave> save)
        {
            Directory.CreateDirectory(folder);
            var saves = new FileTestSaves(folder);
            if (save.TryGet(out TestSave? kept))
            {
                saves.Write(kept);
            }
            else
            {
                File.Delete(Path.Combine(folder, FileTestSaves.FileName));
            }

            return new Navigator(saves, pack => LevelCatalogue.Load(new ResourcesLevelTexts(), pack), OwnerCode.Shipped);
        }

        private static void OpenEntry(ScreenHost host, int entry)
        {
            host.Navigator.Open(entry);
            host.Repaint();
        }

        private static void Tap(Stage.LotScene scene, int piece)
        {
            scene.ScriptDown(new PieceId((byte)piece));
            scene.ScriptUp();
        }

        internal static IEnumerator Slide(Stage.LotScene scene, int piece, Vector2 by, float hold, Shooter? shot, string name)
        {
            scene.ScriptDown(new PieceId((byte)piece));
            for (int step = 1; step <= 8; step++)
            {
                scene.ScriptMoveBy(by * (step / 8f));
                yield return null;
            }

            yield return Wait(hold);
            if (shot is not null)
            {
                yield return shot.Take(name);
            }

            scene.ScriptUp();
        }

        private static void Press(VisualElement view, string className)
        {
            if (view.Q<PlateButton>(className: className) is { } button)
            {
                button.ScriptPress();
            }
        }

        internal static void PressAll(VisualElement view, string className, params int[] places)
        {
            List<PlateButton> buttons = view.Query<PlateButton>(className: className).ToList();
            foreach (int place in places)
            {
                if (place < buttons.Count)
                {
                    buttons[place].ScriptPress();
                }
            }
        }

        private static void PressDone(VisualElement view)
        {
            if (view.Q<PlateButton>(className: StyleNames.Sheet) is { } sheet)
            {
                List<PlateButton> buttons = sheet.Query<PlateButton>(className: StyleNames.ToneAccent).ToList();
                buttons[buttons.Count - 1].ScriptPress();
            }
        }

        internal static WaitForSecondsRealtime Wait(float seconds) => new(seconds);

        /// <summary>
        /// Waits until the scene has told the level's end (6 s at most): the prototype's capture of the win shows its card
        /// 0.3 s after that, up, its stars still to come, the pieces still dropping back in.
        /// </summary>
        private static IEnumerator Told(Stage.LotScene scene)
        {
            float started = Time.realtimeSinceStartup;
            while (!scene.Ended && Time.realtimeSinceStartup - started < 6f)
            {
                yield return null;
            }
        }

        /// <summary>
        /// Waits until the pulsing plate of the class stands at rest, its scale back to 100% (2.5 s at most): PLAY grows to
        /// 103% and back over 1.7 s, and the prototype's capture of the home screen caught it at rest.
        /// </summary>
        internal static IEnumerator AtRest(VisualElement view, string className)
        {
            float started = Time.realtimeSinceStartup;
            while (view.Q<PlateButton>(className: className) is { } plate
                && Mathf.Abs(plate.resolvedStyle.scale.value.x - 1f) > 0.0008f
                && Time.realtimeSinceStartup - started < 2.5f)
            {
                yield return null;
            }
        }

        /// <summary>
        /// Waits until every motion of the host's screens has played out, for a capture of a settled screen: the clocks step
        /// at most 100 ms a frame, so in a slow batch-mode editor they fall behind the real time the waits count. Six
        /// seconds at most, for a screen that never stills.
        /// </summary>
        internal static IEnumerator Still(ScreenHost host)
        {
            float started = Time.realtimeSinceStartup;
            while (!host.IsIdle && Time.realtimeSinceStartup - started < 6f)
            {
                yield return null;
            }
        }

        /// <summary>
        /// A window the captures render to: its size in pixels, and its safe area's insets at the top and the bottom in
        /// pixels, which the game gets as Unity gives a safe area, from the window's bottom left.
        /// </summary>
        internal sealed class Window
        {
            public Window(string name, int width, int height, int top, int bottom)
            {
                Name = name;
                Size = new PixelSize(new HorizontalPixels(width), new VerticalPixels(height));
                SafeArea = new PixelRect(
                    new HorizontalPixels(0),
                    new VerticalPixels(bottom),
                    new PixelSize(new HorizontalPixels(width), new VerticalPixels(height - bottom - top)));
            }

            /// <summary>What the window's PNGs are named after.</summary>
            public string Name { get; }

            public PixelSize Size { get; }

            public PixelRect SafeArea { get; }

            /// <summary>The units that the game's panel has in it.</summary>
            public PanelScale Scale => PanelScale.For(Size, SafeArea);

            /// <summary>A render texture of the window's size, created; its owner releases it.</summary>
            public RenderTexture NewTexture()
            {
                var texture = new RenderTexture(Size.Width.Value, Size.Height.Value, 24, RenderTextureFormat.ARGB32);
                texture.Create();
                return texture;
            }
        }

        /// <summary>Saves what the panel renders, at the end of a frame, as a PNG of its texture's size.</summary>
        internal sealed class Shooter
        {
            private readonly RenderTexture _texture;
            private readonly string _folder;
            private readonly Texture2D _pixels;

            public Shooter(RenderTexture texture, string folder)
            {
                _texture = texture;
                _folder = folder;
                _pixels = new Texture2D(texture.width, texture.height, TextureFormat.RGBA32, false);
            }

            /// <remarks>
            /// Two frames pass first, so the panel has rendered its latest state into the texture: a batch-mode editor never
            /// reaches a frame's end, so WaitForEndOfFrame would wait for ever there.
            /// </remarks>
            public IEnumerator Take(string name)
            {
                yield return null;
                yield return null;
                RenderTexture before = RenderTexture.active;
                RenderTexture.active = _texture;
                _pixels.ReadPixels(new Rect(0, 0, _texture.width, _texture.height), 0, 0);
                _pixels.Apply();
                RenderTexture.active = before;
                File.WriteAllBytes(Path.Combine(_folder, name + ".png"), _pixels.EncodeToPNG());
            }
        }
    }
}
