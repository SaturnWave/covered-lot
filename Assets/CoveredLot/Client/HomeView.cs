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
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;
using LotSize = PuzzleCore.Jam.LotSize;

namespace CoveredLot.Client
{
    /// <summary>
    /// The home screen in the user's design (Covered Lot v2: the prototype's home), a tester's and the owner's (Q179):
    /// Settings and Rules on top, as plates with their icons (Q170: the tag and Test data are on the settings screen), and
    /// for the owner alone the LEVELS plate at the bar's left, as design C's bar has it, which opens their level list;
    /// "COVERED" beside the red LOT plate,
    /// itself a red piece with its disc, which nudges forward every few seconds; the attract lot, which plays the form's
    /// Level 1 along its par order again and again; "LEVELS" with the next level's line, and four level cells, the last
    /// three levels before the next one and the next one, which the cream cell is; and PLAY, which pulses and opens the next
    /// level. Once every level is played the note that the test is over stands in PLAY's place. Testers play in order, so
    /// only the next level's cell opens a level, as PLAY does. Q174 lays it out as design A's column on phones and tall
    /// windows (the attract lot as large as the window leaves it up to its design size, PLAY at the window's foot), and as
    /// design B's on square and wide ones (the title over PLAY and the levels beside the attract lot, without B's tabs,
    /// whose screens do not exist yet).
    /// </summary>
    public sealed class HomeView : VisualElement, IStageEvents
    {
        private const int Cells = 4;

        /// <summary>The attract lot's bays' height, as the prototype's home gives them.</summary>
        private const int AttractBays = 84;

        /// <summary>How far short of the fold's band design B's hero ends.</summary>
        private const float FoldClearance = 8f;

        /// <summary>
        /// The attract box's greatest height in design A's column on a tall window, such as a tablet upright (A's home sets
        /// it for its tall form); on a phone the sheet's 408 holds.
        /// </summary>
        private const float TallAttractHeight = 520f;

        private readonly Navigator _navigator;
        private readonly Ink _ink;
        private readonly MotionClock _clock;
        private readonly Action _screenChanged;
        private readonly Backdrop _backdrop = new(Drawing.Light.High);
        private readonly VisualElement _column = Classed.Element(StyleNames.Column, PickingMode.Ignore);
        private readonly VisualElement _content = Classed.Element(StyleNames.HomeContent, PickingMode.Ignore);
        private readonly VisualElement _bar = Classed.Element(StyleNames.HomeBar, PickingMode.Ignore);
        private readonly VisualElement _titleRow = Classed.Element(StyleNames.TitleRow, PickingMode.Ignore);

        /// <summary>
        /// Design A's lead (Q174): the title over the attract lot, taking the height the bar, the levels and PLAY leave, so
        /// PLAY keeps to the window's foot when the attract lot has stopped at its design height.
        /// </summary>
        private readonly VisualElement _lead = Classed.Element(StyleNames.HomeLead, PickingMode.Ignore);

        /// <summary>Design B's page (Q174): the hero beside the attract lot.</summary>
        private readonly VisualElement _page = Classed.Element(StyleNames.HomePage, PickingMode.Ignore);

        /// <summary>Design B's hero: the title, over the window's middle, then PLAY, the levels and the note under it.</summary>
        private readonly VisualElement _hero = Classed.Element(StyleNames.HomeHero, PickingMode.Ignore);

        /// <summary>The hero's title's box, from the page's top to the window's middle (<see cref="FitHero"/>).</summary>
        private readonly VisualElement _heroTitle = Classed.Element(StyleNames.HeroTitle, PickingMode.Ignore);
        private readonly VisualElement _levels = Classed.Element(StyleNames.Levels, PickingMode.Ignore);
        private readonly VisualElement _lotPlate;
        private readonly VisualElement _attract = Classed.Element(StyleNames.Attract, PickingMode.Ignore);
        private readonly LotScene _scene;
        private readonly Label _levelsLine = Classed.Label(StyleNames.LevelsHead, PickingMode.Ignore);
        private readonly List<LevelCellButton> _cells = new();
        private readonly PlateButton _play;
        private readonly Paragraph _done = new(Copy.TestDone);

        /// <summary>The owner's LEVELS plate (Q179): the grid and its word; no one else's home shows it.</summary>
        private readonly PlateButton _levelList;

        private Option<CatalogueEntry> _attractEntry;
        private GameSession? _attractSession;
        private int _attractRun;
        private bool _active;
        private WindowShape _shape = WindowShape.PhoneUpright;
        private SafeInsets _insets;

