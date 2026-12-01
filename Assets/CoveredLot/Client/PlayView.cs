using System;
using System.Collections.Generic;
using CoveredLot.Core;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using PuzzleCore;
using UnityEngine.UIElements;

namespace CoveredLot.Client
{
    /// <summary>
    /// The play screen of a level (design sections 7 and 9): a top bar with the Levels button, the Rules button, the
    /// entry's title and the Restart button; under it the play field, which holds the status line and the lot; then the
    /// bays row, the line of the bays that are free and the line of the peak against the par; and on a covered level the
    /// ledger and the tags list. Once the level is over, an opaque end card covers the play field and takes every tap
    /// there, while the bays and the lines under it stay in view, so a fail shows the full bays that ended it. The win
    /// card shows "Cleared!", the stars and the peak, with Play again, Next level (only when another entry follows) and
    /// Levels; the fail card shows the fail's sentence, and for full bays the rule that frees them, with Retry and Levels.
    /// Restart, Play again and Retry play the level again with a new session, Next level plays the next entry and Levels
    /// returns to the list, each through the navigator, after which the screen host repaints. A tester (P12), who plays the
    /// levels in order, has no Play again, and once the level is won no Restart either (the navigator's CanPlayAgain shows
    /// both); Home in place of each Levels button goes to the home screen. Rules shows the rules over the screens and leaves
    /// the session as it is. A tap on a tile taps the session, and the screen repaints. The covers' aids (P12 item 4): a long
    /// press on a covered tile opens the pencil-mark wheel over the play field, opaque as a card is, with a button for each
    /// colour of the level, which marks it on the cover or takes the mark off, and Done, which closes it; a tap on a pill
    /// of the ledger picks its colour for the ledger highlight, and a second tap clears it; and for a player who has
    /// Insight, the Insight button under the ledger turns picking on, so that the next tap on a cover shows its colour. A
    /// new session closes the wheel, stops picking and clears the highlight; the rules leave all three as they were. Every
    /// repaint sets every text, class and display from the session's pictures, so nothing a picture no longer shows
    /// survives it. Every string comes from Copy or a picture.
    /// </summary>
    public sealed class PlayView : VisualElement
    {
        private readonly Navigator _navigator;
        private readonly Action _screenChanged;

        private readonly Label _title = Classed.Label(StyleNames.Title);
        private readonly Button _restart;
        private readonly VisualElement _field = Classed.Element(StyleNames.PlayField);
        private readonly Label _status = Classed.Label(StyleNames.Status);
        private readonly BoardView _board;
        private readonly VisualElement _bays = Classed.Element(StyleNames.Bays);
        private readonly List<BayBox> _bayBoxes = new List<BayBox>();
        private readonly Label _baysFree = Classed.Label(StyleNames.HudLine);
        private readonly Label _peak = Classed.Label(StyleNames.HudLine);
        private readonly VisualElement _ledger = Classed.Element(StyleNames.Ledger);
        private readonly List<Label> _pills = new List<Label>();
        private readonly VisualElement _tags = Classed.Element(StyleNames.Tags);
        private readonly List<TagRow> _tagRows = new List<TagRow>();

        private readonly VisualElement _winCard = Classed.Element(StyleNames.Card);
        private readonly Label _winStars = Classed.Label(StyleNames.CardLine);
        private readonly Label _winPeak = Classed.Label(StyleNames.CardLine);
        private readonly Button _playAgain;
        private readonly Button _nextLevel;

        /// <summary>The buttons that leave the level: the top bar's, the win card's and the fail card's, read Levels or, for a tester, Home.</summary>
        private readonly Button[] _leaves;
        private readonly VisualElement _failCard = Classed.Element(StyleNames.Card);
        private readonly Label _failSentence = Classed.Label(StyleNames.CardHeading);
        private readonly Label _failHint = Classed.Label(StyleNames.CardLine);

