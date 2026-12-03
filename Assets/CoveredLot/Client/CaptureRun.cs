using System.Collections;
using System.Collections.Generic;
using System.IO;
using CoveredLot.Client.Chrome;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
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
    /// home and Level 1; the owner's list, the Example, Levels 2, 14 and 32 of form A (the prototype's Levels 1, 3 and 4);
    /// on the Example, the slide's hint, a bump, a slide armed, a flight, a landing, a tarp yanked, a clear, a fail with
    /// its card, the mark sheet, marks on a tarp, the ledger highlight, Insight's pick and peek, Mark, and a win with its
    /// card; and the rules. Each host it shows plays from a save in a folder of its own, so the install's save is never
    /// touched. A release build never runs it.
    /// </summary>
    public static class CaptureRun
    {
        private const int Width = 1080;
        private const int Height = 2424;

        /// <summary>The cover screen's insets as the prototype draws them: a 30-unit status bar and 22 units for the home indicator.</summary>
        private static readonly PixelSize Screen = new(new HorizontalPixels(Width), new VerticalPixels(Height));
        private static readonly PixelRect SafeArea = new(new HorizontalPixels(0), new VerticalPixels(66), new PixelSize(new HorizontalPixels(Width), new VerticalPixels(Height - 66 - 90)));

        public static IEnumerator Run(UIDocument document, string folder)
        {
            Directory.CreateDirectory(folder);
            var texture = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
            texture.Create();
            PanelSettings panel = Object.Instantiate(document.panelSettings);
            panel.targetTexture = texture;
            panel.clearColor = true;
            document.panelSettings = panel;
            var shot = new Shooter(texture, folder);
            yield return null;

            ScreenHost tester = Host(document, Saves(Path.Combine(folder, "save-tester"), Option.None<TestSave>()));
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

            ScreenHost owner = Host(document, Saves(Path.Combine(folder, "save-owner"), Option.Some(TestSave.Start(new TestPlayer.Owner(TestForm.A)))));
            yield return Wait(0.8f);
            yield return shot.Take("08-owner-list");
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

            Debug.Log("CaptureRun: saved the design's captures in " + folder);
            Finished = true;
        }

        /// <summary>Whether a command line asks for the captures run (`-covered-lot-run captures`).</summary>
        public static bool RequestedOn(IReadOnlyList<string> arguments) =>
            Core.Development.DevRuns.OnCommandLine(arguments).TryGet(out Core.Development.DevRun run) && run == Core.Development.DevRun.Captures;

        /// <summary>Whether the run has saved its last capture: the editor's launcher then ends Play mode and the editor.</summary>
        public static bool Finished { get; private set; }

        /// <summary>The way out for each of the Example's pieces: up for the ones facing north, and so on (its level text).</summary>
        private static Vector2 Away(int piece) => piece switch
        {
            0 or 5 or 6 => new Vector2(0f, -45f),
            3 => new Vector2(0f, 45f),
            7 => new Vector2(-45f, 0f),
            _ => new Vector2(45f, 0f),
        };

        private static ScreenHost Host(UIDocument document, Navigator navigator)
        {
            VisualElement root = document.rootVisualElement;
            root.Clear();
            var host = new ScreenHost(navigator, BuildKind.Development);
            root.Add(host);
            host.Pad(SafeInsets.ToPanel(Screen, SafeArea, new PanelSize(new HorizontalPanelUnits(360), new VerticalPanelUnits(808))));
            return host;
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

            return new Navigator(saves, form => LevelCatalogue.Load(new ResourcesLevelTexts(), form), OwnerCode.Shipped);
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

        private static IEnumerator Slide(Stage.LotScene scene, int piece, Vector2 by, float hold, Shooter? shot, string name)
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

        private static void PressAll(VisualElement view, string className, params int[] places)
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

        private static WaitForSecondsRealtime Wait(float seconds) => new(seconds);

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
        private static IEnumerator AtRest(VisualElement view, string className)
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
        private static IEnumerator Still(ScreenHost host)
        {
            float started = Time.realtimeSinceStartup;
            while (!host.IsIdle && Time.realtimeSinceStartup - started < 6f)
            {
                yield return null;
            }
        }

        /// <summary>Saves what the panel renders, at the end of a frame, as a PNG of the cover screen's size.</summary>
        private sealed class Shooter
        {
            private readonly RenderTexture _texture;
            private readonly string _folder;
            private readonly Texture2D _pixels = new(Width, Height, TextureFormat.RGBA32, false);

            public Shooter(RenderTexture texture, string folder)
            {
                _texture = texture;
                _folder = folder;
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
                _pixels.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                _pixels.Apply();
                RenderTexture.active = before;
                File.WriteAllBytes(Path.Combine(_folder, name + ".png"), _pixels.EncodeToPNG());
            }
        }
    }
}
