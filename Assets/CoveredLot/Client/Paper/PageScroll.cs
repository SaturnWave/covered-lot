using System;
using CoveredLot.Core.Layout;
using CoveredLot.Core.Pictures;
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
            _scroll.contentViewport.RegisterCallback<GeometryChangedEvent>(_ => FillThePlace());
            _scroll.Add(Page);
            _window.Add(_scroll);
            Add(_window);
            CutUnderTheBar();
        }

        /// <summary>What scrolls: at least as high as its place, so that a short page can fill it.</summary>
        public VisualElement Page { get; } = Classed.Element(StyleNames.PageScrollPage, PickingMode.Ignore);

        public void ScrollToTheTop() => _scroll.scrollOffset = Vector2.zero;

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
                Page.style.minHeight = place;
            }
        }
    }
}
