using UnityEngine;
using UnityEngine.UI;

namespace LuckyTrio
{
    /// <summary>Mask the original face to its curved bezel for both hit testing and tint.</summary>
    [RequireComponent(typeof(RawImage))]
    public sealed class SpinFace : BaseMeshEffect, ICanvasRaycastFilter
    {
        private const int Segments = 96;
        private const float RadiusX = 194, RadiusY = 67, Offset = 6;

        public bool IsRaycastLocationValid(Vector2 screen, Camera cam)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                graphic.rectTransform, screen, cam, out Vector2 p)) return false;
            return Mathf.Pow(Mathf.Abs(p.x / RadiusX), 2.5f)
                + Mathf.Pow(Mathf.Abs((p.y - Offset) / RadiusY), 2.5f) <= 1;
        }

        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive()) return;
            Rect area = graphic.rectTransform.rect;
            Rect uv = ((RawImage)graphic).uvRect;
            mesh.Clear();
            void Point(float x, float y, float alpha)
            {
                var pos = new Vector2(x, y + Offset);
                var color = graphic.color;
                color.a *= alpha;
                mesh.AddVert(pos, color, Rect.NormalizedToPoint(uv, Rect.PointToNormalized(area, pos)));
            }
            Point(0, 0, 1);
            for (int i = 0; i <= Segments; i++)
            {
                float angle = 2 * Mathf.PI * i / Segments;
                float x = Curve(Mathf.Cos(angle)) * RadiusX;
                float y = Curve(Mathf.Sin(angle)) * RadiusY;
                Point(x * .96f, y * .94f, 1);
                Point(x, y, 0);
                if (i == 0) continue;
                int last = i * 2;
                mesh.AddTriangle(0, last + 1, last - 1);
                mesh.AddTriangle(last - 1, last + 1, last);
                mesh.AddTriangle(last, last + 1, last + 2);
            }
        }

        private static float Curve(float t) => Mathf.Sign(t) * Mathf.Pow(Mathf.Abs(t), .8f);
    }
}
