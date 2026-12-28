using System;
using System.Globalization;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Online;
using PuzzleCore;

namespace CoveredLot.Core.Pictures
{
    /// <summary>
    /// The USS class names of what the screens show in the user's design (Covered Lot v2, docs/design-v2): the screens and
    /// their columns, the plates and their tones, the icons, swatches, stars and separators, the play screen's top bar,
    /// HUD, ledger, lot and bays bands, tags, boosters, toasts, cards and mark sheet, the stage's pieces, tiles, ghosts,
    /// tags and blocker ring, the home screen, the rules, the code ticket, the owner's list, the problem screen, the
    /// development line and the debug overlay above it, and one class for each swatch; and of the paper design's screens
    /// (docs/design-q198): the Daily Lot's page, the league's pages and the choice of a sign, and the duels' page. Every
    /// colour, font, size and spacing lives in CoveredLot.uss; these names are all the Client and the USS share.
    /// </summary>
    public static class StyleNames
    {
        /// <summary>The root of the screens, which carries the design's colours as custom properties.</summary>
        public const string Screen = "cl-screen";

        /// <summary>On the screens' root while the game speaks another language than English, whose words the screens are drawn for.</summary>
        public const string Translated = "cl-translated";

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

        /// <summary>A plate that is held down while the server is asked, and one that takes no press for now.</summary>
        public const string PlateAsking = "cl-plate-asking";
        public const string PlateDull = "cl-plate-dull";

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
        public const string TagColour = "cl-tag-colour";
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

        /// <summary>The fail card that holds what can still win (Q234).</summary>
        public const string RescueCard = "cl-rescue-card";

        /// <summary>That card on an open window: its choices in one row under larger words.</summary>
        public const string RescueAcross = "cl-rescue-across";

        /// <summary>That card on a split screen or a tall window, where a rewind's price and its worth stand on one line.</summary>
        public const string RescueAbreast = "cl-rescue-abreast";
        public const string RescueSplit = "cl-rescue-split";
        public const string RescueSideways = "cl-rescue-sideways";
        public const string RescueHead = "cl-rescue-head";
        public const string RescueWords = "cl-rescue-words";
        public const string RescueTitle = "cl-rescue-title";
        public const string RescueWhy = "cl-rescue-why";
        public const string RescueRow = "cl-rescue-row";

        /// <summary>What stands beside another in a row: a choice, or a rewind's length.</summary>
        public const string RescueNext = "cl-rescue-next";
        public const string RescuePastTheFold = "cl-rescue-past-the-fold";
        public const string RescueChoice = "cl-rescue-choice";
        public const string RescueAgain = "cl-rescue-again";
        public const string RescueBay = "cl-rescue-bay";
        public const string RescueRewind = "cl-rescue-rewind";
        public const string RescueAd = "cl-rescue-ad";

        /// <summary>A rescue that the player's gold does not reach.</summary>
        public const string RescueDull = "cl-rescue-dull";
        public const string RescueArt = "cl-rescue-art";
        public const string RescueCost = "cl-rescue-cost";
        public const string RescueWorth = "cl-rescue-worth";

        /// <summary>The flat ground of a rewind, under its lengths' plates.</summary>
        public const string RescueBed = "cl-rescue-bed";
        public const string RescueMovesBack = "cl-rescue-moves-back";
        public const string RescueLengths = "cl-rescue-lengths";
        public const string RescueLength = "cl-rescue-length";
        public const string RescuePrice = "cl-rescue-price";

        /// <summary>A word on a drawing, which sets its size and its place, and those on the card's own.</summary>
        public const string DrawnWord = "cl-drawn-word";
        public const string RescuePlus = "cl-rescue-plus";
        public const string RescueBayWord = "cl-rescue-bay-word";
        public const string RescueBackWord = "cl-rescue-back-word";
        public const string RescueBoardWord = "cl-rescue-board-word";

        /// <summary>The player's gold and the way out, over, beside or under the choices.</summary>
        public const string RescueEnd = "cl-rescue-end";
        public const string RescueEndAbove = "cl-rescue-end-above";
        public const string RescueEndBeside = "cl-rescue-end-beside";
        public const string RescueEndUnder = "cl-rescue-end-under";
        public const string RescueWayOut = "cl-rescue-way-out";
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

        /// <summary>A level's number of three figures, and of four or more, on its cell.</summary>
        public const string CellNumberOfThree = "cl-cell-number-of-three";
        public const string CellNumberOfFour = "cl-cell-number-of-four";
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

        /// <summary>
        /// The plate in the settings' bar that leads to the player's stats, and the row of a setting with two plates, which a
        /// fold may run between.
        /// </summary>
        public const string SettingsStats = "cl-settings-stats";
        public const string SettingPair = "cl-setting-pair";

        /// <summary>
        /// The settings' foot (Q234): what opens something, the settings of one plate each, one of them, the plates that open the
        /// privacy policy, have the online data deleted and open the credits; and the last line, its words, and the player's code
        /// with what it is. Then a foot with the languages, and the plate that opens them.
        /// </summary>
        public const string SettingsFoot = "cl-settings-foot";
        public const string SettingsSingles = "cl-settings-singles";
        public const string SettingsSingle = "cl-settings-single";
        public const string SettingsDouble = "cl-settings-double";
        public const string SettingsOptions = "cl-settings-options";
        public const string SettingsPolicy = "cl-settings-policy";
        public const string SettingsDelete = "cl-settings-delete";
        public const string SettingsCredits = "cl-settings-credits";
        public const string SettingsLast = "cl-settings-last";
        public const string SettingsLastWords = "cl-settings-last-words";
        public const string SettingsAccount = "cl-settings-account";
        public const string SettingsCode = "cl-settings-code";
        public const string SettingsWithLanguages = "cl-settings-with-languages";
        public const string SettingsOpening = "cl-settings-opening";

        /// <summary>The page of the languages (Q234): their list, the place of one in it, its plate, and its name.</summary>
        public const string Languages = "cl-languages";
        public const string LanguageList = "cl-language-list";
        public const string LanguageCell = "cl-language-cell";
        public const string LanguagePlate = "cl-language-plate";
        public const string LanguageName = "cl-language-name";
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

        /// <summary>A page that shows one of the navigator's screens, its bar lying over what scrolls away under it, and the room under the bar.</summary>
        public const string ScreenPage = "cl-screen-page";
        public const string ScreenBody = "cl-screen-body";

        /// <summary>The bar over a paper ticket: Back and the page's name.</summary>
        public const string PaperBar = "cl-paper-bar";

        /// <summary>The paper's print: a small caption, a figure, and a sentence in lines, or its heavier kind.</summary>
        public const string PaperCaption = "cl-paper-caption";
        public const string PaperFigure = "cl-paper-figure";
        public const string PaperSay = "cl-paper-say";
        public const string PaperBold = "cl-paper-bold";

        /// <summary>The place of a line that is fitted to the room it has.</summary>
        public const string PaperRoom = "cl-paper-room";

        /// <summary>What is shown larger than it is laid out, as a ticket is where a window has more room than a phone.</summary>
        public const string Enlarged = "cl-enlarged";

        /// <summary>The part of a page that scrolls under the page's bar: its place, the window that cuts it off, the scroll and what scrolls.</summary>
        public const string PageScroll = "cl-page-scroll";
        public const string PageScrollWindow = "cl-page-scroll-window";
        public const string PageScrollView = "cl-page-scroll-view";
        public const string PageScrollPage = "cl-page-scroll-page";

        /// <summary>What lies on the paper: a lot under one big tarp, the cream tag that hangs on it with a win's gold, a punched hole, and a stack of coins.</summary>
        public const string CoveredLot = "cl-covered-lot";
        public const string CreamTag = "cl-cream-tag";
        public const string CreamTagWord = "cl-cream-tag-word";
        public const string GoldTag = "cl-gold-tag";
        public const string Hole = "cl-hole";
        public const string Coins = "cl-coins";

