using System;
using System.Collections.Generic;
using CoveredLot.Client.Chrome;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Client.Stage;
using CoveredLot.Core;
using CoveredLot.Core.Catalogue;
using CoveredLot.Core.Daily;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Duels;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Navigation;
using CoveredLot.Core.Pictures;
using CoveredLot.Core.Session;
using CoveredLot.Core.Shop;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;
using LotSize = PuzzleCore.Jam.LotSize;

namespace CoveredLot.Client
{
    /// <summary>
    /// The home screen in the user's design (Covered Lot v2: the prototype's home), a tester's and the owner's (Q179), laid
    /// out as Q173's design C in its early form (Q180), before the gold and the shop existed:
    /// Settings and Rules on the bar, as plates with their icons (Q170: the tag and Test data are on the settings screen),
    /// and for the owner alone the LEVELS plate at the bar's left, which opens their level list; "COVERED" beside the red
    /// LOT plate, itself a red piece with its disc, which nudges forward every few seconds; the attract lot, which plays the
    /// form's Level 1 along its par order again and again; "LEVELS" with the next level's line over a strip of level cells,
    /// the next level's the cream one, which slides under a finger (<see cref="LevelStripView"/>, Q181); and PLAY, which
    /// pulses and opens the next level. On
    /// phones and tall windows the home stays design A's column (Q174): the attract lot as large as the window leaves it up
    /// to its design size, and PLAY at the window's foot, the next level's line under its word. On square and wide windows
    /// design C's menu stands beside the attract lot: the title, the CAMPAIGN ticket (the next level and the stars won)
    /// over PLAY, and the strip's rows at its foot; on a wide window the bar tops the menu. Once every level is played the
    /// note that the test is over stands in PLAY's place, and in the ticket's. Testers play in order, so on their home only
    /// the next level's cell opens a level, as PLAY does; on the owner's a passed level's cell opens that level too. Once the
    /// owner has the Daily Lot and the duels, their tickets (<see cref="HomeTickets"/>, Q199) lie over the levels in every
    /// layout, and the levels' cells are lower, two rows of them on a square window; on a wide one the menu then takes all the
    /// width the attract lot leaves. At the bar's left the owner's gold stands on the plate that leads to the shop (Q107).
    /// </summary>
    public sealed class HomeView : VisualElement, IStageEvents
    {
        /// <summary>The attract lot's bays' height, as the prototype's home gives them.</summary>
        private const int AttractBays = 84;

        /// <summary>
        /// The room between the bar and the attract lot that design C's kit fits the lot with on a square window; the lot and
        /// its bays then stand in the middle of the height under the bar (Q180).
        /// </summary>
        private const int SquareBarGap = 12;

        /// <summary>The title's scale in design C's menu on a square window, where it fills the menu's 250 units.</summary>
        private const float SquareTitleScale = 0.8f;

        /// <summary>The title's scale in design C's menu on a wide window.</summary>
        private const float WideTitleScale = 1.2f;

        /// <summary>
        /// The menu's width on a wide window, for which design C's kit fits the attract lot beside it, and the gap between the
        /// two. With the tickets the menu is wider and the lot as large (Q199).
        /// </summary>
        private const int WideMenu = 385;
        private const int WideMenuGap = 22;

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

        /// <summary>Design C's page (Q180): the menu beside the attract lot.</summary>
        private readonly VisualElement _page = Classed.Element(StyleNames.HomePage, PickingMode.Ignore);

        /// <summary>Design C's menu: on a wide window the bar, then the upper part and the levels at its foot.</summary>
        private readonly VisualElement _menu = Classed.Element(StyleNames.HomeMenu, PickingMode.Ignore);

        /// <summary>The menu's upper part: the title's box, the CAMPAIGN ticket with PLAY, and the note in their place.</summary>
        private readonly VisualElement _upper = Classed.Element(StyleNames.HomeUpper, PickingMode.Ignore);