        /// <param name="clock">The clock of the home screen's own loops: the attract lot's turns, the LOT plate's nudge and PLAY's pulse.</param>
        /// <param name="attractClock">
        /// The attract lot's stage's clock, apart from <paramref name="clock"/>: loading the lot stops every motion of its
        /// clock, which must not stop the loops that load it.
        /// </param>
        /// <param name="showSettings">Opens the settings, which hold the tester's tag and Test data (Q170).</param>
        public HomeView(Navigator navigator, Ink ink, MotionClock clock, MotionClock attractClock, Action screenChanged, Action showRules, Action showSettings)
        {
            _navigator = navigator;
            _ink = ink;
            _clock = clock;
            _screenChanged = screenChanged;
            AddToClassList(StyleNames.View);
            AddToClassList(StyleNames.Home);
            pickingMode = PickingMode.Ignore;
            _column.Add(_content);

            _levelList = new PlateButton(chamfer: 6, depth: 5, ShowLevelList);
            _levelList.SetTone(PlateTone.Dark);
            _levelList.AddToClassList(StyleNames.Press4);
            _levelList.AddToClassList(StyleNames.HomeLevels);
            _levelList.Face.Add(new IconFigure(Icon.Levels, 19f, 2.3f, IconStroke.Round));
            Label levelListLabel = Classed.Label(StyleNames.ButtonLabel, PickingMode.Ignore);
            levelListLabel.text = Copy.Caps(Copy.Levels);
            _levelList.Face.Add(levelListLabel);
            _levelList.style.display = DisplayStyle.None;
            _bar.Add(_levelList);
            _bar.Add(Classed.Element(StyleNames.Spacer, PickingMode.Ignore));
            _bar.Add(BarPlate(Icon.Settings, StyleNames.HomeSettings, 2.3f, showSettings));
            _bar.Add(BarPlate(Icon.Help, StyleNames.HomeBar, 2.4f, showRules));

            Label covered = Classed.Label(StyleNames.TitleCovered, PickingMode.Ignore);
            covered.text = Copy.TitleCovered;
            _titleRow.Add(covered);
            _lotPlate = new LotPlate(ink);
            _titleRow.Add(_lotPlate);

            _scene = new LotScene(ink, attractClock, this, interactive: false);
            _attract.Add(_scene);

            VisualElement head = Classed.Element(StyleNames.LevelsHead, PickingMode.Ignore);
            Label caption = Classed.Label(StyleNames.LevelsHead, PickingMode.Ignore);
            caption.text = Copy.LevelsHeading;
            head.Add(caption);
            head.Add(_levelsLine);
            _levels.Add(head);
            VisualElement cells = Classed.Element(StyleNames.LevelCells, PickingMode.Ignore);
            for (int index = 0; index < Cells; index++)
            {
                var cell = new LevelCellButton(Play);
                _cells.Add(cell);
                cells.Add(cell);
            }

            _levels.Add(cells);
            _play = new PlateButton(chamfer: 10, depth: 7, Play);
            _play.SetTone(PlateTone.Accent);
            _play.AddToClassList(StyleNames.PlayButton);
            _play.AddToClassList(StyleNames.Press6);
            _play.Face.Add(new IconFigure(Icon.Play, 22f, 0f, IconStroke.Filled));
            Label playLabel = Classed.Label(StyleNames.ButtonLabel, PickingMode.Ignore);
            playLabel.text = Copy.Caps(Copy.Play);
            _play.Face.Add(playLabel);
            _done.AddToClassList(StyleNames.DoneNote);

            Add(_backdrop);
            Add(_column);
            Arrange();
            _attract.RegisterCallback<GeometryChangedEvent>(_ => StartAttract());
            _page.RegisterCallback<GeometryChangedEvent>(_ => FitHero());
            _hero.RegisterCallback<GeometryChangedEvent>(_ => FitHero());
            _titleRow.RegisterCallback<GeometryChangedEvent>(_ => FitHero());
        }

        /// <summary>A 46-unit plate of the bar with its icon, at the design's 20 units (Q174's design A).</summary>
        private static PlateButton BarPlate(Icon icon, string className, float stroke, Action clicked)
        {
            var plate = new PlateButton(chamfer: 6, depth: 5, clicked);
            plate.SetTone(PlateTone.Dark);
            plate.AddToClassList(StyleNames.Press4);
            plate.AddToClassList(className);
            plate.Face.Add(new IconFigure(icon, 20f, stroke, IconStroke.Round));
            return plate;
        }

        /// <summary>The attract lot.</summary>
        public LotScene Scene => _scene;

        public void Pad(SafeInsets insets)
        {
            _insets = insets;
            PadForLayout();
        }

        /// <summary>
        /// Lays the home out for the window's shape (Q174): design A's column, with a taller attract box on a tall window, or
        /// design B's page, fitted to the inner screen's fold as the window's orientation runs it.
        /// </summary>
        public void Shape(WindowShape shape)
        {
            if (shape.Matches(_shape))
            {
                return;
            }

            bool relaid = shape.Layout != _shape.Layout;
            _shape = shape;
            if (relaid)
            {
                Arrange();
                PadForLayout();
            }

            _attract.style.maxHeight = _shape.Form == WindowForm.Tall ? new StyleLength(TallAttractHeight) : new StyleLength(StyleKeyword.Null);
            FitHero();
        }