        /// <summary>A lot that is not printed yet, a place still free on the ground, and a small plate of ink over a tear line with its word.</summary>
        public const string BlankLot = "cl-blank-lot";
        public const string DashedPlace = "cl-dashed-place";
        public const string InkPlate = "cl-ink-plate";
        public const string InkPlateWord = "cl-ink-plate-word";

        /// <summary>The rubber stamp: its word, under it the win's stars, and under them a second line; in the dull ink for a day not solved.</summary>
        public const string Stamp = "cl-stamp";
        public const string StampQuiet = "cl-stamp-quiet";
        public const string StampLong = "cl-stamp-long";
        public const string StampWord = "cl-stamp-word";
        public const string StampUnder = "cl-stamp-under";
        public const string StampStars = "cl-stamp-stars";

        /// <summary>A small stamp with a ready-made line, and with one of a single word; and the free place for the player's own, with its words.</summary>
        public const string LineStamp = "cl-line-stamp";
        public const string LineSingle = "cl-line-single";
        public const string LinePlace = "cl-line-place";
        public const string LinePlaceWord = "cl-line-place-word";

        /// <summary>A rubber stamp to press: the block that goes down, its words, and one with a single word.</summary>
        public const string Rubber = "cl-rubber";
        public const string RubberBlock = "cl-rubber-block";
        public const string RubberWord = "cl-rubber-word";
        public const string RubberSingle = "cl-rubber-single";

        /// <summary>Par's flag on the paper: its pole, one that flies back from it, and the word on its pennant.</summary>
        public const string PaperFlag = "cl-paper-flag";
        public const string PaperFlagBack = "cl-paper-flag-back";
        public const string PaperFlagWord = "cl-paper-flag-word";

        /// <summary>The tag that marks the player's own tarp among everyone's tries.</summary>
        public const string YouTag = "cl-you-tag";
        public const string YouTagWord = "cl-you-tag-word";

        /// <summary>
        /// The Daily Lot's page, and what its paper is set for: after the first try, the lot solved on a later one, the day
        /// not solved, the player's very first Daily Lot, and a player with their streak off.
        /// </summary>
        public const string Daily = "cl-daily";
        public const string DailyAfter = "cl-daily-after";
        public const string DailyLater = "cl-daily-later";
        public const string DailyUnsolved = "cl-daily-unsolved";
        public const string DailyFirst = "cl-daily-first";
        public const string DailyStreakOff = "cl-daily-streak-off";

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
        public const string DailyTotalsRow = "cl-daily-totals-row";
        public const string DailyTotal = "cl-daily-total";
        public const string DailyTotalMain = "cl-daily-total-main";
        public const string DailyTotalWords = "cl-daily-total-words";

        /// <summary>The two totals of a player with their streak off, in their place, and smaller once one has three figures.</summary>
        public const string DailySumsPlace = "cl-daily-sums-place";
        public const string DailySums = "cl-daily-sums";
        public const string DailySumsLong = "cl-daily-sums-long";
        public const string DailySum = "cl-daily-sum";
        public const string DailySumMain = "cl-daily-sum-main";
        public const string DailySumFigure = "cl-daily-sum-figure";
        public const string DailyReward = "cl-daily-reward";

        /// <summary>The page's plates, and the place of the league's, which is empty for a player who is not in it.</summary>
        public const string DailyPlates = "cl-daily-plates";
        public const string DailyLeague = "cl-daily-league";
        public const string DailyLeagueNone = "cl-daily-league-none";

        /// <summary>
        /// The place of the page's own plates: the one that plays the lot, and on a day the first try solved SHARE before
        /// it, which leaves it a smaller word.
        /// </summary>
        public const string DailyOwn = "cl-daily-own";
        public const string DailyShare = "cl-daily-share";
        public const string DailyAgain = "cl-daily-again";

        /// <summary>
        /// The picture SHARE sends of such a day: the game's name over the day's ticket, its paper and two stubs, what is
        /// printed on them, and the stamp's place.
        /// </summary>
        public const string SharedDay = "cl-shared-day";
        public const string SharedTitle = "cl-shared-title";
        public const string SharedTicket = "cl-shared-ticket";
        public const string SharedPaper = "cl-shared-paper";
        public const string SharedDate = "cl-shared-date";
        public const string SharedName = "cl-shared-name";
        public const string SharedNumber = "cl-shared-number";
        public const string SharedMonth = "cl-shared-month";
        public const string SharedResult = "cl-shared-result";
        public const string SharedPair = "cl-shared-pair";
        public const string SharedMark = "cl-shared-mark";

        /// <summary>
        /// A plate of one word, as high as PLAY; the lower one stands under a ticket that has said how the day went, the
        /// second, lower still, under the first, and the slim one, the lowest, over a page's red plate or beside it.
        /// </summary>
        public const string WordPlate = "cl-word-plate";
        public const string WordPlateLow = "cl-word-plate-low";
        public const string WordPlateSecond = "cl-word-plate-second";
        public const string WordPlateSlim = "cl-word-plate-slim";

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
        public const string SlipSmaller = "cl-slip-smaller";
        public const string SlipLine = "cl-slip-line";
        public const string SlipLineNext = "cl-slip-line-next";
        public const string SlipLineOn = "cl-slip-line-on";

        /// <summary>
        /// The slip's plates: the main one, the others, a plate after another, one that stands alone, and the quiet way out
        /// with its line; and those with longer words, on the slip that asks before a try is left and before a friend's code.
        /// </summary>
        public const string SlipPlates = "cl-slip-plates";
        public const string SlipLeaving = "cl-slip-leaving";
        public const string SlipCode = "cl-slip-code";
        public const string SlipNext = "cl-slip-next";
        public const string SlipOther = "cl-slip-other";
        public const string SlipIcon = "cl-slip-icon";
        public const string SlipAlone = "cl-slip-alone";
        public const string SlipQuiet = "cl-slip-quiet";
        public const string SlipQuietWord = "cl-slip-quiet-word";
        public const string SlipQuietLine = "cl-slip-quiet-line";

        /// <summary>The slip that offers the ready-made lines after a duel, the wider one with three in a row, and the rubber stamps on it.</summary>
        public const string LinesSlip = "cl-lines-slip";
        public const string LinesAbreast = "cl-lines-abreast";
        public const string LinesStamps = "cl-lines-stamps";

        /// <summary>
        /// The home with tickets over its levels, to the Daily Lot's page and the duels', and the tickets' place; a ticket, the
        /// second of two, and one that has the room of the two.
        /// </summary>
        public const string HomeWithTicket = "cl-home-with-ticket";
        public const string HomeTickets = "cl-home-tickets";
        public const string HomeTicket = "cl-home-ticket";
        public const string HomeTicketNext = "cl-home-ticket-next";
        public const string HomeTicketAlone = "cl-home-ticket-alone";

        /// <summary>A ticket that says what a duel is, one with the day's lot over it, and one that asks nothing of the player.</summary>
        public const string HomeTicketRuled = "cl-home-ticket-ruled";
        public const string HomeTicketCovered = "cl-home-ticket-covered";
        public const string HomeTicketCalm = "cl-home-ticket-calm";

        /// <summary>
        /// A ticket's paper and two stubs, and what is printed on them: the name; how the player stands, and its words; the day's
        /// number; a figure, its number, its captions, and of how many it is; what a duel is; and the badge of a page the player
        /// has not been on yet.
        /// </summary>
        public const string HomeTicketPaper = "cl-home-ticket-paper";
        public const string HomeTicketFront = "cl-home-ticket-front";
        public const string HomeTicketRest = "cl-home-ticket-rest";
        public const string HomeTicketName = "cl-home-ticket-name";
        public const string HomeTicketState = "cl-home-ticket-state";
        public const string HomeTicketWord = "cl-home-ticket-word";
        public const string HomeTicketDay = "cl-home-ticket-day";
        public const string HomeTicketFigure = "cl-home-ticket-figure";
        public const string HomeTicketNumber = "cl-home-ticket-number";
        public const string HomeTicketCaptions = "cl-home-ticket-captions";
        public const string HomeTicketOf = "cl-home-ticket-of";
        public const string HomeTicketRule = "cl-home-ticket-rule";
        public const string HomeTicketBadge = "cl-home-ticket-badge";