        private readonly VisualElement _wheel = Classed.Element(StyleNames.PencilWheel);
        private readonly VisualElement _wheelOptions = Classed.Element(StyleNames.WheelOptions);
        private readonly List<Button> _wheelButtons = new List<Button>();

        /// <summary>The colour each of the wheel's buttons marks, by the button's place in the row, as the wheel was last painted.</summary>
        private readonly List<ColourId> _wheelColours = new List<ColourId>();

        /// <summary>The covered vehicle whose pencil marks the wheel shows; None while the wheel is closed.</summary>
        private Option<PieceId> _wheelPiece;

        /// <summary>The button that picks a cover for the level's Insight, under the ledger; it reads Cancel while picking.</summary>
        private readonly Button _insight;

        /// <summary>Whether a cover is being picked for Insight: the next tap on a covered tile uses it.</summary>
        private bool _picking;

        /// <summary>The colour each of the ledger's pills picks, by the pill's place in the row, as the ledger was last painted.</summary>
        private readonly List<ColourId> _pillColours = new List<ColourId>();

        /// <summary>The colour the ledger highlight picked, whose possible covers the board marks; None while no pill is picked.</summary>
        private Option<ColourId> _highlight;

        /// <summary>The session the screen shows; null until the first is shown.</summary>
        private GameSession? _session;

        /// <param name="navigator">The game's screen flow, which the buttons drive.</param>
        /// <param name="screenChanged">What the buttons do after the navigator has changed the screen: repaint the screens.</param>
        /// <param name="showRules">What the Rules button does: show the rules over the screens.</param>
        /// <param name="boardLaidOut">What the board does after each layout: let the development line name its cells.</param>
        public PlayView(Navigator navigator, Action screenChanged, Action showRules, Action boardLaidOut)
        {
            _navigator = navigator;
            _screenChanged = screenChanged;
            _board = new BoardView(Tap, OpenWheel, boardLaidOut);
            _restart = Classed.Button(Copy.Restart, Again);
            _playAgain = Classed.Button(Copy.PlayAgain, Again);
            _insight = Classed.Button(Copy.InsightButton, TogglePicking);
            _insight.AddToClassList(StyleNames.Insight);
            _nextLevel = Classed.Button(Copy.NextLevel, Next);
            _leaves = new[] { Classed.Button(Copy.Levels, BackToList), Classed.Button(Copy.Levels, BackToList), Classed.Button(Copy.Levels, BackToList) };
            AddToClassList(StyleNames.Play);

            VisualElement topBar = Classed.Element(StyleNames.TopBar);
            topBar.Add(_leaves[0]);
            topBar.Add(Classed.Button(Copy.RulesButton, showRules));
            topBar.Add(_title);
            topBar.Add(_restart);
            Add(topBar);

            Label stillCovered = Classed.Label(StyleNames.Heading);
            stillCovered.text = Copy.StillCoveredHeading;
            _ledger.Add(stillCovered);
            Label tagsHeading = Classed.Label(StyleNames.Heading);
            tagsHeading.text = Copy.TagsHeading;
            _tags.Add(tagsHeading);

            Label cleared = Classed.Label(StyleNames.CardHeading);
            cleared.text = Copy.ClearedHeading;
            _winCard.Add(cleared);
            _winCard.Add(_winStars);
            _winCard.Add(_winPeak);
            _winCard.Add(_playAgain);
            _winCard.Add(_nextLevel);
            _winCard.Add(_leaves[1]);
            _failCard.Add(_failSentence);
            _failCard.Add(_failHint);
            _failCard.Add(Classed.Button(Copy.Retry, Again));
            _failCard.Add(_leaves[2]);
            Label wheelHeading = Classed.Label(StyleNames.CardHeading);
            wheelHeading.text = Copy.PencilWheelHeading;
            _wheel.Add(wheelHeading);
            _wheel.Add(_wheelOptions);
            _wheel.Add(Classed.Button(Copy.Done, CloseWheel));

            _field.Add(_status);
            _field.Add(_board);
            _field.Add(_winCard);
            _field.Add(_failCard);
            _field.Add(_wheel);
            VisualElement area = Classed.Element(StyleNames.PlayArea);
            area.Add(_field);
            area.Add(_bays);
            area.Add(_baysFree);
            area.Add(_peak);
            area.Add(_ledger);
            area.Add(_insight);
            area.Add(_tags);
            Add(area);
            ShowIf(_winCard, false);
            ShowIf(_failCard, false);
            ShowIf(_wheel, false);
        }

