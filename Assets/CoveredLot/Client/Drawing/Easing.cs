using UnityEngine;

namespace CoveredLot.Client.Drawing
{
    /// <summary>
    /// An easing curve of the design (Covered Lot v2): a CSS cubic-bezier from (0,0) to (1,1), solved for its x by 18 steps
    /// of bisection as the prototype solves it, or the prototype's own overshoot, Back. Each takes and gives a share of the
    /// way, 0 to 1; a curve may pass 1 on its way, as the design's springy transitions do. USS transitions know only named
    /// easings, so every transition of the design with a cubic-bezier runs on the motion clock with its own curve.
    /// </summary>
    public readonly struct Curve
    {
        private readonly bool _back;
        private readonly bool _linear;
        private readonly float _ax;
        private readonly float _bx;
        private readonly float _cx;
        private readonly float _ay;
        private readonly float _by;
        private readonly float _cy;

        private Curve(bool linear, bool back, float x1, float y1, float x2, float y2)
        {
            _linear = linear;
            _back = back;
            _cx = 3f * x1;
            _bx = (3f * (x2 - x1)) - _cx;
            _ax = 1f - _cx - _bx;
            _cy = 3f * y1;
            _by = (3f * (y2 - y1)) - _cy;
            _ay = 1f - _cy - _by;
        }

        public static Curve Linear { get; } = new(true, false, 0f, 0f, 1f, 1f);

        /// <summary>cubic-bezier(.2, 0, 0, 1): the standard ease, also the screens' change.</summary>
        public static Curve Standard { get; } = Bezier(0.2f, 0f, 0f, 1f);

        /// <summary>cubic-bezier(.05, .7, .1, 1): a quick start that settles.</summary>
        public static Curve Decelerate { get; } = Bezier(0.05f, 0.7f, 0.1f, 1f);

        /// <summary>cubic-bezier(.35, 0, .85, .2): a slow start that speeds up, as a piece runs out of the lot.</summary>
        public static Curve Accelerate { get; } = Bezier(0.35f, 0f, 0.85f, 0.2f);

        /// <summary>cubic-bezier(.3, 0, .8, .15): the base stage's accelerate, with which a tapped piece runs at its blocker.</summary>
        public static Curve AccelerateToBump { get; } = Bezier(0.3f, 0f, 0.8f, 0.15f);

        /// <summary>cubic-bezier(.45, 0, .2, 1): in and out.</summary>
        public static Curve InOut { get; } = Bezier(0.45f, 0f, 0.2f, 1f);

        /// <summary>cubic-bezier(.22, .45, .3, 1): a piece's flight to its bay.</summary>
        public static Curve Fly { get; } = Bezier(0.22f, 0.45f, 0.3f, 1f);

        /// <summary>The prototype's back: 1 + c3 (t - 1)^3 + c1 (t - 1)^2, with c1 = 1.9 and c3 = c1 + 1.</summary>
        public static Curve Back { get; } = new(false, true, 0f, 0f, 1f, 1f);

        /// <summary>A CSS cubic-bezier through these control points.</summary>
        public static Curve Bezier(float x1, float y1, float x2, float y2) => new(false, false, x1, y1, x2, y2);

        /// <summary>The curve's value at this share of time.</summary>
        public float At(float x)
        {
            if (_linear)
            {
                return x;
            }

            if (_back)
            {
                const float c1 = 1.9f;
                const float c3 = c1 + 1f;
                float u = x - 1f;
                return 1f + (c3 * u * u * u) + (c1 * u * u);
            }

            if (x <= 0f)
            {
                return 0f;
            }

            if (x >= 1f)
            {
                return 1f;
            }

            float low = 0f;
            float high = 1f;
            float t = x;
            for (int step = 0; step < 18; step++)
            {
                float value = (((_ax * t) + _bx) * t + _cx) * t;
                if (Mathf.Abs(value - x) < 1e-5f)
                {
                    break;
                }

                if (value < x)
                {
                    low = t;
                }
                else
                {
                    high = t;
                }

                t = (low + high) / 2f;
            }

            return (((_ay * t) + _by) * t + _cy) * t;
        }
    }
}