        /// <summary>A page printed on paper: the dark ground, and its column as wide as the window.</summary>
        public const string PaperPage = "cl-paper-page";

        /// <summary>The sprocket holes down a continuous sheet's two edges.</summary>
        public const string Sprockets = "cl-sprockets";
        public const string SprocketsLeft = "cl-sprockets-left";
        public const string SprocketsRight = "cl-sprockets-right";

        /// <summary>An index tab that stands up from a sheet's head, the one whose page shows, and its word.</summary>
        public const string PaperTab = "cl-paper-tab";
        public const string PaperTabOn = "cl-paper-tab-on";
        public const string PaperTabWord = "cl-paper-tab-word";

        /// <summary>A league band's tag as it stands in a line of print, and its word.</summary>
        public const string PlaceTag = "cl-place-tag";
        public const string PlaceTagWord = "cl-place-tag-word";

        /// <summary>
        /// A league band's tag as the object it is, hanging on its rope: its print, the copies under it that make a place's print
        /// raised, and a line in the tag's middle.
        /// </summary>
        public const string HangingTag = "cl-hanging-tag";
        public const string HangingPrint = "cl-hanging-print";
        public const string HangingRaised = "cl-hanging-raised";
        public const string HangingMiddle = "cl-hanging-middle";

        /// <summary>What a band's tag is cut from: the 1ST's red plate, the 2ND's and 3RD's dark one, tarp canvas, card and concrete.</summary>
        public const string TagFirst = "cl-tag-first";
        public const string TagPlaced = "cl-tag-placed";
        public const string TagTen = "cl-tag-ten";
        public const string TagTwenty = "cl-tag-twenty";
        public const string TagRest = "cl-tag-rest";

        /// <summary>The league's page, while it shows a month, and while it waits for the player's first Daily Lot of the period.</summary>
        public const string League = "cl-league";
        public const string LeagueMonth = "cl-league-month";
        public const string LeagueToStart = "cl-league-to-start";

        /// <summary>The page's panes: the player's own ticket where the window has room for it, and the one with the tabs and the sheet.</summary>
        public const string LeaguePanes = "cl-league-panes";
        public const string LeaguePane = "cl-league-pane";
        public const string LeagueTabs = "cl-league-tabs";

        /// <summary>The player's days of a week, each a column, and of a month, as a small calendar.</summary>
        public const string LeagueWeek = "cl-league-week";
        public const string LeagueDay = "cl-league-day";
        public const string LeagueDayPoints = "cl-league-day-points";
        public const string LeagueCalendar = "cl-league-calendar";
        public const string LeagueCalendarNames = "cl-league-calendar-names";
        public const string LeagueCalendarWeek = "cl-league-calendar-week";
        public const string LeagueCalendarDay = "cl-league-calendar-day";

        /// <summary>
        /// What a period's print says: its name and its day, how many days count, how points come, which is large where it has
        /// the room, and the tags to win with when one shows.
        /// </summary>
        public const string LeagueHeadLine = "cl-league-head-line";
        public const string LeaguePeriod = "cl-league-period";
        public const string LeagueBest = "cl-league-best";
        public const string LeagueHow = "cl-league-how";
        public const string LeagueHowLarge = "cl-league-how-large";
        public const string LeagueRule = "cl-league-rule";
        public const string LeagueRulePoints = "cl-league-rule-points";
        public const string LeagueTags = "cl-league-tags";
        public const string LeagueTagRow = "cl-league-tag-row";
        public const string LeagueTagsShow = "cl-league-tags-show";

        /// <summary>
        /// A place in large print, that of two figures or more, its number, and beside it its ending over the group's size; and
        /// the player's points.
        /// </summary>
        public const string LeaguePlace = "cl-league-place";
        public const string LeaguePlaceLong = "cl-league-place-long";
        public const string LeaguePlaceNumber = "cl-league-place-number";
        public const string LeaguePlaceAside = "cl-league-place-aside";
        public const string LeaguePlaceEnd = "cl-league-place-end";
        public const string LeaguePlaceOf = "cl-league-place-of";
        public const string LeaguePoints = "cl-league-points";
        public const string LeaguePointsFigure = "cl-league-points-figure";

        /// <summary>A sign's place in a line.</summary>
        public const string LeagueSign = "cl-league-sign";

        /// <summary>The player's own row, a red plate: what it says in one line beside their own ticket, and else in two.</summary>
        public const string LeagueYou = "cl-league-you";
        public const string LeagueYouRow = "cl-league-you-row";
        public const string LeagueYouPrint = "cl-league-you-print";
        public const string LeagueYouLine = "cl-league-you-line";
        public const string LeagueYouWord = "cl-league-you-word";
        public const string LeagueYouStand = "cl-league-you-stand";
        public const string LeagueYouLong = "cl-league-you-long";
        public const string LeagueYouPlace = "cl-league-you-place";
        public const string LeagueYouOf = "cl-league-you-of";
        public const string LeagueYouPoints = "cl-league-you-points";
        public const string LeagueYouFigure = "cl-league-you-figure";
        public const string LeagueYouCaption = "cl-league-you-caption";

        /// <summary>The table: the scroll with its sheets, a sheet, and the second one a wide window tears off.</summary>
        public const string LeagueTable = "cl-league-table";
        public const string LeagueScroll = "cl-league-scroll";
        public const string LeagueSheets = "cl-league-sheets";
        public const string LeagueSheet = "cl-league-sheet";
        public const string LeagueSheetRest = "cl-league-sheet-rest";
        public const string LeaguePaper = "cl-league-paper";

        /// <summary>
        /// The sheet's parts: its head with the period's days, its foot with the tags to win, and the pages between them, the one
        /// the player's plate lies over and the one it lies on, and beside their own ticket the first, the last, and the two the
        /// sheet is torn between.
        /// </summary>
        public const string LeagueHead = "cl-league-head";
        public const string LeagueFoot = "cl-league-foot";
        public const string LeaguePage = "cl-league-page";
        public const string LeaguePageOver = "cl-league-page-over";
        public const string LeaguePageUnder = "cl-league-page-under";
        public const string LeaguePageFirst = "cl-league-page-first";
        public const string LeaguePageLast = "cl-league-page-last";
        public const string LeaguePageTorn = "cl-league-page-torn";
        public const string LeaguePageAfterTear = "cl-league-page-after-tear";

        /// <summary>The tag that hangs where a band ends, and where the last one ends.</summary>
        public const string LeagueHung = "cl-league-hung";
        public const string LeagueHungLast = "cl-league-hung-last";

        /// <summary>A row of the table, every second one tinted.</summary>
        public const string LeagueRow = "cl-league-row";
        public const string LeagueRowTinted = "cl-league-row-tinted";
        public const string LeagueRowPlace = "cl-league-row-place";
        public const string LeagueRowPlaceLong = "cl-league-row-place-long";
        public const string LeagueRowName = "cl-league-row-name";
        public const string LeagueRowPoints = "cl-league-row-points";

        /// <summary>The place at the window's foot where the player's plate waits for its row, and the strip of blank sheet under it.</summary>
        public const string LeagueWaiting = "cl-league-waiting";
        public const string LeagueStrip = "cl-league-strip";

        /// <summary>
        /// The player's own ticket beside the table: its first part, with their place, the others, and the one with how points
        /// come before they have a place.
        /// </summary>
        public const string LeagueOwn = "cl-league-own";
        public const string LeagueOwnFirst = "cl-league-own-first";
        public const string LeagueOwnPart = "cl-league-own-part";
        public const string LeagueOwnRules = "cl-league-own-rules";

        /// <summary>
        /// The sheet with no table on it: what waits for the player's first Daily Lot, the blank one that waits for the server,
        /// the sheet with the covered lot on it, its open part, the large words and the group they join.
        /// </summary>
        public const string LeagueStart = "cl-league-start";
        public const string LeagueStartBlank = "cl-league-start-blank";
        public const string LeagueStartTicket = "cl-league-start-ticket";
        public const string LeagueStartPart = "cl-league-start-part";
        public const string LeagueStartWords = "cl-league-start-words";
        public const string LeagueStartWord = "cl-league-start-word";
        public const string LeagueStartGroup = "cl-league-start-group";

