using UnityEngine;
using UnityEngine.UI;

namespace LuckyTrio
{
    /// <summary>Pass local speed through UV1 so all cells can share one blur material.</summary>
    public sealed class ReelGlyph : Image
    {
        private float blur;

        public void SetBlur(float amount)
        {
            if (Mathf.Approximately(blur, amount)) return;
            blur = amount;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            base.OnPopulateMesh(mesh);
            var vertex = new UIVertex();
            for (int i = 0; i < mesh.currentVertCount; i++)
            {
                mesh.PopulateUIVertex(ref vertex, i);
                vertex.uv1.x = blur;
                mesh.SetUIVertex(vertex, i);
            }
        }
    }
}
