using System;
using CoveredLot.Client.Chrome;
using CoveredLot.Core.Drawing;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// The four plates that play a try (docs/design-q198/pick/replay.html): one piece back, the red one that plays, stops or
    /// begins again, one piece on, and twice the speed. None takes a press until there is a try to play.
    /// </summary>
    public sealed class ReplayPlates : VisualElement
    {
        private const float IconSize = 34f;

        /// <summary>The stroke of the one mark that is drawn as a line, on its 24-unit square.</summary>
        private const float IconStrokeWidth = 2.3f;

        private readonly PlateButton _back;
        private readonly PlateButton _play;
        private readonly PlateButton _on;
        private readonly PlateButton _fast;

        /// <summary>The mark that stands on the red plate.</summary>
        private Icon _mark = Icon.Bars;

        /// <param name="fast">The word on the last plate.</param>
        public ReplayPlates(string fast, Action stepBack, Action playOrStop, Action stepOn, Action changeSpeed)
        {
            AddToClassList(StyleNames.ReplayPlates);
            pickingMode = PickingMode.Ignore;
            _back = Plate(stepBack, Mark(Icon.OneBack));
            _play = Plate(playOrStop, Mark(_mark));
            _on = Plate(stepOn, Mark(Icon.OneOn));
            _fast = Plate(changeSpeed, PaperText.Print(StyleNames.ReplayFast, fast));
            _play.SetTone(PlateTone.Accent);
            _play.AddToClassList(StyleNames.ReplayGo);
            foreach (PlateButton plate in new[] { _back, _play, _on, _fast })
            {
                plate.IsDull = true;
                Add(plate);
            }
        }

        /// <summary>Shows what each plate does now, and which take no press where the try stands.</summary>
        public void Show(ReplayBodyPicture.Shown replay)
        {
            _back.IsDull = !replay.CanStepBack;
            _play.IsDull = !replay.CanPlay;
            _on.IsDull = !replay.CanStepOn;
            _fast.IsDull = !replay.CanPlay;
            _fast.SetTone(replay.IsFast ? PlateTone.On : PlateTone.Dark);
            if (replay.Play != _mark)
            {
                _mark = replay.Play;
                _play.Face.Clear();
                _play.Face.Add(Mark(_mark));
            }
        }

        private static PlateButton Plate(Action pressed, VisualElement print)
        {
            var plate = new PlateButton(chamfer: 10, depth: 7, pressed);
            plate.AddToClassList(StyleNames.ReplayPlate);
            plate.AddToClassList(StyleNames.Press6);
            plate.SetTone(PlateTone.Dark);
            plate.Face.Add(print);
            return plate;
        }

        /// <summary>A plate's mark: a filled shape, but for the arrow that begins the try again.</summary>
        private static IconFigure Mark(Icon icon) => icon == Icon.Restart
            ? new IconFigure(icon, IconSize, IconStrokeWidth, IconStroke.Round)
            : new IconFigure(icon, IconSize, strokeWidth: 0f, IconStroke.Filled);
    }
}