        /// <summary>The box of the menu's title, as high as the title is scaled (<see cref="FitTitle"/>).</summary>
        private readonly VisualElement _titleBox = Classed.Element(StyleNames.TitleBox, PickingMode.Ignore);

        /// <summary>The CAMPAIGN ticket with PLAY under it, which the note replaces once every level is played.</summary>
        private readonly VisualElement _campaign = Classed.Element(StyleNames.Campaign, PickingMode.Ignore);
        private readonly VisualElement _levels = Classed.Element(StyleNames.Levels, PickingMode.Ignore);
        private readonly VisualElement _levelsHead = Classed.Element(StyleNames.LevelsHead, PickingMode.Ignore);

        /// <summary>The strip of level cells under the levels' head, which slides under a finger (Q181).</summary>
        private readonly LevelStripView _strip;
        private readonly VisualElement _lotPlate;
        private readonly VisualElement _attract = Classed.Element(StyleNames.Attract, PickingMode.Ignore);
        private readonly LotScene _scene;
        private readonly Label _levelsLine = Classed.Label(StyleNames.LevelsHead, PickingMode.Ignore);

        /// <summary>PLAY in design A's column, its words over the next level's line (Q180).</summary>
        private readonly PlateButton _columnPlay;
        private readonly Label _playLine = Classed.Label(StyleNames.PlayLine, PickingMode.Ignore);

        /// <summary>PLAY in design C's menu, under the CAMPAIGN ticket.</summary>
        private readonly PlateButton _menuPlay;
        private readonly Label _nextLevel = Classed.Label(StyleNames.TicketValue, PickingMode.Ignore);
        private readonly Label _starsWon = Classed.Label(StyleNames.TicketTotal, PickingMode.Ignore);
        private readonly Paragraph _done = new(Copy.TestDone);

        /// <summary>The plate with the player's gold, which leads to the shop (Q199), and its badge; a player without a shop has none.</summary>
        private readonly PlateButton _shop;
        private readonly Label _gold = Classed.Label(StyleNames.HomeGoldFigure, PickingMode.Ignore);
        private readonly Label _shopBadge = Classed.Label(StyleNames.HomeGoldBadge, PickingMode.Ignore);

        /// <summary>The owner's LEVELS plate (Q179): the grid and its word; no one else's home shows it.</summary>
        private readonly PlateButton _levelList;

        /// <summary>The tickets to the Daily Lot's page and the duels', for a player who has them.</summary>
        private readonly HomeTickets _tickets;

        /// <summary>The home last shown, which a change of layout paints again: each layout's strip shows its own levels.</summary>
        private Option<AppScreen.Home> _shown;
        private Option<CatalogueEntry> _attractEntry;
        private GameSession? _attractSession;
        private int _attractRun;
        private bool _active;

        /// <summary>Whether the home is laid out with the tickets over its levels.</summary>
        private bool _hasTickets;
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

            _shop = new PlateButton(chamfer: 6, depth: 5, ShowShop);
            _shop.SetTone(PlateTone.Dark);
            _shop.AddToClassList(StyleNames.Press4);
            _shop.AddToClassList(StyleNames.HomeGold);
            _shop.Face.Add(new IconFigure(Icon.Coin, 19f, 2.3f, IconStroke.Round));
            _shop.Face.Add(_gold);
            _shop.Add(_shopBadge);
            _bar.Add(_shop);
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

            _levelsHead.Add(Text(StyleNames.LevelsHead, Copy.LevelsHeading));
            _levelsHead.Add(_levelsLine);
            _strip = new LevelStripView(clock, PlayLevel);

            _columnPlay = PlayPlate(chamfer: 10, depth: 7, StyleNames.Press6);
            VisualElement stack = Classed.Element(StyleNames.PlayStack, PickingMode.Ignore);
            VisualElement words = Classed.Element(StyleNames.PlayWords, PickingMode.Ignore);
            AddPlayWords(words, icon: 22f);
            stack.Add(words);
            stack.Add(_playLine);
            _columnPlay.Face.Add(stack);
            _menuPlay = PlayPlate(chamfer: 8, depth: 6, StyleNames.Press5);
            AddPlayWords(_menuPlay.Face, icon: 20f);
            _campaign.Add(CampaignTicket(ink));
            _campaign.Add(_menuPlay);
            _done.AddToClassList(StyleNames.DoneNote);
            _tickets = new HomeTickets(ink, ShowDaily, ShowDuels);

