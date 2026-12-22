using UnityEngine;
using UnityEngine.UI;

namespace LuckyTrio
{
    /// <summary>Wrap the artwork around a cylindrical drum in horizontal strips.</summary>
    public sealed class ReelGlyph : Image
    {
        private const int Bands = 28;
        private Vector2 effects;
        private float offset, height;

        public void SetEffects(float blur, float shine, float position, float fraction)
        {
            var next = new Vector2(blur, shine);
            if (effects == next && position == offset && height == fraction) return;
            effects = next;
            offset = position;
            height = fraction;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (!sprite) return;
            Rect bounds = rectTransform.rect;
            var uv = UnityEngine.Sprites.DataUtility.GetOuterUV(sprite);
            var vertex = UIVertex.simpleVert;
            vertex.uv1 = effects;
            // Project each strip around the payline. Far edges compress vertically
            // and recede in perspective as they roll into the top and bottom shadows.
            float bend = height * 1.85f;
            float centre = Mathf.Clamp(offset * 1.15f, -.65f, .65f);
            for (int i = 0; i <= Bands; i++)
            {
                float t = i / (float)Bands;
                float angle = centre + (t - .5f) * bend;
                float depth = 1 - Mathf.Cos(angle);
                float y = bend > 0 ? (Mathf.Sin(angle) - Mathf.Sin(centre)) / bend : t - .5f;
                float halfWidth = bounds.width * .5f * (1 - .25f * depth);
                Color lit = color;
                lit.r *= 1 - .38f * depth;
                lit.g *= 1 - .54f * depth;
                lit.b *= 1 - .64f * depth;
                vertex.color = lit;
                for (int side = 0; side < 2; side++)
                {
                    vertex.position = new Vector3(side == 0 ? -halfWidth : halfWidth, bounds.height * y);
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
