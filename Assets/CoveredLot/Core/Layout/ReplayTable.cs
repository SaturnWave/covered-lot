using System;
using PuzzleCore;
using PuzzleCore.Jam;

namespace CoveredLot.Core.Layout
{
    /// <summary>
    /// Where the lot and its bays stand on the page of a replay (docs/design-q198/pick/replay.css), in panel units, in the room
    /// the page leaves them. On a phone and a tall window the bays lie under the lot, and what is left of the room is shared
    /// over, between and under them; on a square window they stand beside it, the two in the room's middle; on a wide one they
    /// stand beside a lot of the room's full height, at its right end, and the column beside them takes the rest.
    /// </summary>
    public sealed class ReplayTable
    {
        /// <summary>The bays' room under the lot, the PAR flag's in it.</summary>
        private const int BaysLying = 96;

        /// <summary>The bays' width on a tall window, whose room is wider than they are.</summary>
        private const int BaysOnATallWindow = 348;

        private const int LeastSpace = 6;

        /// <summary>What a tall window leaves under the bays.</summary>
        private const int UnderTheBays = 10;

        /// <summary>The gap between the lot and the bays beside it.</summary>
        private const int BesideTheLot = 16;

        /// <summary>How far under the lot's head the bays beside it begin, and how far over its foot they end.</summary>
        private const int UnderTheHead = 36;

        private const int OverTheFoot = 58;

        /// <summary>A square window's gap between the bar and the lot.</summary>
        private const int UnderTheBar = 8;

        /// <summary>A wide window's column holds this at least, and stands this far from the lot.</summary>
        private const int LeastColumn = 380;

        private const int ColumnGap = 22;

        private ReplayTable(PanelRect lot, PanelRect bays, HorizontalPanelUnits column)
        {
            Lot = lot;
            Bays = bays;
            Column = column;
        }

        /// <summary>The lot's band.</summary>
        public PanelRect Lot { get; }

        /// <summary>The bays' band: wider than high where they lie under the lot, higher than wide where they stand beside it.</summary>
        public PanelRect Bays { get; }

        /// <summary>The width of a wide window's column, at the left of the lot; nothing in the other windows, which have none.</summary>
        public HorizontalPanelUnits Column { get; }

        /// <summary>The table for a lot of this size in the room.</summary>
        /// <param name="form">The window's form.</param>
        /// <param name="room">What the page's bar and its foot leave; on a wide window, all the room of the page.</param>
        /// <param name="size">The lot's size.</param>
        public static ReplayTable In(TicketForm form, PanelRect room, LotSize size) => form switch
        {
            TicketForm.Phone or TicketForm.Split => WithTheBaysUnder(room, size, room.Size.Width.Value, under: Option.None<int>()),
            TicketForm.Tall => WithTheBaysUnder(room, size, BaysOnATallWindow, Option.Some(UnderTheBays)),
            TicketForm.Square => InTheMiddle(room, size),
            TicketForm.Wide => BesideTheColumn(room, size),
            _ => throw new ArgumentOutOfRangeException(nameof(form), form, "The page of a replay has no layout for this form."),
        };

        /// <param name="under">What stands free under the bays; None shares it with the spaces over the lot and between the two.</param>
        private static ReplayTable WithTheBaysUnder(PanelRect room, LotSize size, int baysWidth, Option<int> under)
        {
            int height = room.Size.Height.Value - BaysLying - under.Or(0);
            PanelSize lot = LotGeometry.BoxFor(new PanelSize(room.Size.Width, Down(height - (2 * LeastSpace))), size, LotStage.Replay);
            int free = height - lot.Height.Value;

            // The design shares what is free by 5, 10 and 4 over the lot, between it and the bays, and under them.
            int over = Math.Max(LeastSpace, under.HasValue ? free / 3 : free * 5 / 19);
            int between = Math.Max(LeastSpace, under.HasValue ? free - over : (free - over) * 10 / 14);
            int top = room.Y.Value + over;
            return new ReplayTable(
                Rect(Centred(room, lot.Width.Value), top, lot.Width.Value, lot.Height.Value),
                Rect(Centred(room, baysWidth), top + lot.Height.Value + between, baysWidth, BaysLying),
                Across(0));
        }

        private static ReplayTable InTheMiddle(PanelRect room, LotSize size)
        {
            const int bays = 88;
            int height = room.Size.Height.Value - UnderTheBar;
            PanelSize lot = LotGeometry.BoxFor(new PanelSize(Across(room.Size.Width.Value - BesideTheLot - bays), Down(height)), size, LotStage.Replay);
            int left = Centred(room, lot.Width.Value + BesideTheLot + bays);
            return WithTheBaysBeside(left, room.Y.Value + UnderTheBar, height, lot, bays, column: 0);
        }

        private static ReplayTable BesideTheColumn(PanelRect room, LotSize size)
        {
            const int bays = 100;
            int height = room.Size.Height.Value;
            int beside = ColumnGap + BesideTheLot + bays;
            PanelSize lot = LotGeometry.BoxFor(new PanelSize(Across(room.Size.Width.Value - LeastColumn - beside), Down(height)), size, LotStage.Replay);
            int column = room.Size.Width.Value - beside - lot.Width.Value;
            return WithTheBaysBeside(room.X.Value + column + ColumnGap, room.Y.Value, height, lot, bays, column);
        }

        private static ReplayTable WithTheBaysBeside(int left, int top, int height, PanelSize lot, int bays, int column) => new(
            Rect(left, top, lot.Width.Value, lot.Height.Value),
            Rect(left + lot.Width.Value + BesideTheLot, top + UnderTheHead, bays, height - UnderTheHead - OverTheFoot),
            Across(column));

        private static int Centred(PanelRect room, int width) => room.X.Value + LotGeometry.HalfRoundedUp(Math.Max(0, room.Size.Width.Value - width));

        private static PanelRect Rect(int x, int y, int width, int height) => new(Across(x), Down(y), new PanelSize(Across(width), Down(height)));

        private static HorizontalPanelUnits Across(int units) => new(Math.Max(0, units));

        private static VerticalPanelUnits Down(int units) => new(Math.Max(0, units));
    }
}
