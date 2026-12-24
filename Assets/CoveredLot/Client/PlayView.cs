using System;
using System.Collections.Generic;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Client.Stage;
using CoveredLot.Core;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Core.Settings;
using CoveredLot.Core.Sounds;
using PuzzleCore;
using PuzzleCore.Play;
using SharedClient.Analytics;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client
{
    /// <summary>
    /// The play screen in the user's design (Covered Lot v2: the prototype's play screen): the top bar with Home (Levels for
    /// the owner), the level's plate, Rules and Restart; the HUD's three stars that fall as the peak passes the par, and
    /// "MOST BAYS USED 0" and "PAR 3" with a dot between; on a covered level the ledger ("STILL COVERED" and a pill per
    /// colour, which outlines the tarps that could be it); the lot on its slab and, under it, the tags; the bays free, with
    /// Insight (the owner's) and Mark beside it on a covered level; and the exit dock. Toasts say what a move did; a fail
    /// dims the screen above the bays and drops the fail card; a win slides up the win card; a long press or Mark opens the
    /// mark sheet; with reduced motion these only fade in and out in their places. The lot itself, with every motion, is the
    /// <see cref="LotScene"/>. The session is tapped at once through the navigator's session, as the game always has;
    /// the screen follows what the scene plays. Restart, Play again, Retry, Next level and Home go through the
    /// navigator, after which the screen host repaints. Over a level the player can still give up, in play or on its
    /// fail, Home, on the top bar or the fail card, first shows the leave card (P12 item 6): Give up, Back to the
    /// level, or Home (Levels when leaving goes to the level list), which leaves it as it stands. Once the player
    /// chooses on a fail's card, Retry, an option or the leave card's Home, a player whose play data is logged is asked
    /// whose fault the fail was, and the choice is made at the answer or at SKIP (P12 item 8, Q98); Give up and the top
    /// bar's Restart ask nothing. Once it is time to teach a player Insight, the card that does so comes over the lot
    /// (Q105), and a win's card has a ticket with the gold and the charge of Insight that the win gave (Q229). A try at
    /// the Daily Lot (Q182) or in a duel (Q199) is played here too: its plate has the day, or says that it is a duel's
    /// one try, and it has neither Insight nor a restart, as nothing helps the player in it. Home asks on a paper slip
    /// before it leaves a try in play, and a try that has ended shows no card: the day's page, or the duel's, says what
    /// came of it.
    /// </summary>
    public sealed class PlayView : VisualElement, IStageEvents
    {
        /// <summary>How long a toast shows, in milliseconds of the device's time.</summary>
        private const float ToastShows = 1500f;

        /// <summary>How long the win's card and the mark sheet, which otherwise slide, fade in or out with reduced motion.</summary>
        private const float FadeInPlaceMs = 120f;

        private const float LiftAndClearTogether = 1600f;

        /// <summary>The gap between two pills on a line of design B's square panel (<see cref="SizePills"/>).</summary>
        private const float PillGap = 8f;

        /// <summary>How far a tag row's words may reach past its end, by the layout's rounding, and still lie on one line.</summary>
        private const float RowSlack = 0.5f;

        /// <summary>How long the lot stands still before an ad covers the game (K24), in milliseconds of the device's time.</summary>
        private const float BeforeAnAdMs = 1000f;

        private readonly Navigator _navigator;
        private readonly Ink _ink;
        private readonly MotionClock _ui;
        private readonly GameSounds _sounds;
        private readonly Action _screenChanged;
        private readonly Action _showRules;
        private readonly Action _laidOut;
        private readonly Backdrop _backdrop = new(Drawing.Light.Play);
        private readonly VisualElement _column = Classed.Element(StyleNames.Column, PickingMode.Ignore);

        /// <summary>What the layout arranges, inside the column; the scene, the toast, the dim, the cards and the sheet stand over it.</summary>
        private readonly VisualElement _body = Classed.Element(StyleNames.PlayBody, PickingMode.Ignore);
        private readonly VisualElement _topBar = Classed.Element(StyleNames.TopBar, PickingMode.Ignore);
        private readonly VisualElement _plateNo = Classed.Element(StyleNames.PlateNo, PickingMode.Ignore);
        private readonly VisualElement _plateStars = Classed.Element(StyleNames.PlateStars, PickingMode.Ignore);
        private readonly VisualElement _spacer = Classed.Element(StyleNames.Spacer, PickingMode.Ignore);
        private readonly VisualElement _tagsSpacer = Classed.Element(StyleNames.TagsSpacer, PickingMode.Ignore);
        private readonly VisualElement _bayLine = Classed.Element(StyleNames.BayLine, PickingMode.Ignore);
        private readonly VisualElement _peakLine = Classed.Element(StyleNames.PeakLine, PickingMode.Ignore);

        /// <summary>Design B's row of the lot's column and the side (Q174).</summary>
        private readonly VisualElement _main = Classed.Element(StyleNames.PlayMain, PickingMode.Ignore);
        private readonly VisualElement _lotColumn = Classed.Element(StyleNames.LotColumn, PickingMode.Ignore);

        /// <summary>What stands under design B's lot on a square window: the bays line in one row, and the bays.</summary>
        private readonly VisualElement _under = Classed.Element(StyleNames.UnderLot, PickingMode.Ignore);
        private readonly VisualElement _side = Classed.Element(StyleNames.PlaySide, PickingMode.Ignore);

        /// <summary>Design B's panel: one plate that holds the covers' pieces and the boosters, and on a wide window the bays.</summary>
        private readonly PlateButton _panel = new(chamfer: 10, depth: 6, null);
        private readonly VisualElement _covers = Classed.Element(StyleNames.Covers, PickingMode.Ignore);
        private readonly PlateButton _home;
        private readonly PlateButton _restart;
        private readonly PlateButton _plate;
        private readonly Label _plateKicker = Classed.Label(StyleNames.PlateKicker, PickingMode.Ignore);
        private readonly Label _plateNumber = Classed.Label(StyleNames.PlateNumber, PickingMode.Ignore);
        private readonly Label _plateName = Classed.Label(StyleNames.PlateName, PickingMode.Ignore);
        private readonly StarFigure[] _levelStars = { new(1.8f, LineJoin.Round), new(1.8f, LineJoin.Round), new(1.8f, LineJoin.Round) };
        private readonly Label _peakCaption = Classed.Label(StyleNames.HudLine, PickingMode.Ignore);
        private readonly Label _parCaption = Classed.Label(StyleNames.HudLine, PickingMode.Ignore);
        private readonly VisualElement _ledger = Classed.Element(StyleNames.Ledger, PickingMode.Ignore);
        private readonly Paragraph _ledgerCaption = new(Copy.StillCoveredCaption);
        private readonly List<Pill> _pills = new();
        private readonly VisualElement _lotBand = Classed.Element(StyleNames.LotBand, PickingMode.Ignore);
        private readonly VisualElement _tags = Classed.Element(StyleNames.Tags, PickingMode.Ignore);
        private readonly VisualElement _boosters = Classed.Element(StyleNames.Boosters, PickingMode.Ignore);
        private readonly InsightColumn _insight;
        private readonly Veil _insightVeil;
        private readonly BoosterColumn _mark;
        private readonly Label _freeLine = Classed.Label(StyleNames.FreeLine, PickingMode.Ignore);
        private readonly VisualElement _baysBand = Classed.Element(StyleNames.BaysBand, PickingMode.Ignore);
        private readonly LotScene _scene;
        private readonly Toast _toast;

        /// <summary>
        /// The lanes the toast, and over the dim the cards and the mark sheet, stand in: the column's width in design A's
        /// column, and the phone column's 360 units over the lot in design B's layouts (Q174), so a card does not stretch
        /// across a wide window and stays over what it is about.
        /// </summary>
        private readonly VisualElement _toastLane = Classed.Element(StyleNames.OverlayLane, PickingMode.Ignore);

        private readonly VisualElement _cardLane = Classed.Element(StyleNames.OverlayLane, PickingMode.Ignore);
        private readonly Dim _dim = new();
        private readonly PlateButton _failCard = new(chamfer: 12, depth: 0, null);
        private readonly Paragraph _failTitle = new(string.Empty);
        private readonly Paragraph _failLine = new(string.Empty);
        private readonly Label _failLeaveLabel;
        private readonly VisualElement _offers = Classed.Element(StyleNames.Offers, PickingMode.Ignore);
        private readonly Label _failGold = Classed.Label(StyleNames.FailGold, PickingMode.Ignore);
        private readonly RewardedAdCard _adCard = new();
        private readonly PlateButton _leaveCard = new(chamfer: 12, depth: 0, null);
        private readonly Paragraph _leaveLine = new(Copy.GiveUpLine);
        private readonly Label _leaveHomeLabel;
        private readonly PlateButton _surveyCard = new(chamfer: 12, depth: 0, null);

        /// <summary>Asks before a try at the Daily Lot or in a duel is left, over the whole screen.</summary>
        private readonly SlipView _leaveSlip;

        /// <summary>Teaches Insight (Q105), over the whole screen.</summary>
        private readonly InsightCardView _insightCard;

        /// <summary>Takes every press on the screen while an ad comes between a win and its card.</summary>
        private readonly VisualElement _adCurtain = Classed.Curtain();
        private readonly PlateButton _winCard = new(chamfer: 14, depth: 0, null);
        private readonly Label _winKicker = Classed.Label(StyleNames.WinKicker, PickingMode.Ignore);
        private readonly StarFigure[] _winStars = { new(36f, 1.8f, LineJoin.Round), new(36f, 1.8f, LineJoin.Round), new(36f, 1.8f, LineJoin.Round) };
        private readonly Label _winStarsLine = Classed.Label(StyleNames.CardLine, PickingMode.Ignore);
        private readonly Label _winPeakLine = Classed.Label(StyleNames.CardLine, PickingMode.Ignore);
        private readonly EarnedTicket _earned;
        private readonly PlateButton _next;
        private readonly Label _nextLabel;
        private readonly IconFigure _nextArrow = new(Icon.Next, 19f, 2.6f, IconStroke.Round);
        private readonly PlateButton _playAgain;
        private readonly PlateButton _sheet = new(chamfer: 16, depth: 0, null, squareBottom: true);
        private readonly SheetShade _sheetShade = new();

        /// <summary>What the display takes at the window's foot, under the mark sheet's last plate.</summary>
        private readonly VisualElement _sheetFoot = new() { pickingMode = PickingMode.Ignore };
        private readonly Label _sheetFirst = Classed.Label(StyleNames.SheetChip, PickingMode.Ignore);
        private readonly Label _sheetLast = Classed.Label(StyleNames.SheetChip, PickingMode.Ignore);
        private readonly VisualElement _sheetColours = Classed.Element(StyleNames.SheetColours, PickingMode.Ignore);
        private readonly List<SheetColour> _sheetButtons = new();

        private GameSession? _session;
        private StarRating _shownRating = StarRating.Three;

        /// <summary>The lot band as fitted for the session's lot in design A's column, once a measure has fitted it; a fresh session or layout starts a fit afresh.</summary>
        private Option<LotBandFit> _fit;

        /// <summary>Whether the lot's slot has been given its size for the session and the layout, by the band's fit or the box's.</summary>
        private bool _lotFitted;

        /// <summary>
        /// The window's shape the screen is arranged for (Q174), which the screen host sets as it follows the window; a phone
        /// held upright until then.
        /// </summary>
        private WindowShape _shape = WindowShape.PhoneUpright;

        /// <summary>The safe area's insets, kept so that a new layout pads the column for them.</summary>
        private SafeInsets _insets;

        /// <summary>Whether a layout check waits for the panel's next update (<see cref="CheckLayoutSoon"/>).</summary>
        private bool _layoutCheckQueued;

        /// <summary>The bands the lot was last laid out in, by a load or a relayout.</summary>
        private Option<PanelRect> _laidLot;

        private Option<PanelRect> _laidBays;
        private Option<PieceId> _sheetPiece;
        private Option<ColourId> _highlight;
        private bool _picking;
        private bool _loaded;
        private Option<PanelRect> _lotRect;
        private Option<PanelRect> _baysRect;
        private Option<ColourId> _lastLift;
        private float _lastLiftAt;
        private int _toastShow;

        /// <summary>Where the fail's card stands for the session shown (P12 item 5).</summary>
        private FailCardStage _failStage;

        /// <summary>
        /// Whether the leave card shows now (P12 item 6): until it goes, the dim takes every press above the bays. It
        /// never shows while the simulated ad plays (<see cref="FailCardStage.AdPlaying"/>).
        /// </summary>
        private bool _leaving;

        /// <summary>
        /// Whether an ad comes between the win on screen and its card, from the second before it until the game shows again:
        /// the lot stands still, and no press does anything.
        /// </summary>
        private bool _adComes;

        /// <summary>The fail card's sentence and line, kept from the fail's motion until the card shows.</summary>
        private string _failText = string.Empty;

        private Option<string> _failHint;

        /// <summary>
        /// The choice the player made on a fail, kept while the survey asks whose fault the fail was (P12 item 8), and
        /// whether the fail card showed as it was made: not under the leave card, whose Home is the one choice made off
        /// the card.
        /// </summary>
        private Option<(Action Choice, bool OverTheFailCard)> _chosen;

        /// <param name="navigator">The game's screen flow, which the buttons drive.</param>
        /// <param name="ink">The shared ink.</param>
        /// <param name="sceneClock">The clock of the lot's motions.</param>
        /// <param name="uiClock">The clock of the chrome's motions: toasts, cards, the sheet, the HUD's stars.</param>
        /// <param name="screenChanged">What the buttons do after the navigator has changed the screen: repaint the screens.</param>
        /// <param name="showRules">What Rules does: show the rules over the screens.</param>
        /// <param name="laidOut">What the lot does after each layout: let the development line name its cells.</param>
        /// <param name="sounds">What the lot's moments, the marks and the win's stars sound through.</param>
        public PlayView(
            Navigator navigator,
            Ink ink,
            MotionClock sceneClock,
            MotionClock uiClock,
            Action screenChanged,
            Action showRules,
            Action laidOut,
            GameSounds sounds)
        {
            _sounds = sounds;
            _navigator = navigator;
            _ink = ink;
            _ui = uiClock;
            _screenChanged = screenChanged;
            _showRules = showRules;
            _laidOut = laidOut;
            AddToClassList(StyleNames.View);
            AddToClassList(StyleNames.Play);
            pickingMode = PickingMode.Ignore;
            _scene = new LotScene(ink, sceneClock, this, sounds, interactive: true);
            _toast = new Toast(ink, uiClock);

            _home = Square(Icon.Home, 21f, 2.2f, Leave);
            _restart = Square(Icon.Restart, 20f, 2.4f, Again);
            _plate = new PlateButton(chamfer: 8, depth: 5, null);
            _plate.SetTone(PlateTone.Panel);
            _plate.AddToClassList(StyleNames.LevelPlate);
            _plateNo.Add(_plateKicker);
            _plateNo.Add(_plateNumber);
            _plateNo.Add(_plateName);
            foreach (StarFigure star in _levelStars)
            {
                _plateStars.Add(star);
            }

            _plate.Face.Add(_plateNo);
            _plate.Face.Add(_plateStars);
            _topBar.Add(_home);
            _topBar.Add(_plate);
            VisualElement right = Classed.Element(StyleNames.TopBar, PickingMode.Ignore);
            right.Add(Square(Icon.Help, 20f, 2.4f, Rules));
            right.Add(_restart);
            _topBar.Add(right);

            _peakLine.Add(_peakCaption);
            _peakLine.Add(new SeparatorFigure(dash: false, 12f, 10f));
            _peakLine.Add(_parCaption);
            _bayLine.Add(_freeLine);
            _bayLine.Add(_peakLine);

            _ledgerCaption.AddToClassList(StyleNames.LedgerCaption);
            _ledger.Add(_ledgerCaption);
            _ledgerCaption.RegisterCallback<GeometryChangedEvent>(_ => HangLedgerCaption());
            _ledger.RegisterCallback<GeometryChangedEvent>(_ =>
            {
                SizePills();
                HangLedgerCaption();
            });

            _panel.SetTone(PlateTone.Dark);
            _panel.AddToClassList(StyleNames.PlayPanel);
            _panel.pickingMode = PickingMode.Ignore;
            _panel.Face.pickingMode = PickingMode.Ignore;

            _insight = new InsightColumn(TogglePicking);
            _insightVeil = new Veil(_backdrop, _insight);
            _mark = new BoosterColumn(Icon.Pencil, 23f, Copy.MarkCaption, ToggleMarkMode);
            _column.Add(_body);
            Arrange();

            _column.Add(_scene);
            _toastLane.Add(_toast);
            _column.Add(_toastLane);
            _column.Add(_dim);
            _column.Add(_cardLane);

            _failCard.SetTone(PlateTone.Panel);
            _failCard.AddToClassList(StyleNames.Card);
            _failCard.AddToClassList(StyleNames.FailCard);
            _failTitle.AddToClassList(StyleNames.CardTitle);
            _failLine.AddToClassList(StyleNames.CardLine);
            _failCard.Face.Add(_failTitle);
            _failCard.Face.Add(_failLine);
            _failCard.Face.Add(_offers);
            _failCard.Face.Add(_failGold);
            VisualElement failButtons = Classed.Element(StyleNames.CardButtons, PickingMode.Ignore);
            PlateButton retry = Wide(PlateTone.Accent, Copy.Caps(Copy.Retry), () => Chosen(Again), out _);
            var retryIcon = new IconFigure(Icon.Restart, 19f, 2.6f, IconStroke.Round);
            retryIcon.style.marginRight = 10f;
            retry.Face.Insert(0, retryIcon);
            failButtons.Add(retry);
            failButtons.Add(Wide(PlateTone.Raised, Copy.Caps(Copy.Home), Leave, out _failLeaveLabel));
            _failCard.Face.Add(failButtons);
            _cardLane.Add(_failCard);

            _cardLane.Add(_adCard);
            _navigator.FailDecided = TryShowFailCard;

            _leaveCard.SetTone(PlateTone.Panel);
            _leaveCard.AddToClassList(StyleNames.Card);
            _leaveCard.AddToClassList(StyleNames.FailCard);
            _leaveCard.AddToClassList(StyleNames.LeaveCard);
            var leaveTitle = new Paragraph(Copy.LeaveHeading);
            leaveTitle.AddToClassList(StyleNames.CardTitle);
            _leaveLine.AddToClassList(StyleNames.CardLine);
            _leaveCard.Face.Add(leaveTitle);
            _leaveCard.Face.Add(_leaveLine);
            VisualElement giveUpRow = Classed.Element(StyleNames.CardButtons, PickingMode.Ignore);
            giveUpRow.Add(Wide(PlateTone.Raised, Copy.Caps(Copy.GiveUp), GiveUp, out _));
            _leaveCard.Face.Add(giveUpRow);
            VisualElement leaveButtons = Classed.Element(StyleNames.CardButtons, PickingMode.Ignore);
            leaveButtons.Add(Wide(PlateTone.Accent, Copy.Caps(Copy.Back), BackToTheLevel, out _));
            leaveButtons.Add(Wide(PlateTone.Raised, Copy.Caps(Copy.Home), LeaveAsItStands, out _leaveHomeLabel));
            _leaveCard.Face.Add(leaveButtons);
            _cardLane.Add(_leaveCard);

            _surveyCard.SetTone(PlateTone.Panel);
            _surveyCard.AddToClassList(StyleNames.Card);
            _surveyCard.AddToClassList(StyleNames.FailCard);
            _surveyCard.AddToClassList(StyleNames.SurveyCard);
            var surveyTitle = new Paragraph(Copy.WhoseFault);
            surveyTitle.AddToClassList(StyleNames.CardTitle);
            _surveyCard.Face.Add(surveyTitle);
            foreach (SelfBlameAnswer answer in Copy.SurveyAnswers)
            {
                VisualElement answerRow = Classed.Element(StyleNames.CardButtons, PickingMode.Ignore);
                answerRow.Add(Wide(PlateTone.Raised, Copy.Caps(Copy.SurveyAnswer(answer)), () => Answered(answer), out _));
                _surveyCard.Face.Add(answerRow);
            }

            var skip = new PlateButton(chamfer: 7, depth: 5, Skipped);
            skip.SetTone(PlateTone.Raised);
            skip.AddToClassList(StyleNames.Press4);
            skip.AddToClassList(StyleNames.SurveySkip);
            Label skipLabel = Classed.Label(StyleNames.ButtonLabel, PickingMode.Ignore);
            skipLabel.text = Copy.Caps(Copy.Skip);
            skip.Face.Add(skipLabel);
            _surveyCard.Face.Add(skip);
            _cardLane.Add(_surveyCard);

            _winCard.SetTone(PlateTone.Panel);
            _winCard.AddToClassList(StyleNames.Card);
            _winCard.AddToClassList(StyleNames.WinCard);
            var head = new PlateButton(chamfer: 14, depth: 0, null, squareBottom: true) { pickingMode = PickingMode.Ignore };
            head.SetTone(PlateTone.Accent);
            head.AddToClassList(StyleNames.WinHead);
            head.Face.pickingMode = PickingMode.Ignore;
            head.Face.Add(_winKicker);
            Label cleared = Classed.Label(StyleNames.CardTitle, PickingMode.Ignore);
            cleared.text = Copy.Caps(Copy.ClearedHeading);
            head.Face.Add(cleared);
            VisualElement winStars = Classed.Element(StyleNames.WinStars, PickingMode.Ignore);
            foreach (StarFigure star in _winStars)
            {
                winStars.Add(star);
            }

            head.Face.Add(winStars);
            _winCard.Face.Add(head);
            VisualElement lines = Classed.Element(StyleNames.WinLines, PickingMode.Ignore);
            lines.Add(_winStarsLine);
            lines.Add(_winPeakLine);
            _winCard.Face.Add(lines);
            VisualElement winButtons = Classed.Element(StyleNames.CardButtons, PickingMode.Ignore);
            _next = Wide(PlateTone.Accent, Copy.Caps(Copy.NextLevel), NextOrLeave, out _nextLabel);
            _nextArrow.style.marginLeft = 10f;
            _next.Face.Add(_nextArrow);
            _playAgain = Wide(PlateTone.Raised, Copy.Caps(Copy.PlayAgain), Again, out _);
            winButtons.Add(_next);
            winButtons.Add(_playAgain);
            _winCard.Face.Add(winButtons);
            _earned = new EarnedTicket(ink);
            _winCard.Add(_earned);
            _cardLane.Add(_winCard);

            VisualElement sheetHead = Classed.Element(StyleNames.TopBar, PickingMode.Ignore);
            var sheetTitle = new Paragraph(Copy.PencilWheelHeading);
            sheetTitle.AddToClassList(StyleNames.SheetTitle);
            sheetHead.Add(sheetTitle);
            VisualElement chip = Classed.Element(StyleNames.SheetChip, PickingMode.Ignore);
            chip.Add(_sheetFirst);
            chip.Add(new SeparatorFigure(dash: true, 8f, 10f));
            chip.Add(_sheetLast);
            sheetHead.Add(chip);
            _sheet.SetTone(PlateTone.Panel);
            _sheet.AddToClassList(StyleNames.Sheet);
            _sheet.Face.Add(sheetHead);
            _sheet.Face.Add(_sheetColours);
            _sheet.Face.Add(Wide(PlateTone.Accent, Copy.Caps(Copy.Done), Done, out _));
            _sheet.Face.Add(_sheetFoot);
            _cardLane.Add(_sheetShade);
            _cardLane.Add(_sheet);

            _leaveSlip = new SlipView(ink, PressLeaveSlip);
            _insightCard = new InsightCardView(ink, PressInsightCard);
            Add(_backdrop);
            Add(_column);
            Add(_leaveSlip);
            Add(_insightCard);
            Add(_adCurtain);
            HideOverlays();
            foreach (VisualElement reporter in new VisualElement[] { _lotBand, _baysBand, _column, _body, _main, _under, _tags, _boosters })
            {
                reporter.RegisterCallback<GeometryChangedEvent>(_ => CheckLayoutSoon());
            }
        }

        /// <summary>The lot, with its geometry once laid out.</summary>
        public LotScene Scene => _scene;

        /// <summary>
        /// A touch of the play screen while a level is in play, as GameSession.Touched takes it on master: every press on a
        /// piece (the stage's <see cref="IStageEvents.Touched"/>, whatever the press then does), Insight's picking or Mark
        /// switched on or off, a ledger pill, the mark sheet opened or closed with DONE. A move, a mark and an Insight touch
        /// the session themselves. The stall clock's hooks point it at the session's Touched (<see cref="StallHooks"/>), so
        /// the stall clock counts every touch; the coming and going of the Rules view and of the cards over the lot are the
        /// screen host's (<see cref="ScreenHost.PlayCovered"/>).
        /// </summary>
        public event Action? PlayTouched;

        /// <summary>
        /// A card came over a lot in play (true), or went (false): the leave card (P12 item 6), the slip over a try at the
        /// Daily Lot or in a duel, or the card that teaches Insight (Q105). While it shows it hides the board, so the screen
        /// host counts it among the views that cover a level in play (<see cref="ScreenHost.PlayCovered"/>), whose cover holds
        /// the play clock. It goes before the navigator leaves the lot, so its going is told while the lot is still in play.
        /// </summary>
        public event Action<bool>? LotCovered;

        /// <summary>The settings the scene plays by (U18): how pieces are sent out.</summary>
        public SlideBy SlideBy
        {
            get => _scene.SlideBy;
            set => _scene.SlideBy = value;
        }

        /// <summary>Whether the rules lie over the level, where no ad comes. The screen host says so.</summary>
        internal bool RulesLieOver { get; set; }

        /// <summary>Whether the fail card has come for this fail: it shows, or the leave card, the survey or the ad's card hides it a while.</summary>
        private bool FailCardCame => _failStage is FailCardStage.Shown or FailCardStage.Surveying or FailCardStage.AdPlaying;

        /// <summary>
        /// Whether the survey asks or an ad plays, the simulated one in the fail card's place or one between a win and its
        /// card: the top bar's Home, Restart and Rules, Android's Back and the fail card's choices wait for them, as an ad
        /// takes the whole screen.
        /// </summary>
        private bool SurveyAsksOrAdPlays => _adComes || _failStage is FailCardStage.Surveying or FailCardStage.AdPlaying;

        /// <summary>Whether the player has something open over the lot in play, or a tool of play at hand.</summary>
        private bool IsBusyWithTheLot => _leaving || _insightCard.IsShown || _sheetPiece.HasValue || _picking || _scene.MarkMode;

        /// <summary>Pads the column so that nothing reaches into the display's cutouts, the backdrop staying full-bleed.</summary>
        public void Pad(SafeInsets insets)
        {
            _insets = insets;
            _winCard.style.marginBottom = insets.Bottom.Value;
            _sheetFoot.style.height = insets.Bottom.Value;
            PadForLayout();
        }

        /// <summary>
        /// Lays the screen out for the window's shape (Q174): a new layout arranges the pieces anew and pads the column for
        /// it; in any new form or orientation the layout is checked again, as the overlays' lane keeps off the inner screen's
        /// fold when it runs down the middle.
        /// </summary>
        public void Shape(WindowShape shape)
        {
            if (shape.Matches(_shape))
            {
                return;
            }

            bool relaid = shape.Layout != _shape.Layout;
            _shape = shape;
            _leaveSlip.Shape(shape);
            _insightCard.Shape(shape);
            if (relaid)
            {
                Arrange();
                PadForLayout();
            }

            CheckLayoutSoon();
        }

        private void PadForLayout()
        {
            ColumnPadding padding = ColumnPadding.ForPlay(_shape.Layout, _insets);
            _column.style.paddingTop = padding.Top.Value;
            _column.style.paddingLeft = padding.Left.Value;
            _column.style.paddingBottom = padding.Bottom.Value;
            _column.style.paddingRight = padding.Right.Value;
        }

        /// <summary>
        /// Puts the screen's pieces where the layout has them (Q174). Design A's column, on a phone or a tall window, keeps
        /// today's order with the HUD row gone: the top bar, STILL COVERED, the lot, the clues, the bays line with INSIGHT
        /// and MARK at its ends, and the bays. Design B on a square window runs the top bar across, stands the lot on the
        /// left with the bays line in one row and the bays under it, and the panel on the right with STILL COVERED, the
        /// clues and the two boosters; on a wide window the lot alone takes the left, and the right is the phone's column
        /// without the lot: the top bar's plates at its top, the panel at its foot with the bays line and the bays. A tag
        /// row that wrapped in another layout is let lie on one line again, to be measured anew, and the lot is fitted
        /// afresh.
        /// </summary>
        private void Arrange()
        {
            foreach (VisualElement container in new[] { _body, _main, _lotColumn, _under, _side, _panel.Face, _covers, _boosters })
            {
                container.Clear();
            }

            _lotBand.style.width = StyleKeyword.Null;
            _lotBand.style.height = StyleKeyword.Null;
            switch (_shape.Layout)
            {
                case ScreenLayout.Column:
                    Place(_boosters, _insight, _bayLine, _mark);
                    Place(_body, _topBar, _ledger, _spacer, _lotBand, _tags, _tagsSpacer, _boosters, _baysBand);
                    break;
                case ScreenLayout.Square:
                    Place(_boosters, _insight, _mark);
                    Place(_covers, _ledger, _tags);
                    Place(_panel.Face, _covers, _boosters);
                    Place(_side, _panel);
                    Place(_under, _bayLine, _baysBand);
                    Place(_lotColumn, _lotBand, _spacer, _under);
                    Place(_main, _lotColumn, _side);
                    Place(_body, _topBar, _main);
                    break;
                case ScreenLayout.Wide:
                    Place(_boosters, _insight, _bayLine, _mark);
                    Place(_covers, _ledger, _tags);
                    Place(_panel.Face, _covers, _boosters, _baysBand);
                    Place(_side, _topBar, _panel);
                    Place(_lotColumn, _lotBand);
                    Place(_main, _lotColumn, _side);
                    Place(_body, _main);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(_shape), _shape.Layout, "The play screen has three layouts.");
            }

            _tags.Query(className: StyleNames.TagWords).ForEach(words => words.RemoveFromClassList(StyleNames.TagWrap));
            ShowSide();
            SizePills();
            _fit = Option.None<LotBandFit>();
            _lotFitted = false;
        }

        /// <summary>
        /// Shows design B's side unless a square window would show it empty: a level with no covers has no STILL COVERED,
        /// no clues and no boosters, and a square window's bays stand under the lot (Q174). A wide window's side keeps the
        /// top bar and the bays, and design A has no side.
        /// </summary>
        private void ShowSide() => ShowIf(_side, _shape.Layout != ScreenLayout.Square || (_session?.Entry.Level.IsCoveredLevel ?? false));

        /// <summary>
        /// Design B's square panel sets STILL COVERED's pills two to a line, 8 apart (Q174): each takes half the ledger's
        /// width less half the gap, which a sheet cannot say. In the other layouts a pill takes its own width.
        /// </summary>
        private void SizePills()
        {
            float line = _ledger.contentRect.width;
            StyleLength width = _shape.Layout == ScreenLayout.Square && line > 0f
                ? new StyleLength(Mathf.Floor((line - PillGap) / 2f))
                : new StyleLength(StyleKeyword.Null);
            foreach (Pill pill in _pills)
            {
                pill.style.width = width;
            }
        }

        private static void Place(VisualElement parent, params VisualElement[] children)
        {
            foreach (VisualElement child in children)
            {
                parent.Add(child);
            }
        }

        /// <summary>Paints what is drawn from the ink, once it is resolved.</summary>
        public void InkResolved() => _backdrop.Paint(_ink);

        /// <summary>
        /// Shows the session. A session it has not shown before starts with the sheet closed, no picking, no highlight, no
        /// card and its three stars upright, every motion of the session before it stopped, and its lot drops in once the
        /// bands are laid out; the same session shown again, as Back from the rules shows it, keeps all of it. Home reads
        /// Levels when leaving goes to the level list (the owner's, from the list: Q179).
        /// </summary>
        public void Show(GameSession session)
        {
            bool fresh = session != _session;
            _session = session;
            string leave = Copy.Caps(_navigator.LeavesHome ? Copy.Home : Copy.Levels);
            _failLeaveLabel.text = leave;
            _leaveHomeLabel.text = leave;
            if (fresh)
            {
                CloseLeaveCard();
                CloseInsightCard();
                CloseSurvey();
                HoldForTheAd(false);
                _ui.StopAll();
                foreach (StarFigure star in _levelStars)
                {
                    star.style.translate = StyleKeyword.Null;
                    star.style.rotate = StyleKeyword.Null;
                }

                _sheetPiece = Option.None<PieceId>();
                _picking = false;
                _highlight = Option.None<ColourId>();
                _lastLift = Option.None<ColourId>();
                _failStage = FailCardStage.None;
                _shownRating = StarRating.Three;
                _loaded = false;
                _fit = Option.None<LotBandFit>();
                _lotFitted = false;
                HideOverlays();
                _toast.Hide(at: false);
                BuildTags(session);
                CheckLayoutSoon();
            }

            Paint(session);
        }

        /// <summary>
        /// Looks, in each of the game's frames while this screen shows, whether it is time to teach the player Insight (Q105),
        /// which the passing time alone can make it: its card comes once the lot lies still with nothing open over it.
        /// </summary>
        internal void EachFrame()
        {
            if (_session is not null && _loaded && _scene.IsIdle && !IsBusyWithTheLot && _navigator.IsInsightDue)
            {
                TeachInsight(_session);
            }
        }

        // ----- IStageEvents -----

        public TapFeedback Tap(PieceId piece)
        {
            TapFeedback feedback = _session!.Tap(piece);
            Paint(_session);
            return feedback;
        }

        public void Touched() => PlayTouched?.Invoke();

        public void FreeChanged(int free) => _freeLine.text = Copy.Caps(Copy.BaysFreeLine(free));

        public void Lifted(PieceId piece, ColourId colour)
        {
            _lastLift = Option.Some(colour);
            _lastLiftAt = _ui.Now;
            ShowToast(Copy.CoverLiftedLine(colour), ToastKind.Light, Option.Some(Palette.SwatchOf(colour)));
            if (_sheetPiece.TryGet(out PieceId open) && open == piece)
            {
                CloseSheet();
            }

            Paint(_session!);
        }

        public void Cleared(ColourId colour)
        {
            bool together = _lastLift.TryGet(out ColourId lifted) && lifted == colour && _ui.Now - _lastLiftAt < LiftAndClearTogether;
            ShowToast(together ? Copy.LiftedAndClearedLine(colour) : Copy.SetClearedLine(colour), ToastKind.Light, Option.Some(Palette.SwatchOf(colour)));
            _lastLift = Option.None<ColourId>();
        }

        public void Bumped() => ShowToast(Copy.SomethingInTheWay, ToastKind.Bad, Option.None<Swatch>());

        public void Hinted() => ShowToast(Copy.DragHint, ToastKind.Hint, Option.None<Swatch>());

        public void MarkWanted(PieceId piece)
        {
            if (_session is null || !PencilWheelPicture.Of(_session, piece).HasValue)
            {
                return;
            }

            _sounds.Pressed();
            _scene.MarkMode = false;
            _sheetPiece = Option.Some(piece);
            _scene.Select(_sheetPiece);
            _toast.Hide(at: true);
            Paint(_session);
            Slide(_sheet, open: true);
            Touched();
        }

        public void PickWanted(PieceId piece)
        {
            if (_session is null || !_picking)
            {
                return;
            }

            if (_navigator.UseInsight(piece))
            {
                _picking = false;
                _scene.SetPick(false);
                _scene.Peek(piece);
                _toast.Hide(at: true);
                Paint(_session);
            }
        }

        public void Ended(bool won)
        {
            if (_session is null)
            {
                return;
            }

            _toast.Hide(at: true);
            CloseSheet();
            EndPicture end = EndPicture.Of(_session);
            if (_navigator.PlaysATry)
            {
                Paint(_session);
                TryEnded(end);
                return;
            }

            switch (end)
            {
                case EndPicture.Cleared cleared:
                    WinPlayed(_session, cleared);
                    break;
                case EndPicture.BaysFull full:
                    FailPlayed(full.Text, Option.Some(full.Hint));
                    break;
                case EndPicture.NoMoveLeft stuck:
                    FailPlayed(stuck.Text, Option.None<string>());
                    break;
                case EndPicture.Playing:
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(won), "The play screen has no card for this kind of end picture.");
            }

            Paint(_session);
        }

        // ----- painting -----

        private void Paint(GameSession session)
        {
            HudPicture hud = HudPicture.Of(session);
            switch (hud.Plate)
            {
                case LevelPlate.Numbered numbered:
                    _plateKicker.text = numbered.Kicker;
                    _plateNumber.text = numbered.Number;
                    ShowIf(_plateKicker, true);
                    ShowIf(_plateNumber, true);
                    ShowIf(_plateName, false);
                    break;
                case LevelPlate.Dated dated:
                    _plateKicker.text = dated.Kicker;
                    _plateNumber.text = dated.Day;
                    ShowIf(_plateKicker, true);
                    ShowIf(_plateNumber, true);
                    ShowIf(_plateName, false);
                    break;
                case LevelPlate.Duel duel:
                    _plateKicker.text = duel.Kicker;
                    _plateNumber.text = duel.Tries;
                    ShowIf(_plateKicker, true);
                    ShowIf(_plateNumber, true);
                    ShowIf(_plateName, false);
                    break;
                case LevelPlate.Named named:
                    _plateName.text = named.Name;
                    ShowIf(_plateKicker, false);
                    ShowIf(_plateNumber, false);
                    ShowIf(_plateName, true);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(session), "The play screen has no plate for this kind of level plate.");
            }

            _peakCaption.text = hud.PeakCaption;
            _parCaption.text = hud.ParCaption;
            PaintStars(hud.Rating);
            PaintLedger(hud.Ledger);
            ShowIf(_restart, _navigator.CanPlayAgain);
            bool covered = session.Entry.Level.IsCoveredLevel;
            ShowIf(_covers, covered);
            ShowIf(_insight, covered);
            ShowIf(_mark, covered);
            ShowSide();
            PaintInsight();
            _mark.ShowAtWork(_scene.MarkMode);
            PaintSheet(session);
        }

        /// <summary>INSIGHT as the player has it on this level. A player without it sees its place empty, so that nothing moves once they have it.</summary>
        private void PaintInsight()
        {
            _picking = _picking && _navigator.CanUseInsight;
            Option<InsightPlatePicture> insight = InsightPlatePicture.Of(_navigator);
            _insight.style.visibility = insight.HasValue ? Visibility.Visible : Visibility.Hidden;
            if (insight.TryGet(out InsightPlatePicture? picture))
            {
                _insight.Paint(picture, _picking);
            }
        }

        private void PaintStars(StarRating rating)
        {
            int won = Count(rating);
            for (int index = 0; index < _levelStars.Length; index++)
            {
                _levelStars[index].Show(index < won);
            }

            if (rating == _shownRating)
            {
                return;
            }

            int before = Count(_shownRating);
            _shownRating = rating;
            for (int index = 0; index < _levelStars.Length; index++)
            {
                StarFigure star = _levelStars[index];
                bool wasWon = index < before;
                bool isWon = index < won;
                if (wasWon == isWon)
                {
                    continue;
                }

                float fromY = wasWon ? 0f : 5f;
                float toY = isWon ? 0f : 5f;
                float fromTurn = wasWon ? 0f : -18f;
                float toTurn = isWon ? 0f : -18f;
                MoveIntoPlace(
                    520,
                    t =>
                    {
                        star.style.translate = new Translate(0, fromY + ((toY - fromY) * t));
                        star.style.rotate = new Rotate(Angle.Degrees(fromTurn + ((toTurn - fromTurn) * t)));
                    },
                    Curve.Bezier(0.3f, 1.6f, 0.4f, 1f));
            }
        }

        private void PaintLedger(ReadOnlyArray<LedgerPill> pills)
        {
            ShowIf(_ledger, !pills.IsEmpty);
            while (_pills.Count < pills.Count)
            {
                int place = _pills.Count;
                var pill = new Pill(_ink, _backdrop, () => PickPill(place));
                _pills.Add(pill);
                _ledger.Add(pill);
                SizePills();
            }

            for (int index = 0; index < _pills.Count; index++)
            {
                Pill pill = _pills[index];
                bool shown = index < pills.Count;
                ShowIf(pill, shown);
                if (shown)
                {
                    LedgerPill picture = pills[index];
                    bool on = _highlight.TryGet(out ColourId picked) && picked == picture.Colour;
                    pill.Paint(picture, on);
                }
            }
        }

        private void PaintSheet(GameSession session)
        {
            if (!_sheetPiece.TryGet(out PieceId piece) || !PencilWheelPicture.Of(session, piece).TryGet(out PencilWheelPicture? wheel))
            {
                if (_sheetPiece.HasValue)
                {
                    CloseSheet();
                }

                return;
            }

            _sheetFirst.text = wheel.FirstCell;
            _sheetLast.text = wheel.LastCell;
            while (_sheetButtons.Count < wheel.Options.Count)
            {
                int place = _sheetButtons.Count;
                var button = new SheetColour(_ink, () => ToggleMark(place));
                _sheetButtons.Add(button);
                _sheetColours.Add(button);
            }

            for (int index = 0; index < _sheetButtons.Count; index++)
            {
                bool shown = index < wheel.Options.Count;
                ShowIf(_sheetButtons[index], shown);
                if (shown)
                {
                    _sheetButtons[index].Paint(wheel.Options[index]);
                }
            }
        }

        private void BuildTags(GameSession session)
        {
            _tags.Clear();
            HudPicture hud = HudPicture.Of(session);
            ShowIf(_tags, hud.Tags.TryGet(out CluePicture? clues) && !clues.Rows.IsEmpty);
            if (!hud.Tags.TryGet(out CluePicture? picture))
            {
                return;
            }

            foreach (ClueRow row in picture.Rows)
            {
                var plate = new PlateButton(chamfer: 5, depth: 0, null) { pickingMode = PickingMode.Ignore };
                plate.SetTone(PlateTone.Panel);
                plate.AddToClassList(StyleNames.TagRow);
                plate.Face.pickingMode = PickingMode.Ignore;
                VisualElement line = plate.Face;
                line.Add(new TagBadge(_ink, row.Badge.Text));
                VisualElement words = Classed.Element(StyleNames.TagWords, PickingMode.Ignore);
                foreach (TagPart part in row.Parts)
                {
                    words.Add(TagRunOf(part));
                }

                line.Add(words);
                _tags.Add(plate);
                plate.RegisterCallback<GeometryChangedEvent>(_ => WrapIfWide(plate, words));
            }
        }

        /// <summary>
        /// Lets a tag row break its words onto more lines once it is seen to be wider than the list, as the prototype's rows
        /// wrap, or, stretched to the list's width as design B's square panel stacks them (Q174), once its words are seen to
        /// run past the row's end; a row lies on one line until then, since Unity's layout can break a wrapping row that
        /// fits by a fraction of a unit. A row that wraps keeps wrapping, so the check settles.
        /// </summary>
        private void WrapIfWide(PlateButton plate, VisualElement words)
        {
            float room = _tags.contentRect.width - plate.resolvedStyle.marginLeft - plate.resolvedStyle.marginRight;
            bool wider = room > 0f && plate.layout.width > room;
            bool spills = words.childCount > 0 && words[words.childCount - 1].layout.xMax > words.contentRect.width + RowSlack;
            if (wider || spills)
            {
                words.AddToClassList(StyleNames.TagWrap);
            }
        }

        /// <summary>
        /// One run of a tag's words, as the prototype sets each part in a span of its own: its words, or a colour's token
        /// and letter, so a long row breaks its line only between runs. A space the run ends with ("not ") is a margin of a
        /// space's width, so that the run measures the same however much room its line has.
        /// </summary>
        private VisualElement TagRunOf(TagPart part)
        {
            VisualElement run = Classed.Element(StyleNames.TagRun, PickingMode.Ignore);
            string text;
            switch (part)
            {
                case TagPart.Words words:
                    text = words.Text;
                    break;
                case TagPart.Colour colour:
                    var token = new SwatchToken(_ink, 13f, 0f);
                    token.Show(colour.Swatch);
                    run.Add(token);
                    text = colour.Letter;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(part), "The tags have no look for this kind of part.");
            }

            run.Add(new Label(text.TrimEnd(' ')) { pickingMode = PickingMode.Ignore });
            run.EnableInClassList(StyleNames.TagSpace, text.EndsWith(' '));
            return run;
        }

        // ----- layout -----

        /// <summary>
        /// The lot band takes the largest cells that fit the column's width and the room the rest of the column leaves at
        /// its design sizes (Core's PlayBandHeight), so the lot fills the width on a phone and shrinks only when the tags
        /// need the room. The panel snaps the rows to its pixels, so that room moves with the band's own height; within one
        /// column the band therefore only gets lower once it has a height (Core's LotBandFit), and the fit settles. Says
        /// whether it gave the band a new height, which the panel lays out with this frame.
        /// </summary>
        private bool FitLotBand()
        {
            if (_session is null)
            {
                return false;
            }

            float height = _body.contentRect.height;
            if (!(height > 0f))
            {
                // Not laid out yet: an element's size is NaN before its first layout.
                return false;
            }

            float others = 0f;
            foreach (VisualElement child in _body.Children())
            {
                if (child == _lotBand || child.resolvedStyle.position == Position.Absolute || child.resolvedStyle.display == DisplayStyle.None)
                {
                    continue;
                }

                bool spacer = child.ClassListContains(StyleNames.Spacer) || child.ClassListContains(StyleNames.TagsSpacer);
                others += spacer ? child.resolvedStyle.minHeight.value : child.layout.height + child.resolvedStyle.marginTop + child.resolvedStyle.marginBottom;
            }

            int room = Mathf.Max(0, Mathf.FloorToInt(height - others));
            int width = Mathf.Max(0, Mathf.FloorToInt(_lotBand.layout.width > 0f ? _lotBand.layout.width : 348f));
            VerticalPanelUnits asked = LotGeometry.PlayBandHeight(new HorizontalPanelUnits(width), new VerticalPanelUnits(room), _session.Entry.Level.Size);
            var column = new PanelSize(new HorizontalPanelUnits(width), new VerticalPanelUnits(Mathf.FloorToInt(height)));
            LotBandFit fit = _fit.TryGet(out LotBandFit? last) ? last.Next(column, asked) : LotBandFit.First(column, asked);
            _fit = Option.Some(fit);
            _lotFitted = true;
            return Size(_lotBand.style.height, fit.Band.Value, height => _lotBand.style.height = height);
        }

        /// <summary>
        /// Design B's lot takes the largest cells its room allows, as a box (Q174; Core's LotGeometry.BoxFor): on a square
        /// window the room is the main row's width, less the side's least width and the gap before it while the side shows,
        /// by the lot's column's height less what stands under the lot; on a wide window the row's width less the side's,
        /// by the full height. The slot gets the box's size, and the side takes the rest of the row. Neither room depends on
        /// the slot, so the fit settles at once. Says whether it gave the slot a new size.
        /// </summary>
        private bool FitLotBox()
        {
            if (_session is null)
            {
                return false;
            }

            Rect main = _main.contentRect;
            float lotColumnHeight = _lotColumn.contentRect.height;
            if (!(main.width > 0f) || !(lotColumnHeight > 0f))
            {
                return false;
            }

            float side = Shows(_side) ? _side.resolvedStyle.minWidth.value + _side.resolvedStyle.marginLeft : 0f;
            float under = _under.parent == _lotColumn ? _under.layout.height + _under.resolvedStyle.marginTop + _under.resolvedStyle.marginBottom : 0f;
            if (float.IsNaN(under))
            {
                return false;
            }

            var room = new PanelSize(new HorizontalPanelUnits(Whole.Floor(main.width - side)), new VerticalPanelUnits(Whole.Floor(lotColumnHeight - under)));
            PanelSize slot = LotGeometry.BoxFor(room, _session.Entry.Level.Size, LotStage.Play);
            _lotFitted = true;
            bool wider = Size(_lotBand.style.width, slot.Width.Value, width => _lotBand.style.width = width);
            bool higher = Size(_lotBand.style.height, slot.Height.Value, height => _lotBand.style.height = height);
            return wider || higher;
        }

        /// <summary>Gives a length of the lot's slot a whole number of units unless it has it already; says whether it changed it.</summary>
        private static bool Size(StyleLength given, int units, Action<StyleLength> set)
        {
            if (given.keyword == StyleKeyword.Undefined && Mathf.Approximately(given.value.value, units))
            {
                return false;
            }

            set(units);
            return true;
        }

        /// <summary>
        /// Checks the layout once the current one is done, at the panel's next update: the lot's band height, then the
        /// bands, the overlays and the lot's load or relayout. The bands, the column, the tags and the boosters each report
        /// a layout; one check answers them all, and making it after the layout, not inside it, keeps what it changes from
        /// feeding back into the same layout.
        /// </summary>
        private void CheckLayoutSoon()
        {
            if (_layoutCheckQueued)
            {
                return;
            }

            _layoutCheckQueued = true;
            schedule.Execute(CheckLayout);
        }

        /// <summary>
        /// The layout check: a band given a new height is looked at again at the next update, once the panel has laid it
        /// out, as its size then is the panel's rounding of it to whole pixels, which no comparison can tell from a height
        /// still to come; otherwise the bands are read.
        /// </summary>
        private void CheckLayout()
        {
            _layoutCheckQueued = false;
            if (_shape.Layout == ScreenLayout.Column ? FitLotBand() : FitLotBox())
            {
                CheckLayoutSoon();
                return;
            }

            Measure();
        }

        /// <summary>
        /// Reads the bands after a layout: the overlays follow them, and the lot is laid out again only when a band has
        /// moved or changed size since the lot was last laid out in it. Both bands report each layout, and a band hidden
        /// with its screen reports none at all, so a relayout for every report would stop the lot dropping in, and every
        /// motion with it, for nothing.
        /// </summary>
        private void Measure()
        {
            _lotRect = StageBand.RectIn(_column, _lotBand);
            _baysRect = StageBand.RectIn(_column, _baysBand);
            if (_lotRect.TryGet(out PanelRect lot) && _baysRect.TryGet(out PanelRect bays))
            {
                var screen = new PanelSize(new HorizontalPanelUnits(Whole.Floor(_column.layout.width)), new VerticalPanelUnits(Whole.Floor(_column.layout.height)));
                PlayOverlays overlays = PlayOverlays.For(_shape.Layout, lot, bays, screen);
                _toast.style.top = overlays.ToastTop.Value;
                _failCard.style.top = overlays.FailCardTop.Value;
                _adCard.style.top = overlays.FailCardTop.Value;
                _leaveCard.style.top = overlays.FailCardTop.Value;
                _surveyCard.style.top = overlays.FailCardTop.Value;
                _dim.Light(overlays.Lit);
                _insightCard.StandBeside(_column, _insight, lot);
                PlaceLanes(lot);
                if (_loaded && _session is not null && !(StageBand.IsWhereItWas(_laidLot, lot) && StageBand.IsWhereItWas(_laidBays, bays)))
                {
                    _laidLot = Option.Some(lot);
                    _laidBays = Option.Some(bays);
                    _scene.Relayout(lot, bays);
                }
            }

            LoadWhenLaidOut();
            _insightVeil.MarkDirtyRepaint();
            foreach (Pill pill in _pills)
            {
                pill.Veil.MarkDirtyRepaint();
            }

            _laidOut();
        }

        /// <summary>
        /// Stands the overlays' lanes (<see cref="_toastLane"/>) where Core's <see cref="OverlayLane"/> has them: across the
        /// column on a phone; on a wider window, in either design, as wide as the phone column, centred over the lot as far as
        /// the column allows, so a card keeps the width the design gives it; and upright on the inner screen, on the lot's
        /// side of the fold.
        /// </summary>
        private void PlaceLanes(PanelRect lot)
        {
            OverlayLane lane = OverlayLane.For(_shape, new HorizontalPanelUnits(Whole.Floor(_column.layout.width)), lot);
            foreach (VisualElement each in new[] { _toastLane, _cardLane })
            {
                each.style.left = lane.Left.Value;
                each.style.right = lane.Right.Value;
            }
        }

        /// <summary>
        /// Loads the session's lot, with its pieces dropping in, once both bands are laid out and the lot's band has been
        /// given the height worked out for this lot (a band still at an earlier height would change in the next layout, and
        /// the relayout that follows would stop the drop).
        /// </summary>
        private void LoadWhenLaidOut()
        {
            if (_loaded || _session is null || !_lotRect.TryGet(out PanelRect lot) || !_baysRect.TryGet(out PanelRect bays)
                || !_lotFitted)
            {
                return;
            }

            _loaded = true;
            _laidLot = Option.Some(lot);
            _laidBays = Option.Some(bays);
            _scene.Load(_session, lot, bays, LotStage.Play, intro: true);
            Paint(_session);
        }

        // ----- buttons -----

        /// <summary>
        /// The level afresh: the top bar's Restart, the fail card's Retry and the win card's Play again. While the survey
        /// asks or an ad plays, it does nothing, as Home does.
        /// </summary>
        private void Again()
        {
            if (SurveyAsksOrAdPlays)
            {
                return;
            }

            _navigator.Again();
            _screenChanged();
        }

        /// <summary>
        /// Rules, on the top bar: the rules come over the screens. A press another finger still holds on the lot is let go
        /// first, so that no move is made and no mark sheet opens under them. While the survey asks or an ad plays, Rules
        /// does nothing, as Home does.
        /// </summary>
        private void Rules()
        {
            if (SurveyAsksOrAdPlays)
            {
                return;
            }

            _scene.CancelPress();
            _showRules();
        }

        private void BackToList()
        {
            _navigator.BackToList();
            _screenChanged();
        }

        /// <summary>
        /// Android's Back over a level or a try (<see cref="ScreenHost.Back"/>): it closes what is open there, the slip that
        /// asks before a try is left as its KEEP PLAYING does, the card that teaches Insight as its NOT NOW does, the
        /// leave card as its Back does, the mark sheet as its DONE does, Insight's picking or the mark mode as their
        /// buttons do; otherwise it is the top bar's Home (<see cref="Leave"/>), which brings the leave card over a level
        /// the player can still give up, asks before a try that has something to lose, and leaves a won level.
        /// </summary>
        internal void Back()
        {
            if (_leaveSlip.Back() || _insightCard.Back())
            {
                return;
            }

            bool inPlay = _session is not null && _session.Outcome is PuzzleCore.Rules.Outcome.InPlay;
            if (_leaving)
            {
                BackToTheLevel();
            }
            else if (_sheetPiece.HasValue)
            {
                Done();
            }
            else if (_picking && inPlay)
            {
                TogglePicking();
            }
            else if (_scene.MarkMode && inPlay)
            {
                ToggleMarkMode();
            }
            else
            {
                Leave();
            }
        }

        /// <summary>
        /// Home, on the top bar or the fail card (P12 item 6): over a level the player can still give up, in play or on its
        /// fail, the leave card comes over it in the fail card's place, and the dim takes every press above the bays until
        /// it goes; on a tester's next level its line tells what Give up does: open the level after it, or on the last end
        /// the test (Q88). A press another finger still holds on the lot is let go, so that no move is made and no mark
        /// sheet opens under the card. Over a level won, Home leaves at once; while the survey asks or an ad plays, or the
        /// card shows already, Home does nothing. From a try at the Daily Lot it leaves for the day's page, and from one in
        /// a duel for the duels', asking first on the slip while there is something to lose.
        /// </summary>
        private void Leave()
        {
            if (SurveyAsksOrAdPlays)
            {
                return;
            }

            if (_navigator.PlaysATry)
            {
                AskOrLeaveTheTry();
                return;
            }

            if (!_navigator.CanConcede)
            {
                BackToList();
                return;
            }

            if (_leaving)
            {
                return;
            }

            _leaving = true;
            _scene.CancelPress();
            CloseSheet();
            ShowIf(_failCard, false);
            Option<string> line = Copy.GiveUpLineFor(_navigator.ConcedeNext);
            if (line.TryGet(out string? words))
            {
                _leaveLine.Text = words;
            }

            ShowIf(_leaveLine, line.HasValue);
            _dim.pickingMode = PickingMode.Position;
            if (!FailCardCame)
            {
                _ui.Run(320, (t, _) => _dim.style.opacity = _leaving || FailCardCame ? t : 0f, Curve.Linear);
            }

            DropIn(_leaveCard);
            LotCovered?.Invoke(true);
        }

        /// <summary>Home, in a try: the slip asks when the navigator says so, and otherwise the try is left at once.</summary>
        private void AskOrLeaveTheTry()
        {
            if (!_navigator.AsksBeforeLeaving.TryGet(out LeavingTheTry leaving))
            {
                LeaveTheTry();
                return;
            }

            _scene.CancelPress();
            CloseSheet();
            _leaveSlip.Show(Option.Some(SlipPicture.Of(leaving)));
            LotCovered?.Invoke(true);
        }

        private void PressLeaveSlip(SlipAct act)
        {
            _leaveSlip.Show(Option.None<SlipPicture>());
            LotCovered?.Invoke(false);
            switch (act)
            {
                case SlipAct.KeepPlaying:
                    break;
                case SlipAct.Leave:
                    LeaveTheTry();
                    break;
                case SlipAct.GiveUp:
                    _ = _navigator.GiveUpTheTry();
                    _screenChanged();
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(act), act, "The slip over a try has no such plate.");
            }
        }

        private void LeaveTheTry()
        {
            _navigator.LeaveTheTry();
            _screenChanged();
        }

        /// <summary>
        /// The try at the Daily Lot or in a duel has ended, and its last motion has played: a win goes at once to the day's
        /// page, or the duel's, where its stamp and stars are; a fail first says in a toast why it ended, as the page says
        /// only that it did.
        /// </summary>
        private void TryEnded(EndPicture end)
        {
            switch (end)
            {
                case EndPicture.Cleared:
                    LeaveTheTry();
                    break;
                case EndPicture.BaysFull full:
                    _ui.Start(LeaveAfter(full.Text));
                    break;
                case EndPicture.NoMoveLeft stuck:
                    _ui.Start(LeaveAfter(stuck.Text));
                    break;
                case EndPicture.Playing:
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(end), "A try has no such end.");
            }
        }

        /// <summary>Says why the try ended for as long as a toast shows, then leaves it, unless the player has left it meanwhile.</summary>
        private IEnumerator<Cue> LeaveAfter(string why)
        {
            GameSession? ended = _session;
            ShowToast(why, ToastKind.Bad, Option.None<Swatch>());
            yield return _ui.WaitOnTheDevice(ToastShows);
            if (_navigator.PlaysATry && _navigator.Screen.SessionInPlay.TryGet(out GameSession? inPlay) && inPlay == ended)
            {
                LeaveTheTry();
            }
        }

        /// <summary>
        /// The leave card's Give up (P12 item 6): the card goes, and the navigator gives the level up and leaves it. The card
        /// shows only over a level the navigator can give up, and no move is made under it, so the navigator never refuses.
        /// </summary>
        private void GiveUp()
        {
            CloseLeaveCard();
            _ = _navigator.Concede();
            _screenChanged();
        }

        /// <summary>
        /// The leave card's Back: the card goes and the level is as it was, under its fail card again on a fail; a fail
        /// whose motion played, or whose choices came in, while the card showed shows its card now, under the dim the leave
        /// card laid. Otherwise the dim goes with the card.
        /// </summary>
        private void BackToTheLevel()
        {
            CloseLeaveCard();
            if (FailCardCame)
            {
                ShowIf(_failCard, true);
                return;
            }

            TryShowFailCard();
            if (!FailCardCame)
            {
                _dim.style.opacity = 0f;
            }
        }

        /// <summary>
        /// The leave card's Home (Levels when leaving goes to the level list): the card goes, and the level is left as it stands; on a fail, once
        /// the survey has its answer or its skip (P12 item 8).
        /// </summary>
        private void LeaveAsItStands()
        {
            CloseLeaveCard();
            Chosen(BackToList);
        }

        /// <summary>
        /// A choice on the fail card (P12 item 8, Q98): Retry, an option, or the leave card's Home on a fail. When the
        /// navigator asks whose fault the fail was, the survey card comes in the fail card's place, the dim taking
        /// every press above the bays until it is answered or skipped, and the choice waits for the reply; otherwise the
        /// choice is made at once. A choice while the survey asks or the ad plays is let go: only another finger's, let go
        /// in the frame the first hid the card, can come then.
        /// </summary>
        private void Chosen(Action choice)
        {
            if (SurveyAsksOrAdPlays)
            {
                return;
            }

            if (_failStage is not FailCardStage.Shown || !_navigator.AsksWhoseFault)
            {
                choice();
                return;
            }

            _failStage = FailCardStage.Surveying;
            _chosen = Option.Some((choice, Shows(_failCard)));
            ShowIf(_failCard, false);
            _dim.pickingMode = PickingMode.Position;
            DropIn(_surveyCard);
        }

        /// <summary>The survey's answer, which the navigator keeps with the fail (<see cref="Replied"/>).</summary>
        private void Answered(SelfBlameAnswer answer) => Replied(() => _navigator.FaultTold(answer));

        /// <summary>
        /// The survey's SKIP (Q98): the navigator keeps that the fail goes with no answer (<see cref="Replied"/>).
        /// </summary>
        private void Skipped() => Replied(_navigator.SurveySkipped);

        /// <summary>
        /// The survey's reply, an answer or SKIP: the navigator is told it, the survey card goes, and the choice the player
        /// made is made where it was made: over the fail card, which shows again should an option not be taken, or with
        /// the card hidden for the leave card's Home, as when no survey asks.
        /// </summary>
        private void Replied(Action tellTheNavigator)
        {
            if (_failStage is not FailCardStage.Surveying || !_chosen.TryGet(out (Action Choice, bool OverTheFailCard) chosen))
            {
                return;
            }

            tellTheNavigator();
            CloseSurvey();
            ShowIf(_failCard, chosen.OverTheFailCard);
            chosen.Choice();
        }

        /// <summary>The survey card goes, when it shows: the dim lets presses through again, the choice it kept is let go, and the fail card has come as before.</summary>
        private void CloseSurvey()
        {
            if (_failStage is not FailCardStage.Surveying)
            {
                return;
            }

            _failStage = FailCardStage.Shown;
            _chosen = Option.None<(Action Choice, bool OverTheFailCard)>();
            ShowIf(_surveyCard, false);
            _dim.pickingMode = PickingMode.Ignore;
        }

        /// <summary>The leave card goes, when it shows: the dim lets presses through again, and the cover it was is told gone.</summary>
        private void CloseLeaveCard()
        {
            if (!_leaving)
            {
                return;
            }

            _leaving = false;
            ShowIf(_leaveCard, false);
            _dim.pickingMode = PickingMode.Ignore;
            LotCovered?.Invoke(false);
        }

        private void NextOrLeave()
        {
            if (_navigator.HasNext)
            {
                _ = _navigator.Next();
            }
            else
            {
                _navigator.BackToList();
            }

            _screenChanged();
        }

        /// <summary>
        /// Teaches the player Insight (Q105, Q124): its first charges are theirs as the card comes, so that INSIGHT, lit under it,
        /// counts them. A press another finger still holds on the lot is let go, so that no move is made under the card.
        /// </summary>
        private void TeachInsight(GameSession session)
        {
            _navigator.InsightTaught();
            _scene.CancelPress();
            _toast.Hide(at: true);
            Paint(session);
            if (InsightPlatePicture.Of(_navigator).TryGet(out InsightPlatePicture? insight))
            {
                _insightCard.Show(insight);
                LotCovered?.Invoke(true);
            }
        }

        /// <summary>The card's TRY IT, and INSIGHT lit under it, go on to picking the cover to lift; its NOT NOW leaves the level as it was.</summary>
        private void PressInsightCard(SlipAct act)
        {
            CloseInsightCard();
            switch (act)
            {
                case SlipAct.LiftACover:
                    TogglePicking();
                    break;
                case SlipAct.Back:
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(act), act, "The card that teaches Insight has no such plate.");
            }
        }

        private void CloseInsightCard()
        {
            if (!_insightCard.IsShown)
            {
                return;
            }

            _insightCard.Hide();
            LotCovered?.Invoke(false);
        }

        /// <summary>INSIGHT's press: it starts picking the cover to lift, ends it, or says why Insight can lift none on this level now (Q229).</summary>
        private void TogglePicking()
        {
            if (_session is null || !(_session.Outcome is PuzzleCore.Rules.Outcome.InPlay))
            {
                return;
            }

            Touched();
            if (_picking)
            {
                _picking = false;
                _scene.SetPick(false);
                _toast.Hide(at: true);
            }
            else if (_navigator.CanUseInsight)
            {
                CloseSheet();
                _scene.MarkMode = false;
                _picking = true;
                _scene.SetPick(true);
                ShowToast(Copy.PickACover, ToastKind.Hint, Option.None<Swatch>(), stays: true);
            }
            else if (InsightPlatePicture.Of(_navigator).TryGet(out InsightPlatePicture? insight) && insight.Reason.TryGet(out string? reason))
            {
                int show = ++_toastShow;
                _toast.ShowOfInsight(reason);
                _ui.Start(HideToastAfter(show));
            }

            Paint(_session);
        }

        private void ToggleMarkMode()
        {
            if (_session is null || !(_session.Outcome is PuzzleCore.Rules.Outcome.InPlay))
            {
                return;
            }

            Touched();
            bool on = !_scene.MarkMode;
            _picking = false;
            _scene.SetPick(false);
            _scene.MarkMode = on;
            if (on)
            {
                ShowToast(Copy.PickACoverToMark, ToastKind.Hint, Option.None<Swatch>(), stays: true);
            }
            else
            {
                _toast.Hide(at: true);
            }

            Paint(_session);
        }

        private void PickPill(int place)
        {
            if (_session is null)
            {
                return;
            }

            ReadOnlyArray<LedgerPill> pills = HudPicture.Of(_session).Ledger;
            if (place >= pills.Count)
            {
                return;
            }

            if (_session.Outcome is PuzzleCore.Rules.Outcome.InPlay)
            {
                Touched();
            }

            ColourId colour = pills[place].Colour;
            _highlight = _highlight.TryGet(out ColourId picked) && picked == colour ? Option.None<ColourId>() : Option.Some(colour);
            _scene.Highlight(_highlight);
            Paint(_session);
        }

        private void ToggleMark(int place)
        {
            if (_session is null || !_sheetPiece.TryGet(out PieceId piece) || !PencilWheelPicture.Of(_session, piece).TryGet(out PencilWheelPicture? wheel))
            {
                return;
            }

            _ = _session.ToggleMark(piece, wheel.Options[place].Colour);
            _sounds.Marked();
            _scene.RefreshCover(piece);
            Paint(_session);
        }

        /// <summary>The sheet's DONE: a touch of the screen, and the sheet closes. A lift, the level's end or Insight's picking close it with no touch.</summary>
        private void Done()
        {
            Touched();
            CloseSheet();
        }

        private void CloseSheet()
        {
            if (!_sheetPiece.HasValue)
            {
                return;
            }

            _sheetPiece = Option.None<PieceId>();
            _scene.Select(Option.None<PieceId>());
            Slide(_sheet, open: false);
        }

        // ----- overlays -----

        private void HideOverlays()
        {
            ShowIf(_adCard, false);
            ShowIf(_failCard, false);
            ShowIf(_leaveCard, false);
            ShowIf(_surveyCard, false);
            ShowIf(_winCard, false);
            ShowIf(_sheet, false);
            ShowIf(_sheetShade, true);
            _leaveSlip.Show(Option.None<SlipPicture>());
            _dim.style.opacity = 0f;
        }

        /// <summary>
        /// The fail's motion has played: its card shows once the navigator has the fail's choices (P12 item 5), which come
        /// with the engine's two solves on a worker thread, done by now on any phone but the slowest.
        /// </summary>
        private void FailPlayed(string title, Option<string> line)
        {
            _failStage = FailCardStage.Waiting;
            _failText = title;
            _failHint = line;
            TryShowFailCard();
        }

        /// <summary>
        /// Shows the fail card with the fail's choices, once both its motion has played and the choices are in, and not while
        /// the leave card shows, whose Back shows it then; otherwise nothing.
        /// </summary>
        private void TryShowFailCard()
        {
            if (_failStage is not FailCardStage.Waiting || _leaving || _session is null || !FailCardPicture.Of(_navigator).TryGet(out FailCardPicture? picture))
            {
                return;
            }

            _failStage = FailCardStage.Shown;
            BuildOffers(picture);
            ShowFailCard(_failText, _failHint);
            _navigator.FailCardShown();
        }

        /// <summary>
        /// The fail card's rows (Q128: built from the design's parts, plainly): a plate for each spare, the option's words
        /// and its price, and for a rewind its caption (<see cref="OfferCaption"/>) above a plate for each length; a plate
        /// the player's gold does not pay for shows dimmed and takes no press, and a plate pressed may first ask whose fault
        /// the fail was (P12 item 8). Under them, the player's gold.
        /// </summary>
        private void BuildOffers(FailCardPicture picture)
        {
            _offers.Clear();
            foreach (OfferRowPicture row in picture.Rows)
            {
                if (row.Lengths.Count == 0)
                {
                    PlateButton plate = OfferPlate(row.Label, row.Price, row.CanTake, () => Chosen(() => TakeSpareRow(row)));
                    _offers.Add(plate);
                    continue;
                }

                var caption = new OfferCaption();
                caption.AddWords(Copy.Caps(row.Label));
                caption.AddWords(Copy.Caps(row.LengthsLine));
                if (row.Price.Length > 0)
                {
                    caption.AddWords(Copy.Caps(row.Price));
                }

                _offers.Add(caption);
                VisualElement lengths = Classed.Element(StyleNames.CardButtons, PickingMode.Ignore);
                lengths.AddToClassList(StyleNames.OfferLengths);
                foreach (RewindLengthPicture length in row.Lengths)
                {
                    PlateButton plate = Wide(PlateTone.Raised, length.Label, () => Chosen(() => TakeRewindRow(row, length)), out _);
                    plate.AddToClassList(StyleNames.OfferLength);
                    plate.SetEnabled(row.CanTake);
                    lengths.Add(plate);
                }

                _offers.Add(lengths);
            }

            _failGold.text = picture.GoldLine.TryGet(out string? gold) ? Copy.Caps(gold) : string.Empty;
            ShowIf(_failGold, picture.GoldLine.HasValue);
            ShowIf(_offers, picture.Rows.Count > 0);
        }

        /// <summary>One spare's plate: its words on the left, its price on the right.</summary>
        private static PlateButton OfferPlate(string label, string price, bool canTake, Action clicked)
        {
            PlateButton plate = Wide(PlateTone.Raised, Copy.Caps(label), clicked, out _);
            plate.AddToClassList(StyleNames.Offer);
            if (price.Length > 0)
            {
                Label priceLabel = Classed.Label(StyleNames.OfferPrice, PickingMode.Ignore);
                priceLabel.text = Copy.Caps(price);
                plate.Face.Add(priceLabel);
            }

            plate.SetEnabled(canTake);
            return plate;
        }

        private void TakeSpareRow(OfferRowPicture row)
        {
            if (!row.Paid.TryGet(out PaidOption option))
            {
                GoOnIf(_navigator.TakeFreeSpare());
                return;
            }

            if (option == PaidOption.AdForSpare)
            {
                PlayAd(() => _navigator.Take(option, new MoveCount(0)));
                return;
            }

            GoOnIf(_navigator.Take(option, new MoveCount(0)));
        }

        private void TakeRewindRow(OfferRowPicture row, RewindLengthPicture length)
        {
            if (!row.Paid.TryGet(out PaidOption option))
            {
                return;
            }

            if (option == PaidOption.AdForRewind)
            {
                PlayAd(() => _navigator.Take(option, length.Moves));
                return;
            }

            GoOnIf(_navigator.Take(option, length.Moves));
        }

        /// <summary>
        /// The simulated rewarded ad (no ads SDK in the greybox): the fail card makes way for the ad's card, which counts
        /// down its seconds, and then the ad's grant is taken; the attempt goes on, or the fail card shows again.
        /// </summary>
        private void PlayAd(Func<bool> grant)
        {
            _failStage = FailCardStage.AdPlaying;
            ShowIf(_failCard, false);
            ShowIf(_adCard, true);
            _ui.Start(AdRoutine(grant));
        }

        private IEnumerator<Cue> AdRoutine(Func<bool> grant)
        {
            yield return _ui.Start(_adCard.CountDown(_ui));
            _failStage = FailCardStage.Shown;
            ShowIf(_adCard, false);
            if (grant())
            {
                GoOn();
            }
            else
            {
                ShowIf(_failCard, true);
            }
        }

        private void GoOnIf(bool tookIt)
        {
            if (tookIt)
            {
                GoOn();
            }
        }

        /// <summary>
        /// The attempt goes on from its fail, with the spare or a rewind: the card and the dim go, and the lot is laid out
        /// again from the session as it now is, its bays one more after the spare, the vehicles a rewind took back in it.
        /// </summary>
        private void GoOn()
        {
            _failStage = FailCardStage.None;
            ShowIf(_failCard, false);
            ShowIf(_adCard, false);
            _dim.style.opacity = 0f;
            if (_session is not null && _laidLot.TryGet(out PanelRect lot) && _laidBays.TryGet(out PanelRect bays))
            {
                _scene.Load(_session, lot, bays, LotStage.Play, intro: false);
                Paint(_session);
            }
        }

        private void ShowFailCard(string title, Option<string> line)
        {
            _failTitle.Text = title;
            _failLine.Text = line.TryGet(out string? text) ? text : string.Empty;
            ShowIf(_failLine, line.HasValue);

            // The dim follows the card from where it stands, laid already after the leave card's Back: an option taken while
            // the card still comes in leaves no dim over the level in play.
            float from = _dim.style.opacity.value;
            _ui.Run(320, (t, _) => _dim.style.opacity = FailCardCame ? Mathf.Lerp(from, 1f, t) : 0f, Curve.Linear);
            DropIn(_failCard);
        }

        /// <summary>
        /// Moves something into its place, from elsewhere, smaller or turned: the step is given the share of its way it has
        /// gone. With reduced motion it is there at once, and only what fades beside it plays.
        /// </summary>
        private void MoveIntoPlace(float milliseconds, Action<float> step, Curve curve)
        {
            if (_ui.Reduced)
            {
                step(1f);
                return;
            }

            _ui.Run(milliseconds, (t, _) => step(t), curve);
        }

        /// <summary>
        /// Slides a card up from under the screen's foot to its place, or back down there; with reduced motion it fades in, or
        /// out, in its place.
        /// </summary>
        /// <param name="away">How far under its place it lies when it is away, in percent of its height.</param>
        private Cue SlideOrFade(VisualElement card, bool comes, float away, float milliseconds, Curve curve)
        {
            card.style.opacity = _ui.Reduced && comes ? 0f : 1f;
            if (_ui.Reduced)
            {
                card.style.translate = new Translate(0, 0);
                return _ui.Run(FadeInPlaceMs, (t, _) => card.style.opacity = comes ? t : 1f - t, Curve.Linear);
            }

            return _ui.Run(milliseconds, (t, _) => card.style.translate = new Translate(0, Length.Percent(away * (comes ? 1f - t : t))), curve);
        }

        /// <summary>A card drops in over the level: it fades in as it falls into place and grows to its size.</summary>
        private void DropIn(PlateButton card)
        {
            ShowIf(card, true);
            card.style.opacity = 0f;
            _ui.Run(200, (t, _) => card.style.opacity = t, Curve.Linear);
            MoveIntoPlace(
                480,
                t =>
                {
                    card.style.translate = new Translate(0, -28f * (1f - t));
                    card.style.scale = new Scale(Vector2.one * (0.9f + (0.1f * t)));
                },
                Curve.Bezier(0.2f, 1.35f, 0.4f, 1f));
        }

        /// <summary>
        /// The lot is cleared: the win's card comes, or first an ad, where the navigator has one. None comes while the rules
        /// lie over the level.
        /// </summary>
        private void WinPlayed(GameSession won, EndPicture.Cleared cleared)
        {
            if (_navigator.AdComesNext && !RulesLieOver)
            {
                _ui.Start(AdBeforeTheCard(won, cleared));
            }
            else
            {
                ShowWinCard(cleared);
            }
        }

        /// <summary>
        /// The ad between a win and its card (K24, Q32): for a second of the device's time the lot stands still and no press
        /// does anything, so that none meant for the game reaches the ad. Then the ad covers the game, and once the game shows
        /// again, the card comes and the lot plays on.
        /// </summary>
        private IEnumerator<Cue> AdBeforeTheCard(GameSession won, EndPicture.Cleared cleared)
        {
            HoldForTheAd(true);
            yield return _ui.WaitOnTheDevice(BeforeAnAdMs);
            _navigator.ShowTheAd(closed: () =>
            {
                if (_session == won)
                {
                    HoldForTheAd(false);
                    ShowWinCard(cleared);
                }
            });
        }

        private void HoldForTheAd(bool holds)
        {
            _adComes = holds;
            _scene.StandsStill = holds;
            ShowIf(_adCurtain, holds);
        }

        private void ShowWinCard(EndPicture.Cleared cleared)
        {
            _winKicker.text = Copy.Caps(HudPicture.Of(_session!).Title);
            _winStarsLine.text = cleared.StarsLine;
            _winPeakLine.text = cleared.PeakLine;
            Option<EarnedPicture> earned = EarnedPicture.Of(_navigator);
            _earned.Show(earned);
            _winCard.EnableInClassList(StyleNames.WinEarned, earned.HasValue);
            bool hasNext = _navigator.HasNext;
            _nextLabel.text = Copy.Caps(hasNext ? Copy.NextLevel : _navigator.LeavesHome ? Copy.Home : Copy.Levels);
            ShowIf(_nextArrow, hasNext);
            ShowIf(_playAgain, _navigator.CanPlayAgain);
            int won = Count(cleared.Rating);
            for (int index = 0; index < _winStars.Length; index++)
            {
                StarFigure star = _winStars[index];
                star.Show(index < won);
                star.style.opacity = 0f;
                star.style.scale = new Scale(Vector2.one * 0.2f);
                star.style.rotate = new Rotate(Angle.Degrees(-60f));
            }

            ShowIf(_winCard, true);
            SlideOrFade(_winCard, comes: true, away: 130f, 640, Curve.Bezier(0.2f, 1.2f, 0.35f, 1f));
            for (int index = 0; index < _winStars.Length; index++)
            {
                _ui.Start(StarIn(_winStars[index], 380f + (index * 190f), index < won ? Option.Some((StarRating)(index + 1)) : Option.None<StarRating>()));
            }
        }

        /// <summary>A star of the win's card comes at its turn, which keeps its time with reduced motion too: it fades in as it grows and turns into place.</summary>
        /// <param name="earned">Which star it is, if the player has won it: only those sound.</param>
        private IEnumerator<Cue> StarIn(StarFigure star, float delay, Option<StarRating> earned)
        {
            yield return _ui.WaitOnTheDevice(delay);
            if (earned.TryGet(out StarRating rating))
            {
                _sounds.StarCame(rating);
            }

            _ui.Run(120, (t, _) => star.style.opacity = t, Curve.Linear);
            MoveIntoPlace(
                560,
                t =>
                {
                    star.style.scale = new Scale(Vector2.one * (0.2f + (0.8f * t)));
                    star.style.rotate = new Rotate(Angle.Degrees(-60f * (1f - t)));
                },
                Curve.Bezier(0.2f, 1.8f, 0.35f, 1f));
        }

        /// <summary>
        /// Slides the sheet up from under the screen's foot, where it lies closed (110% of its height down, as the
        /// prototype's), or back down; while it is shown its own shadow stands for the closed sheet's.
        /// </summary>
        private void Slide(VisualElement sheet, bool open)
        {
            ShowIf(sheet, true);
            ShowIf(_sheetShade, false);
            _ui.Start(SlideRoutine(sheet, open));
        }

        private IEnumerator<Cue> SlideRoutine(VisualElement sheet, bool open)
        {
            yield return SlideOrFade(sheet, comes: open, away: 110f, 420, Curve.Bezier(0.2f, 1.15f, 0.35f, 1f));
            if (!open && !_sheetPiece.HasValue)
            {
                if (sheet.layout.height > 0f)
                {
                    _sheetShade.style.height = sheet.layout.height;
                }

                ShowIf(sheet, false);
                ShowIf(_sheetShade, true);
            }
        }

        /// <summary>
        /// Moves STILL COVERED left only as far as its widest line, COVERED, needs to end where the first pill starts: the
        /// caption keeps the prototype's 50-unit box, so the pills stand where the prototype's stand, but the prototype lets
        /// the letter-spaced word run 8 units out of the box and under the first pill, where here it shows whole.
        /// </summary>
        private void HangLedgerCaption()
        {
            if (_shape.Layout == ScreenLayout.Square)
            {
                // Design B's square panel sets the caption on a line of its own, over the pills (Q174).
                _ledgerCaption.style.translate = StyleKeyword.Null;
                return;
            }

            VisualElement? first = null;
            foreach (Pill pill in _pills)
            {
                if (pill.resolvedStyle.display != DisplayStyle.None)
                {
                    first = pill;
                    break;
                }
            }

            if (first is null || !(_ledgerCaption.WidestLine > 0f) || float.IsNaN(first.layout.x) || float.IsNaN(_ledgerCaption.layout.x))
            {
                return;
            }

            float room = first.layout.x - _ledgerCaption.layout.x;
            _ledgerCaption.style.translate = new Translate(-Mathf.Max(0f, _ledgerCaption.WidestLine - room), 0f);
        }

        private void ShowToast(string text, ToastKind kind, Option<Swatch> swatch, bool stays = false)
        {
            if (text.Length == 0)
            {
                return;
            }

            int show = ++_toastShow;
            _toast.Show(text, kind, swatch);
            if (!stays)
            {
                _ui.Start(HideToastAfter(show));
            }
        }

        private IEnumerator<Cue> HideToastAfter(int show)
        {
            yield return _ui.WaitOnTheDevice(ToastShows);
            if (show == _toastShow)
            {
                _toast.Hide(at: true);
            }
        }

        // ----- parts -----

        private static PlateButton Square(Icon icon, float size, float stroke, Action clicked)
        {
            var button = new PlateButton(chamfer: 6, depth: 5, clicked);
            button.SetTone(PlateTone.Dark);
            button.AddToClassList(StyleNames.Press4);
            button.Face.Add(new IconFigure(icon, size, stroke, IconStroke.Round));
            return button;
        }

        private static PlateButton Wide(PlateTone tone, string text, Action clicked, out Label label)
        {
            var button = new PlateButton(chamfer: 8, depth: 6, clicked);
            button.SetTone(tone);
            button.AddToClassList(StyleNames.Press5);
            label = Classed.Label(StyleNames.ButtonLabel, PickingMode.Ignore);
            label.text = text;
            button.Face.Add(label);
            return button;
        }

        private static int Count(StarRating rating) => rating switch
        {
            StarRating.One => 1,
            StarRating.Two => 2,
            StarRating.Three => 3,
            _ => throw new ArgumentOutOfRangeException(nameof(rating), "The HUD has no stars for this rating."),
        };

        private static void ShowIf(VisualElement element, bool shown) =>
            element.style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;

        /// <summary>
        /// Whether the element shows as <see cref="ShowIf"/> last left it: shown unless it was hidden.
        /// </summary>
        private static bool Shows(VisualElement element) => element.style.display.value != DisplayStyle.None;

        /// <summary>Where the fail's card stands (P12 item 5), one stage at a time, from the fail to the attempt's going on.</summary>
        private enum FailCardStage
        {
            /// <summary>No fail, or the fail's motion still plays.</summary>
            None,

            /// <summary>The fail's motion has played: its card shows once the navigator has the fail's choices.</summary>
            Waiting,

            /// <summary>The fail card has come; the leave card may hide it a while (P12 item 6).</summary>
            Shown,

            /// <summary>
            /// The survey asks whose fault the fail was in the fail card's place (P12 item 8), the choice the player made on
            /// the card kept until they answer or skip; the dim takes every press meanwhile.
            /// </summary>
            Surveying,

            /// <summary>
            /// The simulated ad's card shows in the fail card's place: it stands for a real ad, which takes the whole screen,
            /// so the top bar's Home, Restart and Rules wait for it to end.
            /// </summary>
            AdPlaying,
        }

        /// <summary>
        /// A pill of the ledger: the colour's swatch and how many are still covered, on a plate a shade darker than the HUD,
        /// cream when picked, and faded as one layer at none.
        /// </summary>
        private sealed class Pill : PlateButton
        {
            private readonly SwatchToken _token;
            private readonly Label _count = Classed.Label(StyleNames.PillCount, PickingMode.Ignore);

            public Pill(Ink ink, Backdrop backdrop, Action clicked)
                : base(chamfer: 5, depth: 0, clicked)
            {
                AddToClassList(StyleNames.Pill);
                _token = new SwatchToken(ink, 18f, 0f);
                Face.Add(_token);
                Face.Add(_count);
                Veil = new Veil(backdrop, this);
            }

            /// <summary>The veil that fades the pill at none as one layer.</summary>
            public Veil Veil { get; }

            public void Paint(LedgerPill pill, bool on)
            {
                _token.Show(pill.Swatch);
                _count.text = pill.Count;
                SetTone(on ? PlateTone.On : PlateTone.Panel);
                EnableInClassList(StyleNames.Faded, pill.IsEmpty && !on);
            }
        }

        /// <summary>
        /// The clue badge that starts a tag row (the prototype's badge span): a white luggage tag, its left corners cut by 4
        /// units, with a grey hole before the clue's number.
        /// </summary>
        private sealed class TagBadge : VisualElement
        {
            private const float Cut = 4f;
            private const float HoleX = 4.5f;
            private const float HoleRadius = 1.5f;

            private readonly Ink _ink;
            private readonly Vector2[] _outline = new Vector2[6];

            public TagBadge(Ink ink, string number)
            {
                _ink = ink;
                AddToClassList(StyleNames.TagBadge);
                pickingMode = PickingMode.Ignore;
                Label label = Classed.Label(StyleNames.BadgeNumber, PickingMode.Ignore);
                label.text = number;
                Add(label);
                generateVisualContent += Draw;
            }

            private void Draw(MeshGenerationContext context)
            {
                float w = resolvedStyle.width;
                float h = resolvedStyle.height;
                if (!_ink.IsResolved || !(w > 0f) || !(h > 0f))
                {
                    return;
                }

                _outline[0] = new Vector2(Cut, 0f);
                _outline[1] = new Vector2(w, 0f);
                _outline[2] = new Vector2(w, h);
                _outline[3] = new Vector2(Cut, h);
                _outline[4] = new Vector2(0f, h - Cut);
                _outline[5] = new Vector2(0f, Cut);
                Shapes.FillPolygon(context, _outline, 6, Vector2.zero, _ink.White);
                Shapes.FillCircle(context.painter2D, new Vector2(HoleX, h / 2f), HoleRadius, _ink.TarpSide);
            }
        }

        /// <summary>
        /// The closed mark sheet's soft shadow: the prototype's sheet, closed, lies 110% of its height down, under the screen's
        /// foot, and its drop shadow reaches up over the foot (the bays and their tokens darken toward the bottom). The
        /// shadow alone stands where the sheet would lie, from the same --cl-drop properties as a plate's.
        /// </summary>
        private sealed class SheetShade : VisualElement
        {
            private static readonly CustomStyleProperty<Color> DropProperty = new("--cl-drop");
            private static readonly CustomStyleProperty<float> DropYProperty = new("--cl-drop-y");
            private static readonly CustomStyleProperty<float> DropBlurProperty = new("--cl-drop-blur");

            private Color _drop;
            private float _dropY;
            private float _dropBlur;

            public SheetShade()
            {
                AddToClassList(StyleNames.SheetShade);
                pickingMode = PickingMode.Ignore;
                generateVisualContent += Draw;
                RegisterCallback<CustomStyleResolvedEvent>(resolved =>
                {
                    ICustomStyle custom = resolved.customStyle;
                    _drop = custom.TryGetValue(DropProperty, out Color drop) ? drop : Color.clear;
                    _dropY = custom.TryGetValue(DropYProperty, out float dropY) ? dropY : 0f;
                    _dropBlur = custom.TryGetValue(DropBlurProperty, out float dropBlur) ? dropBlur : 0f;
                    MarkDirtyRepaint();
                });
            }

            private void Draw(MeshGenerationContext context)
            {
                float width = layout.width;
                float height = layout.height;
                if (width > 0f && height > 0f)
                {
                    SoftShadow.Draw(context, new Rect(0f, 0f, width, height), new Vector2(0f, _dropY), _dropBlur, _drop);
                }
            }
        }

        /// <summary>A colour of the mark sheet: its swatch and letter, cream with a red ring and a tick while marked.</summary>
        private sealed class SheetColour : PlateButton
        {
            private readonly SwatchToken _token;
            private readonly Label _letter = Classed.Label(StyleNames.SheetColour, PickingMode.Ignore);
            private readonly IconFigure _tick = new(Icon.Check, 13f, 3.4f, IconStroke.Square);

            public SheetColour(Ink ink, Action clicked)
                : base(chamfer: 7, depth: 5, clicked)
            {
                IsQuiet = true;
                AddToClassList(StyleNames.SheetColour);
                AddToClassList(StyleNames.Press4);
                _token = new SwatchToken(ink, 26f, 1.6f);
                Face.Add(_token);
                _tick.style.marginLeft = 4f;
                VisualElement row = Classed.Element(StyleNames.HudStars, PickingMode.Ignore);
                row.Add(_letter);
                row.Add(_tick);
                Face.Add(row);
            }

            public void Paint(WheelOption option)
            {
                _token.Show(option.Swatch);
                _letter.text = option.Letter;
                _tick.style.display = option.Marked ? DisplayStyle.Flex : DisplayStyle.None;
                SetTone(option.Marked ? PlateTone.On : PlateTone.Dark);
                foreach (Swatch swatch in (Swatch[])Enum.GetValues(typeof(Swatch)))
                {
                    EnableInClassList(StyleNames.Of(swatch), swatch == option.Swatch);
                }
            }
        }
    }
}
