using System;
using System.Globalization;
using PuzzleCore;

namespace CoveredLot.Core.Pictures
{
    /// <summary>
    /// The USS class names of what the screens show in the user's design (Covered Lot v2, docs/design-v2): the screens and
    /// their columns, the plates and their tones, the icons, swatches, stars and separators, the play screen's top bar,
    /// HUD, ledger, lot and bays bands, tags, boosters, toasts, cards and mark sheet, the stage's pieces, tiles, ghosts,
    /// tags and blocker ring, the home screen, the rules, the code ticket, the owner's list, the problem screen, the
    /// development line and the debug overlay above it, and one class for each swatch. Every colour, font, size and spacing
    /// lives in CoveredLot.uss; these names are all the Client and the USS share.
    /// </summary>
    public static class StyleNames
    {
        /// <summary>The root of the screens, which carries the design's colours as custom properties.</summary>
        public const string Screen = "cl-screen";

        /// <summary>A screen: its full-bleed background and its column.</summary>
        public const string View = "cl-view";

        /// <summary>A screen's column: 360 units wide, centred, inside the safe area.</summary>
        public const string Column = "cl-column";

        public const string Play = "cl-play";
        public const string Home = "cl-home";
        public const string Rules = "cl-rules";
        public const string FirstLaunch = "cl-first-launch";
        public const string LevelList = "cl-level-list";
        public const string Problems = "cl-problems";

        /// <summary>A chamfered plate on its base; pressable ones sink when pressed.</summary>
        public const string Plate = "cl-plate";
        public const string PlateFace = "cl-plate-face";
        public const string Pressable = "cl-pressable";

        /// <summary>The plates' tones: the dark plate, the red one, the cream one of a picked toggle, the raised one of a card's second button, and the panel of the level's plate.</summary>
        public const string ToneDark = "cl-tone-dark";
        public const string ToneAccent = "cl-tone-accent";
        public const string ToneOn = "cl-tone-on";
        public const string ToneRaised = "cl-tone-raised";
        public const string TonePanel = "cl-tone-panel";

        /// <summary>How far a pressed plate's face sinks: 4, 5 or 6 units.</summary>
        public const string Press4 = "cl-press-four";
        public const string Press5 = "cl-press-five";
        public const string Press6 = "cl-press-six";

        public const string Icon = "cl-icon";
        public const string Token = "cl-token";
        public const string Star = "cl-star";
        public const string Won = "cl-won";
        public const string Separator = "cl-separator";
        public const string ButtonLabel = "cl-button-label";

        /// <summary>A paragraph set line by line as the design's browser sets it, and each of its lines, as high as the design's line-height.</summary>
        public const string Paragraph = "cl-paragraph";
        public const string Line = "cl-line";

        /// <summary>
        /// A faded group: a ledger pill at none and Insight with none left, which their veils fade, and a tarp the ledger's
        /// pill does not light, which its colours fade.
        /// </summary>
        public const string Faded = "cl-faded";

        /// <summary>A faded group's veil: the backdrop drawn again over the group, at the share the fade takes away.</summary>
        public const string Veil = "cl-veil";

        public const string TopBar = "cl-top-bar";
        public const string LevelPlate = "cl-level-plate";
        public const string PlateKicker = "cl-plate-kicker";
        public const string PlateNumber = "cl-plate-number";
        public const string PlateName = "cl-plate-name";
        public const string Hud = "cl-hud";
        public const string HudStars = "cl-hud-stars";
        public const string HudLine = "cl-hud-line";
        public const string Ledger = "cl-ledger";
        public const string LedgerCaption = "cl-ledger-caption";
        public const string Pill = "cl-pill";
        public const string PillCount = "cl-pill-count";
        public const string Spacer = "cl-spacer";
        public const string TagsSpacer = "cl-tags-spacer";
        public const string LotBand = "cl-lot-band";
        public const string BaysBand = "cl-bays-band";
        public const string Tags = "cl-tags";
        public const string TagRow = "cl-tag-row";
        public const string TagBadge = "cl-tag-badge";
        public const string TagWords = "cl-tag-words";
        public const string TagRun = "cl-tag-run";
        public const string TagSpace = "cl-tag-space";
        public const string TagWrap = "cl-tag-wrap";
        public const string Boosters = "cl-boosters";
        public const string Booster = "cl-booster";
        public const string BoosterCaption = "cl-booster-caption";
        public const string BoosterCount = "cl-booster-count";
        public const string FreeLine = "cl-free-line";
        public const string Toast = "cl-toast";
        public const string ToastText = "cl-toast-text";
        public const string ToastBad = "cl-toast-bad";
        public const string ToastHint = "cl-toast-hint";
        public const string Dim = "cl-dim";
        public const string Card = "cl-card";
        public const string FailCard = "cl-fail-card";
        public const string WinCard = "cl-win-card";
        public const string CardTitle = "cl-card-title";
        public const string CardLine = "cl-card-line";
        public const string CardButtons = "cl-card-buttons";
        public const string Offers = "cl-offers";
        public const string Offer = "cl-offer";
        public const string OfferPrice = "cl-offer-price";
        public const string OfferCaption = "cl-offer-caption";
        public const string OfferCaptionPart = "cl-offer-caption-part";
        public const string OfferLengths = "cl-offer-lengths";
        public const string OfferLength = "cl-offer-length";
        public const string FailGold = "cl-fail-gold";
        public const string AdCard = "cl-ad-card";
        public const string AdCountdown = "cl-ad-countdown";
        public const string LeaveCard = "cl-leave-card";
        public const string SurveyCard = "cl-survey-card";
        public const string SurveySkip = "cl-survey-skip";
        public const string WinHead = "cl-win-head";
        public const string WinKicker = "cl-win-kicker";
        public const string WinStars = "cl-win-stars";
        public const string WinLines = "cl-win-lines";
        public const string Sheet = "cl-sheet";
        public const string SheetTitle = "cl-sheet-title";
        public const string SheetChip = "cl-sheet-chip";
        public const string SheetColours = "cl-sheet-colours";
        public const string SheetColour = "cl-sheet-colour";