        /// <summary>The choice of the player's sign over the page: its two panes, the badge with their name, and the plates.</summary>
        public const string Signs = "cl-signs";
        public const string SignsPanes = "cl-signs-panes";
        public const string SignsBadge = "cl-signs-badge";
        public const string SignsPart = "cl-signs-part";
        public const string SignsHeading = "cl-signs-heading";
        public const string SignsWho = "cl-signs-who";
        public const string SignsOwn = "cl-signs-own";
        public const string SignsNamed = "cl-signs-named";
        public const string SignsName = "cl-signs-name";
        public const string SignsLine = "cl-signs-line";
        public const string SignsSeen = "cl-signs-seen";
        public const string SignsPicks = "cl-signs-picks";
        public const string SignsRow = "cl-signs-row";
        public const string SignsPick = "cl-signs-pick";
        public const string SignsNone = "cl-signs-none";

        /// <summary>
        /// What a closed period came to: the page, its ticket with the hole the tag hangs from, the ticket's paper, the words on
        /// its front, which a month's has no days under, the stub at its head, and the page's foot.
        /// </summary>
        public const string LeagueClosed = "cl-league-closed";
        public const string ClosedPage = "cl-closed-page";
        public const string ClosedTicket = "cl-closed-ticket";
        public const string ClosedPaper = "cl-closed-paper";
        public const string ClosedFront = "cl-closed-front";
        public const string ClosedCameTo = "cl-closed-came-to";
        public const string ClosedAlone = "cl-closed-alone";
        public const string ClosedHeading = "cl-closed-heading";
        public const string ClosedGot = "cl-closed-got";
        public const string ClosedDays = "cl-closed-days";
        public const string ClosedStub = "cl-closed-stub";
        public const string ClosedHole = "cl-closed-hole";
        public const string ClosedEnds = "cl-closed-ends";
        public const string ClosedUntil = "cl-closed-until";
        public const string ClosedSentence = "cl-closed-sentence";

        /// <summary>How the league works, told once: the ticket with its words and the rooms the tags hang in, and the two answers.</summary>
        public const string LeagueIntro = "cl-league-intro";
        public const string IntroPaper = "cl-intro-paper";
        public const string IntroFront = "cl-intro-front";
        public const string IntroWhat = "cl-intro-what";
        public const string IntroTitle = "cl-intro-title";
        public const string IntroLine = "cl-intro-line";
        public const string IntroWeek = "cl-intro-week";
        public const string IntroRewards = "cl-intro-rewards";
        public const string IntroSentence = "cl-intro-sentence";
        public const string IntroStub = "cl-intro-stub";
        public const string IntroRoom = "cl-intro-room";
        public const string IntroMiddle = "cl-intro-middle";
        public const string IntroPlates = "cl-intro-plates";
        public const string IntroOut = "cl-intro-out";
        public const string IntroFoot = "cl-intro-foot";

        /// <summary>The plate on the Daily Lot's page that opens the league.</summary>
        public const string LeaguePlate = "cl-league-plate";
        public const string LeaguePlateStanding = "cl-league-plate-standing";
        public const string LeaguePlateTitle = "cl-league-plate-title";
        public const string LeaguePlatePlace = "cl-league-plate-place";
        public const string LeaguePlateNumber = "cl-league-plate-number";
        public const string LeaguePlateOf = "cl-league-plate-of";
        public const string LeaguePlateName = "cl-league-plate-name";
        public const string LeaguePlateGained = "cl-league-plate-gained";
        public const string LeaguePlatePoints = "cl-league-plate-points";
        public const string LeaguePlateBadge = "cl-league-plate-badge";

        /// <summary>
        /// The duels' page, and what its paper is set for: a try that is not in, a rating that has not settled, and no duel
        /// over yet. On it what the player does, and under or beside that the duels that are over.
        /// </summary>
        public const string Duels = "cl-duels";
        public const string DuelsOpen = "cl-duels-open";
        public const string DuelsUnsettled = "cl-duels-unsettled";
        public const string DuelsNone = "cl-duels-none";
        public const string DuelsAct = "cl-duels-act";
        public const string DuelsResults = "cl-duels-results";

        /// <summary>The small red heading of a duel's stub, and the line over a list: its name, and its count at the other end.</summary>
        public const string DuelHeading = "cl-duel-heading";
        public const string DuelListHead = "cl-duel-list-head";
        public const string DuelListName = "cl-duel-list-name";

        /// <summary>The ticket with the player's rating: its paper, and the stubs of the rating and of the counts.</summary>
        public const string DuelRate = "cl-duel-rate";
        public const string DuelRateTicket = "cl-duel-rate-ticket";
        public const string DuelRatePaper = "cl-duel-rate-paper";
        public const string DuelRating = "cl-duel-rating";
        public const string DuelRatingFigure = "cl-duel-rating-figure";
        public const string DuelRatingSettles = "cl-duel-rating-settles";
        public const string DuelCounts = "cl-duel-counts";
        public const string DuelCount = "cl-duel-count";
        public const string DuelCountFigure = "cl-duel-count-figure";

        /// <summary>The stub of a try that is not in, on top of the rating: its headline in two parts and its sentence; and the open try's lot on its corner.</summary>
        public const string DuelTry = "cl-duel-try";
        public const string DuelTryUnsent = "cl-duel-try-unsent";
        public const string DuelTryStart = "cl-duel-try-start";
        public const string DuelTryEnd = "cl-duel-try-end";
        public const string DuelTrySentence = "cl-duel-try-sentence";
        public const string OpenTryLot = "cl-open-try-lot";

        /// <summary>The plate that starts a duel, its word over what a duel is; and the three small ones under it.</summary>
        public const string DuelStart = "cl-duel-start";
        public const string DuelStartWord = "cl-duel-start-word";
        public const string DuelStartUnder = "cl-duel-start-under";
        public const string DuelWays = "cl-duel-ways";
        public const string DuelWay = "cl-duel-way";
        public const string DuelWayWords = "cl-duel-way-words";

        /// <summary>
        /// The three places for results that wait, and those of them that stand beside a ticket with its code on it, which is
        /// as wide as that needs: the player's half of a duel, and a friend's whole ticket with its two stubs.
        /// </summary>
        public const string DuelWaiting = "cl-duel-waiting";
        public const string DuelPlaces = "cl-duel-places";
        public const string DuelPlacesCoded = "cl-duel-places-coded";
        public const string DuelHalf = "cl-duel-half";
        public const string DuelFriend = "cl-duel-friend";
        public const string DuelFriendTry = "cl-duel-friend-try";
        public const string DuelFriendCode = "cl-duel-friend-code";

        /// <summary>What a waiting try came to: its bays beside their word, or two words under each other.</summary>
        public const string DuelBays = "cl-duel-bays";
        public const string DuelBaysFigure = "cl-duel-bays-figure";
        public const string DuelWords = "cl-duel-words";

        /// <summary>A duel that is over, as a row of the list: won, lost, or without a result; its small ticket with the two halves.</summary>
        public const string DuelRows = "cl-duel-rows";
        public const string DuelRow = "cl-duel-row";
        public const string DuelRowWon = "cl-duel-row-won";
        public const string DuelRowLost = "cl-duel-row-lost";
        public const string DuelRowVoid = "cl-duel-row-void";
        public const string DuelRowFiller = "cl-duel-row-filler";
        public const string DuelRowPaper = "cl-duel-row-paper";
        public const string DuelRowMine = "cl-duel-row-mine";
        public const string DuelRowTheirs = "cl-duel-row-theirs";
        public const string DuelRowOutcome = "cl-duel-row-outcome";
        public const string DuelRowWord = "cl-duel-row-word";
        public const string DuelRowChange = "cl-duel-row-change";
        public const string DuelRowBays = "cl-duel-row-bays";
        public const string DuelRowUnsolved = "cl-duel-row-unsolved";
        public const string DuelRowName = "cl-duel-row-name";
        public const string DuelRowNameLine = "cl-duel-row-name-line";
        public const string DuelRowTo = "cl-duel-row-to";
        public const string DuelRowBadge = "cl-duel-row-badge";
        public const string DuelRowSentence = "cl-duel-row-sentence";

