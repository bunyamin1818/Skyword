using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Skyword.UI
{
    [RequireComponent(typeof(CanvasRenderer))]
    public class LineGraphic : MaskableGraphic
    {
        public float width = 10f;
        public List<Vector2> points = new List<Vector2>();
        public bool capEnds = true;
        public bool nodes;
        public int nodeCount;

        public void SetPoints(List<Vector2> value)
        {
            points = value ?? new List<Vector2>();
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (points == null || points.Count == 0)
                return;
            Color32 c = color;
            for (int i = 0; i < points.Count - 1; i++)
            {
                Vector2 a = points[i];
                Vector2 b = points[i + 1];
                Vector2 delta = b - a;
                if (delta.sqrMagnitude < 0.0001f)
                    continue;
                Vector2 n = new Vector2(-delta.y, delta.x).normalized * (width * 0.5f);
                int start = vh.currentVertCount;
                vh.AddVert(a - n, c, Vector2.zero);
                vh.AddVert(a + n, c, Vector2.zero);
                vh.AddVert(b + n, c, Vector2.zero);
                vh.AddVert(b - n, c, Vector2.zero);
                vh.AddTriangle(start, start + 1, start + 2);
                vh.AddTriangle(start, start + 2, start + 3);
            }
            if (nodes)
            {
                for (int i = 0; i < Mathf.Min(nodeCount, points.Count); i++)
                {
                    AddDisc(vh, points[i], 7, Color.Lerp(color, Color.white, .12f));
                    AddDisc(vh, points[i], 3.5f, Color.white);
                }
                return;
            }
            if (capEnds)
            {
                AddDisc(vh, points[0], width * 0.5f, c);
                AddDisc(vh, points[points.Count - 1], width * 0.5f, c);
            }
            for (int i = 1; i < points.Count - 1; i++)
                AddDisc(vh, points[i], width * 0.5f, c);
        }

        private void AddDisc(VertexHelper vh, Vector2 center, float radius, Color32 c)
        {
            const int segments = 12;
            int start = vh.currentVertCount;
            vh.AddVert(center, c, Vector2.zero);
            for (int i = 0; i <= segments; i++)
            {
                float a = Mathf.PI * 2f * i / segments;
                vh.AddVert(center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius, c, Vector2.zero);
            }
            for (int i = 0; i < segments; i++)
                vh.AddTriangle(start, start + 1 + i, start + 2 + i);
        }
    }
}