        /// <summary>The closed mark sheet's soft shadow, which it casts up over the screen's foot from below it.</summary>
        public const string SheetShade = "cl-sheet-shade";

        public const string Stage = "cl-stage";
        public const string Piece = "cl-piece";

        /// <summary>A piece in the lot that a player can touch.</summary>
        public const string Tile = "cl-tile";
        public const string Ghost = "cl-ghost";
        public const string Badge = "cl-badge";
        public const string BadgeNumber = "cl-badge-number";
        public const string Blocker = "cl-blocker";
        public const string ParFlag = "cl-par-flag";

        /// <summary>The home screen's content inside its column's padding, which its parts are placed in as the prototype places them.</summary>
        public const string HomeContent = "cl-home-content";
        public const string HomeBar = "cl-home-bar";

        /// <summary>The home bar's Settings plate, beside its Rules plate (Q170).</summary>
        public const string HomeSettings = "cl-home-settings";
        public const string TesterTag = "cl-tester-tag";
        public const string TitleRow = "cl-title-row";
        public const string TitleCovered = "cl-title-covered";
        public const string TitleLot = "cl-title-lot";
        public const string Attract = "cl-attract";
        public const string Levels = "cl-levels";
        public const string LevelsHead = "cl-levels-head";
        public const string LevelCells = "cl-level-cells";
        public const string LevelCell = "cl-level-cell";
        public const string CellNumber = "cl-cell-number";
        public const string CellWide = "cl-cell-wide";
        public const string CellStars = "cl-cell-stars";
        public const string PlayButton = "cl-play-button";
        public const string DoneNote = "cl-done-note";

        public const string RulesBar = "cl-rules-bar";
        public const string RulesTitle = "cl-rules-title";
        public const string RulesScroll = "cl-rules-scroll";
        public const string RulesArt = "cl-rules-art";
        public const string RuleCard = "cl-rule-card";
        public const string RuleNumber = "cl-rule-number";
        public const string RuleText = "cl-rule-text";

        public const string CodeTitle = "cl-code-title";
        public const string Ticket = "cl-ticket";
        public const string TicketHead = "cl-ticket-head";
        public const string TicketNumber = "cl-ticket-number";
        public const string TicketRule = "cl-ticket-rule";
        public const string TicketPrompt = "cl-ticket-prompt";
        public const string CodeCells = "cl-code-cells";
        public const string CodeCell = "cl-code-cell";
        public const string CodeField = "cl-code-field";
        public const string CodeError = "cl-code-error";

        public const string ListBar = "cl-list-bar";
        public const string ListBarWraps = "cl-list-bar-wraps";
        public const string LevelScroll = "cl-level-scroll";

        public const string PlayData = "cl-play-data";
        public const string Choices = "cl-choices";
        public const string Choice = "cl-choice";
        public const string ChoiceText = "cl-choice-text";

        /// <summary>The settings (P12 item 11): the view, a setting's heading, the row of its plates, a plate, and the speed between Slower and Faster.</summary>
        public const string Settings = "cl-settings";
        public const string SettingHead = "cl-setting-head";
        public const string SettingRow = "cl-setting-row";
        public const string SettingChoice = "cl-setting-choice";
        public const string SettingValue = "cl-setting-value";

        /// <summary>
        /// The settings' parts that Q170 adds: the scroll under their bar, the row of a tester's tag over the settings, and
        /// the row of the Test data plate under them.
        /// </summary>
        public const string SettingsScroll = "cl-settings-scroll";
        public const string SettingsTag = "cl-settings-tag";
        public const string SettingsData = "cl-settings-data";
        public const string Message = "cl-message";
        public const string ProblemLine = "cl-problem-line";
        public const string DevLine = "cl-dev-line";

        /// <summary>The foot of a development build's screens, which holds the debug overlay's lines and then the development line.</summary>
        public const string DevBlock = "cl-dev-block";

        /// <summary>A line of the debug overlay (P12 item 10), which looks as the development line does.</summary>
        public const string DevOverlayLine = "cl-dev-overlay-line";

        /// <summary>The plates' tones, each a class, one at a time on a plate.</summary>
        public static ReadOnlyArray<string> Tones { get; } = ReadOnlyArray.Of(ToneDark, ToneAccent, ToneOn, ToneRaised, TonePanel);

        /// <summary>The element name of the figure of the lot's piece with this number, "piece-3", by which a test that references no engine finds it.</summary>
        public static string PieceElement(int piece) => "piece-" + piece.ToString(CultureInfo.InvariantCulture);

        /// <summary>The class of a swatch, for what shows a colour by its class.</summary>
        public static string Of(Swatch swatch) => swatch switch
        {
            Swatch.Red => "cl-swatch-red",
            Swatch.Blue => "cl-swatch-blue",
            Swatch.Yellow => "cl-swatch-yellow",
            Swatch.Green => "cl-swatch-green",
            Swatch.Pink => "cl-swatch-pink",
            Swatch.Orange => "cl-swatch-orange",
            _ => throw new ArgumentOutOfRangeException(nameof(swatch), "There is no class for this swatch."),
        };
    }
}