        /// <summary>In place of the list before the first: one ticket that is not printed yet, its head over its two halves.</summary>
        public const string DuelBlank = "cl-duel-blank";
        public const string DuelBlankHead = "cl-duel-blank-head";
        public const string DuelBlankSay = "cl-duel-blank-say";
        public const string DuelBlankHalves = "cl-duel-blank-halves";
        public const string DuelBlankHalf = "cl-duel-blank-half";
        public const string DuelBlankTo = "cl-duel-blank-to";

        /// <summary>A friend's code: its eight wells in two groups, the well the next letter falls into, and the wells of a code that opens no duel.</summary>
        public const string Wells = "cl-wells";
        public const string WellsGroup = "cl-wells-group";
        public const string WellsDull = "cl-wells-dull";
        public const string Well = "cl-well";
        public const string WellNext = "cl-well-next";
        public const string WellLetter = "cl-well-letter";

        /// <summary>
        /// The two pages of a friend duel's ticket, before the player's own try and with the code to send: the part to send
        /// over, or beside, the stub the player keeps, and the plates under the ticket.
        /// </summary>
        public const string FriendDuel = "cl-friend-duel";
        public const string CodeToSend = "cl-code-to-send";
        public const string FriendTicket = "cl-friend-ticket";
        public const string FriendSend = "cl-friend-send";
        public const string FriendHeading = "cl-friend-heading";
        public const string FriendSays = "cl-friend-says";
        public const string FriendSay = "cl-friend-say";
        public const string FriendSmall = "cl-friend-small";
        public const string FriendKeep = "cl-friend-keep";
        public const string FriendPlates = "cl-friend-plates";

        /// <summary>The tarp over the wells of a code to come, and the three words painted on it.</summary>
        public const string FriendCovered = "cl-friend-covered";
        public const string FriendTarp = "cl-friend-tarp";
        public const string FriendTarpWords = "cl-friend-tarp-words";
        public const string FriendTarpTop = "cl-friend-tarp-top";
        public const string FriendTarpMiddle = "cl-friend-tarp-middle";
        public const string FriendTarpFoot = "cl-friend-tarp-foot";

        /// <summary>On the stub: the rule before the player's try, and that the rating stays; or the try itself, its bays or two words, and what comes of it.</summary>
        public const string FriendRule = "cl-friend-rule";
        public const string FriendStays = "cl-friend-stays";
        public const string FriendTry = "cl-friend-try";
        public const string FriendTryBays = "cl-friend-try-bays";
        public const string FriendTryFigure = "cl-friend-try-figure";
        public const string FriendTryWord = "cl-friend-try-word";
        public const string FriendTryWords = "cl-friend-try-words";
        public const string FriendNotes = "cl-friend-notes";

        /// <summary>
        /// The page where a friend's code is typed: its ticket with what to type and the wells, the stamp across the wells,
        /// and where the keys stand beside the ticket, the pane that holds it and PLAY.
        /// </summary>
        public const string TypingCode = "cl-typing";
        public const string TypingTicket = "cl-typing-ticket";
        public const string TypingSay = "cl-typing-say";
        public const string TypingSentence = "cl-typing-sentence";
        public const string TypingWells = "cl-typing-wells";
        public const string TypingBox = "cl-typing-box";
        public const string TypingMark = "cl-typing-mark";
        public const string TypingLeft = "cl-typing-left";

        /// <summary>The game's own keys: their rows, the row over a fold that runs across the window, and what is printed on a key.</summary>
        public const string Keys = "cl-keys";
        public const string KeysRow = "cl-keys-row";
        public const string KeysRowOverTheFold = "cl-keys-over-the-fold";
        public const string Key = "cl-key";
        public const string KeyLetter = "cl-key-letter";
        public const string KeyWord = "cl-key-word";

        /// <summary>A duel's own page, and in its bar's corner the way never to meet the opponent again.</summary>
        public const string DuelEnded = "cl-ended";
        public const string BlockCorner = "cl-block-corner";
        public const string BlockWord = "cl-block-word";

        /// <summary>Its ticket: won, or lost, and the player's half alone on it, beside a place that is still free or was torn out.</summary>
        public const string EndedTicket = "cl-ended-ticket";
        public const string EndedWon = "cl-ended-won";
        public const string EndedLost = "cl-ended-lost";
        public const string EndedAlone = "cl-ended-alone";
        public const string EndedTorn = "cl-ended-torn";
        public const string EndedPaper = "cl-ended-paper";

        /// <summary>The halves, with who played each and their bays, or the two words of a try without any; the par between them, and the stamp.</summary>
        public const string EndedHalves = "cl-ended-halves";
        public const string EndedHalf = "cl-ended-half";
        public const string EndedMine = "cl-ended-mine";
        public const string EndedTheirs = "cl-ended-theirs";
        public const string EndedWho = "cl-ended-who";
        public const string EndedName = "cl-ended-name";
        public const string EndedBays = "cl-ended-bays";
        public const string EndedWords = "cl-ended-words";
        public const string EndedWordsLong = "cl-ended-words-long";
        public const string EndedPar = "cl-ended-par";
        public const string EndedMark = "cl-ended-mark";

        /// <summary>The ticket with room for a line at the foot of each half, and the two places: the player's and their opponent's.</summary>
        public const string EndedLined = "cl-ended-lined";
        public const string EndedMyLine = "cl-ended-my-line";
        public const string EndedTheirLine = "cl-ended-their-line";

        /// <summary>The place of a half that is not there: who is to come, what the duel waits for or why nobody came, and what follows.</summary>
        public const string EndedFree = "cl-ended-free";
        public const string EndedAwaited = "cl-ended-awaited";
        public const string EndedSay = "cl-ended-say";
        public const string EndedThen = "cl-ended-then";

        /// <summary>The ticket's foot: the rating before the duel, after it and the change; that a friend's duel changes none; or how far the player's try is.</summary>
        public const string EndedFoot = "cl-ended-foot";
        public const string EndedRating = "cl-ended-rating";
        public const string EndedBefore = "cl-ended-before";
        public const string EndedAfter = "cl-ended-after";
        public const string EndedChange = "cl-ended-change";
        public const string EndedKept = "cl-ended-kept";
        public const string EndedHeadline = "cl-ended-headline";

        /// <summary>
        /// The plates under the ticket: those that watch the tries, over how long these stay, or the one to the duels' page while
        /// the duel waits; and the red one, or its place while there is none.
        /// </summary>
        public const string EndedPlates = "cl-ended-plates";
        public const string EndedPlatesWaiting = "cl-ended-plates-waiting";
        public const string EndedWatch = "cl-ended-watch";
        public const string EndedWatchAlone = "cl-ended-watch-alone";
        public const string EndedWatchPlates = "cl-ended-watch-plates";
        public const string EndedStay = "cl-ended-stay";
        public const string EndedDuels = "cl-ended-duels";
        public const string EndedNoMain = "cl-ended-no-main";

        /// <summary>The rating board's page, and when the player is among its top; what of it scrolls, and its parts side by side.</summary>
        public const string RatingBoard = "cl-board";
        public const string BoardInTheTop = "cl-board-in-the-top";
        public const string BoardList = "cl-board-list";
        public const string BoardPanes = "cl-board-panes";

        /// <summary>
        /// A piece of its printed list, on a sheet: the one with the player's part, a wide window's with the top in columns, one
        /// that runs down to the page's foot, and one that is still blank.
        /// </summary>
        public const string BoardSheet = "cl-board-sheet";
        public const string BoardNear = "cl-board-near";
        public const string BoardBest = "cl-board-best";
        public const string BoardSheetFilling = "cl-board-sheet-filling";
        public const string BoardSheetBlank = "cl-board-sheet-blank";
        public const string BoardPaper = "cl-board-paper";
        public const string BoardColumns = "cl-board-columns";