            Add(_backdrop);
            Add(_column);
            SizeTheTickets();
            Arrange();
            _page.RegisterCallback<GeometryChangedEvent>(_ => FitAttract());
            _attract.RegisterCallback<GeometryChangedEvent>(_ =>
            {
                FitMenu();
                StartAttract();
            });
            _menu.RegisterCallback<GeometryChangedEvent>(FitTitleToNewWidth);
            _titleRow.RegisterCallback<GeometryChangedEvent>(FitTitleToNewWidth);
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

        /// <summary>
        /// PLAY: a red plate that opens the next level. Design A's, in the column, is 66 units with a base of 7 and corners
        /// cut 10; design C's, in the menu, is the first launch's START plate, 60 units with a base of 6 and corners cut 8.
        /// </summary>
        private PlateButton PlayPlate(int chamfer, int depth, string press)
        {
            var plate = new PlateButton(chamfer: chamfer, depth: depth, Play);
            plate.SetTone(PlateTone.Accent);
            plate.AddToClassList(StyleNames.PlayButton);
            plate.AddToClassList(press);
            return plate;
        }

        /// <summary>PLAY's words: the triangle at this size, then PLAY.</summary>
        private static void AddPlayWords(VisualElement parent, float icon)
        {
            parent.Add(new IconFigure(Icon.Play, icon, 0f, IconStroke.Filled));
            Label word = Classed.Label(StyleNames.ButtonLabel, PickingMode.Ignore);
            word.text = Copy.Caps(Copy.Play);
            parent.Add(word);
        }

        /// <summary>
        /// Design C's CAMPAIGN ticket (Q180), the first launch's code ticket at the menu's width, turned the same way:
        /// CAMPAIGN and its number over the dashed line, then NEXT LEVEL over the next level's number at the left and STARS
        /// over a star and the stars won at the right. It only shows; PLAY under it plays.
        /// </summary>
        private PlateButton CampaignTicket(Ink ink)
        {
            var ticket = new PlateButton(chamfer: 14, depth: 0, null);
            ticket.SetTone(PlateTone.On);
            ticket.AddToClassList(StyleNames.Ticket);
            ticket.pickingMode = PickingMode.Ignore;
            ticket.Face.pickingMode = PickingMode.Ignore;
            VisualElement head = Classed.Element(StyleNames.TicketHead, PickingMode.Ignore);
            head.Add(Text(StyleNames.TicketHead, Copy.CampaignHeading));
            head.Add(Text(StyleNames.TicketNumber, Copy.TicketNumber));
            ticket.Face.Add(head);
            ticket.Face.Add(new DashedRule(ink));

            VisualElement next = Classed.Element(StyleNames.TicketEntry, PickingMode.Ignore);
            next.Add(Text(StyleNames.TicketKicker, Copy.NextLevelKicker));
            next.Add(_nextLevel);
            VisualElement stars = Classed.Element(StyleNames.TicketEntry, PickingMode.Ignore);
            stars.AddToClassList(StyleNames.TicketStars);
            stars.Add(Text(StyleNames.TicketKicker, Copy.StarsKicker));
            VisualElement count = Classed.Element(StyleNames.TicketCount, PickingMode.Ignore);
            var star = new StarFigure(15f, 1.8f, LineJoin.Round);
            star.Show(won: true);
            count.Add(star);
            count.Add(_starsWon);
            stars.Add(count);
            VisualElement columns = Classed.Element(StyleNames.TicketColumns, PickingMode.Ignore);
            columns.Add(next);
            columns.Add(stars);
            ticket.Face.Add(columns);
            return ticket;
        }