        /// <summary>The lot of the level in play.</summary>
        public BoardView Board => _board;

        /// <summary>
        /// Shows the session as it is now. A session it has not shown before starts with the pencil-mark wheel closed, no
        /// cover being picked for Insight and no ledger highlight, and the board makes fresh elements for it; the same
        /// session shown again, as Back from the rules shows it, keeps all three. The buttons that leave the level read
        /// Home for a tester and Levels otherwise.
        /// </summary>
        public void Show(GameSession session)
        {
            if (session != _session)
            {
                _wheelPiece = Option.None<PieceId>();
                _picking = false;
                _highlight = Option.None<ColourId>();
            }

            _session = session;
            string leave = _navigator.PlaysInOrder ? Copy.Home : Copy.Levels;
            foreach (Button button in _leaves)
            {
                button.text = leave;
            }

            Paint(session);
        }

        private static void ShowIf(VisualElement element, bool shown) =>
            element.style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;

        private void Tap(PieceId piece)
        {
            // A tile exists only once a session is shown, so a click always finds one.
            if (_session is null)
            {
                return;
            }

            if (_picking)
            {
                // While a cover is picked for Insight, a tap drives nothing out: on a cover it uses the Insight.
                _picking = !_navigator.UseInsight(piece);
            }
            else
            {
                _session.Tap(piece);
            }

            Paint(_session);
        }

        /// <summary>Starts picking a cover for Insight, or stops it.</summary>
        private void TogglePicking()
        {
            _picking = !_picking;
            if (_session is not null)
            {
                Paint(_session);
            }
        }

        private void Again()
        {
            _navigator.Again();
            _screenChanged();
        }

        /// <summary>Plays the next entry. The button shows only while one follows, so the navigator always opens it.</summary>
        private void Next()
        {
            _ = _navigator.Next();
            _screenChanged();
        }

        private void BackToList()
        {
            _navigator.BackToList();
            _screenChanged();
        }

        private void Paint(GameSession session)
        {
            HudPicture hud = HudPicture.Of(session);
            PaintInsight(session);
            _title.text = hud.Title;
            _status.text = _picking ? Copy.PickACover : hud.StatusLine;
            _board.Show(session, _highlight);
            PaintBays(hud.Bays);
            _baysFree.text = hud.BaysFreeLine;
            _peak.text = hud.PeakLine;
            PaintLedger(hud.Ledger);
            PaintTags(hud.Tags);
            PaintCard(EndPicture.Of(session));

            // A tap can win the level, after which a tester may not play it again.
            ShowIf(_restart, _navigator.CanPlayAgain);
            ShowIf(_playAgain, _navigator.CanPlayAgain);
            PaintWheel(session);
        }

        /// <summary>
        /// The Insight button: shown to a player who has Insight on a covered level, for the whole level, so the lot never
        /// moves when it is spent; enabled while the level can still use its Insight, when it reads Insight, or Cancel while
        /// a cover is being picked. Picking stops once the level can no longer use its Insight.
        /// </summary>
        private void PaintInsight(GameSession session)
        {
            _picking = _picking && _navigator.CanUseInsight;
            _insight.text = _picking ? Copy.Cancel : Copy.InsightButton;
            ShowIf(_insight, _navigator.HasInsight && session.Entry.Level.IsCoveredLevel);
            _insight.SetEnabled(_navigator.CanUseInsight);
        }

