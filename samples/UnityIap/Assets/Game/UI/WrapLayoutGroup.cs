using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Sample.Game.UI
{
    /// <summary>
    /// A layout group that lays its children out left to right at their preferred sizes and starts a new row when
    /// the next one would not fit: the debug screen's toolbar, which has more buttons than one row holds once the
    /// labels get long. uGUI's own groups only ever scroll or squeeze.
    /// </summary>
    public sealed class WrapLayoutGroup : LayoutGroup
    {
        [SerializeField] float spacingX = 8f;
        [SerializeField] float spacingY = 8f;

        readonly List<Rect> placed = new List<Rect>();
        float contentHeight;

        public override void CalculateLayoutInputHorizontal()
        {
            base.CalculateLayoutInputHorizontal();
            float widest = 0f;
            float total = 0f;
            for (int i = 0; i < rectChildren.Count; i++)
            {
                float width = LayoutUtility.GetPreferredWidth(rectChildren[i]);
                widest = Mathf.Max(widest, width);
                total += width + (i > 0 ? spacingX : 0f);
            }

            // Wants the whole row, takes what it is given and wraps.
            SetLayoutInputForAxis(widest + padding.horizontal, total + padding.horizontal, 1f, 0);
        }

        public override void CalculateLayoutInputVertical()
        {
            Arrange(rectTransform.rect.width);
            SetLayoutInputForAxis(contentHeight, contentHeight, -1f, 1);
        }

        public override void SetLayoutHorizontal()
        {
            Arrange(rectTransform.rect.width);
            for (int i = 0; i < rectChildren.Count; i++)
            {
                SetChildAlongAxis(rectChildren[i], 0, placed[i].x, placed[i].width);
            }
        }

        public override void SetLayoutVertical()
        {
            for (int i = 0; i < rectChildren.Count && i < placed.Count; i++)
            {
                SetChildAlongAxis(rectChildren[i], 1, placed[i].y, placed[i].height);
            }
        }

        /// <summary>
        /// Rows of children at their preferred sizes, each child centred in its row's height.
        /// </summary>
        void Arrange(float width)
        {
            placed.Clear();
            float limit = width - padding.horizontal;
            float x = padding.left;
            float y = padding.top;
            float rowHeight = 0f;
            int rowStart = 0;

            for (int i = 0; i < rectChildren.Count; i++)
            {
                float w = LayoutUtility.GetPreferredWidth(rectChildren[i]);
                float h = LayoutUtility.GetPreferredHeight(rectChildren[i]);
                if (i > rowStart && x + w > padding.left + limit + 0.01f)
                {
                    CentreRow(rowStart, i, rowHeight);
                    y += rowHeight + spacingY;
                    x = padding.left;
                    rowHeight = 0f;
                    rowStart = i;
                }

                placed.Add(new Rect(x, y, w, h));
                x += w + spacingX;
                rowHeight = Mathf.Max(rowHeight, h);
            }

            CentreRow(rowStart, rectChildren.Count, rowHeight);
            contentHeight = (rectChildren.Count > 0 ? y + rowHeight : 0f) + padding.bottom;
        }

        void CentreRow(int from, int to, float rowHeight)
        {
            for (int i = from; i < to; i++)
            {
                Rect r = placed[i];
                placed[i] = new Rect(r.x, r.y + (rowHeight - r.height) / 2f, r.width, r.height);
            }
        }
    }
}