        private static Label Text(string className, string text)
        {
            Label label = Classed.Label(className, PickingMode.Ignore);
            label.text = text;
            return label;
        }

        /// <summary>The attract lot.</summary>
        public LotScene Scene => _scene;

        public void Pad(SafeInsets insets)
        {
            _insets = insets;
            PadForLayout();
        }

        /// <summary>
        /// Lays the home out for the window's shape: design A's column (Q174), with a taller attract box on a tall window, or
        /// design C's page (Q180), and paints the last home shown again, as each layout's strip shows its own levels and each
        /// size of the tickets is printed its own way.
        /// </summary>
        public void Shape(WindowShape shape)
        {
            if (shape.Matches(_shape))
            {
                return;
            }

            bool relaid = shape.Layout != _shape.Layout;
            _shape = shape;
            SizeTheTickets();
            if (relaid)
            {
                Arrange();
                PadForLayout();
            }

            if (_shown.TryGet(out AppScreen.Home? home))
            {
                Paint(home);
            }

            _attract.style.maxHeight = _shape.Form == WindowForm.Tall ? new StyleLength(TallAttractHeight) : new StyleLength(StyleKeyword.Null);
            FitTitle();
            FitMenu();
            FitAttract();
        }

        /// <summary>Sizes the tickets for the window, and keeps them under the fold of an inner screen held sideways.</summary>
        private void SizeTheTickets()
        {
            PaperSize.SetOn(this, _shape.Ticket);
            EnableInClassList(StyleNames.FoldAcross, _shape.FoldsAcrossTheMiddle);
        }

        /// <summary>Pads the home for its layout; design A's column with the tickets, as the screens drawn as tickets.</summary>
        private void PadForLayout()
        {
            bool isTicketColumn = _hasTickets && _shape.Layout == ScreenLayout.Column;
            ColumnPadding padding = isTicketColumn ? ColumnPadding.ForTicket(_insets) : ColumnPadding.ForHome(_shape.Layout, _insets);
            _column.style.paddingTop = padding.Top.Value;
            _column.style.paddingLeft = padding.Left.Value;
            _column.style.paddingBottom = padding.Bottom.Value;
            _column.style.paddingRight = padding.Right.Value;
        }

        /// <summary>
        /// Builds the home's tree for its layout, with as many rows of level cells as its strip holds. Design A's column: the
        /// bar, the lead (the title over the attract lot), the tickets, the levels and PLAY, or the note in PLAY's place. Design
        /// C's page: the menu (the title, the CAMPAIGN ticket with PLAY or the note in their place, the tickets and the levels)
        /// beside the attract lot, under the bar on a square window and with the bar at the menu's top on a wide one.
        /// </summary>
        private void Arrange()
        {
            foreach (VisualElement container in new[] { _content, _lead, _page, _menu, _upper, _titleBox, _levels })
            {
                container.Clear();
            }

            _titleBox.style.height = StyleKeyword.Null;
            _menu.style.minHeight = StyleKeyword.Null;
            _titleRow.style.scale = StyleKeyword.Null;
            _columnPlay.style.scale = new Scale(Vector2.one);
            _menuPlay.style.scale = new Scale(Vector2.one);
            Place(_levels, _levelsHead, _strip);
            LayTheStrip();
            switch (_shape.Layout)
            {
                case ScreenLayout.Column:
                    Place(_lead, _titleRow, _attract);
                    Place(_content, _bar, _lead, _tickets, _levels, _columnPlay, _done);
                    break;
                case ScreenLayout.Square:
                    PlaceTheUpperMenu();
                    Place(_menu, _upper, _tickets, _levels);
                    Place(_page, _menu, _attract);
                    Place(_content, _bar, _page);
                    break;
                case ScreenLayout.Wide:
                    PlaceTheUpperMenu();
                    Place(_menu, _bar, _upper, _tickets, _levels);
                    Place(_page, _menu, _attract);
                    Place(_content, _page);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(_shape), _shape.Layout, "The home has three layouts.");
            }
        }