        /// <summary>
        /// Opens the pencil-mark wheel on the vehicle, which a long press on its tile asks for: only while the level is in
        /// play and the session shows the vehicle covered. Says whether it opened.
        /// </summary>
        private bool OpenWheel(PieceId piece)
        {
            if (_session is null || !PencilWheelPicture.Of(_session, piece).HasValue)
            {
                return false;
            }

            _wheelPiece = Option.Some(piece);
            PaintWheel(_session);
            return true;
        }

        private void CloseWheel()
        {
            _wheelPiece = Option.None<PieceId>();
            ShowIf(_wheel, false);
        }

        /// <summary>
        /// Shows the wheel of the vehicle it is open on, with the marks the session holds now: a button for each colour of
        /// the level, in its swatch, filled while marked. A wheel whose vehicle the session no longer shows covered closes.
        /// </summary>
        private void PaintWheel(GameSession session)
        {
            if (!_wheelPiece.TryGet(out PieceId piece) || !PencilWheelPicture.Of(session, piece).TryGet(out PencilWheelPicture? wheel))
            {
                CloseWheel();
                return;
            }

            Classed.Resize(_wheelButtons, _wheelOptions, wheel.Options.Count, NewWheelButton);
            _wheelColours.Clear();
            for (int index = 0; index < wheel.Options.Count; index++)
            {
                WheelOption option = wheel.Options[index];
                _wheelColours.Add(option.Colour);
                _wheelButtons[index].text = option.Letter;
                SwatchClasses.Paint(_wheelButtons[index], Option.Some(option.Swatch));
                _wheelButtons[index].EnableInClassList(StyleNames.Marked, option.Marked);
            }

            ShowIf(_wheel, true);
        }

        /// <summary>
        /// A button of the wheel, made for the next place in its row, which marks the colour painted on that place. It takes
        /// no focus: the theme outlines a focused button in its own blue, which on the wheel would stand for another colour.
        /// </summary>
        private Button NewWheelButton()
        {
            int place = _wheelButtons.Count;
            Button button = Classed.Button(string.Empty, () => ToggleMark(place));
            button.AddToClassList(StyleNames.WheelOption);
            button.focusable = false;
            return button;
        }

        /// <summary>Marks the colour of the wheel's button at the place on the vehicle the wheel is open on, or takes the mark off, and repaints.</summary>
        private void ToggleMark(int place)
        {
            if (_session is null || !_wheelPiece.TryGet(out PieceId piece))
            {
                return;
            }

            _ = _session.ToggleMark(piece, _wheelColours[place]);
            Paint(_session);
        }

        private void PaintBays(ReadOnlyArray<BayPicture> bays)
        {
            Classed.Resize(_bayBoxes, _bays, bays.Count, () => new BayBox());
            for (int index = 0; index < bays.Count; index++)
            {
                _bayBoxes[index].Paint(bays[index]);
            }
        }

        /// <summary>
        /// The ledger's pills, on a covered level; a level without covers has none, and no ledger. A tap on a pill picks its
        /// colour for the ledger highlight, or clears it when it is the one picked; the picked pill is filled.
        /// </summary>
        private void PaintLedger(ReadOnlyArray<LedgerPill> pills)
        {
            ShowIf(_ledger, !pills.IsEmpty);
            Classed.Resize(_pills, _ledger, pills.Count, NewPill);
            _pillColours.Clear();
            for (int index = 0; index < pills.Count; index++)
            {
                _pillColours.Add(pills[index].Colour);
                _pills[index].text = pills[index].Text;
                SwatchClasses.Paint(_pills[index], Option.Some(pills[index].Swatch));
                _pills[index].EnableInClassList(StyleNames.Selected, IsHighlighted(pills[index].Colour));
            }
        }

        /// <summary>A pill of the ledger, made for the next place in its row, which picks the colour painted on that place.</summary>
        private Label NewPill()
        {
            int place = _pills.Count;
            Label pill = Classed.Label(StyleNames.Pill);
            pill.RegisterCallback<ClickEvent>(_ => PickPill(place));
            return pill;
        }