        /// <summary>A part of the sheet: the first, one after a tear, those over and under the player's plate, the last, and one that is torn at its foot.</summary>
        public const string BoardPart = "cl-board-part";
        public const string BoardPartFirst = "cl-board-part-first";
        public const string BoardPartAfterTear = "cl-board-part-after-tear";
        public const string BoardPartOver = "cl-board-part-over";
        public const string BoardPartUnder = "cl-board-part-under";
        public const string BoardPartLast = "cl-board-part-last";
        public const string BoardPartTorn = "cl-board-part-torn";

        /// <summary>What is printed on it: a heading, who has a place, a word on the blank sheet, and the rows, every second one tinted.</summary>
        public const string BoardHeading = "cl-board-heading";
        public const string BoardNoPlace = "cl-board-no-place";
        public const string BoardWord = "cl-board-word";
        public const string BoardRow = "cl-board-row";
        public const string BoardRowTinted = "cl-board-row-tinted";
        public const string BoardPlace = "cl-board-place";
        public const string BoardPlaceLong = "cl-board-place-long";
        public const string BoardName = "cl-board-name";
        public const string BoardRating = "cl-board-rating";

        /// <summary>The player's plate across the list, its print, with their place in the top or without one, and the plate's place at the window's foot, on a strip.</summary>
        public const string BoardYou = "cl-board-you";
        public const string BoardYouPrint = "cl-board-you-print";
        public const string BoardYouPlaced = "cl-board-you-placed";
        public const string BoardYouLine = "cl-board-you-line";
        public const string BoardYouPlace = "cl-board-you-place";
        public const string BoardYouWord = "cl-board-you-word";
        public const string BoardYouRating = "cl-board-you-rating";
        public const string BoardWaiting = "cl-board-waiting";
        public const string BoardStrip = "cl-board-strip";
        public const string BoardStripHoles = "cl-board-strip-holes";

        /// <summary>The board of a player who is not on it, and when nobody is: the list's paper with an empty lot, and the one with the player's own rating.</summary>
        public const string BoardVacant = "cl-board-vacant";
        public const string BoardNobody = "cl-board-nobody";
        public const string BoardVacantTop = "cl-board-vacant-top";
        public const string BoardStub = "cl-board-stub";
        public const string BoardNoOne = "cl-board-no-one";
        public const string EmptyLot = "cl-empty-lot";
        public const string BoardMine = "cl-board-mine";
        public const string BoardMineRating = "cl-board-mine-rating";
        public const string BoardMineWhy = "cl-board-mine-why";
        public const string BoardMineSay = "cl-board-mine-say";

        /// <summary>A duel's replay (Q199): the page, the room of its lot and bays, a wide window's column beside them, and its foot, with the sheet and the plates.</summary>
        public const string Replay = "cl-replay";
        public const string ReplayTable = "cl-replay-table";
        public const string ReplaySide = "cl-replay-side";
        public const string ReplayFoot = "cl-replay-foot";

        /// <summary>The plate that says whose try it is: the name's place, the name, each line of it, the last with the player's sign, and what the try came to beside the lot's par.</summary>
        public const string ReplayTitle = "cl-replay-title";
        public const string ReplayNamePlace = "cl-replay-name-place";
        public const string ReplayName = "cl-replay-name";
        public const string ReplayNameLine = "cl-replay-name-line";
        public const string ReplayNameEnd = "cl-replay-name-end";
        public const string ReplaySign = "cl-replay-sign";
        public const string ReplayResult = "cl-replay-result";
        public const string ReplayTry = "cl-replay-try";
        public const string ReplayPar = "cl-replay-par";

        /// <summary>The sheet of its moves: the paper, a row, one after another, a piece's place, a piece that is still in the lot, a sentence in place of the rows, and a word on the blank sheet.</summary>
        public const string ReplayMoves = "cl-replay-moves";
        public const string ReplayPaper = "cl-replay-paper";
        public const string ReplayRow = "cl-replay-row";
        public const string ReplayRowNext = "cl-replay-row-next";
        public const string ReplayMove = "cl-replay-move";
        public const string ReplayMoveToCome = "cl-replay-move-to-come";
        public const string ReplaySay = "cl-replay-say";
        public const string ReplayWord = "cl-replay-word";

        /// <summary>The plates that play it: their row, a plate, the red one, and the word on the last.</summary>
        public const string ReplayPlates = "cl-replay-plates";
        public const string ReplayPlate = "cl-replay-plate";
        public const string ReplayGo = "cl-replay-go";
        public const string ReplayFast = "cl-replay-fast";

        /// <summary>Words painted with a stencil on a tarp or on the ground (Q199): a line, its letters, the bridges over them, and a line under another.</summary>
        public const string PaintedWord = "cl-painted-word";
        public const string PaintedLetters = "cl-painted-letters";
        public const string PaintedBridges = "cl-painted-bridges";
        public const string PaintedNext = "cl-painted-next";

        /// <summary>The shop's page (Q199, version B), and the same while nothing on it is sold for money; and what takes its presses while it waits for the store.</summary>
        public const string Shop = "cl-shop";
        public const string ShopWithoutMoney = "cl-shop-without-money";
        public const string ShopCurtain = "cl-shop-curtain";

        /// <summary>Home's plate with the player's gold, which leads to the shop; its figure, its badge, and the badge while the tickets' own are the home's news.</summary>
        public const string HomeGold = "cl-home-gold";
        public const string HomeGoldFigure = "cl-home-gold-figure";
        public const string HomeGoldBadge = "cl-home-gold-badge";
        public const string HomeGoldBadgeQuiet = "cl-home-gold-badge-quiet";

        /// <summary>The home of a player whose lives count (Q102), and those beside the gold: the heart, and how many they hold.</summary>
        public const string HomeWithLives = "cl-home-with-lives";
        public const string Lives = "cl-lives";
        public const string LivesHeart = "cl-lives-heart";
        public const string LivesHeld = "cl-lives-held";

        /// <summary>
        /// The card over the home while a level waits for a life (Q104, Q229), a slip of its own: its print, the red line, the
        /// giant figure, whether that is one digit, and its unit, the longest one smaller.
        /// </summary>
        public const string LivesCard = "cl-lives-card";
        public const string LivesPart = "cl-lives-part";
        public const string LivesHeading = "cl-lives-heading";
        public const string LivesAmount = "cl-lives-amount";
        public const string LivesOne = "cl-lives-one";
        public const string LivesFigure = "cl-lives-figure";
        public const string LivesUnit = "cl-lives-unit";
        public const string LivesUnitLong = "cl-lives-unit-long";

        /// <summary>What the card says under the strip of lives: a sentence, the one after it, and one that stands alone.</summary>
        public const string LivesTell = "cl-lives-tell";
        public const string LivesSay = "cl-lives-say";
        public const string LivesSayNext = "cl-lives-say-next";
        public const string LivesSayAlone = "cl-lives-say-alone";

        /// <summary>The strip of lives across the card's paper; the two ways on that share a row; and the plate that plays an ad, whose words are long.</summary>
        public const string LivesStrip = "cl-lives-strip";
        public const string LivesWays = "cl-lives-ways";
        public const string LivesWatch = "cl-lives-watch";

        /// <summary>
        /// The card that teaches Insight (Q105, Q229), a slip of its own; its plates side by side, on every window but a phone's;
        /// INSIGHT, lit over the dim; the card's print; its red line, with an eye; and the piece half out from under its tarp.
        /// </summary>
        public const string InsightCard = "cl-insight-card";
        public const string InsightAbreast = "cl-insight-abreast";
        public const string InsightLit = "cl-insight-lit";
        public const string InsightPart = "cl-insight-part";
        public const string InsightHeading = "cl-insight-heading";
        public const string HalfCovered = "cl-half-covered";