        /// <summary>Lays the levels' strip out for the layout's rows and way of sliding, with lower cells under the tickets.</summary>
        private void LayTheStrip() => _strip.Lay(_hasTickets ? LevelStrip.UnderATicket(_shape.Layout) : LevelStrip.Of(_shape.Layout));

        /// <summary>The menu's upper part: the title's box, then the CAMPAIGN ticket with PLAY, and the note.</summary>
        private void PlaceTheUpperMenu()
        {
            Place(_titleBox, _titleRow);
            Place(_upper, _titleBox, _campaign, _done);
        }

        private static void Place(VisualElement parent, params VisualElement[] children)
        {
            foreach (VisualElement child in children)
            {
                parent.Add(child);
            }
        }

        /// <summary>
        /// Fits the title again when the menu's width or the title row's changes, never when only a height does: the scale
        /// follows the widths alone. The title's box takes the row's height as laid out, rounded to the screen's pixels from
        /// where the row stands. A wide window's menu shares its free height out above and below the part that holds the
        /// title, so a box of a new height moves the row, and the row's height, rounded from its new place, can come out a
        /// pixel off; fitting to that height would move the row back, and so on for ever (Q180: Unity's "Layout update is
        /// struggling" on a wide window once every level was played).
        /// </summary>
        private void FitTitleToNewWidth(GeometryChangedEvent changed)
        {
            if (!Mathf.Approximately(changed.oldRect.width, changed.newRect.width))
            {
                FitTitle();
            }
        }

        /// <summary>
        /// Scales the title for design C's menu (Q180), from its top left: to 0.8 on a square window, where it fills the
        /// menu's 250 units, and to 1.2 on a wide one, never wider than the menu. Its box takes the scaled height, as a scale
        /// moves nothing laid out around it.
        /// </summary>
        private void FitTitle()
        {
            if (_shape.Layout == ScreenLayout.Column)
            {
                return;
            }

            float width = _titleRow.layout.width;
            float height = _titleRow.layout.height;
            float menu = _menu.layout.width;
            if (!(width > 0f) || !(height > 0f) || !(menu > 0f))
            {
                return;
            }

            float scale = Mathf.Min(_shape.Layout == ScreenLayout.Square ? SquareTitleScale : WideTitleScale, menu / width);
            if (!Mathf.Approximately(_titleRow.resolvedStyle.scale.value.x, scale))
            {
                _titleRow.style.scale = new Scale(new Vector2(scale, scale));
            }

            Set(_titleBox.style.height, height * scale, length => _titleBox.style.height = length);
        }

        /// <summary>
        /// Stands design C's menu beside the attract lot on a square window (Q180): at least as high as the lot and its bays
        /// together, so that its title stands level with the lot's top and its levels' foot level with the bays' foot, as
        /// C's kit lines them up. Both stand in the middle of the height under the bar, so a menu taller than the lot and its
        /// bays keeps its own height. On a wide window the menu runs the content's height.
        /// </summary>
        private void FitMenu()
        {
            if (_shape.Layout != ScreenLayout.Square || !_attractEntry.TryGet(out CatalogueEntry? entry) || !(_attract.layout.width > 0f))
            {
                return;
            }

            (PanelRect lot, PanelRect bays) = AttractRoom(entry.Level.Size);
            Set(_menu.style.minHeight, lot.Size.Height.Value + bays.Size.Height.Value, length => _menu.style.minHeight = length);
        }

