using UnityEngine;
using UnityEngine.UI;

namespace LuckyTrio
{
    /// <summary>Each strip of the artwork rotates around the same horizontal axle.</summary>
    public sealed class ReelGlyph : Image
    {
        private const int Bands = 40;
        private Vector2 effects;
        private float centre, arc, radius, perspective, faceWidth;

        public void SetRoll(float offset, float pitch, float windowHeight, float size, float blur, float shine)
        {
            var next = new Vector2(blur, shine);
            // A shorter angular pitch lets Classic show the adjacent symbols.
            bool stacked = pitch < windowHeight * .75f;
            float step = stacked ? .68f : 1.43f;
            float angle = offset * step;
            float span = step * size / pitch;
            if (effects == next && centre == angle && arc == span) return;
            effects = next;
            centre = angle;
            arc = span;
            perspective = stacked ? .34f : .88f;
            // The projected silhouette lies just beyond the lip of the window.
            radius = windowHeight * .535f * Mathf.Sqrt(1 + 2 * perspective);
            // Compensate for the projected arc length at the centre line.
            // Preserve the original proportions without scaling the entire stage.
            faceWidth = size * (stacked ? 1.03f : 1.14f);
            rectTransform.anchoredPosition = new Vector2(0, Project(Mathf.Clamp(centre, -Horizon, Horizon)));
            SetVerticesDirty();
        }

        private float Horizon => Mathf.Acos(perspective / (1 + perspective));
        private float Scale(float angle) => 1 / (1 + perspective * (1 - Mathf.Cos(angle)));
        private float Project(float angle) => radius * Mathf.Sin(angle) * Scale(angle);

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (!sprite || arc <= 0) return;
            float limit = Horizon;
            float bottom = Mathf.Max(-limit, centre - arc * .5f);
            float top = Mathf.Min(limit, centre + arc * .5f);
            if (bottom >= top) return;

            var uv = UnityEngine.Sprites.DataUtility.GetOuterUV(sprite);
            var vertex = UIVertex.simpleVert;
            vertex.uv1 = effects;
            float origin = rectTransform.anchoredPosition.y;
            for (int i = 0; i <= Bands; i++)
            {
                // Clip at the tangent rather than folding the back of the drum forward.
                float angle = Mathf.Lerp(bottom, top, i / (float)Bands);
                float t = (angle - centre) / arc + .5f;
                float y = Project(angle) - origin;
                float halfWidth = faceWidth * .5f * Scale(angle);
                float depth = 1 - Mathf.Cos(angle);
                Color lit = color;
                lit.r *= 1 - .58f * depth;
                lit.g *= 1 - .77f * depth;
                lit.b *= 1 - .92f * depth;
                vertex.color = lit;
                for (int side = 0; side < 2; side++)
                {
                    vertex.position = new Vector3(side == 0 ? -halfWidth : halfWidth, y);
                    vertex.uv0 = new Vector2(side == 0 ? uv.x : uv.z, Mathf.Lerp(uv.y, uv.w, t));
                    mesh.AddVert(vertex);
                }
                if (i == 0) continue;
                int row = i * 2;
                mesh.AddTriangle(row - 2, row, row + 1);
                mesh.AddTriangle(row - 2, row + 1, row - 1);
            }
        }
    }
}
