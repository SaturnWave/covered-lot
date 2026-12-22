using System;
using System.Globalization;
using CoveredLot.Core.Layout;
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

        /// <summary>A screen's column: 360 units wide, centred, inside the safe area; the home's and play's take their layout's width.</summary>
        public const string Column = "cl-column";

        /// <summary>The screens in a window that design A's column lays out (Q174): the phone and tall forms.</summary>
        public const string LayoutColumn = "cl-layout-column";

        /// <summary>The screens in a window that design B lays out on its square form (Q174): the inner screen.</summary>
        public const string LayoutSquare = "cl-layout-square";

        /// <summary>The screens in a window that design B lays out on its wide form (Q174): a tablet sideways.</summary>
        public const string LayoutWide = "cl-layout-wide";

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

        /// <summary>The level plate's kicker and number, or its name: over its stars in design A, beside them in design B.</summary>
        public const string PlateNo = "cl-plate-no";

        /// <summary>The level plate's three stars, which were the HUD's row until Q174 gave its height to the lot.</summary>
        public const string PlateStars = "cl-plate-stars";

        /// <summary>A row of figures and labels centred on one line: the mark sheet's letter and tick.</summary>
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

        /// <summary>The bays line: the bays free over the most bays used and par, which moved there from the HUD (Q174).</summary>
        public const string BayLine = "cl-bay-line";

        /// <summary>The most bays used and par, side by side under the bays free.</summary>
        public const string PeakLine = "cl-peak-line";

        /// <summary>What the play screen's layout arranges inside its column, under the scene and the overlays.</summary>
        public const string PlayBody = "cl-play-body";

        /// <summary>Design B's row on a square or wide window: the lot's column and the side (Q174).</summary>
        public const string PlayMain = "cl-play-main";

        /// <summary>Design B's column of the lot, with what stands under it on a square window.</summary>
        public const string LotColumn = "cl-lot-column";

        /// <summary>What stands under design B's lot on a square window: the bays line in one row, and the bays.</summary>
        public const string UnderLot = "cl-under-lot";

        /// <summary>Design B's side of the lot, which holds the panel, and on a wide window the top bar over it.</summary>
        public const string PlaySide = "cl-play-side";

        /// <summary>Design B's panel: one plate for STILL COVERED, the clues and the boosters, and on a wide window the bays.</summary>
        public const string PlayPanel = "cl-play-panel";

        /// <summary>STILL COVERED and the clues, together in design B's panel.</summary>
        public const string Covers = "cl-covers";

        /// <summary>The lane the play screen's toast, cards and mark sheet stand in: over the lot, as wide as a phone's column, in design B.</summary>
        public const string OverlayLane = "cl-overlay-lane";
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

        /// <summary>Design A's lead on the home (Q174): the title over the attract lot, taking the height left.</summary>
        public const string HomeLead = "cl-home-lead";

        /// <summary>Design C's page on the home's square and wide windows (Q180): the menu beside the attract lot.</summary>
        public const string HomePage = "cl-home-page";

        /// <summary>Design C's menu: the title, the CAMPAIGN ticket and PLAY at its top, the levels at its foot; on a wide window the bar over them.</summary>
        public const string HomeMenu = "cl-home-menu";

        /// <summary>The menu's upper part: the title, then the CAMPAIGN ticket with PLAY, or the note once every level is played.</summary>
        public const string HomeUpper = "cl-home-upper";

        /// <summary>The box of the menu's scaled title, as large as the title is scaled to.</summary>
        public const string TitleBox = "cl-title-box";

        /// <summary>The CAMPAIGN ticket with PLAY under it.</summary>
        public const string Campaign = "cl-campaign";
        public const string HomeBar = "cl-home-bar";

        /// <summary>The home bar's Settings plate, beside its Rules plate (Q170).</summary>
        public const string HomeSettings = "cl-home-settings";

        /// <summary>The owner's LEVELS plate at the home bar's left (Q179), which opens their level list.</summary>
        public const string HomeLevels = "cl-home-levels";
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

        /// <summary>The home strip's window (Q181), which shows its rows and clips the cells sliding in and out.</summary>
        public const string LevelWindow = "cl-level-window";

        /// <summary>The track in the home strip's window, which holds the cells and moves as the strip slides.</summary>
        public const string LevelTrack = "cl-level-track";

        /// <summary>The lock in a locked cell's stars' place (Q181).</summary>
        public const string CellLock = "cl-cell-lock";
        public const string PlayButton = "cl-play-button";

        /// <summary>
        /// PLAY's face on a phone or a tall window (Q180): its words, the triangle and PLAY in a row, over the line that names
        /// the next level.
        /// </summary>
        public const string PlayStack = "cl-play-stack";
        public const string PlayWords = "cl-play-words";
        public const string PlayLine = "cl-play-line";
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

        /// <summary>
        /// The CAMPAIGN ticket's body (Q180): two entries, each its small words over its value, the next level's number at
        /// the left, and at the right the stars, a star beside their count.
        /// </summary>
        public const string TicketColumns = "cl-ticket-columns";
        public const string TicketEntry = "cl-ticket-entry";
        public const string TicketStars = "cl-ticket-stars";
        public const string TicketKicker = "cl-ticket-kicker";
        public const string TicketValue = "cl-ticket-value";
        public const string TicketCount = "cl-ticket-count";
        public const string TicketTotal = "cl-ticket-total";
        public const string CodeCells = "cl-code-cells";
        public const string CodeCell = "cl-code-cell";
        public const string CodeField = "cl-code-field";
        public const string CodeError = "cl-code-error";

        public const string ListBar = "cl-list-bar";
        public const string ListBarWraps = "cl-list-bar-wraps";

        /// <summary>The owner's way back from the level list to the home (Q179), before the list's title.</summary>
        public const string ListHome = "cl-list-home";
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

        /// <summary>
        /// The size a screen's paper tickets are printed in (Q199), one class for each <see cref="TicketForm"/>, on the
        /// screen; and beside it, on a square or a wide window, the class the two share.
        /// </summary>
        public const string PaperPhone = "cl-paper-phone";
        public const string PaperSplit = "cl-paper-split";
        public const string PaperTall = "cl-paper-tall";
        public const string PaperSquare = "cl-paper-square";
        public const string PaperWide = "cl-paper-wide";
        public const string PaperLarge = "cl-paper-large";

        /// <summary>The bar over a paper ticket: Back and the page's name.</summary>
        public const string PaperBar = "cl-paper-bar";

        /// <summary>The paper's print: a small caption, a figure, and a sentence in lines, or its heavier kind.</summary>
        public const string PaperCaption = "cl-paper-caption";
        public const string PaperFigure = "cl-paper-figure";
        public const string PaperSay = "cl-paper-say";
        public const string PaperBold = "cl-paper-bold";

        /// <summary>What lies on the paper: a lot under one big tarp, the tag with a win's gold, a punched hole, and a stack of coins.</summary>
        public const string CoveredLot = "cl-covered-lot";
        public const string GoldTag = "cl-gold-tag";
        public const string GoldTagWord = "cl-gold-tag-word";
        public const string Hole = "cl-hole";
        public const string Coins = "cl-coins";

        /// <summary>The rubber stamp: its word, and under it a second line or the win's stars; in the dull ink for a day not solved.</summary>
        public const string Stamp = "cl-stamp";
        public const string StampQuiet = "cl-stamp-quiet";
        public const string StampWord = "cl-stamp-word";
        public const string StampUnder = "cl-stamp-under";
        public const string StampStars = "cl-stamp-stars";

        /// <summary>Par's flag on the paper: its pole, and the word on its pennant.</summary>
        public const string PaperFlag = "cl-paper-flag";
        public const string PaperFlagWord = "cl-paper-flag-word";

        /// <summary>The tag that marks the player's own tarp among everyone's tries.</summary>
        public const string YouTag = "cl-you-tag";
        public const string YouTagWord = "cl-you-tag-word";

        /// <summary>
        /// The Daily Lot's page, and what its paper is set for: after the first try, the lot solved on a later one, the day
        /// not solved, and the player's very first Daily Lot.
        /// </summary>
        public const string Daily = "cl-daily";
        public const string DailyAfter = "cl-daily-after";
        public const string DailyLater = "cl-daily-later";
        public const string DailyUnsolved = "cl-daily-unsolved";
        public const string DailyFirst = "cl-daily-first";

        /// <summary>
        /// The day's ticket: its paper in two halves, the date over the words, and everyone's tries over the days; and over
        /// the paper the covered lot, or the stamp.
        /// </summary>
        public const string DailyTicket = "cl-daily-ticket";
        public const string DailyPaper = "cl-daily-paper";
        public const string DailyFront = "cl-daily-front";
        public const string DailyRest = "cl-daily-rest";
        public const string DailyLot = "cl-daily-lot";
        public const string DailyMark = "cl-daily-mark";

        public const string DailyDate = "cl-daily-date";
        public const string DailyWeekday = "cl-daily-weekday";
        public const string DailyNumber = "cl-daily-number";
        public const string DailyMonth = "cl-daily-month";

        /// <summary>The stub under the date: before the try what the Daily Lot is, or that a try is open; after it what came of it.</summary>
        public const string DailyWords = "cl-daily-words";
        public const string DailyText = "cl-daily-text";
        public const string DailyLines = "cl-daily-lines";
        public const string DailyOpen = "cl-daily-open";
        public const string DailyCry = "cl-daily-cry";
        public const string DailyResult = "cl-daily-result";
        public const string DailyPairs = "cl-daily-pairs";
        public const string DailyPair = "cl-daily-pair";
        public const string DailyAside = "cl-daily-aside";
        public const string DailyCounts = "cl-daily-counts";
        public const string DailyPar = "cl-daily-par";
        public const string DailyBays = "cl-daily-bays";

        /// <summary>The stub of everyone's first tries: how many of them solved it, and the chart, or the line in its place.</summary>
        public const string DailyMiddle = "cl-daily-middle";
        public const string DailyPercent = "cl-daily-percent";
        public const string DailyPercentFigure = "cl-daily-percent-figure";
        public const string DailyFiguresLine = "cl-daily-figures-line";

        /// <summary>The chart: a bar's count, YOU over the player's own, its body and what it counts under it.</summary>
        public const string Tries = "cl-tries";
        public const string TriesBar = "cl-tries-bar";
        public const string TriesUnsolved = "cl-tries-unsolved";
        public const string TriesYours = "cl-tries-yours";
        public const string TriesYou = "cl-tries-you";
        public const string TriesCount = "cl-tries-count";
        public const string TriesBody = "cl-tries-body";
        public const string TriesLabel = "cl-tries-label";

        /// <summary>The stub of the last seven days, the totals and the next reward.</summary>
        public const string DailyDays = "cl-daily-days";
        public const string DailyWeek = "cl-daily-week";
        public const string DailyDay = "cl-daily-day";
        public const string DailyToday = "cl-daily-today";
        public const string DailyPoints = "cl-daily-points";
        public const string DailyTotals = "cl-daily-totals";
        public const string DailyTotal = "cl-daily-total";
        public const string DailyTotalMain = "cl-daily-total-main";
        public const string DailyTotalWords = "cl-daily-total-words";
        public const string DailyReward = "cl-daily-reward";

        /// <summary>The page's plates, the league's place beside them on square and wide windows, and the plate that waits for the server.</summary>
        public const string DailyPlates = "cl-daily-plates";
        public const string DailyLeague = "cl-daily-league";
        public const string DailyAsking = "cl-daily-asking";

        /// <summary>A plate of one word, as high as PLAY; the lower one stands under a ticket that has said how the day went.</summary>
        public const string WordPlate = "cl-word-plate";
        public const string WordPlateLow = "cl-word-plate-low";

        /// <summary>
        /// The slip: a question or a message on a paper ticket of its own over the dimmed screen, its plates over its foot;
        /// raised over the fold of an inner screen held sideways.
        /// </summary>
        public const string Slip = "cl-slip";
        public const string SlipRaised = "cl-slip-raised";
        public const string SlipCard = "cl-slip-card";
        public const string SlipSheet = "cl-slip-sheet";
        public const string SlipPart = "cl-slip-part";
        public const string SlipHeading = "cl-slip-heading";
        public const string SlipSentence = "cl-slip-sentence";
        public const string SlipTwo = "cl-slip-two";
        public const string SlipLine = "cl-slip-line";

        /// <summary>
        /// The slip's plates: the main one, the others, a plate after another, one that stands alone, and the quiet way out
        /// with its line; and the plates of the slip that asks before a try is left, whose words are longer.
        /// </summary>
        public const string SlipPlates = "cl-slip-plates";
        public const string SlipLeaving = "cl-slip-leaving";
        public const string SlipNext = "cl-slip-next";
        public const string SlipOther = "cl-slip-other";
        public const string SlipAlone = "cl-slip-alone";
        public const string SlipQuiet = "cl-slip-quiet";
        public const string SlipQuietWord = "cl-slip-quiet-word";
        public const string SlipQuietLine = "cl-slip-quiet-line";

        /// <summary>
        /// The home with the ticket to the Daily Lot's page, the ticket, its look once the day's first try has ended, its paper
        /// and two stubs, what is printed on them, and the badge of a page the player has not been on yet.
        /// </summary>
        public const string HomeWithTicket = "cl-home-with-ticket";
        public const string HomeTicket = "cl-home-ticket";
        public const string HomeTicketPlayed = "cl-home-ticket-played";
        public const string HomeTicketPaper = "cl-home-ticket-paper";
        public const string HomeTicketFront = "cl-home-ticket-front";
        public const string HomeTicketRest = "cl-home-ticket-rest";
        public const string HomeTicketName = "cl-home-ticket-name";
        public const string HomeTicketState = "cl-home-ticket-state";
        public const string HomeTicketWord = "cl-home-ticket-word";
        public const string HomeTicketDay = "cl-home-ticket-day";
        public const string HomeTicketBadge = "cl-home-ticket-badge";

        /// <summary>The home on an inner screen held sideways, whose fold runs across the middle.</summary>
        public const string FoldAcross = "cl-fold-across";

        /// <summary>The plates' tones, each a class, one at a time on a plate.</summary>
        public static ReadOnlyArray<string> Tones { get; } = ReadOnlyArray.Of(ToneDark, ToneAccent, ToneOn, ToneRaised, TonePanel);

        /// <summary>The layouts' classes, one at a time on the screens' root.</summary>
        public static ReadOnlyArray<string> Layouts { get; } = ReadOnlyArray.Of(LayoutColumn, LayoutSquare, LayoutWide);

        /// <summary>The paper tickets' sizes' classes, one at a time on a screen drawn as tickets.</summary>
        public static ReadOnlyArray<string> Papers { get; } = ReadOnlyArray.Of(PaperPhone, PaperSplit, PaperTall, PaperSquare, PaperWide);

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

        /// <summary>The class of a layout of the home and play screens, which the screens' root carries while it holds.</summary>
        public static string Of(ScreenLayout layout) => layout switch
        {
            ScreenLayout.Column => LayoutColumn,
            ScreenLayout.Square => LayoutSquare,
            ScreenLayout.Wide => LayoutWide,
            _ => throw new ArgumentOutOfRangeException(nameof(layout), "There is no class for this layout."),
        };

        /// <summary>The class of the size the paper tickets are printed in, which a screen drawn as tickets carries.</summary>
        public static string Of(TicketForm form) => form switch
        {
            TicketForm.Phone => PaperPhone,
            TicketForm.Split => PaperSplit,
            TicketForm.Tall => PaperTall,
            TicketForm.Square => PaperSquare,
            TicketForm.Wide => PaperWide,
            _ => throw new ArgumentOutOfRangeException(nameof(form), "There is no class for this form of the tickets."),
        };
    }
}
