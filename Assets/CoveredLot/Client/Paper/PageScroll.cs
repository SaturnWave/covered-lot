using System;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
using PuzzleCore;
using UnityEngine;
using UnityEngine.UIElements;

namespace CoveredLot.Client.Paper
{
    /// <summary>
    /// The part of a page that scrolls under the page's bar and runs off the window's foot. What lies on it may show past its
    /// place at the sides and down to the window's edge, and a little over its head while it stands at its top, where the
    /// corner of a turned ticket and its shadow reach; scrolled, it passes under the bar's foot.
    /// </summary>
    public sealed class PageScroll : VisualElement
    {
        /// <summary>How far over its place the page shows while it stands at its top: less than would reach the bar's words.</summary>
        private const float HeadRoom = 20f;

        /// <summary>What cuts the page off, which moves as the page leaves its top, while the scroll in it stays where it is.</summary>
        private readonly VisualElement _window = Classed.Element(StyleNames.PageScrollWindow, PickingMode.Ignore);
        private readonly ScrollView _scroll = new(ScrollViewMode.Vertical);

        /// <summary>Where the page is to stand once it is laid out; None as soon as it is.</summary>
        private Option<float> _returnsTo;

        /// <summary>Whether a part of the page runs on past its place, and how high that part was when it was last laid out.</summary>
        private bool _runsOn;
        private readonly FollowedSize _past = new();

        /// <param name="scrolled">Is told whenever the page has been scrolled; null on a page where nothing else moves with it.</param>
        public PageScroll(Action? scrolled = null)
        {
            AddToClassList(StyleNames.PageScroll);
            pickingMode = PickingMode.Ignore;
            _scroll.AddToClassList(StyleNames.PageScrollView);
            _scroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            _scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            _scroll.contentContainer.style.paddingTop = HeadRoom;
            _scroll.verticalScroller.valueChanged += _ =>
            {
                CutUnderTheBar();
                scrolled?.Invoke();
            };
            _scroll.contentViewport.RegisterCallback<GeometryChangedEvent>(_ =>
            {
                FillThePlace();
                Return();
            });
            _scroll.contentContainer.RegisterCallback<GeometryChangedEvent>(_ => Return());
            _scroll.Add(Page);
            _window.Add(_scroll);
            Add(_window);
            CutUnderTheBar();
        }

        /// <summary>What scrolls: at least as high as its place, so that a short page can fill it.</summary>
        public VisualElement Page { get; } = Classed.Element(StyleNames.PageScrollPage, PickingMode.Ignore);

        /// <summary>How far down the page is scrolled.</summary>
        public float Place => _scroll.scrollOffset.y;

        public void ScrollToTheTop()
        {
            _returnsTo = Option.None<float>();
            _scroll.scrollOffset = Vector2.zero;
        }

        /// <summary>
        /// Scrolls down to this place for a player who comes back to the page. While it was hidden the page had no height, and
        /// has none until it is laid out again, so it is scrolled then.
        /// </summary>
        public void ReturnTo(float place) => _returnsTo = Option.Some(place);

        /// <summary>Lets the page show this far past its place: to its left, and by the column's own padding to its right and under it.</summary>
        public void Reach(float left, ColumnPadding padding) => Reach(left, right: padding.Right.Value, foot: padding.Bottom.Value);

        /// <summary>Lets the page show this far past its place, to its left, to its right and under it.</summary>
        public void Reach(float left, float right, float foot)
        {
            _window.style.left = -left;
            _window.style.right = -right;
            _window.style.bottom = -foot;
            _scroll.contentContainer.style.paddingLeft = left;
            _scroll.contentContainer.style.paddingRight = right;
            _scroll.contentContainer.style.paddingBottom = foot;
            FillThePlace();
        }

        /// <summary>
        /// Lets this part of the page run on past its place, so that the rest fills the place as if the part were not there.
        /// None for a page that is all to fill it.
        /// </summary>
        public void RunOn(Option<VisualElement> part)
        {
            _runsOn = part.HasValue;
            if (part.TryGet(out VisualElement? past))
            {
                // Until it is laid out it counts as high as the last one was: the page is printed anew with one like it.
                past.RegisterCallback<GeometryChangedEvent>(_ =>
                {
                    if (_past.Follow(past.layout.size))
                    {
                        FillThePlace();
                    }
                });
            }

            FillThePlace();
        }

        /// <summary>
        /// Laying the page out takes several passes, as its sentences find their lines and its tickets their heights: it is
        /// scrolled in each of them, and the next frame's update ends that.
        /// </summary>
        private void Return()
        {
            if (_returnsTo.TryGet(out float place) && _scroll.contentContainer.layout.height > 0f)
            {
                _scroll.scrollOffset = new Vector2(0f, place);
                _scroll.schedule.Execute(() => _returnsTo = Option.None<float>());
            }
        }

        private void CutUnderTheBar()
        {
            float over = Mathf.Clamp(HeadRoom - _scroll.scrollOffset.y, 0f, HeadRoom);
            _window.style.top = -over;
            _scroll.style.top = over - HeadRoom;
        }

        private void FillThePlace()
        {
            float place = _scroll.contentViewport.layout.height - HeadRoom - _scroll.contentContainer.resolvedStyle.paddingBottom;
            if (place > 0f)
            {
                Page.style.minHeight = place + (_runsOn ? _past.Value.y : 0f);
            }
        }
    }
}
