using CoveredLot.Client.Drawing;
using CoveredLot.Core.Pictures;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// The day's bays with nothing in them and par's flag after par's bay (docs/design-q198/kit/more.js, "tray"): the play
    /// screen's rail as it lies on a square window's ticket once a later try has solved the lot. A well is as large as the
    /// design draws it, or smaller where the paper has less room.
    /// </summary>
    public sealed class EmptyBays : VisualElement
    {
        /// <summary>The side of a well, where the paper has room for it.</summary>
        private const float DesignWell = 44f;

        // Every measure of the rail is a fraction of a well's side.
        private const float Gap = 0.12f;
        private const float Edge = 0.18f;
        private const float Thickness = 0.14f;

        /// <summary>The rail's height with its thickness.</summary>
        private const float Height = 1f + (2f * Edge) + Thickness;

        private readonly Ink _ink;
        private readonly PaperFlag _flag;
        private readonly int _bays;
        private readonly int _par;

        /// <param name="bays">How many bays the lot has.</param>
        /// <param name="par">After how many of them the flag stands.</param>
        public EmptyBays(Ink ink, int bays, int par, string flag)
        {
            _ink = ink;
            _bays = bays;
            _par = par;
            AddToClassList(StyleNames.DailyBays);
            pickingMode = PickingMode.Ignore;
            _flag = new PaperFlag(ink, flag);
            Add(_flag);
            generateVisualContent += Draw;
            RegisterCallback<GeometryChangedEvent>(_ => PlaceFlag());
        }

        /// <summary>The side of a well: the design's, or what the paper's width leaves for each.</summary>
        private float Well => Mathf.Min(DesignWell, layout.width / (_bays + ((_bays - 1) * Gap) + (2f * Edge)));

        /// <summary>Stands the flag's pole in the middle of the gap after par's well, down to the rail's foot.</summary>
        private void PlaceFlag()
        {
            float well = Well;
            if (!(well > 0f))
            {
                return;
            }

            float gap = (Edge + (_par * (1f + Gap)) - (Gap / 2f)) * well;
            _flag.style.left = gap - (_flag.layout.width / 2f);
            style.height = Height * well;
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            float well = Well;
            if (!_ink.IsResolved || !(well > 0f))
            {
                return;
            }

            Painter2D painter = context.painter2D;
            float width = (_bays + ((_bays - 1) * Gap) + (2f * Edge)) * well;
            float height = (1f + (2f * Edge)) * well;
            float face = Thickness * well;
            Shapes.FillRect(painter, 3f, face + 8f, width - 6f, height, _ink.Shadow35);
            Shapes.FillRect(painter, 0f, 4f, width, height + face - 4f, _ink.RailFace);
            Shapes.FillRect(painter, 0f, 0f, width, height, _ink.RailTop);
            Shapes.FillRect(painter, 0f, 0f, width, 2f, _ink.RailRim);
            for (int bay = 0; bay < _bays; bay++)
            {
                float x = (Edge + (bay * (1f + Gap))) * well;
                float y = Edge * well;
                Shapes.FillRect(painter, x, y, well, well, _ink.Well);
                Shapes.FillRect(painter, x, y, well, Mathf.Max(2f, well / 10f), _ink.WellShade);
                Shapes.FillRect(painter, x, y + well - 1.5f, well, 1.5f, _ink.WellLip);
            }
        }
    }
}