        /// <summary>
        /// The card for a new kind of tag (Q234), a slip of its own; the place of the row of the list that stays lit; its print;
        /// the window cut in it with the tag, and what the tag means, whose second sentence is lighter; its small lot, and the
        /// number on the tag there.
        /// </summary>
        public const string NewTag = "cl-new-tag";
        public const string NewTagRow = "cl-new-tag-row";
        public const string NewTagPart = "cl-new-tag-part";
        public const string ClueWindow = "cl-clue-window";
        public const string NewTagMeaning = "cl-new-tag-meaning";
        public const string NewTagSecond = "cl-new-tag-second";
        public const string NewTagLot = "cl-new-tag-lot";
        public const string NewTagNumber = "cl-new-tag-number";

        /// <summary>
        /// The slip about the player's online data, over the settings (Q115, Q234): its place, the card on it, and what the card
        /// says, that it asks, that the data is gone, or that it is still there; its plates, two of them beside each other, and
        /// the one that says that the server is being asked.
        /// </summary>
        public const string DataSlip = "cl-data-slip";
        public const string DataCard = "cl-data-card";
        public const string DataAsks = "cl-data-asks";
        public const string DataGone = "cl-data-gone";
        public const string DataStillThere = "cl-data-still-there";
        public const string DataPlates = "cl-data-plates";
        public const string DataAbreast = "cl-data-abreast";
        public const string DataMoment = "cl-data-moment";

        /// <summary>
        /// That slip's ticket: the stub torn off it, its paper, its head with the sentence and the lines, of which a next one stands
        /// apart or runs on; its two stubs, one, the one of what stays, the things on it and what it says; a duel's two results
        /// and the word between them; the days; and a level's plate, its number and its stars, and the gold.
        /// </summary>
        public const string DataTicket = "cl-data-ticket";
        public const string DataAway = "cl-data-away";
        public const string DataPaper = "cl-data-paper";
        public const string DataHead = "cl-data-head";
        public const string DataSentence = "cl-data-sentence";
        public const string DataLine = "cl-data-line";
        public const string DataLineNext = "cl-data-line-next";
        public const string DataLineOn = "cl-data-line-on";
        public const string DataStubs = "cl-data-stubs";
        public const string DataStub = "cl-data-stub";
        public const string DataStays = "cl-data-stays";
        public const string DataThings = "cl-data-things";
        public const string DataSay = "cl-data-say";
        public const string DataDuel = "cl-data-duel";
        public const string DataBays = "cl-data-bays";
        public const string DataTo = "cl-data-to";
        public const string DataDays = "cl-data-days";
        public const string DataLevel = "cl-data-level";
        public const string DataLevelNumber = "cl-data-level-number";
        public const string DataStars = "cl-data-stars";
        public const string DataGold = "cl-data-gold";

        /// <summary>
        /// The credits' page (Q234): its ticket and the ticket's paper; the paper's words, which are the name's stub and the
        /// thanks' one; the game's name as large as the window has it, that name, its first word, the lot's room, and the maker;
        /// whose something is, the type's place, the lines that say so, and the engine; and the stub under the lot, and the lot.
        /// </summary>
        public const string Credits = "cl-credits";
        public const string CreditsTicket = "cl-credits-ticket";
        public const string CreditsPaper = "cl-credits-paper";
        public const string CreditsWords = "cl-credits-words";
        public const string CreditsName = "cl-credits-name";
        public const string CreditsLogoSize = "cl-credits-logo-size";
        public const string CreditsLogo = "cl-credits-logo";
        public const string CreditsCovered = "cl-credits-covered";
        public const string CreditsRoom = "cl-credits-room";
        public const string CreditsMaker = "cl-credits-maker";
        public const string CreditsThanks = "cl-credits-thanks";
        public const string CreditsOne = "cl-credits-one";
        public const string CreditsType = "cl-credits-type";
        public const string CreditsLines = "cl-credits-lines";
        public const string CreditsEngine = "cl-credits-engine";
        public const string CreditsShow = "cl-credits-show";
        public const string CreditsLot = "cl-credits-lot";

        /// <summary>
        /// The ticket with what a win gave (Q229), and the win card that has one; the ticket of a win that gave gold alone; its
        /// paper; a stub, the gold's, the place its coins stand on, the eye that stands for a charge, and how much of it over its name.
        /// </summary>
        public const string Earned = "cl-earned";
        public const string WinEarned = "cl-win-earned";
        public const string EarnedAlone = "cl-earned-alone";
        public const string EarnedPaper = "cl-earned-paper";
        public const string EarnedStub = "cl-earned-stub";
        public const string EarnedGold = "cl-earned-gold";
        public const string EarnedCoins = "cl-earned-coins";
        public const string InsightMark = "cl-insight-mark";
        public const string EarnedWhat = "cl-earned-what";
        public const string EarnedCount = "cl-earned-count";
        public const string EarnedWord = "cl-earned-word";

        /// <summary>
        /// The page of the player's stats (Q101, Q229): the ticket, the cord it hangs by, its paper, the two stubs that share the
        /// left of an open one, the three stubs, and a stub's red heading.
        /// </summary>
        public const string Stats = "cl-stats";
        public const string StatsTicket = "cl-stats-ticket";
        public const string StatsCord = "cl-stats-cord";
        public const string StatsPaper = "cl-stats-paper";
        public const string StatsLeft = "cl-stats-left";
        public const string StatsCampaign = "cl-stats-campaign";
        public const string StatsBays = "cl-stats-bays";
        public const string StatsDaily = "cl-stats-daily";
        public const string StatsHead = "cl-stats-head";

        /// <summary>The levels passed, in giant print and in words, and what they came to under them.</summary>
        public const string StatsGiant = "cl-stats-giant";
        public const string StatsPassed = "cl-stats-passed";
        public const string StatsGot = "cl-stats-got";

        /// <summary>The stars' place, their print, its figure and its star; and the covered levels won without Insight, with their figure.</summary>
        public const string StatsStars = "cl-stats-stars";
        public const string StatsStarsPrint = "cl-stats-stars-print";
        public const string StatsStarsFigure = "cl-stats-stars-figure";
        public const string StatsStar = "cl-stats-star";
        public const string StatsCovered = "cl-stats-covered";
        public const string StatsCoveredFigure = "cl-stats-covered-figure";

        /// <summary>
        /// The place of the days solved, the two others' and each one's place in it; a figure with its words, the figure, and
        /// the words of any.
        /// </summary>
        public const string StatsSolved = "cl-stats-solved";
        public const string StatsOthers = "cl-stats-others";
        public const string StatsOther = "cl-stats-other";
        public const string StatsPair = "cl-stats-pair";
        public const string StatsFigure = "cl-stats-figure";
        public const string StatsWords = "cl-stats-words";

        /// <summary>What stands in the Daily Lot's stub before the first day solved: a sentence, and the day's lot under its tarp.</summary>
        public const string StatsSentence = "cl-stats-sentence";
        public const string StatsLot = "cl-stats-lot";

        /// <summary>The bays the wins stand in, a bay's count, and its word.</summary>
        public const string StatsRail = "cl-stats-rail";
        public const string StatsCount = "cl-stats-count";
        public const string StatsBayWord = "cl-stats-bay-word";

        /// <summary>The player's gold at the end of the bar.</summary>
        public const string Purse = "cl-purse";
        public const string PurseGold = "cl-purse-gold";

        /// <summary>The ground the wares stand on, what fills it in one column or in two halves, what stands under or beside the starter pack there, and a small lot on a skin's ground.</summary>
        public const string Yard = "cl-yard";
        public const string InHalves = "cl-in-halves";
        public const string Wares = "cl-wares";
        public const string SmallLot = "cl-small-lot";

        /// <summary>The starter pack: the words on its tarp, its mark while it is new, and the plate with its price.</summary>
        public const string StarterPack = "cl-starter-pack";
        public const string PackWords = "cl-pack-words";
        public const string PackName = "cl-pack-name";
        public const string PackHolds = "cl-pack-holds";
        public const string PackOnce = "cl-pack-once";
        public const string PackBadge = "cl-pack-badge";
        public const string PackPrice = "cl-pack-price";
        public const string PackPriceWord = "cl-pack-price-word";