        private void PadForLayout()
        {
            ColumnPadding padding = ColumnPadding.ForHome(_shape.Layout, _insets);
            _column.style.paddingTop = padding.Top.Value;
            _column.style.paddingLeft = padding.Left.Value;
            _column.style.paddingBottom = padding.Bottom.Value;
            _column.style.paddingRight = padding.Right.Value;
        }

        /// <summary>
        /// Builds the home's tree for its layout. Design A's column: the bar, the lead (the title over the attract lot), the
        /// levels and PLAY, or the note in PLAY's place. Design B's page, under the bar: the hero (the title, then PLAY or
        /// the note, and the levels) beside the attract lot.
        /// </summary>
        private void Arrange()
        {
            foreach (VisualElement container in new[] { _content, _lead, _page, _hero, _heroTitle })
            {
                container.Clear();
            }

            _heroTitle.style.height = StyleKeyword.Null;
            _hero.style.width = StyleKeyword.Null;
            _attract.style.marginLeft = StyleKeyword.Null;
            _titleRow.style.scale = StyleKeyword.Null;
            switch (_shape.Layout)
            {
                case ScreenLayout.Column:
                    Place(_lead, _titleRow, _attract);
                    Place(_content, _bar, _lead, _levels, _play, _done);
                    break;
                case ScreenLayout.Square:
                case ScreenLayout.Wide:
                    Place(_heroTitle, _titleRow);
                    Place(_hero, _heroTitle, _play, _done, _levels);
                    Place(_page, _hero, _attract);
                    Place(_content, _bar, _page);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(_shape), _shape.Layout, "The home has three layouts.");
            }
        }

        private static void Place(VisualElement parent, params VisualElement[] children)
        {
            foreach (VisualElement child in children)
            {
                parent.Add(child);
            }
        }

        /// <summary>
        /// Fits design B's hero to the window (Q174). Its title ends 22 units over the window's middle and PLAY starts 16
        /// under it, so that sideways on the inner screen the fold runs between them: the title's box reaches from the page's
        /// top to the middle, and the title stands on its foot. Upright on the inner screen the fold runs down the middle
        /// instead: the hero there reaches to 8 units short of the fold's band and the attract lot starts at the band's far
        /// edge, so the fold runs between them, where design B's tab rail, left out until its screens exist, kept the hero
        /// at the sheet's 232 units. The title spans the hero's width, as design B scales it to 0.74 at 232 units and to
        /// 1.43 at 448. The offsets leave out the screen host's motions as a screen comes in.
        /// </summary>
        private void FitHero()
        {
            if (_shape.Layout == ScreenLayout.Column)
            {
                return;
            }

            float pageTop = _column.layout.y + _content.layout.y + _page.layout.y;
            float pageLeft = _column.layout.x + _content.layout.x + _page.layout.x;
            if (float.IsNaN(pageTop) || float.IsNaN(pageLeft) || !(layout.width > 0f) || !(layout.height > 0f))
            {
                return;
            }

            Set(_heroTitle.style.height, Mathf.Max(0f, Mathf.Floor((layout.height / 2f) - pageTop)), length => _heroTitle.style.height = length);
            float hero = _hero.layout.width;
            if (_shape.FoldsDownTheMiddle)
            {
                hero = Mathf.Floor((layout.width / 2f) - (WindowShape.FoldBand / 2f) - FoldClearance - pageLeft);
                Set(_hero.style.width, hero, length => _hero.style.width = length);
                Set(_attract.style.marginLeft, WindowShape.FoldBand + FoldClearance, length => _attract.style.marginLeft = length);
            }
            else
            {
                _hero.style.width = StyleKeyword.Null;
                _attract.style.marginLeft = StyleKeyword.Null;
            }

            float title = _titleRow.layout.width;
            float room = hero - _heroTitle.resolvedStyle.paddingLeft;
            if (title > 0f && room > 0f)
            {
                float scale = room / title;
                if (!Mathf.Approximately(_titleRow.resolvedStyle.scale.value.x, scale))
                {
                    _titleRow.style.scale = new Scale(new Vector2(scale, scale));
                }
            }
        }

        /// <summary>Gives a length its value unless it has it already, so that a fit run again changes nothing.</summary>
        private static void Set(StyleLength given, float units, Action<StyleLength> set)
        {
            if (given.keyword == StyleKeyword.Undefined && Mathf.Approximately(given.value.value, units))
            {
                return;
            }

            set(units);
        }

        public void InkResolved() => _backdrop.Paint(_ink);

