using UnityEngine;

namespace CoveredLot.Client.Drawing
{
    /// <summary>
    /// A fade toward a flat ground, as the browser shows a group faded as one layer over it (the prototype's ledger fades a
    /// tarp it does not light to 35% over the lot's floor): each colour of the group comes out as the ground mixed with it
    /// at the fade's strength, keeping its own alpha, so that the group's shapes, drawn in their faded colours at full
    /// opacity, cover one another as they do unfaded and look as the faded layer does. Unity fades each shape of a faded
    /// element on its own, which lets every shape show through the one above it, and its filters, which fade a group as one
    /// layer, hung the GPU of the development machine. The colours are the sheet's, through the ink; the fade only mixes
    /// two of them.
    /// </summary>
    public readonly struct GroundFade
    {
        private readonly Color _ground;
        private readonly float _strength;

        /// <param name="ground">The flat ground the group lies on.</param>
        /// <param name="strength">How much of the group shows, 0 to 1: the prototype's opacity.</param>
        public GroundFade(Color ground, float strength)
        {
            _ground = ground;
            _strength = Mathf.Clamp01(strength);
            IsFaded = _strength < 1f;
        }

        /// <summary>No fade: every colour as it is.</summary>
        public static GroundFade None => new(Color.clear, 1f);

        public bool IsFaded { get; }

        /// <summary>The colour as the faded group shows it.</summary>
        public Color Of(Color colour)
        {
            if (!IsFaded)
            {
                return colour;
            }

            Color mixed = Color.Lerp(_ground, colour, _strength);
            mixed.a = colour.a;
            return mixed;
        }
    }
}
