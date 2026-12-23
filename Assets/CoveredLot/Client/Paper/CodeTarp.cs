using CoveredLot.Client.Drawing;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// The tarp over the wells of a code to come (docs/design-q198/pick/friend.css, ".cloth"): a little smaller than what it
    /// covers, so that the wells' edges show, its lower right corner turned back over the last of them, and on it the words
    /// that say what the player does first, a line each.
    /// </summary>
    public sealed class CodeTarp : VisualElement
    {
        private readonly Ink _ink;
        private readonly TurnedTarp _tarp;
        private readonly float _unit;
        private readonly float _cut;
        private readonly Vector2 _turned;

        /// <param name="unit">The size of the tarp's unit, in which its lines and its thickness are given.</param>
        /// <param name="cut">How far its corners are cut.</param>
        /// <param name="turned">How far along its foot, and up its right side, the turned corner reaches.</param>
        /// <param name="words">The three words, from the top.</param>
        private CodeTarp(Ink ink, float unit, float cut, Vector2 turned, ReadOnlyArray<string> words)
        {
            _ink = ink;
            _tarp = new TurnedTarp(ink);
            _unit = unit;
            _cut = cut;
            _turned = turned;
            AddToClassList(StyleNames.FriendTarp);
            pickingMode = PickingMode.Ignore;
            Add(Classed.Box(
                StyleNames.FriendTarpWords,
                PaperText.Print(StyleNames.FriendTarpTop, words[0]),
                PaperText.Print(StyleNames.FriendTarpMiddle, words[1]),
                PaperText.Print(StyleNames.FriendTarpFoot, words[2])));
            generateVisualContent += Draw;
        }

        /// <summary>The tarp as large as the window's ticket has it, its corner turned farther where there is room beside the words.</summary>
        public static CodeTarp In(Ink ink, WindowShape window, ReadOnlyArray<string> words) => window.Ticket switch
        {
            TicketForm.Square => new CodeTarp(ink, unit: 1.6f, cut: 32f, new Vector2(214f, window.FoldsAcrossTheMiddle ? 162f : 182f), words),
            TicketForm.Wide => new CodeTarp(ink, unit: 2f, cut: 40f, new Vector2(250f, 205f), words),
            _ => new CodeTarp(ink, unit: 1f, cut: 18f, new Vector2(42f, 34f), words),
        };

        private void Draw(MeshGenerationContext context)
        {
            float width = layout.width;
            float height = layout.height - TurnedTarp.DepthAt(_unit);
            if (_ink.IsResolved && width > 0f && height > 0f)
            {
                _tarp.Draw(context, new Rect(0f, 0f, width, height), _unit, _cut, _turned);
            }
        }
    }
}
