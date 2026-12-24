using System;
using System.Collections.Generic;
using CoveredLot.Client.Drawing;
using CoveredLot.Client.Paper;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Account
{
    /// <summary>
    /// The slip about the player's online data, over the settings (Q115, Q234; docs/design-q198/pick/settings.html, "YOUR ONLINE
    /// DATA"): it asks whether all of it shall be deleted, and then says that it is gone, or that no answer came. From the press
    /// that has it deleted until the answer that plate stays down, and nothing else takes a press, as a deletion on its way
    /// cannot be called back.
    /// </summary>
    public sealed class OnlineDataSlipView : VisualElement
    {
        private readonly Ink _ink;
        private readonly Action _delete;
        private readonly VisualElement _card = Classed.Element(StyleNames.DataCard, PickingMode.Ignore);
        private readonly List<WordPlate> _plates = new();
        private readonly PageTimer _asking;
        private Option<OnlineDataSlipPicture> _shown;
        private WindowShape _shape = WindowShape.PhoneUpright;
        private bool _isDeleting;

        /// <param name="ink">The design's colours.</param>
        /// <param name="delete">Has the data deleted; <see cref="Tell"/> then says what came of it.</param>
        public OnlineDataSlipView(Ink ink, Action delete)
        {
            _ink = ink;
            _delete = delete;
            _asking = PageTimer.ForTheAskingWord(this);
            AddToClassList(StyleNames.DataSlip);
            style.display = DisplayStyle.None;
            PaperSize.SetOn(this, _shape.Ticket);
            Add(new Dim());
            Add(_card);
        }

        private bool IsLarge => _shape.Ticket is TicketForm.Square or TicketForm.Wide;

        /// <summary>Asks whether all of it shall go.</summary>
        public void Ask() => Show(Option.Some(OnlineDataSlipPicture.Asks));

        /// <summary>Says what came of the deletion: all of it is gone, or no answer came.</summary>
        public void Tell(bool isGone) => Show(Option.Some(isGone ? OnlineDataSlipPicture.Deleted : OnlineDataSlipPicture.NotDeleted));

        /// <summary>Lays the slip out for the window; its top edge has one place in all three.</summary>
        public void Shape(WindowShape shape)
        {
            _shape = shape;
            PaperSize.SetOn(this, shape.Ticket);
            Print();
        }

        /// <summary>Keeps the slip as far under a display's upper bar as the design has it under none.</summary>
        public void Pad(SafeInsets insets) => _card.style.marginTop = insets.Top.Value;

        /// <summary>Android's Back over the settings: puts the slip away, but not while the data is being deleted. Returns whether a slip shows.</summary>
        internal bool Back()
        {
            if (!_shown.HasValue)
            {
                return false;
            }

            Press(SlipAct.Back);
            return true;
        }

        private void Show(Option<OnlineDataSlipPicture> slip)
        {
            _shown = slip;
            _isDeleting = false;
            style.display = slip.HasValue ? DisplayStyle.Flex : DisplayStyle.None;
            Print();
        }

        private void Print()
        {
            _asking.Stop();
            _card.Clear();
            _plates.Clear();
            if (!_shown.TryGet(out OnlineDataSlipPicture? slip))
            {
                return;
            }

            SetLook(slip.Servers);
            _card.Add(new OnlineDataTicket(_ink, slip, _shape.Ticket));
            _card.Add(PlatesOf(slip));
            if (_isDeleting)
            {
                HoldThePlates(slip);
            }
        }

        private void SetLook(ServersStub servers)
        {
            _card.EnableInClassList(StyleNames.DataAsks, servers == ServersStub.LeansAway);
            _card.EnableInClassList(StyleNames.DataGone, servers == ServersStub.IsGone);
            _card.EnableInClassList(StyleNames.DataStillThere, servers == ServersStub.IsWhole);
        }

        /// <summary>The plates on the ticket's foot: beside each other where the window has room for that or the slip asks, else one under the other.</summary>
        private VisualElement PlatesOf(OnlineDataSlipPicture slip)
        {
            bool isAlone = slip.Plates.Count == 1;
            bool areAbreast = IsLarge || (!isAlone && (_shape.Ticket == TicketForm.Tall || slip.Servers == ServersStub.LeansAway));
            VisualElement plates = Classed.Element(StyleNames.SlipPlates, PickingMode.Ignore);
            plates.AddToClassList(StyleNames.DataPlates);
            plates.EnableInClassList(StyleNames.DataAbreast, areAbreast);
            foreach (SlipPlate plate in slip.Plates)
            {
                WordPlate button = plate.Look == SlipPlateLook.Main ? SlipPlates.Main(plate, Press) : SlipPlates.Darker(plate, areAbreast, Press);
                button.EnableInClassList(StyleNames.SlipNext, _plates.Count > 0);
                button.EnableInClassList(StyleNames.SlipAlone, isAlone);
                _plates.Add(button);
                plates.Add(button);
            }

            return plates;
        }

        private void Press(SlipAct act)
        {
            if (_isDeleting || !_shown.TryGet(out OnlineDataSlipPicture? slip))
            {
                return;
            }

            switch (act)
            {
                case SlipAct.Back:
                    Show(Option.None<OnlineDataSlipPicture>());
                    break;
                case SlipAct.DeleteOnlineData:
                    _isDeleting = true;
                    HoldThePlates(slip);
                    _delete();
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(act), act, "This slip has no plate for this.");
            }
        }

        /// <summary>Until the answer the plate that has it deleted stays down, and says so once the answer takes a while; neither takes a press.</summary>
        private void HoldThePlates(OnlineDataSlipPicture slip)
        {
            for (int index = 0; index < _plates.Count; index++)
            {
                WordPlate plate = _plates[index];
                plate.pickingMode = PickingMode.Ignore;
                plate.Face.pickingMode = PickingMode.Ignore;
                if (slip.Plates[index].Act == SlipAct.DeleteOnlineData)
                {
                    plate.AddToClassList(StyleNames.PlateAsking);
                    _asking.SayLater(() =>
                    {
                        plate.AddToClassList(StyleNames.DataMoment);
                        plate.Word = slip.AskingPlate;
                    });
                }
            }
        }
    }
}
