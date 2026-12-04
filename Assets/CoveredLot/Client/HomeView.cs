using System;
using System.Collections.Generic;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Stage;
using CoveredLot.Core;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Core.Testing;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client
{
    /// <summary>
    /// A tester's home screen in the user's design (Covered Lot v2: the prototype's home): the tester's tag and Rules on top,
    /// "COVERED" beside the red LOT plate, itself a red piece with its disc, which nudges forward every few seconds; the
    /// attract lot, which plays the form's Level 1 along its par order again and again; "LEVELS" with the next level's line,
    /// four level cells around the next level, which the cream cell is; and PLAY, which pulses and opens the next level.
    /// Once every level is played the note that the test is over stands in PLAY's place. Testers play in order, so only the
    /// next level's cell opens a level, as PLAY does.
    /// </summary>
    public sealed class HomeView : VisualElement, IStageEvents
    {
        private const int Cells = 4;

        private readonly Navigator _navigator;
        private readonly Ink _ink;
        private readonly MotionClock _clock;
        private readonly Action _screenChanged;
        private readonly Backdrop _backdrop = new(Drawing.Light.High);
        private readonly VisualElement _column = Classed.Element(StyleNames.Column, PickingMode.Ignore);
        private readonly VisualElement _testerTag = Classed.Element(StyleNames.TesterTag, PickingMode.Ignore);
        private readonly Label _testerCode = Classed.Label(StyleNames.TesterTag, PickingMode.Ignore);
        private readonly Label _testerForm = Classed.Label(StyleNames.TesterTag, PickingMode.Ignore);
        private readonly VisualElement _lotPlate;
        private readonly VisualElement _attract = Classed.Element(StyleNames.Attract, PickingMode.Ignore);
        private readonly LotScene _scene;
        private readonly Label _levelsLine = Classed.Label(StyleNames.LevelsHead, PickingMode.Ignore);
        private readonly List<LevelCellButton> _cells = new();
        private readonly PlateButton _play;
        private readonly Paragraph _done = new(Copy.TestDone);
        private readonly Dictionary<int, StarRating> _stars = new();

        private Option<CatalogueEntry> _attractEntry;
        private GameSession? _attractSession;
        private int _attractRun;
        private bool _active;

        /// <param name="clock">The clock of the home screen's own loops: the attract lot's turns, the LOT plate's nudge and PLAY's pulse.</param>
        /// <param name="attractClock">
        /// The attract lot's stage's clock, apart from <paramref name="clock"/>: loading the lot stops every motion of its
        /// clock, which must not stop the loops that load it.
        /// </param>
        public HomeView(Navigator navigator, Ink ink, MotionClock clock, MotionClock attractClock, Action screenChanged, Action showRules, Option<Action> showTestData)
        {
            _navigator = navigator;
            _ink = ink;
            _clock = clock;
            _screenChanged = screenChanged;
            AddToClassList(StyleNames.View);
            AddToClassList(StyleNames.Home);
            pickingMode = PickingMode.Ignore;
            VisualElement content = Classed.Element(StyleNames.HomeContent, PickingMode.Ignore);
            _column.Add(content);

            VisualElement bar = Classed.Element(StyleNames.HomeBar, PickingMode.Ignore);
            _testerTag.Add(_testerCode);
            _testerTag.Add(new SeparatorFigure(dash: false, 10f, 10f));
            _testerTag.Add(_testerForm);
            bar.Add(_testerTag);
            bar.Add(Classed.Element(StyleNames.Spacer, PickingMode.Ignore));
            if (showTestData.TryGet(out Action? openTestData))
            {
                var testData = new PlateButton(chamfer: 6, depth: 5, openTestData);
                testData.SetTone(PlateTone.Dark);
                testData.AddToClassList(StyleNames.Press4);
                testData.AddToClassList(StyleNames.HomeData);
                Label testDataLabel = Classed.Label(StyleNames.ButtonLabel, PickingMode.Ignore);
                testDataLabel.text = Copy.Caps(Copy.TestData);
                testData.Face.Add(testDataLabel);
                bar.Add(testData);
            }

            var rules = new PlateButton(chamfer: 6, depth: 5, showRules);
            rules.SetTone(PlateTone.Dark);
            rules.AddToClassList(StyleNames.Press4);
            rules.AddToClassList(StyleNames.HomeBar);
            rules.Face.Add(new IconFigure(Icon.Help, 20f, 2.4f, IconStroke.Round));
            bar.Add(rules);
            content.Add(bar);

            VisualElement titleRow = Classed.Element(StyleNames.TitleRow, PickingMode.Ignore);
            Label covered = Classed.Label(StyleNames.TitleCovered, PickingMode.Ignore);
            covered.text = Copy.TitleCovered;
            titleRow.Add(covered);
            _lotPlate = new LotPlate(ink);
            titleRow.Add(_lotPlate);
            content.Add(titleRow);

            _scene = new LotScene(ink, attractClock, this, interactive: false);
            _attract.Add(_scene);
            content.Add(_attract);

            VisualElement levels = Classed.Element(StyleNames.Levels, PickingMode.Ignore);
            VisualElement head = Classed.Element(StyleNames.LevelsHead, PickingMode.Ignore);
            Label caption = Classed.Label(StyleNames.LevelsHead, PickingMode.Ignore);
            caption.text = Copy.LevelsHeading;
            head.Add(caption);
            head.Add(_levelsLine);
            levels.Add(head);
            VisualElement cells = Classed.Element(StyleNames.LevelCells, PickingMode.Ignore);
            for (int index = 0; index < Cells; index++)
            {
                var cell = new LevelCellButton(Play);
                _cells.Add(cell);
                cells.Add(cell);
            }

            levels.Add(cells);
            _play = new PlateButton(chamfer: 10, depth: 7, Play);
            _play.SetTone(PlateTone.Accent);
            _play.AddToClassList(StyleNames.PlayButton);
            _play.AddToClassList(StyleNames.Press6);
            _play.Face.Add(new IconFigure(Icon.Play, 22f, 0f, IconStroke.Filled));
            Label playLabel = Classed.Label(StyleNames.ButtonLabel, PickingMode.Ignore);
            playLabel.text = Copy.Caps(Copy.Play);
            _play.Face.Add(playLabel);
            levels.Add(_play);
            _done.AddToClassList(StyleNames.DoneNote);
            levels.Add(_done);
            content.Add(levels);

            Add(_backdrop);
            Add(_column);
            _attract.RegisterCallback<GeometryChangedEvent>(_ => StartAttract());
        }

        /// <summary>The attract lot.</summary>
        public LotScene Scene => _scene;

        public void Pad(SafeInsets insets) => ScreenColumns.Pad(_column, insets);

        public void InkResolved() => _backdrop.Paint(_ink);

        /// <summary>Remembers the stars of a won level for its cell while the game runs; the save keeps no stars yet.</summary>
        public void Won(LevelNumber level, StarRating rating) => _stars[level.Value] = rating;

        /// <summary>Shows the home screen, and starts its motions: the attract lot, the LOT plate's nudge and PLAY's pulse.</summary>
        public void Show(AppScreen.Home home)
        {
            bool tester = _navigator.Player.TryGet(out TestPlayer? player) && player is TestPlayer.Tester;
            _testerTag.style.visibility = tester ? Visibility.Visible : Visibility.Hidden;
            if (player is TestPlayer.Tester someone)
            {
                _testerCode.text = Copy.TesterCaption(someone.Code);
                _testerForm.text = Copy.FormCaption(someone.Form);
            }

            int levels = home.Levels;
            int next = home.Next.TryGet(out LevelNumber number) ? number.Value : levels + 1;
            _levelsLine.text = home.Next.TryGet(out LevelNumber shown) ? Copy.Caps(Copy.HomeLine(shown, levels)) : Copy.AllPlayedLine(levels);
            int first = Mathf.Max(1, Mathf.Min(next - 1, levels - (Cells - 1)));
            for (int index = 0; index < Cells; index++)
            {
                int level = first + index;
                LevelCellButton cell = _cells[index];
                bool exists = level >= 1 && level <= levels;
                cell.style.visibility = exists ? Visibility.Visible : Visibility.Hidden;
                if (exists)
                {
                    var levelNumber = new LevelNumber(level);
                    Option<StarRating> stars = _stars.TryGetValue(level, out StarRating rating) ? Option.Some(rating) : Option.None<StarRating>();
                    cell.Paint(Copy.LevelNumberText(levelNumber), current: level == next, stars);
                }
            }

            _play.style.display = home.Next.HasValue ? DisplayStyle.Flex : DisplayStyle.None;
            _done.style.display = home.Next.HasValue ? DisplayStyle.None : DisplayStyle.Flex;
            _attractEntry = home.Attract;
            if (!_active)
            {
                _active = true;
                StartAttract();
                _clock.Start(Nudge());
                _clock.Start(Pulse());
            }
        }

        /// <summary>Stops the home screen's motions, as the screen is left.</summary>
        public void Leave()
        {
            _active = false;
            _attractRun++;
            _scene.StopAll();
            _clock.StopAll();
            _lotPlate.style.translate = new Translate(0, 0);
            _play.style.scale = new Scale(Vector2.one);
        }

        // ----- IStageEvents: the attract lot plays its own session -----

        public TapFeedback Tap(PieceId piece) => _attractSession is null ? throw new InvalidOperationException("The attract lot taps only its own session.") : _attractSession.Tap(piece);

        public void FreeChanged(int free)
        {
        }

        public void Lifted(PieceId piece, ColourId colour)
        {
        }

        public void Cleared(ColourId colour)
        {
        }

        public void Touched()
        {
        }

        public void Bumped()
        {
        }

        public void Hinted()
        {
        }

        public void MarkWanted(PieceId piece)
        {
        }

        public void PickWanted(PieceId piece)
        {
        }

        public void Ended(bool won)
        {
        }

        /// <summary>
        /// Starts the attract lot's run once the lot is laid out: a width that is not yet a number (NaN, before the first
        /// layout) waits for the layout's geometry change, which starts it, so a launch onto the home screen starts one run.
        /// </summary>
        private void StartAttract()
        {
            if (!_active || !_attractEntry.HasValue || !(_attract.layout.width > 0f))
            {
                return;
            }

            int run = ++_attractRun;
            _clock.Start(Attract(run));
        }

        /// <summary>
        /// The prototype's attract: load, wait 1.3 s, play the par order a piece every 640 ms, wait for the end (24 s at most),
        /// wait 2.6 s, again. A run that a later one has replaced stops after its wait, as the prototype's checks its run.
        /// </summary>
        private IEnumerator<Cue> Attract(int run)
        {
            if (!_attractEntry.TryGet(out CatalogueEntry? entry) || !AttractPlay.OrderOf(entry).TryGet(out ReadOnlyArray<PieceId> order))
            {
                yield break;
            }

            var lot = new PanelRect(new HorizontalPanelUnits(0), new VerticalPanelUnits(0), new PanelSize(new HorizontalPanelUnits(344), new VerticalPanelUnits(324)));
            var bays = new PanelRect(new HorizontalPanelUnits(0), new VerticalPanelUnits(324), new PanelSize(new HorizontalPanelUnits(344), new VerticalPanelUnits(84)));
            while (run == _attractRun)
            {
                _attractSession = new GameSession(entry);
                _scene.Load(_attractSession, lot, bays, LotStage.Home, intro: true);
                yield return _clock.Wait(1300);
                if (run != _attractRun)
                {
                    yield break;
                }

                _scene.Autoplay(ReadOnlyOrder(order), 640f);
                float waited = 0f;
                while (!_scene.Finished && waited < 24000f && run == _attractRun)
                {
                    yield return _clock.Wait(100);
                    waited += 100f;
                }

                yield return _clock.Wait(2600);
            }
        }

        private static IReadOnlyList<PieceId> ReadOnlyOrder(ReadOnlyArray<PieceId> order)
        {
            var list = new List<PieceId>();
            foreach (PieceId piece in order)
            {
                list.Add(piece);
            }

            return list;
        }

        /// <summary>The LOT plate's nudge: still for 80% of 3.6 s, forward 10 units, back past its place by 3, and home.</summary>
        private IEnumerator<Cue> Nudge()
        {
            Curve snap = Curve.Bezier(0.3f, 0f, 0.8f, 0.2f);
            while (_active)
            {
                yield return _clock.Run(
                    3600,
                    (_, raw) =>
                    {
                        float x = raw < 0.8f ? 0f
                            : raw < 0.87f ? 10f * ((raw - 0.8f) / 0.07f)
                            : raw < 0.94f ? 10f - (13f * snap.At((raw - 0.87f) / 0.07f))
                            : -3f + (3f * ((raw - 0.94f) / 0.06f));
                        _lotPlate.style.translate = new Translate(x, 0);
                    },
                    Curve.Linear);
            }
        }

        /// <summary>PLAY's pulse: grown to 103% and back over 1.7 s, eased in and out.</summary>
        private IEnumerator<Cue> Pulse()
        {
            Curve ease = Curve.Bezier(0.42f, 0f, 0.58f, 1f);
            while (_active)
            {
                yield return _clock.Run(
                    1700,
                    (t, _) =>
                    {
                        float grown = t < 0.5f ? 0.03f * (t / 0.5f) : 0.03f * (1f - ((t - 0.5f) / 0.5f));
                        _play.style.scale = new Scale(Vector2.one * (1f + grown));
                    },
                    ease);
            }
        }

        private void Play()
        {
            _navigator.Play();
            _screenChanged();
        }

        /// <summary>
        /// The red LOT plate of the title: a red piece whose right corners are cut, on its dark base 4 units below, with a
        /// gleam along its top, the mark colour's disc and LOT. The word is drawn from its letters' outlines (Core's
        /// <see cref="LotWord"/>), cut by the plate's outline as the prototype's clip-path cuts it: its T runs past the cut
        /// corner. It starts after the disc and its margin, as the prototype's flex row sets it, on the baseline of a line as
        /// high as its size, centred on the plate.
        /// </summary>
        private sealed class LotPlate : VisualElement
        {
            private const float Cut = 15f;

            /// <summary>How far, at most, a chord of a letter's curve strays from the curve, in units: a fiftieth.</summary>
            private const float ChordTolerance = 0.02f;

            private readonly Ink _ink;
            private readonly VisualElement _disc = Classed.Element(StyleNames.Token, PickingMode.Ignore);
            private readonly Vector2[] _points = new Vector2[6];

            /// <summary>The word's outlines as placed for the layout below, each a letter's outer outline or a counter.</summary>
            private readonly List<(Vector2[] Outline, bool Counter)> _word = new();
            private float _wordStart = float.NaN;
            private float _wordBaseline;
            private float _wordWidth;
            private float _wordHeight;

            public LotPlate(Ink ink)
            {
                _ink = ink;
                AddToClassList(StyleNames.TitleLot);
                pickingMode = PickingMode.Ignore;
                usageHints = UsageHints.DynamicTransform;
                _disc.generateVisualContent += context =>
                {
                    if (_ink.IsResolved)
                    {
                        Shapes.FillCircle(context.painter2D, new Vector2(6f, 6f), 6f, _ink.Mark);
                    }
                };
                Add(_disc);
                generateVisualContent += Draw;
                _disc.RegisterCallback<GeometryChangedEvent>(_ => MarkDirtyRepaint());
            }

            private void Draw(MeshGenerationContext context)
            {
                if (!_ink.IsResolved)
                {
                    return;
                }

                Painter2D painter = context.painter2D;
                float w = resolvedStyle.width;
                float h = resolvedStyle.height;
                SetPlate(w, h);
                Shapes.FillPolygon(painter, _points, 6, new Vector2(0f, 4f), _ink.AccentBase);
                Shapes.FillPolygon(painter, _points, 6, Vector2.zero, _ink.Accent);
                _points[0] = new Vector2(0f, 0f);
                _points[1] = new Vector2(w - Cut, 0f);
                _points[2] = new Vector2(w - Cut + 2f, 2f);
                _points[3] = new Vector2(0f, 2f);
                Shapes.FillPolygon(painter, _points, 4, Vector2.zero, _ink.Gleam30);
                DrawWord(painter, w, h);
            }

            /// <summary>
            /// LOT in white, from the shipped font's outlines (Core's LotWord): each letter's curves cut into chords that keep
            /// within a fiftieth of a unit of them and filled as polygons, the outer outline in white and a counter (the O's)
            /// in the plate's red over it, so that no fill holds a hole and every edge is smoothed; the painter's own curves
            /// came out coarser, and a filled hole lost its smoothing near where its outline closes. The T, which reaches the
            /// plate's cut corner, is cut along the plate's outline by geometry, as the prototype's clip-path cuts it.
            /// </summary>
            private void DrawWord(Painter2D painter, float w, float h)
            {
                float start = _disc.layout.xMax + _disc.resolvedStyle.marginRight;
                if (float.IsNaN(start))
                {
                    return;
                }

                const float scale = (float)LotWord.Size / LotWord.EmUnits;
                float lineTop = (h - LotWord.Size) / 2f;
                float baseline = lineTop + ((LotWord.Size - ((LotWord.Ascent + LotWord.Descent) * scale)) / 2f) + (LotWord.Ascent * scale);
                if (start != _wordStart || baseline != _wordBaseline || w != _wordWidth || h != _wordHeight)
                {
                    PlaceWord(start, baseline, w, h, scale);
                }

                foreach ((Vector2[] outline, bool counter) in _word)
                {
                    if (!counter)
                    {
                        Shapes.FillPolygon(painter, outline, outline.Length, Vector2.zero, _ink.White);
                    }
                }

                foreach ((Vector2[] outline, bool counter) in _word)
                {
                    if (counter)
                    {
                        Shapes.FillPolygon(painter, outline, outline.Length, Vector2.zero, _ink.Accent);
                    }
                }
            }

            /// <summary>The letters' outlines where the plate's layout puts them, worked out again only when that layout changes.</summary>
            private void PlaceWord(float start, float baseline, float w, float h, float scale)
            {
                _word.Clear();
                SetPlate(w, h);
                var plate = (Vector2[])_points.Clone();
                for (int index = 0; index < LotWord.Letters.Count; index++)
                {
                    float origin = start + (LotWord.Origins[index] * scale);
                    bool reachesCut = origin + (LotWord.Advances[index] * scale) > w - Cut;
                    List<Vector2[]> outlines = Shapes.Contours(LotWord.Letters[index], new Vector2(origin, baseline), scale, ChordTolerance);
                    float outward = outlines.Count > 0 ? Mathf.Sign(Shapes.SignedArea(outlines[0], outlines[0].Length)) : 1f;
                    foreach (Vector2[] outline in outlines)
                    {
                        bool counter = Mathf.Sign(Shapes.SignedArea(outline, outline.Length)) != outward;
                        Vector2[] placed = reachesCut ? Shapes.ClipToConvex(outline, plate, plate.Length) : outline;
                        if (placed.Length >= 3)
                        {
                            _word.Add((placed, counter));
                        }
                    }
                }

                _wordStart = start;
                _wordBaseline = baseline;
                _wordWidth = w;
                _wordHeight = h;
            }

            private void SetPlate(float w, float h)
            {
                _points[0] = new Vector2(0f, 0f);
                _points[1] = new Vector2(w - Cut, 0f);
                _points[2] = new Vector2(w, Cut);
                _points[3] = new Vector2(w, h - Cut);
                _points[4] = new Vector2(w - Cut, h);
                _points[5] = new Vector2(0f, h);
            }
        }

        /// <summary>
        /// A level cell of the home screen: the level's number over three small stars; cream for the next level, the one
        /// cell a press reaches, which plays it as PLAY does.
        /// </summary>
        private sealed class LevelCellButton : PlateButton
        {
            private readonly Label _number = Classed.Label(StyleNames.CellNumber, PickingMode.Ignore);
            private readonly StarFigure[] _stars = { new(11f, 2.4f, LineJoin.Miter), new(11f, 2.4f, LineJoin.Miter), new(11f, 2.4f, LineJoin.Miter) };

            public LevelCellButton(Action open)
                : base(chamfer: 7, depth: 5, open)
            {
                AddToClassList(StyleNames.LevelCell);
                AddToClassList(StyleNames.Press4);
                Face.Add(_number);
                VisualElement row = Classed.Element(StyleNames.CellStars, PickingMode.Ignore);
                foreach (StarFigure star in _stars)
                {
                    row.Add(star);
                }

                Face.Add(row);
            }

            public void Paint(string number, bool current, Option<StarRating> stars)
            {
                _number.text = number;
                SetTone(current ? PlateTone.On : PlateTone.Dark);
                pickingMode = current ? PickingMode.Position : PickingMode.Ignore;
                Face.pickingMode = pickingMode;
                int won = stars.TryGet(out StarRating rating) ? rating switch
                {
                    StarRating.One => 1,
                    StarRating.Two => 2,
                    _ => 3,
                } : 0;
                for (int index = 0; index < _stars.Length; index++)
                {
                    _stars[index].Show(index < won);
                }
            }
        }
    }
}