        /// <summary>Picks the colour of the pill at the place for the ledger highlight, or clears the highlight when it is that colour, and repaints.</summary>
        private void PickPill(int place)
        {
            if (_session is null)
            {
                return;
            }

            ColourId colour = _pillColours[place];
            _highlight = IsHighlighted(colour) ? Option.None<ColourId>() : Option.Some(colour);
            Paint(_session);
        }

        private bool IsHighlighted(ColourId colour) => _highlight.TryGet(out ColourId picked) && picked == colour;

        /// <summary>The tags list's rows, on a covered level with tags; any other level has no tags list.</summary>
        private void PaintTags(Option<CluePicture> tags)
        {
            ReadOnlyArray<ClueRow> rows = tags.TryGet(out CluePicture? picture) ? picture.Rows : ReadOnlyArray.Empty<ClueRow>();
            ShowIf(_tags, !rows.IsEmpty);
            Classed.Resize(_tagRows, _tags, rows.Count, () => new TagRow());
            for (int index = 0; index < rows.Count; index++)
            {
                _tagRows[index].Paint(rows[index]);
            }
        }

        private void PaintCard(EndPicture end)
        {
            switch (end)
            {
                case EndPicture.Playing:
                    ShowIf(_winCard, false);
                    ShowIf(_failCard, false);
                    break;
                case EndPicture.Cleared cleared:
                    _winStars.text = cleared.StarsLine;
                    _winPeak.text = cleared.PeakLine;
                    ShowIf(_nextLevel, _navigator.HasNext);
                    ShowIf(_winCard, true);
                    ShowIf(_failCard, false);
                    break;
                case EndPicture.BaysFull full:
                    ShowFailCard(full.Text, Option.Some(full.Hint));
                    break;
                case EndPicture.NoMoveLeft stuck:
                    ShowFailCard(stuck.Text, Option.None<string>());
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(end), "The play screen has no card for this kind of end picture.");
            }
        }

        /// <summary>The fail card with the fail's sentence, and under it the hint when the fail has one.</summary>
        private void ShowFailCard(string sentence, Option<string> hint)
        {
            _failSentence.text = sentence;
            _failHint.text = hint.TryGet(out string? line) ? line : string.Empty;
            ShowIf(_failHint, hint.HasValue);
            ShowIf(_winCard, false);
            ShowIf(_failCard, true);
        }

        /// <summary>One bay of the bays row: a light outline while empty, and the swatch and letter of the colour waiting in it.</summary>
        private sealed class BayBox : VisualElement
        {
            private readonly Label _letter = Classed.Label(StyleNames.BayLetter, PickingMode.Ignore);

            public BayBox()
            {
                AddToClassList(StyleNames.Bay);
                pickingMode = PickingMode.Ignore;
                Add(_letter);
            }

            public void Paint(BayPicture bay)
            {
                switch (bay)
                {
                    case BayPicture.Empty:
                        SwatchClasses.Paint(this, Option.None<Swatch>());
                        _letter.text = string.Empty;
                        break;
                    case BayPicture.Filled filled:
                        SwatchClasses.Paint(this, Option.Some(filled.Swatch));
                        _letter.text = filled.Letter;
                        break;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(bay), "The bays row has no look for this kind of bay.");
                }
            }
        }

        /// <summary>One row of the tags list: the vehicle's badge, then its tags.</summary>
        private sealed class TagRow : VisualElement
        {
            private readonly BadgeLabel _badge = new BadgeLabel();
            private readonly Label _line = Classed.Label(StyleNames.TagLine);

            public TagRow()
            {
                AddToClassList(StyleNames.TagRow);
                Add(_badge);
                Add(_line);
            }

            public void Paint(ClueRow row)
            {
                _badge.Show(Option.Some(row.Badge));
                _line.text = row.Line;
            }
        }
    }
}