        /// <summary>The packs of gold, and the same in the starter pack's place; a row of them, one of them, the first of two that share a row, one that has a row to itself, and its print; and a price on its tag.</summary>
        public const string GoldPacks = "cl-gold-packs";
        public const string GoldPacksLarge = "cl-gold-packs-large";
        public const string GoldPackRow = "cl-gold-pack-row";
        public const string GoldPack = "cl-gold-pack";
        public const string GoldPackFirstOfTwo = "cl-gold-pack-first-of-two";
        public const string GoldPackLone = "cl-gold-pack-lone";
        public const string GoldPackPrint = "cl-gold-pack-print";
        public const string GoldPackAmount = "cl-gold-pack-amount";
        public const string PriceTag = "cl-price-tag";

        /// <summary>The empty place of what costs money: its lowest rows, one of them, a line said there, and the plate that asks the store again.</summary>
        public const string EmptyGoods = "cl-empty-goods";
        public const string EmptyGoodsRows = "cl-empty-goods-rows";
        public const string EmptyGoodsRow = "cl-empty-goods-row";
        public const string EmptyGoodsLine = "cl-empty-goods-line";
        public const string EmptyGoodsPlate = "cl-empty-goods-plate";

        /// <summary>The skins, in one of three sizes: their rows, a row, a skin, its print, and the plate that puts it in use.</summary>
        public const string Skins = "cl-skins";
        public const string SkinsBesideThePack = "cl-skins-beside-pack";
        public const string SkinsBesideTheGold = "cl-skins-beside-gold";
        public const string SkinsLargest = "cl-skins-largest";
        public const string SkinRows = "cl-skin-rows";
        public const string SkinRow = "cl-skin-row";
        public const string ShopSkin = "cl-shop-skin";
        public const string SkinPrint = "cl-skin-print";
        public const string SkinName = "cl-skin-name";
        public const string SkinTerm = "cl-skin-term";
        public const string SkinInMoney = "cl-skin-in-money";
        public const string SkinInUse = "cl-skin-in-use";
        public const string SkinUse = "cl-skin-use";
        public const string SkinUseWord = "cl-skin-use-word";

        /// <summary>The rule that a skin changes nothing but the look: under the skins, in the one place their last row leaves, or in the two.</summary>
        public const string SkinsRule = "cl-skins-rule";
        public const string SkinsRuleInAPlace = "cl-skins-rule-place";
        public const string SkinsRuleInTheRest = "cl-skins-rule-rest";

        /// <summary>The shelf of the Daily Lot's grounds under the wares, and a row of it, one of two on an inner screen held upright.</summary>
        public const string Grounds = "cl-grounds";
        public const string GroundsRow = "cl-grounds-row";

        /// <summary>What stands under the shop's ground: the plate that sells Remove Ads with its words, the flat tile in a plate's place, and the words that restore the purchases.</summary>
        public const string ShopFoot = "cl-shop-foot";
        public const string AdsPlate = "cl-ads-plate";
        public const string AdsWords = "cl-ads-words";
        public const string AdsName = "cl-ads-name";
        public const string AdsBrings = "cl-ads-brings";
        public const string FlatTile = "cl-flat-tile";
        public const string FlatTileWords = "cl-flat-tile-words";
        public const string Restore = "cl-restore";

        /// <summary>The page of one skin: its lot, its words with its painted name, its price and what that is worth, the coins the player has for it and how many they are, and under the ground the plate that gets it.</summary>
        public const string SkinPage = "cl-skin-page";
        public const string SkinLot = "cl-skin-lot";
        public const string SkinTells = "cl-skin-tells";
        public const string SkinPainted = "cl-skin-painted";
        public const string SkinCost = "cl-skin-cost";
        public const string SkinPrice = "cl-skin-price";
        public const string SkinWorth = "cl-skin-worth";
        public const string SavedCoins = "cl-saved-coins";
        public const string SkinHave = "cl-skin-have";
        public const string SkinFoot = "cl-skin-foot";
        public const string GetPlate = "cl-get-plate";
        public const string GetPlateDull = "cl-get-plate-dull";

        /// <summary>The page of one of the Daily Lot's grounds: its words where a strip runs round the yard, the days that give it in a line as wide as its place, and that line's letters.</summary>
        public const string GroundPage = "cl-ground-page";
        public const string GroundInStrip = "cl-ground-in-strip";
        public const string GroundReach = "cl-ground-reach";
        public const string WideLineLetters = "cl-wide-line-letters";

        /// <summary>The stub on it: the same for a week, once the ground is the player's, and with the stamp alone; its days, their holes, what it says under them, how many days the player has, and the stamp in its place.</summary>
        public const string GroundStub = "cl-ground-stub";
        public const string GroundWeek = "cl-ground-week";
        public const string GroundEarned = "cl-ground-earned";
        public const string GroundStampedAlone = "cl-ground-stamped-alone";
        public const string GroundDays = "cl-ground-days";
        public const string GroundHoles = "cl-ground-holes";
        public const string GroundTells = "cl-ground-tells";
        public const string GroundHave = "cl-ground-have";
        public const string GroundHaveWords = "cl-ground-have-words";
        public const string GroundStampPlace = "cl-ground-stamp-place";
        public const string GroundStamp = "cl-ground-stamp";

        /// <summary>
        /// The card of a ground that the Daily Lot has given: its page, and all that is printed for it, which has the class of the
        /// ground too.
        /// </summary>
        public const string PrizePage = "cl-prize-page";
        public const string PrizeSheet = "cl-prize-sheet";
        public const string PrizeCobble = "cl-prize-cobble";
        public const string PrizeTimber = "cl-prize-timber";
        public const string PrizeMarble = "cl-prize-marble";
        public const string PrizeBrass = "cl-prize-brass";

        /// <summary>
        /// Its ticket and the ticket's paper: the half with the print and the one the board hangs before; on the first, what was
        /// done, the figure with its words beside it or under it, and the holes of the days.
        /// </summary>
        public const string PrizeTicket = "cl-prize-ticket";
        public const string PrizePaper = "cl-prize-paper";
        public const string PrizeHalf = "cl-prize-half";
        public const string PrizeGround = "cl-prize-ground";
        public const string PrizeDone = "cl-prize-done";
        public const string PrizeHead = "cl-prize-head";
        public const string PrizeTally = "cl-prize-tally";
        public const string PrizeTallyUnder = "cl-prize-tally-under";
        public const string PrizeFigure = "cl-prize-figure";
        public const string PrizeWords = "cl-prize-words";
        public const string PrizeWord = "cl-prize-word";
        public const string PrizeDays = "cl-prize-days";
        public const string PrizeHoles = "cl-prize-holes";

        /// <summary>The point the board hangs from, the board with its ropes, a layer over all of it, and what stands at the card's foot.</summary>
        public const string PrizeHook = "cl-prize-hook";
        public const string PrizeHanging = "cl-prize-hanging";
        public const string PrizeLayer = "cl-prize-layer";
        public const string PrizeEnds = "cl-prize-ends";
        public const string PrizeTheirs = "cl-prize-theirs";

        /// <summary>A screen on an inner screen held sideways, whose fold runs across the middle.</summary>
        public const string FoldAcross = "cl-fold-across";

        /// <summary>The settings on an inner screen held upright, whose fold runs down the middle.</summary>
        public const string FoldDown = "cl-fold-down";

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

        /// <summary>The class of what a league band's tag is cut from, which gives the tag its colours.</summary>
        public static string Of(LeagueBand band) => band switch
        {
            LeagueBand.First => TagFirst,
            LeagueBand.Second or LeagueBand.Third => TagPlaced,
            LeagueBand.FourthToTenth => TagTen,
            LeagueBand.EleventhToTwentieth => TagTwenty,
            LeagueBand.TwentyFirstOn => TagRest,
            _ => throw new ArgumentOutOfRangeException(nameof(band), "There is no class for this band."),
        };
    }
}