        /// <summary>
        /// Makes the attract lot's box as wide as the lot itself on a wide window with the tickets (Q199), so that the lot stands
        /// at the page's right edge as large as beside the usual menu, and the menu takes all the rest, where the two tickets lie
        /// side by side. It follows the page's size, which nothing on the page changes. Elsewhere the box takes the width the
        /// layout gives it.
        /// </summary>
        private void FitAttract()
        {
            if (_shape.Layout != ScreenLayout.Wide || !_hasTickets || !_attractEntry.TryGet(out CatalogueEntry? entry))
            {
                _attract.style.width = StyleKeyword.Null;
                return;
            }

            if (_page.layout.width > 0f)
            {
                Set(_attract.style.width, WideSlot(entry.Level.Size).Width.Value, length => _attract.style.width = length);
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
            _shown = Option.Some(home);
            Paint(home);
            _levelList.style.display = _navigator.CanShowLevelList ? DisplayStyle.Flex : DisplayStyle.None;
            _attractEntry = home.Attract;
            FitMenu();
            FitAttract();
            if (!_active)
            {
                _active = true;
                StartAttract();
                _clock.Start(Nudge());
                _clock.Start(Pulse());
            }
        }

        /// <summary>
        /// Paints the home's levels: their line, the cells of the layout's strip, PLAY's line and the CAMPAIGN ticket, or the
        /// note in PLAY's and the ticket's place once every level is played; and the tickets to the Daily Lot's page and the
        /// duels', for a player who has them.
        /// </summary>
        private void Paint(AppScreen.Home home)
        {
            int levels = home.Levels;
            bool playing = home.Next.TryGet(out LevelNumber next);
            _levelsLine.text = playing ? Copy.Caps(Copy.HomeLine(next, levels)) : Copy.AllPlayedLine(levels);
            _strip.Show(home);
            if (playing)
            {
                _playLine.text = Copy.PlayLine(next);
                _nextLevel.text = Copy.LevelNumberText(next);
            }

            _starsWon.text = Copy.StarsWonText(home.Stars);
            _columnPlay.style.display = playing ? DisplayStyle.Flex : DisplayStyle.None;
            _campaign.style.display = playing ? DisplayStyle.Flex : DisplayStyle.None;
            _done.style.display = playing ? DisplayStyle.None : DisplayStyle.Flex;
            LayWithTickets(home.DailyTicket.HasValue);
            Option<DuelTicketPicture> duels = DuelTicketOf(home);
            bool ticketsAreNew = duels.TryGet(out DuelTicketPicture? duel) && duel.Badge.HasValue;
            if (home.DailyTicket.TryGet(out DailyPage? today))
            {
                DailyTicketPicture daily = DailyTicketPicture.Of(today, home.LeagueInShort);
                ticketsAreNew |= daily.Badge.HasValue;
                _tickets.Show(daily, duels, _shape.Ticket);
            }

            PaintTheShop(home.ShopPlate, ticketsAreNew);
        }

        /// <summary>The gold's plate. Its badge is red like the tickets', but in the pillars' concrete while one of those has the home's news.</summary>
        private void PaintTheShop(Option<ShopInShort> shop, bool ticketsAreNew)
        {
            _shop.style.display = shop.HasValue ? DisplayStyle.Flex : DisplayStyle.None;
            if (shop.TryGet(out ShopInShort? open))
            {
                ShopPlatePicture plate = ShopPlatePicture.Of(open);
                _gold.text = plate.Gold;
                _shopBadge.text = plate.Badge.Or(string.Empty);
                _shopBadge.style.display = plate.Badge.HasValue ? DisplayStyle.Flex : DisplayStyle.None;
                _shopBadge.EnableInClassList(StyleNames.HomeGoldBadgeQuiet, ticketsAreNew);
            }
        }

        private static Option<DuelTicketPicture> DuelTicketOf(AppScreen.Home home) =>
            home.DuelTicket.TryGet(out DuelsPage? duels) ? Option.Some(DuelTicketPicture.Of(duels)) : Option.None<DuelTicketPicture>();

        /// <summary>
        /// Lays the home out with the tickets over its levels, or without them: they change the strip, the column's padding and
        /// a wide window's menu, and the sheet closes up the rest around them.
        /// </summary>
        private void LayWithTickets(bool hasTickets)
        {
            if (hasTickets == _hasTickets)
            {
                return;
            }

            _hasTickets = hasTickets;
            EnableInClassList(StyleNames.HomeWithTicket, hasTickets);
            LayTheStrip();
            PadForLayout();
            FitAttract();
        }

        /// <summary>Stops the home screen's motions, as the screen is left.</summary>
        public void Leave()
        {
            _active = false;
            _attractRun++;
            _scene.StopAll();
            _strip.Stop();
            _clock.StopAll();
            _lotPlate.style.translate = new Translate(0, 0);
            _columnPlay.style.scale = new Scale(Vector2.one);
            _menuPlay.style.scale = new Scale(Vector2.one);
        }

        /// <summary>The PLAY the layout shows: design A's in the column, design C's in the menu.</summary>
        private PlateButton PlacedPlay => _shape.Layout == ScreenLayout.Column ? _columnPlay : _menuPlay;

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
        /// The attract lot's room in its box, the lot and its bays' 84 units together in the box's middle. Design A (Q174):
        /// the box's width, the lot as high as it is wide but no higher than the box leaves over the bays; on a phone the box
        /// stops at its design height, 408, so the lot is today's 344 x 324. Design C (Q180): the lot's slot fitted as a box
        /// in what the bays leave, as the designs' kit fits it (<see cref="LotGeometry.BoxFor"/>), in the middle of the box's
        /// width; on a square window the kit fits it 12 units short of the height under the bar.
        /// </summary>
        private (PanelRect Lot, PanelRect Bays) AttractRoom(LotSize size)
        {
            int width = Whole.Floor(_attract.layout.width);
            int height = Whole.Floor(_attract.layout.height);
            int over = Mathf.Max(0, height - AttractBays);
            PanelSize slot = _shape.Layout switch
            {
                ScreenLayout.Column => new PanelSize(new HorizontalPanelUnits(width), new VerticalPanelUnits(Mathf.Min(width, over))),
                ScreenLayout.Square => LotGeometry.BoxFor(new PanelSize(new HorizontalPanelUnits(width), new VerticalPanelUnits(Mathf.Max(0, over - SquareBarGap))), size, LotStage.Home),
                ScreenLayout.Wide => WideSlot(size),
                _ => throw new ArgumentOutOfRangeException(nameof(_shape), _shape.Layout, "The home has three layouts."),
            };
            int left = (width - slot.Width.Value) / 2;
            int top = Mathf.Max(0, (height - slot.Height.Value - AttractBays) / 2);
            var lot = new PanelRect(new HorizontalPanelUnits(left), new VerticalPanelUnits(top), slot);
            var bays = new PanelRect(new HorizontalPanelUnits(left), new VerticalPanelUnits(top + slot.Height.Value), new PanelSize(slot.Width, new VerticalPanelUnits(AttractBays)));
            return (lot, bays);
        }

        /// <summary>The attract lot's slot on a wide window, fitted in the width the usual menu leaves of the page and the height the bays leave.</summary>
        private PanelSize WideSlot(LotSize size)
        {
            int width = Mathf.Max(0, Whole.Floor(_page.layout.width) - WideMenuGap - WideMenu);
            int height = Mathf.Max(0, Whole.Floor(_page.layout.height) - AttractBays);
            return LotGeometry.BoxFor(new PanelSize(new HorizontalPanelUnits(width), new VerticalPanelUnits(height)), size, LotStage.Home);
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
                        PlacedPlay.style.scale = new Scale(Vector2.one * (1f + grown));
                    },
                    ease);
            }
        }

        private void Play()
        {
            _navigator.Play();
            _screenChanged();
        }

        /// <summary>A press on a level cell that plays its level: the next level's, or on the owner's home a passed level's (Q181).</summary>
        private void PlayLevel(LevelNumber level)
        {
            _navigator.Play(level);
            _screenChanged();
        }

        private void ShowLevelList()
        {
            _navigator.ShowLevelList();
            _screenChanged();
        }

        private void ShowDaily()
        {
            _navigator.ShowDaily();
            _screenChanged();
        }

        private void ShowDuels()
        {
            _navigator.ShowDuels();
            _screenChanged();
        }

        private void ShowShop()
        {
            _navigator.ShowShop();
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
    }
}
