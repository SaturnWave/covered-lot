using System;
using System.Collections.Generic;
using System.Linq;
using CoveredLot.Client.Drawing;
using CoveredLot.Core;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Core.Settings;
using CoveredLot.Core.Sounds;
using PuzzleCore;
using PuzzleCore.Jam;
using PuzzleCore.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Stage
{
    /// <summary>What the stage tells the screen it stands on, as the prototype's stage emits its events.</summary>
    public interface IStageEvents
    {
        /// <summary>Taps the session with the piece and returns what the tap did; the screen keeps the session.</summary>
        TapFeedback Tap(PieceId piece);

        /// <summary>The bays free changed: a piece flew off to one, or three left it.</summary>
        void FreeChanged(int free);

        /// <summary>A tarp came off as its piece left, showing the colour.</summary>
        void Lifted(PieceId piece, ColourId colour);

        /// <summary>Three of a colour left the bays.</summary>
        void Cleared(ColourId colour);

        /// <summary>
        /// A press on a piece while the level is in play, whatever the press then does: a slide or a tap that sends the
        /// piece out, a bump, the slide's hint, a long press, a press let go before its slide armed or held too long, a
        /// press that Insight's pick or Mark cannot take, a second finger's. The player is at the board: after the merge
        /// with master the screen tells the session (GameSession.Touched), so the stall clock counts every touch of the
        /// board, not only the moves.
        /// </summary>
        void Touched();

        /// <summary>A piece ran into what stands in its way.</summary>
        void Bumped();

        /// <summary>A piece that could leave was only tapped, while pieces leave by a slide.</summary>
        void Hinted();

        /// <summary>A long press, or a tap while Mark is on, asks for a tarp's marks.</summary>
        void MarkWanted(PieceId piece);

        /// <summary>A tap while Insight picks asks to lift a tarp.</summary>
        void PickWanted(PieceId piece);

        /// <summary>
        /// The level's end is told, as the prototype's stage tells it: a win once the lot's marks have faded, before its
        /// replay, which plays on under the win card; a fail after its flash and the lot's dimming.
        /// </summary>
        void Ended(bool won);
    }

    /// <summary>
    /// The lot as the design stages it (Covered Lot v2: covered-lot-game.js Stage and covered-lot-game-v2.js Stage2): the
    /// slab, the pillars, the pieces and their tarps, the ahead links, the exit dock, and every motion of the prototype,
    /// from the pieces dropping in, a slide armed toward the lot's edge, a tarp yanked off, a flight to the bay, the
    /// squash and dust of the landing, three of a kind jumping, flashing and bursting, the others springing over, a bump
    /// against a blocker, Insight's peek, to the win's replay and the fail's flash. The session is tapped at once, as the
    /// game always has; the stage then plays what the tap did, from the engine's events, and its sequences keep the
    /// prototype's order and timing on the motion clock, and sounds each moment as it is seen (P15 item 3). With reduced
    /// motion a piece fades out and in at its bay instead of flying there, as the prototype has it, and nothing shakes,
    /// nudges or goes past its place and back. It drives no rules: what blocks a slide, which covers the ledger outlines and
    /// which bay a piece takes all come from Core.
    /// </summary>
    public sealed class LotScene : VisualElement
    {
        private const float ArmDistance = 20f;

        /// <summary>How far a lost level's pieces fade under its card: to 30% (the prototype's fail).</summary>
        private const float FailDim = 0.3f;
        private const float MoveThreshold = 6f;
        private const long LongPressMs = 500;

        private readonly Ink _ink;
        private readonly MotionClock _clock;
        private readonly IStageEvents _events;
        private readonly GameSounds _sounds;
        private readonly bool _interactive;
        private readonly Layer _root;
        private readonly SlabFigure _floor;
        private readonly VisualElement _ghosts = Layer.Plain();
        private readonly PillarsFigure _pillars;
        private readonly LaneFigure _lane;
        private readonly VisualElement _pieces = Layer.Plain();
        private readonly FloorVeil _floorVeil;
        private readonly LinksFigure _links;
        private readonly VisualElement _marks = Layer.Plain();
        private readonly RailFigure _rail;
        private readonly VisualElement _tokens = Layer.Plain();
        private readonly VisualElement _flying = Layer.Plain();
        private readonly VisualElement _touches = Layer.Plain();
        private readonly VisualElement _effects = Layer.Plain();
        private readonly BracketsFigure _highlight;
        private readonly BracketsFigure _selection;
        private readonly PickFigure _pick;
        private readonly List<Piece> _all = new();
        private readonly List<BayEntry> _slots = new();
        private readonly List<PieceId> _moves = new();
        private readonly Stack<ParticleFigure> _spareParticles = new();

        private GameSession? _session;
        private LotStage _stageKind;
        private Option<LotGeometry> _geometry;
        private Option<BayRailGeometry> _bayRail;
        private int _flyingCount;

        /// <summary>How many pieces are about to leave whose taps the session has taken (<see cref="PlayOut"/>).</summary>
        private int _settingOut;

        /// <summary>The state of the stage's scatter (<see cref="Scatter"/>).</summary>
        private uint _scatter = 0x9E3779B9u;
        private int _clearing;
        private bool _ending;
        private bool _auto;

        /// <summary>
        /// Whether the pieces are still dropping in (the intro): until they land, the lot takes no press, so the second tap
        /// of a double tap on the plate that loaded the level (Retry, Next level, Play) makes no move in it.
        /// </summary>
        private bool _droppingIn;
        private RingFigure? _blockRing;
        private Option<ColourId> _highlighted;
        private Drag? _drag;
        private RepeatedMotion? _pickPulse;

        /// <summary>The tarp whose marks are open, outlined in red (<see cref="Select"/>).</summary>
        private Option<PieceId> _selected;

        /// <param name="ink">The shared ink.</param>
        /// <param name="clock">The clock the stage's motions run on.</param>
        /// <param name="events">What the stage tells its screen.</param>
        /// <param name="sounds">What the stage's moments sound through.</param>
        /// <param name="interactive">Whether a player can touch the pieces, which they cannot in the home screen's attract lot and in a replay.</param>
        public LotScene(Ink ink, MotionClock clock, IStageEvents events, GameSounds sounds, bool interactive)
        {
            _ink = ink;
            _clock = clock;
            _events = events;
            _sounds = sounds;
            _interactive = interactive;
            AddToClassList(StyleNames.Stage);
            pickingMode = PickingMode.Ignore;
            _root = new Layer();
            _floor = new SlabFigure(ink);
            _pillars = new PillarsFigure(ink);
            _lane = new LaneFigure(ink);
            _floorVeil = new FloorVeil(ink, paintsAhead: interactive);
            _links = new LinksFigure(ink);
            _rail = new RailFigure(ink);
            _highlight = new BracketsFigure(ink, accent: false, arm: 9f);
            _selection = new BracketsFigure(ink, accent: true, arm: 11f);
            _pick = new PickFigure(ink);
            _marks.Add(_highlight);
            _marks.Add(_selection);
            _marks.Add(_pick);
            foreach (VisualElement layer in new[] { _floor, _ghosts, _pillars, _lane, _pieces, _floorVeil, _links, _marks, _rail, _tokens, _flying, _touches, _effects })
            {
                _root.Add(layer);
            }

            Add(_root);
        }

        /// <summary>How a piece is sent out: a slide, the default, or a tap (U18's setting).</summary>
        public SlideBy SlideBy { get; set; } = SlideBy.Drag;

        /// <summary>Whether Insight picks a tarp: the next tap on one asks to lift it.</summary>
        public bool PickMode { get; private set; }

        /// <summary>Whether Mark is on: the next tap on a tarp asks for its marks.</summary>
        public bool MarkMode { get; set; }

        /// <summary>The lot's geometry as laid out; None before the first layout.</summary>
        public Option<LotGeometry> Geometry => _geometry;

        /// <summary>The bays' rail as laid out; None before the first layout.</summary>
        internal Option<BayRailGeometry> Rail => _bayRail;

        /// <summary>Whether nothing moves on the stage.</summary>
        public bool IsIdle => _clock.IsIdle;

        /// <summary>Whether every motion on the stage stands still where it is, as while an ad covers the game.</summary>
        public bool StandsStill
        {
            get => _clock.StandsStill;
            set => _clock.StandsStill = value;
        }

        /// <summary>
        /// Shows the session's lot in the bands, as the prototype's load does: every figure made afresh from the session as
        /// it is now, and, when asked, the pieces dropping in. Any motion still running stops.
        /// </summary>
        public void Load(GameSession session, PanelRect lotBand, PanelRect baysBand, LotStage stage, bool intro)
        {
            StopAll();
            _session = session;
            _stageKind = stage;
            _ending = false;
            _selected = Option.None<PieceId>();
            _moves.Clear();
            Build(lotBand, baysBand);
            if (intro && _geometry.HasValue)
            {
                _droppingIn = true;
                _clock.Start(Intro());
            }
        }

        /// <summary>
        /// Lays the lot out again in new bands, as it now stands, with no motion: a change of the screen's size. What the
        /// screen has turned on stays on (Insight's pick, Mark, the ledger highlight, the open sheet's outline). A level
        /// that is over stays ended, dimmed when it was lost; one whose end had not played out yet ends at once, so the
        /// screen still shows its card.
        /// </summary>
        public void Relayout(PanelRect lotBand, PanelRect baysBand)
        {
            if (_session is null)
            {
                return;
            }

            bool picking = PickMode;
            bool marking = MarkMode;
            bool ended = Ended;
            Option<ColourId> highlighted = _highlighted;
            Option<PieceId> selected = _selected;
            StopAll();
            Build(lotBand, baysBand);
            MarkMode = marking;
            if (picking)
            {
                SetPick(true);
            }

            if (highlighted.HasValue)
            {
                Highlight(highlighted);
            }

            Select(selected);
            if (_session.Outcome is Outcome.InPlay)
            {
                return;
            }

            _ending = true;
            Ended = true;
            Finished = true;
            if (_session.Outcome is Outcome.Failed && !IsReplay)
            {
                FadeLayers(FailDim);
            }

            if (!ended)
            {
                _events.Ended(won: _session.Outcome is Outcome.Won);
            }
        }

        /// <summary>Stops every motion and drops every drag, as the prototype's stopAll.</summary>
        public void StopAll()
        {
            _clock.StopAll();
            if (_drag is not null)
            {
                EndDrag();
            }

            _auto = false;
            _droppingIn = false;
        }

        /// <summary>
        /// Turns Insight's pick on or off: a dashed red outline round every tarp it can lift, pulsing until the player has
        /// picked, or standing where motion is reduced.
        /// </summary>
        public void SetPick(bool on)
        {
            EndThePick();
            PickMode = on;
            if (!on || _session is null)
            {
                return;
            }

            var boxes = new List<Rect>();
            foreach (Piece piece in _all)
            {
                if (piece.Covered && !piece.Gone && !piece.Peeked)
                {
                    boxes.Add(new Rect(piece.Rest.x - 5f, piece.Rest.y - 5f, piece.Rest.width + 10f, piece.Rest.height + Depth + 10f));
                }
            }

            _pick.Show(boxes);
            _pickPulse = _clock.Repeat(900, share => _pick.style.opacity = 0.55f + (0.45f * Mathf.Cos(Mathf.PI * 2f * share)));
        }

        private void EndThePick()
        {
            PickMode = false;
            _pickPulse?.Stop();
            _pickPulse = null;
            _pick.style.opacity = 1f;
            _pick.Show(Array.Empty<Rect>());
        }

        /// <summary>Outlines in cream the tarps that could still be the colour (the ledger highlight) and dims the rest; None clears it.</summary>
        public void Highlight(Option<ColourId> colour)
        {
            _highlighted = colour;
            if (_session is null)
            {
                return;
            }

            var candidates = new HashSet<byte>();
            if (colour.TryGet(out ColourId picked))
            {
                foreach (PieceId id in LedgerHighlight.CoversOf(_session, picked))
                {
                    candidates.Add(id.Value);
                }
            }

            var boxes = new List<Rect>();
            foreach (Piece piece in _all)
            {
                if (!piece.Covered || piece.Gone)
                {
                    continue;
                }

                bool lit = candidates.Contains(piece.Id.Value);
                piece.Figure.Faded = colour.HasValue && !lit;
                if (lit)
                {
                    boxes.Add(new Rect(piece.Rest.x - 5f, piece.Rest.y - 5f, piece.Rest.width + 10f, piece.Rest.height + Depth + 10f));
                }
            }

            _highlight.Show(boxes);
            _highlight.style.opacity = 0f;
            _clock.Run(160, (t, _) => _highlight.style.opacity = t, Curve.Linear);
        }

        /// <summary>Outlines in red the tarp whose marks are open, or none.</summary>
        public void Select(Option<PieceId> piece)
        {
            _selected = piece;
            if (piece.TryGet(out PieceId id) && Find(id) is { } selected)
            {
                Rect rest = selected.Rest;
                _selection.Show(new[] { new Rect(rest.x - 6f, rest.y - 6f, rest.width + 12f, rest.height + Depth + 12f) });
            }
            else
            {
                _selection.Show(Array.Empty<Rect>());
            }
        }

        /// <summary>Draws a tarp's extras again after its marks changed: the tag, and the tape with the marked colours.</summary>
        public void RefreshCover(PieceId id)
        {
            if (Find(id) is { } piece && !piece.Gone)
            {
                CoverExtras(piece);
            }

            if (_highlighted.HasValue)
            {
                Highlight(_highlighted);
            }
        }

        /// <summary>Insight's peek: the tarp fades off a piece that keeps it, showing its colour (the prototype's peek).</summary>
        public void Peek(PieceId id)
        {
            if (_session is null || Find(id) is not { } piece || piece.Gone)
            {
                return;
            }

            _sounds.Peeked();
            piece.Peeked = true;
            piece.Swatch = Option.Some(SwatchShownOn(id));
            PieceFigure over = Figure(piece, Option.None<Swatch>(), _flying);
            over.HasSide = false;
            over.Shape();
            piece.Figure.Paint(piece.Swatch, peeked: true);
            CoverExtras(piece);
            Burst(new Vector2(piece.Figure.X, piece.Figure.Y), _ink.Cream, 8, 0.5f);
            _clock.Start(FadeAndDrop(over, 420f));
            if (_highlighted.HasValue)
            {
                Highlight(_highlighted);
            }
        }

        /// <summary>Plays the pieces out in this order, one every gap, as the home screen's attract lot does (the prototype's autoplay).</summary>
        public Routine Autoplay(IReadOnlyList<PieceId> order, float gap) => _clock.Start(AutoplayRoutine(order, gap));

        /// <summary>
        /// Plays a piece out as the autoplay does, but one whose tap the session has taken already: a replay's page steps
        /// through the try itself, and may send the next piece off while this one still flies.
        /// </summary>
        public void PlayOut(TapFeedback.Moved moved)
        {
            if (Find(moved.Piece) is { Gone: false } piece)
            {
                _clock.Start(PlayOutRoutine(piece, moved));
            }
        }

        /// <summary>Drops one piece into the lot as the start drops them all: the one that a replay's step back has put there again.</summary>
        public void DropBackIn(PieceId id)
        {
            if (Find(id) is { Gone: false } piece)
            {
                Raise(piece.Figure);
                _clock.Start(DropIn(piece.Figure, delay: 0f));
            }
        }

        /// <summary>Whether the level's end has been told (<see cref="IStageEvents.Ended"/>); a win's replay may still be playing.</summary>
        public bool Ended { get; private set; }

        /// <summary>Whether the level's end has played out, a win's replay included: the stage has nothing left to show (the prototype's finish).</summary>
        public bool Finished { get; private set; }

        private float Depth => _geometry.TryGet(out LotGeometry? geometry) ? geometry.Depth : 6f;

        /// <summary>Whether the lot is only watched: it then shows no clues, and at its end the lot stays as the try left it.</summary>
        private bool IsReplay => _stageKind == LotStage.Replay;

        /// <summary>
        /// Fades the layers a lost level dims under its card (the prototype's pieces, ghosts, links, pillars and marks), each
        /// as one layer over the lot's floor, to show this much of them: the floor's veil lays the floor over the ghosts, the
        /// pillars and the pieces, whose shapes lie on one another, by the share the fade takes away, so that the floor's
        /// lines show through them as through the prototype's board (<see cref="FloorVeil"/>); the links and the marks,
        /// each shape of one colour and drawn over the veil, fade by the layer's opacity.
        /// </summary>
        private void FadeLayers(float shows)
        {
            _floorVeil.Cover(1f - shows);
            _links.style.opacity = shows;
            _marks.style.opacity = shows;
        }

        private void Build(PanelRect lotBand, PanelRect baysBand)
        {
            GameSession session = _session!;
            foreach (VisualElement layer in new[] { _ghosts, _pieces, _tokens, _flying, _touches, _effects })
            {
                layer.Clear();
            }

            foreach (VisualElement layer in new VisualElement[] { _floor, _ghosts, _pillars, _pieces, _links, _marks, _rail })
            {
                layer.style.opacity = 1f;
            }

            _floorVeil.Cover(0f);

            _root.style.translate = new Translate(0, 0);
            _all.Clear();
            _slots.Clear();
            _flyingCount = 0;
            _settingOut = 0;
            _clearing = 0;
            ClearBlocker();
            _highlighted = Option.None<ColourId>();
            EndThePick();
            MarkMode = false;
            Ended = false;
            Finished = false;
            _highlight.Show(Array.Empty<Rect>());
            _selection.Show(Array.Empty<Rect>());
            _lane.Hide();
            BoardPicture board = BoardPicture.Of(session);
            HudPicture hud = HudPicture.Of(session);
            _geometry = LotGeometry.Fit(lotBand, board.Size, _stageKind);
            _bayRail = RailIn(baysBand, hud.Bays.Count);
            if (!_geometry.TryGet(out LotGeometry? geometry) || !_bayRail.TryGet(out BayRailGeometry? rail))
            {
                return;
            }

            _floor.Show(geometry, board.Size);
            _floorVeil.Show(geometry, board.Size);
            var pillarCells = new List<GridCell>();
            foreach (PillarPicture pillar in board.Pillars)
            {
                pillarCells.Add(pillar.Cell);
            }

            _pillars.Show(geometry, pillarCells);
            _links.Show(geometry, IsReplay ? ReadOnlyArray.Empty<AheadLinkPicture>() : board.AheadLinks);
            _links.style.opacity = 1f;
            _rail.Show(rail, session.Entry.PeakPar.Bays.Value, Copy.ParFlag);
            bool coveredLevel = session.Entry.Level.IsCoveredLevel;
            foreach (TilePicture tile in board.Tiles)
            {
                Piece piece = MakePiece(tile.Piece, tile.Box, tile.Facing, tile.Badge, geometry, startsCovered: StartsCovered(session, tile.Piece));

                // A piece in the lot still wears its tarp, which comes off only as the piece leaves (the engine's Park); an
                // Insight, this attempt's or one carried over from an earlier attempt, shows its colour through it, as Peek does.
                piece.Covered = piece.StartsCovered;
                piece.Peeked = piece.StartsCovered && tile.Face is TileFace.Open;
                piece.Swatch = tile.Face is TileFace.Open open ? Option.Some(open.Swatch) : Option.None<Swatch>();
                piece.Figure.Paint(piece.Covered && !piece.Peeked ? Option.None<Swatch>() : piece.Swatch, peeked: piece.Peeked);
                CoverExtras(piece);
                _pieces.Add(piece.Figure);
                if (_interactive)
                {
                    WireInput(piece);
                }
            }

            foreach (GhostPicture ghost in board.Ghosts)
            {
                Piece piece = MakePiece(ghost.Piece, ghost.Box, FacingOf(session, ghost.Piece), ghost.Badge, geometry, startsCovered: StartsCovered(session, ghost.Piece));
                piece.Gone = true;
                piece.Swatch = Option.Some(ghost.Swatch);
                if (coveredLevel)
                {
                    GhostFigure figure = Ghost(piece, ghost.Swatch, ghost.MarkConfirmed);
                    figure.style.opacity = 1f;
                }
            }

            for (int index = 0; index < session.Entry.Level.VehicleCount; index++)
            {
                var id = new PieceId((byte)index);
                if (Find(id) is null)
                {
                    LotLevel level = session.Entry.Level;
                    Piece left = MakePiece(id, GridBox.Of(level, id), FacingOf(session, id), Option.None<ClueNumber>(), geometry, StartsCovered(session, id));
                    left.Gone = true;
                    left.Swatch = Option.Some(SwatchShownOn(id));
                }
            }

            for (int place = 0; place < hud.Bays.Count; place++)
            {
                if (hud.Bays[place] is BayPicture.Filled filled)
                {
                    PieceFigure token = Token(filled.Swatch, rail, place);
                    _slots.Add(new BayEntry(filled.Swatch, token) { State = EntryState.Landed });
                }
            }

            _events.FreeChanged(FreeCount());
        }

        /// <summary>
        /// The bays' rail in its band. A replay has it beside the lot on the wider windows, in a band higher than it is wide
        /// (<see cref="ReplayTable"/>), where it stands upright.
        /// </summary>
        private Option<BayRailGeometry> RailIn(PanelRect band, int bays) =>
            IsReplay && band.Size.Height.Value > band.Size.Width.Value ? BayRailGeometry.FitUpright(band, bays) : BayRailGeometry.Fit(band, bays);

        private Piece MakePiece(PieceId id, GridBox box, Facing facing, Option<ClueNumber> badge, LotGeometry geometry, bool startsCovered)
        {
            PanelRect rect = geometry.PieceRect(box);
            var rest = new Rect(rect.X.Value, rect.Y.Value, rect.Size.Width.Value, rect.Size.Height.Value);
            int length = Math.Max(box.Rows, box.Columns);
            bool vertical = facing == Facing.North || facing == Facing.South;
            float back = (length - 1) / 2f * geometry.Cell;
            Vector2 backOffset = facing switch
            {
                Facing.North => new Vector2(0f, back),
                Facing.South => new Vector2(0f, -back),
                Facing.East => new Vector2(-back, 0f),
                _ => new Vector2(back, 0f),
            };
            Option<string> tag = !IsReplay && badge.TryGet(out ClueNumber number) ? Option.Some(number.Text) : Option.None<string>();
            var piece = new Piece(id, box, facing, vertical, rest, backOffset, tag)
            {
                StartsCovered = startsCovered,
            };
            piece.Figure = Figure(piece, Option.None<Swatch>(), null);
            piece.Figure.Id = Option.Some(id);
            _all.Add(piece);
            return piece;
        }

        private PieceFigure Figure(Piece piece, Option<Swatch> colour, VisualElement? parent)
        {
            LotGeometry geometry = _geometry.TryGet(out LotGeometry? fitted) ? fitted : throw new InvalidOperationException("A piece is made only in a laid-out lot.");
            var figure = new PieceFigure(
                _ink,
                piece.Rest.center.x,
                piece.Rest.center.y,
                piece.Rest.width,
                piece.Rest.height,
                piece.Facing,
                geometry.Nose,
                colour,
                piece.Back.x,
                piece.Back.y,
                geometry.Cell * 0.16f)
            {
                Depth = geometry.Depth,
                Inner = geometry.Inner,
            };
            figure.Shape();
            parent?.Add(figure);
            return figure;
        }

        private PieceFigure Token(Swatch swatch, BayRailGeometry rail, int place)
        {
            Vector2 well = WellCentre(rail, place);
            float side = rail.Well - 8f;
            var token = new PieceFigure(_ink, well.x, well.y, side, side, Facing.North, 3f, Option.Some(swatch), 0f, 0f, rail.Well * 0.15f)
            {
                Depth = 4f,
            };
            token.Shape();
            _tokens.Add(token);
            return token;
        }

        private static Vector2 WellCentre(BayRailGeometry rail, int place)
        {
            PanelRect well = rail.WellAt(Math.Min(place, rail.Bays - 1));
            return new Vector2(well.X.Value + (rail.Well / 2f), well.Y.Value + (rail.Well / 2f));
        }

        private void CoverExtras(Piece piece)
        {
            PieceFigure figure = piece.Figure;
            if (!piece.StartsCovered || _session is null)
            {
                figure.ClearExtras();
                return;
            }

            float inner = figure.Inner;
            float left = figure.MarkX - (inner / 2f) + 3f;
            float top = figure.MarkY - (inner / 2f) + 3f;
            figure.ShowTag(piece.Badge, left, top + 1f);
            var marks = new List<Swatch>();
            if (!piece.Peeked)
            {
                foreach (ColourId colour in _session.MarksOn(piece.Id).Colours)
                {
                    marks.Add(Palette.SwatchOf(colour));
                }
            }

            figure.ShowTape(marks, left, figure.MarkY + (inner / 2f) - 5f, inner);
        }

        private GhostFigure Ghost(Piece piece, Swatch swatch, bool confirmed)
        {
            LotGeometry geometry = _geometry.TryGet(out LotGeometry? fitted) ? fitted : throw new InvalidOperationException("A ghost is made only in a laid-out lot.");
            var ghost = new GhostFigure(_ink, piece.Rest, piece.Facing, geometry.Nose, swatch, piece.Back, geometry.Cell, geometry.Inner, piece.Badge, confirmed);
            _ghosts.Add(ghost);
            return ghost;
        }

        private void WireInput(Piece piece)
        {
            PieceFigure figure = piece.Figure;
            figure.pickingMode = PickingMode.Position;
            figure.AddToClassList(StyleNames.Tile);
            figure.RegisterCallback<PointerDownEvent>(down => Down(down, piece));
            figure.RegisterCallback<PointerMoveEvent>(move => Moved(move));
            figure.RegisterCallback<PointerUpEvent>(up => Release(up.pointerId));
            figure.RegisterCallback<PointerCancelEvent>(cancel => Cancel(cancel.pointerId));
        }

        // ----- input (the prototype's down, onMove, onUp) -----

        private void Down(PointerDownEvent down, Piece piece)
        {
            if (Begin(piece, this.WorldToLocal(down.position), down.pointerId))
            {
                down.StopPropagation();
            }
        }

        /// <summary>
        /// A press on a piece at this point of the stage (the prototype's down); says whether the press was taken. Every press
        /// on a piece while the level is in play is told as a touch first (<see cref="IStageEvents.Touched"/>), whatever it
        /// then does.
        /// </summary>
        private bool Begin(Piece piece, Vector2 at, int pointerId)
        {
            if (!_interactive || _session is null || piece.Gone || !(_session.Outcome is Outcome.InPlay) || _ending || _auto || _droppingIn)
            {
                return false;
            }

            _events.Touched();
            if (piece.Busy)
            {
                return false;
            }

            if (PickMode)
            {
                if (piece.Covered && !piece.Peeked)
                {
                    _events.PickWanted(piece.Id);
                }

                return true;
            }

            if (MarkMode)
            {
                if (piece.Covered)
                {
                    _events.MarkWanted(piece.Id);
                }

                return true;
            }

            if (_drag is not null)
            {
                return true;
            }

            ClearBlocker();
            Option<SlideBlocker> blocker = SlideBlocker.Of(_session, piece.Id);
            _drag = new Drag(piece, at, pointerId, blocker, blocker.TryGet(out SlideBlocker? found) ? GapTo(piece, found) : float.PositiveInfinity);
            if (pointerId != ScriptPointer)
            {
                piece.Figure.CapturePointer(pointerId);
            }

            if (piece.Covered)
            {
                Drag started = _drag;
                _drag.LongPress = schedule.Execute(() => LongPress(started)).StartingIn(LongPressMs);
            }

            Press(piece, true);
            return true;
        }

        /// <summary>The pointer id of a press the captures run makes (<see cref="ScriptDown"/>), which no device pointer has.</summary>
        private const int ScriptPointer = -7;

        /// <summary>The captures run's press on a piece, at its centre (development builds' design captures).</summary>
        internal void ScriptDown(PieceId id)
        {
            if (Find(id) is { } piece)
            {
                _ = Begin(piece, new Vector2(piece.Figure.X, piece.Figure.Y), ScriptPointer);
            }
        }

        /// <summary>The captures run's drag of its press, this far from where it began.</summary>
        internal void ScriptMoveBy(Vector2 delta)
        {
            if (_drag is { } drag)
            {
                DragTo(drag.Start + delta, ScriptPointer);
            }
        }

        /// <summary>The captures run's release of its press.</summary>
        internal void ScriptUp() => Release(ScriptPointer);

        /// <summary>The Ahead tags' links the lot draws now, for the tests' reads.</summary>
        internal IReadOnlyList<(Vector2 From, Vector2 To, bool Same)> LinksShown => _links.Shown;

        /// <summary>The pillars the lot draws now, their centres and their side, for the tests' reads.</summary>
        internal PillarsFigure PillarsShown => _pillars;

        /// <summary>The floor's veil over the pieces, for the tests' reads.</summary>
        internal FloorVeil FloorVeilShown => _floorVeil;

        /// <summary>The colours of the tokens standing in the bays, from the first bay on, as the bays show them: for the tests' reads.</summary>
        internal List<Swatch> BayColours()
        {
            var colours = new List<Swatch>();
            foreach (PieceFigure token in _tokens.Children().OfType<PieceFigure>().OrderBy(token => token.X))
            {
                if (token.Colour.TryGet(out Swatch swatch))
                {
                    colours.Add(swatch);
                }
            }

            return colours;
        }

        /// <summary>A test's slide of the piece: a press at its centre, a drag toward its nose past the slide's arming, and the release.</summary>
        internal void ScriptSlide(PieceId id)
        {
            if (Find(id) is null)
            {
                return;
            }

            ScriptArm(id);
            ScriptUp();
        }

        /// <summary>A test's press of the piece at its centre, dragged toward its nose past the slide's arming and held: <see cref="ScriptUp"/> lets it go.</summary>
        internal void ScriptArm(PieceId id)
        {
            if (Find(id) is not { } piece)
            {
                return;
            }

            ScriptDown(id);
            ScriptMoveBy(piece.Direction * (ArmDistance * 2f));
        }

        private void LongPress(Drag drag)
        {
            if (_drag != drag || drag.Moved)
            {
                return;
            }

            drag.LongFired = true;
            drag.LongPress = null;
            SetOff(drag.Piece, 0f);
            Press(drag.Piece, false);
            _events.MarkWanted(drag.Piece.Id);
        }

        private void Moved(PointerMoveEvent move) => DragTo(this.WorldToLocal(move.position), move.pointerId);

        /// <summary>The press dragged to this point of the stage (the prototype's onMove).</summary>
        private void DragTo(Vector2 at, int pointerId)
        {
            Drag? drag = _drag;
            if (drag is null || pointerId != drag.PointerId)
            {
                return;
            }

            Vector2 delta = at - drag.Start;
            if (!drag.Moved && delta.magnitude > MoveThreshold)
            {
                drag.Moved = true;
                drag.LongPress?.Pause();
                drag.LongPress = null;
            }

            if (SlideBy != SlideBy.Drag || drag.LongFired)
            {
                return;
            }

            Piece piece = drag.Piece;
            float forward = Vector2.Dot(delta, piece.Direction);
            float off = forward >= 0f ? Mathf.Min(forward, drag.Limit) : Mathf.Max(forward * 0.2f, -6f);
            SetOff(piece, off);
            if (drag.Blocker.TryGet(out SlideBlocker? blocker))
            {
                if (forward >= drag.Limit && !drag.Contact)
                {
                    drag.Contact = true;
                    Contact(piece, blocker);
                }

                return;
            }

            bool armed = off >= ArmDistance;
            if (forward > 8f || armed)
            {
                ShowLane(piece, armed);
            }
            else
            {
                _lane.Hide();
            }

            if (armed != drag.Armed)
            {
                drag.Armed = armed;
                ArmWell(armed);
                if (armed)
                {
                    _sounds.Armed();
                }
            }
        }

        /// <summary>
        /// The press cancelled, as a system gesture may take a touch: no move and no tap, and the piece goes back to its
        /// place. Only the cancelled pointer's own press ends; another finger's cancel leaves it. (Today's input path reports
        /// a cancelled touch as a release, so this guards a later one that tells them apart.)
        /// </summary>
        private void Cancel(int pointerId)
        {
            Drag? drag = _drag;
            if (drag is null || pointerId != drag.PointerId)
            {
                return;
            }

            EndDrag();
            _lane.Hide();
            ArmWell(false);
            if (!drag.LongFired)
            {
                _clock.Start(ReturnHome(drag.Piece));
            }
        }

        /// <summary>
        /// Lets go of the press a finger still holds on a piece, if any, as a cancelled one (<see cref="Cancel"/>):
        /// no move, no tap and no long press, and the piece goes back to its place. The play screen calls it as the
        /// leave card (P12 item 6) or the rules come over the lot, which a second finger may still be pressing; that
        /// finger's later moves and its release find no press.
        /// </summary>
        public void CancelPress()
        {
            if (_drag is { } drag)
            {
                Cancel(drag.PointerId);
            }
        }

        /// <summary>The press let go (the prototype's onUp).</summary>
        private void Release(int pointerId)
        {
            Drag? drag = _drag;
            if (drag is null || pointerId != drag.PointerId)
            {
                return;
            }

            EndDrag();
            Piece piece = drag.Piece;
            if (drag.LongFired)
            {
                return;
            }

            bool tap = !drag.Moved && (Time.realtimeSinceStartup - drag.Began) * 1000f < LongPressMs;
            _lane.Hide();
            ArmWell(false);
            if (SlideBy == SlideBy.Tap)
            {
                if (tap)
                {
                    DoTap(piece);
                }
                else
                {
                    Press(piece, false);
                }

                return;
            }

            if (drag.Armed)
            {
                Commit(piece);
                return;
            }

            if (drag.Contact)
            {
                _clock.Start(ReturnHome(piece));
                return;
            }

            if (tap)
            {
                if (drag.Blocker.HasValue)
                {
                    DoTap(piece);
                }
                else
                {
                    _clock.Start(Teach(piece));
                }

                return;
            }

            _clock.Start(ReturnHome(piece));
        }

        private void EndDrag()
        {
            Drag? drag = _drag;
            _drag = null;
            if (drag is null)
            {
                return;
            }

            drag.LongPress?.Pause();
            if (drag.PointerId != ScriptPointer && drag.Piece.Figure.HasPointerCapture(drag.PointerId))
            {
                drag.Piece.Figure.ReleasePointer(drag.PointerId);
            }
        }

        private void Commit(Piece piece)
        {
            TapFeedback feedback = _events.Tap(piece.Id);
            if (feedback is TapFeedback.Moved moved)
            {
                _clock.Start(Exit(piece, moved));
                return;
            }

            _clock.Start(ReturnHome(piece));
        }

        private void DoTap(Piece piece)
        {
            TapFeedback feedback = _events.Tap(piece.Id);
            switch (feedback)
            {
                case TapFeedback.Moved moved:
                    _clock.Start(Exit(piece, moved));
                    break;
                case TapFeedback.Bumped:
                    if (SlideBlocker.Of(_session!, piece.Id).TryGet(out SlideBlocker? blocker))
                    {
                        _clock.Start(Bump(piece, blocker));
                    }
                    else
                    {
                        Press(piece, false);
                    }

                    break;
                default:
                    Press(piece, false);
                    break;
            }
        }

        // ----- small motions -----

        private void Press(Piece piece, bool on) => LiftTo(piece.Figure, on ? -3f : 0f, 70f);

        private Tween LiftTo(PieceFigure figure, float to, float milliseconds)
        {
            object job = new object();
            figure.userData = job;
            float from = figure.Lift;
            return _clock.Run(
                milliseconds,
                (t, _) =>
                {
                    if (figure.userData != job)
                    {
                        return;
                    }

                    figure.Lift = from + ((to - from) * t);
                    figure.Shape();
                },
                Curve.Standard);
        }

        private void SetOff(Piece piece, float off)
        {
            piece.Off = off;
            piece.Figure.X = piece.Rest.center.x + (piece.Direction.x * off);
            piece.Figure.Y = piece.Rest.center.y + (piece.Direction.y * off);
            piece.Figure.Move();
        }

        /// <summary>How far the piece's front lies from the lot's edge it faces.</summary>
        private float EdgeDistance(Piece piece)
        {
            LotGeometry geometry = _geometry.TryGet(out LotGeometry? fitted) ? fitted : throw new InvalidOperationException("No lot is laid out.");
            PanelRect lot = geometry.Lot;
            Rect rest = piece.Rest;
            return piece.Facing switch
            {
                Facing.North => rest.yMin - lot.Y.Value,
                Facing.South => lot.Y.Value + lot.Size.Height.Value - rest.yMax,
                Facing.East => lot.X.Value + lot.Size.Width.Value - rest.xMax,
                _ => rest.xMin - lot.X.Value,
            };
        }

        /// <summary>How far the piece may slide before it touches its blocker (Stage2.gapTo).</summary>
        private float GapTo(Piece piece, SlideBlocker blocker)
        {
            LotGeometry geometry = _geometry.TryGet(out LotGeometry? fitted) ? fitted : throw new InvalidOperationException("No lot is laid out.");
            float cell = geometry.Cell;
            bool pillar = blocker is SlideBlocker.Pillar;
            float inset = pillar ? (cell - geometry.PillarSide) / 2f : geometry.Gap;
            float gap = (blocker.FreeCells * cell) + geometry.Gap + inset - 1f;
            if (piece.Facing == Facing.North)
            {
                gap -= pillar ? geometry.Depth + 2f : geometry.Depth;
            }

            return Mathf.Max(0f, gap);
        }

        private void ShowLane(Piece piece, bool armed)
        {
            if (!_geometry.TryGet(out LotGeometry? geometry))
            {
                return;
            }

            PieceFigure figure = piece.Figure;
            Vector2 d = piece.Direction;
            var front = new Vector2(figure.X + (d.x * ((figure.W / 2f) + 4f)), figure.Y + (d.y * ((figure.H / 2f) + 4f)));
            PanelRect lot = geometry.Lot;
            float endX = d.x > 0f ? lot.X.Value + lot.Size.Width.Value : d.x < 0f ? lot.X.Value : front.x;
            float endY = d.y > 0f ? lot.Y.Value + lot.Size.Height.Value : d.y < 0f ? lot.Y.Value : front.y;
            _lane.Show(front, new Vector2(endX, endY), d, armed);
        }

        private void ArmWell(bool on)
        {
            _rail.Arm(on && _slots.Count < (_bayRail.TryGet(out BayRailGeometry? rail) ? rail.Bays : 0) ? _slots.Count : -1);
        }

        private void ClearBlocker()
        {
            _blockRing?.RemoveFromHierarchy();
            _blockRing = null;
        }

        private void MarkBlocker(SlideBlocker blocker)
        {
            ClearBlocker();
            if (!_geometry.TryGet(out LotGeometry? geometry))
            {
                return;
            }

            Rect box;
            switch (blocker)
            {
                case SlideBlocker.Pillar pillar:
                    PanelRect cell = geometry.CellRect(pillar.Cell);
                    float side = geometry.PillarSide;
                    box = new Rect(cell.X.Value + ((geometry.Cell - side) / 2f), cell.Y.Value + ((geometry.Cell - side) / 2f), side, side);
                    break;
                case SlideBlocker.Piece other when Find(other.Id) is { } piece:
                    box = new Rect(piece.Rest.x, piece.Rest.y, piece.Rest.width, piece.Rest.height + geometry.Depth);
                    break;
                default:
                    return;
            }

            const float offset = 4f;
            var ring = new RingFigure(_ink, box.x - offset, box.y - offset, box.width + (2f * offset), box.height + (2f * offset));
            ring.AddToClassList(StyleNames.Blocker);
            _marks.Add(ring);
            _blockRing = ring;
            if (!_clock.Reduced)
            {
                _clock.Run(220, (_, raw) => ring.style.scale = new Scale(Vector2.one * (1.18f - (0.18f * Curve.Back.At(raw)))), Curve.Linear);
            }
        }

        private void Contact(Piece piece, SlideBlocker blocker)
        {
            MarkBlocker(blocker);
            _events.Bumped();
            _sounds.Knocked();
            PieceFigure figure = piece.Figure;
            Vector2 d = piece.Direction;
            var at = new Vector2(figure.X + (d.x * ((figure.W / 2f) + 2f)), figure.Y + (d.y * ((figure.H / 2f) + 2f)));
            var sparks = new FlashFigure(_ink);
            _effects.Add(sparks);
            sparks.Sparks(at, d, 1f, 1f);
            _clock.Start(DropAfter(sparks, _clock.Run(240, (t, _) => sparks.Sparks(at, d, 1f + (0.4f * t), 1f - t), Curve.Linear)));
            if (_clock.Reduced)
            {
                return;
            }

            _clock.Run(
                200,
                (t, _) =>
                {
                    float s = Mathf.Sin(Mathf.PI * t) * 0.08f;
                    if (piece.Vertical)
                    {
                        figure.ScaleY = 1f - s;
                        figure.ScaleX = 1f + (s * 0.5f);
                    }
                    else
                    {
                        figure.ScaleX = 1f - s;
                        figure.ScaleY = 1f + (s * 0.5f);
                    }

                    figure.Move();
                },
                Curve.Linear);
            if (blocker is SlideBlocker.Piece other && Find(other.Id) is { } hit)
            {
                PieceFigure struck = hit.Figure;
                _clock.Run(
                    320,
                    (t, _) =>
                    {
                        float s = 3f * Mathf.Sin(Mathf.PI * t * 2f) * (1f - t);
                        struck.NudgeX = d.x * s;
                        struck.NudgeY = d.y * s;
                        struck.Rotation = 4f * Mathf.Sin(Mathf.PI * t * 3f) * (1f - t);
                        struck.Move();
                    },
                    Curve.Linear);
            }
        }

        // ----- sequences (the prototype's async chains) -----

        /// <summary>
        /// The next value of the stage's scatter, from 0 up to 1, for the sparks, the dust, a yanked tarp's spin and the
        /// shake: the prototype draws these from Math.random, and the game from a fixed xorshift sequence, as the Client holds
        /// no random type; the same play scatters the same way each time.
        /// </summary>
        private float Scatter()
        {
            _scatter ^= _scatter << 13;
            _scatter ^= _scatter >> 17;
            _scatter ^= _scatter << 5;
            return (_scatter >> 8) / 16777216f;
        }

        /// <summary>
        /// The pieces drop in from the top left (the prototype's intro): ordered by their top-left cell's row plus column, a
        /// tie kept in the order of their ids, as the prototype's stable sort keeps it, one every 30 ms. The lot takes
        /// presses again once the last has landed.
        /// </summary>
        private IEnumerator<Cue> Intro()
        {
            List<Piece> pieces = _all.Where(piece => !piece.Gone).OrderBy(piece => piece.Box.Row.Value + piece.Box.Column.Value).ToList();
            foreach (Piece piece in pieces)
            {
                Raise(piece.Figure);
            }

            _links.style.opacity = 0f;
            var drops = new List<Cue>();
            for (int index = 0; index < pieces.Count; index++)
            {
                drops.Add(_clock.Start(DropIn(pieces[index].Figure, index * 30f)));
            }

            yield return MotionClock.All(drops);
            _droppingIn = false;
            yield return _clock.Run(220, (t, _) => _links.style.opacity = t, Curve.Linear);
        }

        /// <summary>A piece about to drop in: unseen, over its place.</summary>
        private static void Raise(PieceFigure figure)
        {
            figure.Opacity = 0f;
            figure.Lift = 22f;
            figure.Shape();
        }

        private IEnumerator<Cue> DropIn(PieceFigure figure, float delay)
        {
            yield return _clock.Wait(delay);
            yield return _clock.Run(
                420,
                (t, raw) =>
                {
                    figure.Opacity = Mathf.Min(1f, raw * 3f);
                    figure.Lift = _clock.Reduced ? 0f : 22f * (1f - Curve.Back.At(raw));
                    figure.Shape();
                },
                Curve.Linear);
        }

        /// <summary>
        /// Shows how a tapped piece is sent out, by the lane before it and a nudge of 5 units along it; with reduced motion the
        /// piece stands still, and the lane shows as long.
        /// </summary>
        private IEnumerator<Cue> Teach(Piece piece)
        {
            const float nudgeOut = 110f;
            const float nudgeBack = 170f;
            ShowLane(piece, armed: false);
            _events.Hinted();
            if (_clock.Reduced)
            {
                yield return _clock.Pause(nudgeOut + nudgeBack);
            }
            else
            {
                yield return _clock.Run(nudgeOut, (t, _) => SetOff(piece, 5f * t), Curve.Decelerate);
                yield return _clock.Run(nudgeBack, (t, _) => SetOff(piece, 5f * (1f - t)), Curve.Standard);
            }

            Press(piece, false);
            yield return _clock.Pause(240);
            if (_drag is null)
            {
                _lane.Hide();
            }
        }

        private IEnumerator<Cue> ReturnHome(Piece piece)
        {
            float from = piece.Off;
            yield return _clock.Run(180, (t, _) => SetOff(piece, from * (1f - t)), Curve.Decelerate);
            Press(piece, false);
        }

        private IEnumerator<Cue> Bump(Piece piece, SlideBlocker blocker)
        {
            float gap = GapTo(piece, blocker);
            piece.Busy = true;
            yield return _clock.Run(Mathf.Max(70f, 60f + (gap * 0.45f)), (t, _) => SetOff(piece, gap * t), Curve.AccelerateToBump);
            Contact(piece, blocker);
            yield return _clock.Run(230, (t, _) => SetOff(piece, gap * (1f - t)), Curve.Decelerate);
            piece.Busy = false;
            Press(piece, false);
        }

        private IEnumerator<Cue> Exit(Piece piece, TapFeedback.Moved moved)
        {
            GameSession session = _session!;
            BayRailGeometry rail = _bayRail.TryGet(out BayRailGeometry? fitted) ? fitted : throw new InvalidOperationException("No rail is laid out.");
            LotGeometry geometry = _geometry.TryGet(out LotGeometry? lot) ? lot : throw new InvalidOperationException("No lot is laid out.");
            PieceFigure figure = piece.Figure;
            Swatch swatch = SwatchLeaving(session, moved);
            bool lifted = Lifted(moved.Events, out ColourId liftedColour);
            Option<ColourId> cleared = ClearedColour(moved.Events);
            piece.Gone = true;
            piece.Swatch = Option.Some(swatch);
            figure.pickingMode = PickingMode.Ignore;
            figure.RemoveFromClassList(StyleNames.Tile);
            _moves.Add(piece.Id);
            ClearBlocker();
            _lane.Hide();
            ArmWell(false);
            var entry = new BayEntry(swatch, null) { State = EntryState.Flying, LiftedToo = lifted, ClearedColour = cleared };
            _slots.Add(entry);
            _flyingCount++;
            _events.FreeChanged(FreeCount());
            if (_highlighted.HasValue)
            {
                Highlight(_highlighted);
                figure.Faded = false;
            }

            bool covered = piece.Covered;
            if (covered)
            {
                if (_clock.Reduced)
                {
                    figure.ClearExtras();
                    figure.Paint(Option.Some(swatch), peeked: false);
                }
                else
                {
                    YankTarp(piece, swatch);
                    _sounds.TarpPulled();
                }

                _sounds.Revealed();
                piece.Covered = false;
                _events.Lifted(piece.Id, lifted ? liftedColour : ColourOf(session, piece.Id));
            }

            bool coveredLevel = session.Entry.Level.IsCoveredLevel;
            if (_clock.Reduced)
            {
                yield return _clock.Run(120, (t, _) => { figure.Opacity = 1f - t; figure.Move(); }, Curve.Linear);
                figure.RemoveFromHierarchy();
                if (coveredLevel)
                {
                    FadeIn(Ghost(piece, swatch, Confirmed(session, piece)));
                }

                PieceFigure token = Token(swatch, rail, Math.Max(0, _slots.IndexOf(entry)));
                token.Opacity = 0f;
                token.Move();
                entry.Token = token;
                _sounds.Landed(swatch);
                yield return _clock.Run(120, (t, _) => { token.Opacity = t; token.Move(); }, Curve.Linear);
                entry.State = EntryState.Landed;
                _flyingCount--;
                foreach (Cue motion in CheckClear(swatch))
                {
                    yield return motion;
                }

                CheckEnd();
                yield break;
            }

            float start = piece.Off;
            float along = piece.Vertical ? piece.Rest.height : piece.Rest.width;
            float distance = Mathf.Max(1f, EdgeDistance(piece) + (along * 0.55f) + geometry.Pad + 4f - start);
            float duration = Mathf.Min(300f, Mathf.Max(140f, 100f + (distance * 0.45f)));
            float lift0 = figure.Lift;
            if (covered)
            {
                yield return _clock.Wait(90);
            }

            _sounds.SlidOut();
            yield return _clock.Run(
                duration,
                (t, _) =>
                {
                    figure.Lift = lift0 + ((5f - lift0) * Mathf.Min(1f, t * 2.5f));
                    figure.ScaleX = piece.Vertical ? 1f - (0.06f * t) : 1f + (0.1f * t);
                    figure.ScaleY = piece.Vertical ? 1f + (0.1f * t) : 1f - (0.06f * t);
                    piece.Off = start + (distance * t);
                    figure.X = piece.Rest.center.x + (piece.Direction.x * piece.Off);
                    figure.Y = piece.Rest.center.y + (piece.Direction.y * piece.Off);
                    figure.Shape();
                },
                Curve.Accelerate);
            _flying.Add(figure);
            if (coveredLevel)
            {
                FadeIn(Ghost(piece, swatch, Confirmed(session, piece)));
            }

            foreach (Cue motion in Fly(figure, entry, piece.Direction, rail))
            {
                yield return motion;
            }
        }

        private IEnumerable<Cue> Fly(PieceFigure figure, BayEntry entry, Vector2 d, BayRailGeometry rail)
        {
            float token = rail.Well - 8f;
            float x0 = figure.X;
            float y0 = figure.Y;
            float w0 = figure.W;
            float h0 = figure.H;
            float k0 = figure.K;
            float mx0 = figure.MarkX;
            float my0 = figure.MarkY;
            float ms0 = figure.MarkScale;
            float ms1 = rail.Well * 0.15f;
            float sx0 = figure.ScaleX;
            float sy0 = figure.ScaleY;
            float depth0 = figure.Depth;
            var p1 = new Vector2(x0 + (d.x * 80f), y0 + (d.y * 80f) - 30f);
            Vector2 target = WellCentre(rail, Math.Max(0, _slots.IndexOf(entry)));
            float duration = Mathf.Min(600f, Mathf.Max(320f, 250f + (Vector2.Distance(target, new Vector2(x0, y0)) * 0.45f)));
            float spin = (d.x != 0f ? d.x : d.y) * 14f;

            // The piece comes down on a lying rail, and in from the lot's side on an upright one (the prototype's fly).
            Vector2 beforeTheWell = rail.IsUpright ? new Vector2(-100f, -30f) : new Vector2(0f, -130f);
            figure.ClearExtras();
            yield return _clock.Run(
                duration,
                (t, raw) =>
                {
                    Vector2 well = WellCentre(rail, Math.Max(0, _slots.IndexOf(entry)));
                    Vector2 p2 = well + beforeTheWell;
                    float u = 1f - t;
                    figure.X = (u * u * u * x0) + (3f * u * u * t * p1.x) + (3f * u * t * t * p2.x) + (t * t * t * well.x);
                    figure.Y = (u * u * u * y0) + (3f * u * u * t * p1.y) + (3f * u * t * t * p2.y) + (t * t * t * well.y);
                    float m = Curve.InOut.At(Mathf.Min(1f, raw * 1.4f));
                    figure.W = w0 + ((token - w0) * m);
                    figure.H = h0 + ((token - h0) * m);
                    figure.K = k0 + ((3f - k0) * m);
                    figure.MarkX = mx0 * (1f - m);
                    figure.MarkY = my0 * (1f - m);
                    figure.MarkScale = ms0 + ((ms1 - ms0) * m);
                    figure.ScaleX = sx0 + ((1f - sx0) * m);
                    figure.ScaleY = sy0 + ((1f - sy0) * m);
                    float arc = Mathf.Sin(Mathf.PI * raw);
                    figure.Lift = (5f * (1f - raw)) + (arc * 16f);
                    figure.Depth = depth0 + ((4f - depth0) * m);
                    figure.Rotation = spin * Mathf.Sin(Mathf.PI * raw) * 0.6f;
                    figure.Shape();
                },
                Curve.Fly);
            Vector2 landed = WellCentre(rail, Math.Max(0, _slots.IndexOf(entry)));
            figure.RemoveFromHierarchy();
            PieceFigure settled = new PieceFigure(_ink, landed.x, landed.y, token, token, Facing.North, 3f, figure.Colour, 0f, 0f, ms1) { Depth = 4f };
            settled.Shape();
            _tokens.Add(settled);
            entry.Token = settled;
            Dust(new Vector2(landed.x, landed.y + (token / 2f) + 3f), token);
            _sounds.Landed(entry.Swatch);
            yield return _clock.Run(
                260,
                (t, _) =>
                {
                    float s = t < 0.35f ? 1f - (0.22f * Mathf.Sin(Mathf.PI * t / 0.35f)) : 1f + (0.08f * Mathf.Sin(Mathf.PI * (t - 0.35f) / 0.65f) * (1f - t));
                    settled.ScaleY = s;
                    settled.ScaleX = 2f - s;
                    settled.NudgeY = (1f - s) * token * 0.5f;
                    settled.Move();
                },
                Curve.Linear);
            settled.ScaleX = 1f;
            settled.ScaleY = 1f;
            settled.NudgeY = 0f;
            settled.Move();
            entry.State = EntryState.Landed;
            _flyingCount--;
            foreach (Cue motion in CheckClear(entry.Swatch))
            {
                yield return motion;
            }

            CheckEnd();
        }

        private IEnumerable<Cue> CheckClear(Swatch swatch)
        {
            var three = new List<BayEntry>();
            foreach (BayEntry slot in _slots)
            {
                if (slot.Swatch == swatch && slot.State == EntryState.Landed && three.Count < 3)
                {
                    three.Add(slot);
                }
            }

            if (three.Count < 3)
            {
                yield break;
            }

            foreach (BayEntry slot in three)
            {
                slot.State = EntryState.Clearing;
            }

            _clearing++;
            BayEntry last = three[2];
            ColourId colour = last.ClearedColour.TryGet(out ColourId named) ? named : ColourOfSwatch(swatch);
            _events.Cleared(colour);
            _sounds.Cleared(swatch);
            var jumps = new List<Cue>();
            for (int index = 0; index < 3; index++)
            {
                jumps.Add(_clock.Start(Jump(three[index].Token!, index * 55f)));
            }

            yield return MotionClock.All(jumps);
            foreach (BayEntry slot in three)
            {
                slot.Token!.FlashTop = Option.Some(_ink.White);
                slot.Token.FlashSide = Option.Some(_ink.FlashSide);
                slot.Token.Shape();
            }

            yield return _clock.Wait(70);
            foreach (BayEntry slot in three)
            {
                PieceFigure token = slot.Token!;
                Burst(new Vector2(token.X, token.Y - token.Lift), _ink.TopOf(swatch), 10, 0.9f);
            }

            yield return _clock.Run(
                150,
                (t, _) =>
                {
                    foreach (BayEntry slot in three)
                    {
                        slot.Token!.Scale = 1.12f + (0.4f * t);
                        slot.Token.Opacity = 1f - t;
                        slot.Token.Move();
                    }
                },
                Curve.Linear);
            foreach (BayEntry slot in three)
            {
                slot.Token!.RemoveFromHierarchy();
                _slots.Remove(slot);
            }

            _events.FreeChanged(FreeCount());
            var springs = new List<Cue>();
            int stagger = 0;
            BayRailGeometry rail = _bayRail.TryGet(out BayRailGeometry? fitted) ? fitted : throw new InvalidOperationException("No rail is laid out.");
            for (int index = 0; index < _slots.Count; index++)
            {
                PieceFigure? token = _slots[index].Token;
                if (token is null)
                {
                    continue;
                }

                Vector2 to = WellCentre(rail, index);
                if (Mathf.Abs(token.X - to.x) < 0.5f && Mathf.Abs(token.Y - to.y) < 0.5f)
                {
                    continue;
                }

                springs.Add(_clock.Start(Spring(token, to, stagger * 45f)));
                stagger++;
            }

            yield return MotionClock.All(springs);
            _clearing--;
        }

        private IEnumerator<Cue> Jump(PieceFigure token, float delay)
        {
            yield return _clock.Wait(delay);
            yield return _clock.Run(
                150,
                (t, _) =>
                {
                    token.Lift = 9f * t;
                    token.Scale = 1f + (0.12f * t);
                    token.Shape();
                },
                Curve.Decelerate);
        }

        private IEnumerator<Cue> Spring(PieceFigure token, Vector2 to, float delay)
        {
            yield return _clock.Wait(delay);
            float fx = token.X;
            float fy = token.Y;
            yield return _clock.Run(
                300,
                (t, raw) =>
                {
                    float e = _clock.Reduced ? raw : Curve.Back.At(raw);
                    token.X = fx + ((to.x - fx) * e);
                    token.Y = fy + ((to.y - fy) * e);
                    token.Lift = _clock.Reduced ? 0f : 6f * Mathf.Sin(Mathf.PI * raw);
                    token.Shape();
                },
                Curve.Linear);
        }

        private void CheckEnd()
        {
            if (_ending || _settingOut > 0 || _flyingCount > 0 || _clearing > 0 || _session is null || _session.Outcome is Outcome.InPlay)
            {
                return;
            }

            _ending = true;
            if (_session.Outcome is Outcome.Failed)
            {
                _clock.Start(FailSequence());
            }
            else if (IsReplay)
            {
                _sounds.Won();
                TellTheEnd(won: true);
            }
            else
            {
                _clock.Start(WinSequence());
            }
        }

        /// <summary>The level has ended, and nothing more plays.</summary>
        private void TellTheEnd(bool won)
        {
            Ended = true;
            Finished = true;
            _events.Ended(won);
        }

        private IEnumerator<Cue> FailSequence()
        {
            yield return _clock.Wait(140);
            int full = _slots.Count;
            Shake(5f, 340f);
            _sounds.Failed();
            yield return _clock.Run(520, (_, raw) => _rail.Flash(full, 0.5f + (0.5f * Mathf.Cos(Mathf.PI * 4f * raw))), Curve.Linear);
            if (!IsReplay)
            {
                yield return _clock.Run(300, (t, _) => FadeLayers(1f - ((1f - FailDim) * t)), Curve.Standard);
            }

            TellTheEnd(won: false);
        }

        private IEnumerator<Cue> WinSequence()
        {
            yield return _clock.Wait(200);
            var faded = new VisualElement[] { _ghosts, _links, _marks };
            yield return _clock.Run(
                180,
                (t, _) =>
                {
                    foreach (VisualElement layer in faded)
                    {
                        layer.style.opacity = 1f - t;
                    }
                },
                Curve.Linear);
            _ghosts.Clear();
            _links.Show(_geometry.TryGet(out LotGeometry? geometry) ? geometry : throw new InvalidOperationException("No lot is laid out."), ReadOnlyArray.Empty<AheadLinkPicture>());
            ClearBlocker();
            _highlight.Show(Array.Empty<Rect>());
            _selection.Show(Array.Empty<Rect>());
            foreach (VisualElement layer in faded)
            {
                layer.style.opacity = 1f;
            }

            // The prototype's stage tells the win here, so its card slides up while the pieces drop back in below it.
            Ended = true;
            _sounds.Won();
            _events.Ended(won: true);
            var made = new List<PieceFigure>();
            foreach (PieceId id in _moves)
            {
                if (Find(id) is not { } piece || !piece.Swatch.TryGet(out Swatch swatch))
                {
                    continue;
                }

                PieceFigure figure = Figure(piece, Option.Some(swatch), _pieces);
                figure.WoreTarp = piece.StartsCovered;
                figure.Opacity = 0f;
                figure.Lift = 18f;
                figure.Shape();
                made.Add(figure);
                _clock.Run(
                    380,
                    (_, raw) =>
                    {
                        figure.Opacity = Mathf.Min(1f, raw * 3f);
                        figure.Lift = _clock.Reduced ? 0f : 18f * (1f - Curve.Back.At(raw));
                        figure.Shape();
                    },
                    Curve.Linear);
                yield return _clock.Wait(55);
            }

            yield return _clock.Wait(300);
            PanelRect lot = geometry.Lot;
            float[][] spots = { new[] { 0.25f, 0.3f }, new[] { 0.75f, 0.4f }, new[] { 0.5f, 0.7f } };
            for (int index = 0; index < spots.Length; index++)
            {
                var at = new Vector2(lot.X.Value + (lot.Size.Width.Value * spots[index][0]), lot.Y.Value + (lot.Size.Height.Value * spots[index][1]));
                _clock.Start(BurstAfter(index * 160f, at, made));
            }

            yield return _clock.Wait(500);
            Finished = true;
        }

        private IEnumerator<Cue> BurstAfter(float delay, Vector2 at, List<PieceFigure> made)
        {
            yield return _clock.Wait(delay);
            Color colour = _ink.Cream;
            if (made.Count > 0 && made[(int)(Scatter() * made.Count)].Colour.TryGet(out Swatch swatch))
            {
                colour = _ink.TopOf(swatch);
            }

            Burst(at, colour, 14, 1.1f);
        }

        private IEnumerator<Cue> AutoplayRoutine(IReadOnlyList<PieceId> order, float gap)
        {
            _auto = true;
            foreach (PieceId id in order)
            {
                yield return _clock.Pause(gap);
                if (Find(id) is not { } piece || piece.Gone)
                {
                    continue;
                }

                foreach (Cue motion in SetOut(piece))
                {
                    yield return motion;
                }

                TapFeedback feedback = _events.Tap(piece.Id);
                if (feedback is TapFeedback.Moved moved)
                {
                    _clock.Start(Exit(piece, moved));
                }
            }

            _auto = false;
        }

        private IEnumerator<Cue> PlayOutRoutine(Piece piece, TapFeedback.Moved moved)
        {
            _settingOut++;
            foreach (Cue motion in SetOut(piece))
            {
                yield return motion;
            }

            _settingOut--;
            _clock.Start(Exit(piece, moved));
        }

        /// <summary>How a piece leaves that no player slides: a touch on it, and the first of its slide.</summary>
        private IEnumerable<Cue> SetOut(Piece piece)
        {
            TouchAt(new Vector2(piece.Figure.X, piece.Figure.Y));
            yield return LiftTo(piece.Figure, -2f, 70f);
            yield return _clock.Run(120, (t, _) => SetOff(piece, 18f * t), Curve.Decelerate);
        }

        private IEnumerator<Cue> FadeAndDrop(VisualElement element, float milliseconds)
        {
            yield return _clock.Run(milliseconds, (t, _) => element.style.opacity = 1f - t, Curve.Standard);
            element.RemoveFromHierarchy();
        }

        private static IEnumerator<Cue> DropAfter(VisualElement element, Cue motion)
        {
            yield return motion;
            element.RemoveFromHierarchy();
        }

        private void FadeIn(VisualElement element) => _clock.Run(260, (t, _) => element.style.opacity = t, Curve.Linear);

        // ----- effects -----

        private void YankTarp(Piece piece, Swatch swatch)
        {
            PieceFigure figure = piece.Figure;
            Vector2 d = piece.Direction;
            PieceFigure tarp = Figure(piece, Option.None<Swatch>(), _flying);
            tarp.X = figure.X;
            tarp.Y = figure.Y;
            tarp.Lift = figure.Lift;
            tarp.HasSide = false;
            figure.GiveExtrasTo(tarp);
            tarp.Shape();
            figure.Paint(Option.Some(swatch), peeked: false);
            figure.Shape();
            float sx0 = tarp.X;
            float sy0 = tarp.Y;
            float spin = (d.x != 0f ? d.x : -d.y) * (Scatter() > 0.5f ? 1f : -1f) * 22f;
            _clock.Start(DropAfter(tarp, _clock.Run(
                460,
                (_, raw) =>
                {
                    float e = Curve.Decelerate.At(raw);
                    tarp.X = sx0 - (d.x * 30f * e);
                    tarp.Y = sy0 - (d.y * 30f * e) - (6f * Mathf.Sin(Mathf.PI * raw));
                    tarp.Lift = 4f + (16f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, raw * 0.9f)));
                    tarp.Rotation = spin * e;
                    tarp.ScaleX = 1f - (0.35f * e);
                    tarp.ScaleY = 1f - (0.5f * e);
                    tarp.Opacity = raw < 0.45f ? 1f : 1f - ((raw - 0.45f) / 0.55f);
                    tarp.Shape();
                },
                Curve.Linear)));
            Burst(new Vector2(figure.X - (d.x * figure.W * 0.4f), figure.Y - (d.y * figure.H * 0.4f)), _ink.Tarp, 7, 0.55f);
        }

        private void Burst(Vector2 at, Color colour, int count, float power)
        {
            var parts = new List<(ParticleFigure Figure, float Vx, float Vy, float Spin, float Turn)>();
            for (int index = 0; index < count; index++)
            {
                float angle = (-Mathf.PI / 2f) + ((Scatter() - 0.5f) * Mathf.PI * 1.5f);
                float speed = (110f + (Scatter() * 190f)) * power;
                float size = 3f + (Scatter() * 4.5f);
                ParticleFigure particle = Particle();
                particle.Set(ParticleKind.Square, size, colour, at);
                parts.Add((particle, Mathf.Cos(angle) * speed, Mathf.Sin(angle) * speed, Scatter() * 90f, (Scatter() - 0.5f) * 900f));
            }

            Tween burst = _clock.Run(
                720,
                (_, raw) =>
                {
                    float time = raw * 0.72f;
                    foreach ((ParticleFigure figure, float vx, float vy, float spin, float turn) in parts)
                    {
                        figure.style.translate = new Translate(vx * time, (vy * time) + (0.5f * 980f * time * time));
                        figure.style.rotate = new Rotate(Angle.Degrees(spin + (turn * time)));
                        figure.style.opacity = raw < 0.6f ? 1f : 1f - ((raw - 0.6f) / 0.4f);
                    }
                },
                Curve.Linear);
            _clock.Start(ReleaseAfter(burst, parts.ConvertAll(part => part.Figure)));
        }

        private void Dust(Vector2 at, float width)
        {
            var puffs = new List<(ParticleFigure Figure, float Dx, float Dy)>();
            for (int index = 0; index < 6; index++)
            {
                float side = index % 2 == 1 ? 1f : -1f;
                ParticleFigure puff = Particle();
                puff.Set(ParticleKind.Puff, 2f, _ink.Dust, at);
                puffs.Add((puff, side * ((width / 2f) + 2f + (Scatter() * 10f)), -2f - (Scatter() * 6f)));
            }

            Tween dust = _clock.Run(
                340,
                (t, _) =>
                {
                    float e = Curve.Decelerate.At(t);
                    foreach ((ParticleFigure figure, float dx, float dy) in puffs)
                    {
                        figure.style.translate = new Translate(dx * e, dy * e);
                        figure.style.scale = new Scale(Vector2.one * (1f + (3.5f * t)));
                        figure.style.opacity = 1f - t;
                    }
                },
                Curve.Linear);
            _clock.Start(ReleaseAfter(dust, puffs.ConvertAll(puff => puff.Figure)));
        }

        private void TouchAt(Vector2 at)
        {
            var ring = new FlashFigure(_ink);
            _touches.Add(ring);
            ring.Ring(at, 24f, 1f);
            _clock.Start(DropAfter(ring, _clock.Run(440, (t, raw) => ring.Ring(at, 24f - (12f * Curve.Decelerate.At(raw)), 1f - raw), Curve.Linear)));
        }

        /// <summary>Shakes the whole lot, less and less; with reduced motion it stands still.</summary>
        private void Shake(float amplitude, float milliseconds)
        {
            if (!_clock.Reduced)
            {
                _clock.Start(ShakeRoutine(amplitude, milliseconds));
            }
        }

        private IEnumerator<Cue> ShakeRoutine(float amplitude, float milliseconds)
        {
            yield return _clock.Run(
                milliseconds,
                (t, _) =>
                {
                    float a = amplitude * (1f - t);
                    _root.style.translate = t >= 1f ? new Translate(0, 0) : new Translate((Scatter() - 0.5f) * 2f * a, (Scatter() - 0.5f) * a);
                },
                Curve.Linear);
            _root.style.translate = new Translate(0, 0);
        }

        private ParticleFigure Particle()
        {
            ParticleFigure particle = _spareParticles.Count > 0 ? _spareParticles.Pop() : new ParticleFigure();
            _effects.Add(particle);
            return particle;
        }

        private IEnumerator<Cue> ReleaseAfter(Cue motion, List<ParticleFigure> particles)
        {
            yield return motion;
            foreach (ParticleFigure particle in particles)
            {
                particle.RemoveFromHierarchy();
                _spareParticles.Push(particle);
            }
        }

        // ----- what the session says -----

        private int FreeCount()
        {
            int bays = _bayRail.TryGet(out BayRailGeometry? rail) ? rail.Bays : 0;
            int used = 0;
            foreach (BayEntry slot in _slots)
            {
                if (slot.State != EntryState.Clearing)
                {
                    used++;
                }
            }

            return Math.Max(0, bays - used);
        }

        private Piece? Find(PieceId id)
        {
            foreach (Piece piece in _all)
            {
                if (piece.Id == id)
                {
                    return piece;
                }
            }

            return null;
        }

        private static bool StartsCovered(GameSession session, PieceId piece) => session.Entry.Level.VehicleOf(piece).StartsCovered;

        private static Facing FacingOf(GameSession session, PieceId piece) => session.Entry.Level.VehicleOf(piece).Facing;

        private static ColourId ColourOf(GameSession session, PieceId piece) => session.Entry.Level.VehicleOf(piece).Colour;

        private Swatch SwatchShownOn(PieceId piece) => Palette.SwatchOf(ColourOf(_session!, piece));

        private static ColourId ColourOfSwatch(Swatch swatch)
        {
            for (byte value = 1; value <= 6; value++)
            {
                var colour = new ColourId(value);
                if (Palette.SwatchOf(colour) == swatch)
                {
                    return colour;
                }
            }

            throw new ArgumentOutOfRangeException(nameof(swatch), "No colour id has this swatch.");
        }

        private static Swatch SwatchLeaving(GameSession session, TapFeedback.Moved moved) => Palette.SwatchOf(ColourOf(session, moved.Piece));

        private static bool Confirmed(GameSession session, Piece piece) =>
            piece.StartsCovered && session.MarksOn(piece.Id).Contains(ColourOf(session, piece.Id));

        private static bool Lifted(ReadOnlyArray<PuzzleEvent> events, out ColourId colour)
        {
            foreach (PuzzleEvent item in events)
            {
                if (item is PuzzleEvent.CoverLifted lifted)
                {
                    colour = lifted.Colour;
                    return true;
                }
            }

            colour = default;
            return false;
        }

        private static Option<ColourId> ClearedColour(ReadOnlyArray<PuzzleEvent> events)
        {
            foreach (PuzzleEvent item in events)
            {
                if (item is PuzzleEvent.SetCleared cleared)
                {
                    return Option.Some(cleared.Colour);
                }
            }

            return Option.None<ColourId>();
        }

        /// <summary>A layer of the stage: an absolute element over the whole stage that lets touches through.</summary>
        private sealed class Layer : VisualElement
        {
            public Layer()
            {
                pickingMode = PickingMode.Ignore;
                usageHints = UsageHints.DynamicTransform;
                style.position = Position.Absolute;
                style.left = 0;
                style.top = 0;
                style.right = 0;
                style.bottom = 0;
            }

            public static VisualElement Plain()
            {
                var layer = new VisualElement { pickingMode = PickingMode.Ignore };
                layer.style.position = Position.Absolute;
                layer.style.left = 0;
                layer.style.top = 0;
                layer.style.right = 0;
                layer.style.bottom = 0;
                return layer;
            }
        }

        /// <summary>One vehicle on the stage, with its figure and what the stage knows of it.</summary>
        private sealed class Piece
        {
            public Piece(PieceId id, GridBox box, Facing facing, bool vertical, Rect rest, Vector2 back, Option<string> badge)
            {
                Id = id;
                Box = box;
                Facing = facing;
                Vertical = vertical;
                Rest = rest;
                Back = back;
                Badge = badge;
                Direction = facing switch
                {
                    Facing.North => new Vector2(0f, -1f),
                    Facing.South => new Vector2(0f, 1f),
                    Facing.East => new Vector2(1f, 0f),
                    _ => new Vector2(-1f, 0f),
                };
            }

            public PieceId Id { get; }

            public GridBox Box { get; }

            public Facing Facing { get; }

            public bool Vertical { get; }

            public Rect Rest { get; }

            public Vector2 Back { get; }

            public Vector2 Direction { get; }

            public Option<string> Badge { get; }

            public PieceFigure Figure { get; set; } = null!;

            public bool StartsCovered { get; set; }

            public bool Covered { get; set; }

            public bool Peeked { get; set; }

            public Option<Swatch> Swatch { get; set; }

            public bool Gone { get; set; }

            public bool Busy { get; set; }

            public float Off { get; set; }
        }

        private enum EntryState
        {
            Flying,
            Landed,
            Clearing,
        }

        /// <summary>A bay's entry: the colour waiting, or flying in, or clearing, and its token.</summary>
        private sealed class BayEntry
        {
            public BayEntry(Swatch swatch, PieceFigure? token)
            {
                Swatch = swatch;
                Token = token;
            }

            public Swatch Swatch { get; }

            public PieceFigure? Token { get; set; }

            public EntryState State { get; set; }

            public bool LiftedToo { get; set; }

            public Option<ColourId> ClearedColour { get; set; }
        }

        /// <summary>A press on a piece, from its down to its up.</summary>
        private sealed class Drag
        {
            public Drag(Piece piece, Vector2 start, int pointerId, Option<SlideBlocker> blocker, float limit)
            {
                Piece = piece;
                Start = start;
                PointerId = pointerId;
                Blocker = blocker;
                Limit = limit;
                Began = Time.realtimeSinceStartup;
            }

            public Piece Piece { get; }

            public Vector2 Start { get; }

            public int PointerId { get; }

            public Option<SlideBlocker> Blocker { get; }

            public float Limit { get; }

            public float Began { get; }

            public bool Moved { get; set; }

            public bool Armed { get; set; }

            public bool Contact { get; set; }

            public bool LongFired { get; set; }

            public IVisualElementScheduledItem? LongPress { get; set; }
        }
    }
}
