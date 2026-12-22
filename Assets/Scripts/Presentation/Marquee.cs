using UnityEngine;
using UnityEngine.UI;

namespace LuckyTrio
{
    /// <summary>Single mesh of warm bulbs. Each byte describes one vertical strip of seven LEDs.</summary>
    public sealed class Marquee : MaskableGraphic
    {
        private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789+-! .";
        private static readonly byte[,] Letters =
        {
            {126,9,9,9,126},{127,73,73,73,54},{62,65,65,65,34},{127,65,65,34,28},
            {127,73,73,73,65},{127,9,9,9,1},{62,65,73,73,122},{127,8,8,8,127},
            {65,65,127,65,65},{32,64,64,64,63},{127,8,20,34,65},{127,64,64,64,64},
            {127,2,12,2,127},{127,4,8,16,127},{62,65,65,65,62},{127,9,9,9,6},
            {62,65,81,33,94},{127,9,25,41,70},{38,73,73,73,50},{1,1,127,1,1},
            {63,64,64,64,63},{31,32,64,32,31},{63,64,56,64,63},{99,20,8,20,99},
            {3,4,120,4,3},{97,81,73,69,67},
            {62,81,73,69,62},{0,66,127,64,0},{98,81,73,73,70},{34,65,73,73,54},
            {24,20,18,127,16},{39,69,69,69,57},{62,73,73,73,50},{1,113,9,5,3},
            {54,73,73,73,54},{38,73,73,73,62},
            {8,8,62,8,8},{8,8,8,8,8},{0,0,95,0,0},{0,0,0,0,0},{0,0,64,0,0}
        };

        [SerializeField] private Texture2D bulb;
        [SerializeField] private string message = "MATCH 3 TO WIN";
        public override Texture mainTexture => bulb != null ? bulb : Texture2D.whiteTexture;
        public string Message => message;

        public void Show(string text)
        {
            if (message == text) return;
            message = text;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (string.IsNullOrEmpty(message)) return;
            Rect bounds = rectTransform.rect;
            int columns = message.Length * 6 - 1;
            float pitch = Mathf.Min(bounds.width / columns, bounds.height / 7.0f);
            float r = pitch * 1.04f;
            for (int i = 0; i < message.Length; i++)
            {
                int glyph = Alphabet.IndexOf(message[i]);
                if (glyph < 0) continue;
                for (int col = 0; col < 5; col++)
                for (int row = 0; row < 7; row++)
                {
                    if ((Letters[glyph, col] & (1 << row)) == 0) continue;
                    float x = (i * 6 + col - (columns - 1) * 0.5f) * pitch;
                    float y = (3 - row) * pitch;
                    int n = mesh.currentVertCount;
                    mesh.AddVert(new Vector3(x-r, y-r), color, new Vector2(0, 0));
                    mesh.AddVert(new Vector3(x-r, y+r), color, new Vector2(0, 1));
                    mesh.AddVert(new Vector3(x+r, y+r), color, new Vector2(1, 1));
                    mesh.AddVert(new Vector3(x+r, y-r), color, new Vector2(1, 0));
                    mesh.AddTriangle(n, n+1, n+2);
                    mesh.AddTriangle(n, n+2, n+3);
                }
            }
        }
    }
}