        /// <summary>Shows the home screen, and starts its motions: the attract lot, the LOT plate's nudge and PLAY's pulse.</summary>
        public void Show(AppScreen.Home home)
        {
            int levels = home.Levels;
            int next = home.Next.TryGet(out LevelNumber number) ? number.Value : levels + 1;
            _levelsLine.text = home.Next.TryGet(out LevelNumber shown) ? Copy.Caps(Copy.HomeLine(shown, levels)) : Copy.AllPlayedLine(levels);
            int first = Mathf.Max(1, Mathf.Min(next - (Cells - 1), levels - (Cells - 1)));
            for (int index = 0; index < Cells; index++)
            {
                int level = first + index;
                LevelCellButton cell = _cells[index];
                bool exists = level >= 1 && level <= levels;
                cell.style.visibility = exists ? Visibility.Visible : Visibility.Hidden;
                if (exists)
                {
                    var levelNumber = new LevelNumber(level);
                    cell.Paint(Copy.LevelNumberText(levelNumber), current: level == next, home.Stars.Of(levelNumber));
                }
            }

            _play.style.display = home.Next.HasValue ? DisplayStyle.Flex : DisplayStyle.None;
            _done.style.display = home.Next.HasValue ? DisplayStyle.None : DisplayStyle.Flex;
            _levelList.style.display = _navigator.CanShowLevelList ? DisplayStyle.Flex : DisplayStyle.None;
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

            (PanelRect lot, PanelRect bays) = AttractRoom(entry.Level.Size);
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

        /// <summary>
        /// The attract lot's room in its box (Q174), the lot and its bays' 84 units together in the box's middle. Design A:
        /// the box's width, the lot as high as it is wide but no higher than the box leaves over the bays; on a phone the box
        /// stops at its design height, 408, so the lot is today's 344 x 324. Design B: the lot's slot fitted as a box in what
        /// the bays leave, as the designs' kit fits it (<see cref="LotGeometry.BoxFor"/>), at the box's right edge, under
        /// Rules.
        /// </summary>
        private (PanelRect Lot, PanelRect Bays) AttractRoom(LotSize size)
        {
            int width = Whole.Floor(_attract.layout.width);
            int height = Whole.Floor(_attract.layout.height);
            int over = Mathf.Max(0, height - AttractBays);
            PanelSize slot = _shape.Layout == ScreenLayout.Column
                ? new PanelSize(new HorizontalPanelUnits(width), new VerticalPanelUnits(Mathf.Min(width, over)))
                : LotGeometry.BoxFor(new PanelSize(new HorizontalPanelUnits(width), new VerticalPanelUnits(over)), size, LotStage.Home);
            int left = width - slot.Width.Value;
            int top = Mathf.Max(0, (height - slot.Height.Value - AttractBays) / 2);
            var lot = new PanelRect(new HorizontalPanelUnits(left), new VerticalPanelUnits(top), slot);
            var bays = new PanelRect(new HorizontalPanelUnits(left), new VerticalPanelUnits(top + slot.Height.Value), new PanelSize(slot.Width, new VerticalPanelUnits(AttractBays)));
            return (lot, bays);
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

        private void ShowLevelList()
        {
            _navigator.ShowLevelList();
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

                float w = resolvedStyle.width;
                float h = resolvedStyle.height;
                SetPlate(w, h);
                Shapes.FillPolygon(context, _points, 6, new Vector2(0f, 4f), _ink.AccentBase);
                Shapes.FillPolygon(context, _points, 6, Vector2.zero, _ink.Accent);
                _points[0] = new Vector2(0f, 0f);
                _points[1] = new Vector2(w - Cut, 0f);
                _points[2] = new Vector2(w - Cut + 2f, 2f);
                _points[3] = new Vector2(0f, 2f);
                Shapes.FillPolygon(context, _points, 4, Vector2.zero, _ink.Gleam30);
                DrawWord(context, w, h);
            }

            /// <summary>
            /// LOT in white, from the shipped font's outlines (Core's LotWord): each letter's curves cut into chords that keep
            /// within a fiftieth of a unit of them and filled as polygons, the outer outline in white and a counter (the O's)
            /// in the plate's red over it, so that no fill holds a hole and every edge is smoothed; the painter's own curves
            /// came out coarser, and a filled hole lost its smoothing near where its outline closes. The T, which reaches the
            /// plate's cut corner, is cut along the plate's outline by geometry, as the prototype's clip-path cuts it.
            /// </summary>
            private void DrawWord(MeshGenerationContext context, float w, float h)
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
                        Shapes.FillPolygon(context, outline, outline.Length, Vector2.zero, _ink.White);
                    }
                }

                foreach ((Vector2[] outline, bool counter) in _word)
                {
                    if (counter)
                    {
                        Shapes.FillPolygon(context, outline, outline.Length, Vector2.zero, _ink.Accent);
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
