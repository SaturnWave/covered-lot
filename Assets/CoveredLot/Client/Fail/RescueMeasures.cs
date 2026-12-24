using System;
using CoveredLot.Core.Layout;
using UnityEngine;

namespace CoveredLot.Client.Fail
{
    /// <summary>How large the choices of the fail card and the things on them are, in units (docs/design-q198/pick/fail.html, "SIZE").</summary>
    internal sealed class RescueMeasures
    {
        private RescueMeasures()
        {
        }

        /// <summary>The size of each choice, the free retry among them.</summary>
        public Vector2 Choice { get; private set; }

        /// <summary>How many times its drawn size RETRY's arrow has.</summary>
        public float ArrowScale { get; private set; }

        /// <summary>The side of a well in the full strip on +1 BAY.</summary>
        public float StripWell { get; private set; }

        /// <summary>The side of the new bay's well over it, which is held nearer to the eye.</summary>
        public float NewWell { get; private set; }

        /// <summary>The side of the well that REWIND's vehicle backs out of.</summary>
        public float BackWell { get; private set; }

        /// <summary>The size of the word on that vehicle.</summary>
        public float BackWord { get; private set; }

        /// <summary>How many times its drawn size the ad's board has.</summary>
        public float BoardScale { get; private set; }

        public static RescueMeasures For(FailCardForm form) => form switch
        {
            FailCardForm.Phone => new RescueMeasures
            {
                Choice = new Vector2(148f, 152f), ArrowScale = 1.04f, StripWell = 45f, NewWell = 54f, BackWell = 37f, BackWord = 17f, BoardScale = 1.04f,
            },
            FailCardForm.Split => new RescueMeasures
            {
                Choice = new Vector2(166f, 140f), ArrowScale = 0.92f, StripWell = 40.3f, NewWell = 50f, BackWell = 37f, BackWord = 17f, BoardScale = 0.94f,
            },
            FailCardForm.Tall => new RescueMeasures
            {
                Choice = new Vector2(184f, 140f), ArrowScale = 0.92f, StripWell = 47f, NewWell = 52f, BackWell = 37f, BackWord = 17f, BoardScale = 0.94f,
            },
            FailCardForm.Upright => new RescueMeasures
            {
                Choice = new Vector2(160f, 208f), ArrowScale = 1.5f, StripWell = 49f, NewWell = 59f, BackWell = 52f, BackWord = 20f, BoardScale = 1.18f,
            },
            FailCardForm.Sideways => new RescueMeasures
            {
                Choice = new Vector2(176f, 202f), ArrowScale = 1.42f, StripWell = 55f, NewWell = 64f, BackWell = 52f, BackWord = 20f, BoardScale = 1.29f,
            },
            FailCardForm.Wide => new RescueMeasures
            {
                Choice = new Vector2(156f, 217f), ArrowScale = 1.5f, StripWell = 47f, NewWell = 58f, BackWell = 52f, BackWord = 19.5f, BoardScale = 1.16f,
            },
            _ => throw new ArgumentOutOfRangeException(nameof(form), form, "The fail card's choices have no measures in this form."),
        };
    }
}
