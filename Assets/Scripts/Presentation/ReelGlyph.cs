using UnityEngine;
using UnityEngine.UI;

namespace LuckyTrio
{
    /// <summary>Pass per-cell motion through UV1 without allocating a material per symbol.</summary>
    public sealed class ReelGlyph : Image
    {
        private Vector2 effects;

        public void SetEffects(float blur, float shine)
        {
            var next = new Vector2(blur, shine);
            if (effects == next) return;
            effects = next;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            base.OnPopulateMesh(mesh);
            var vertex = new UIVertex();
            for (int i = 0; i < mesh.currentVertCount; i++)
            {
                mesh.PopulateUIVertex(ref vertex, i);
                vertex.uv1 = effects;
                mesh.SetUIVertex(vertex, i);
            }
        }
    }
}
