using UnityEngine;

namespace LuckyTrio
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class ReelView : MonoBehaviour
    {
        [SerializeField] private ReelTiming timing;
        [SerializeField] private Sprite[] symbols;
        [SerializeField] private ReelGlyph[] cells;
        [SerializeField] private float pitch = 336;
        [SerializeField] private float symbolSize = 272;

        private int order;
        private int origin;
        private int travel;
        private bool struck;
        public Symbol Center { get; private set; }
        public Sprite ArtFor(Symbol symbol) => symbols[(int)symbol];
        public bool Stopped { get; private set; }

        public void Display(int index, Symbol initial)
        {
            order = index;
            origin = (int)initial;
            travel = 0;
            Stopped = true;
            Draw(0, 0);
        }

        // A whole number of extra turns gives variety without swapping the result
        // at the last moment. The repeating strip is continuous between spins.
        public void StartSpin(Symbol target)
        {
            origin = (int)Center;
            int minimum = 12 + order * 7;
            travel = minimum + Mod4((int)target - origin - minimum);
            Stopped = false;
            struck = false;
            Draw(0, 0);
        }

        public bool Advance(float elapsed)
        {
            if (Stopped) return false;
            float position = timing.Position(elapsed, order, travel, out float speed);
            Draw(position, speed);
            Stopped = elapsed >= timing.Duration(order);
            if (struck || elapsed < timing.Impact(order)) return false;
            struck = true;
            return true;
        }

        public void Celebrate(float intensity, float shine) => Draw(travel, 0, intensity, shine);

        private static int Mod4(int value) => (value % 4 + 4) % 4;

        private void Draw(float position, float speed, float pulse = 0f, float shine = 0f)
        {
            int nearest = Mathf.RoundToInt(position);
            Center = (Symbol)Mod4(origin + nearest);
            for (int i = 0; i < cells.Length; i++)
            {
                int step = nearest + i - cells.Length / 2;
                float offset = step - position;
                var cell = cells[i];
                int symbol = Mod4(origin + step);
                cell.sprite = symbols[symbol];
                float edge = Mathf.Clamp01(Mathf.Abs(offset) * pitch / RectHeight);
                // Leave a flat shoulder around the payline. Tiny residual
                // changes in rect size can otherwise be coalesced by Unity.
                float squash = edge < 0.012f ? 1f : 1 - edge * edge * 0.34f;
                float factor = symbol == (int)Symbol.Bars ? 0.87f : 1;
                float size = symbolSize * factor * (1 + (step == nearest ? pulse : 0));
                cell.rectTransform.sizeDelta = new Vector2(size, size * squash);
                cell.rectTransform.anchoredPosition = new Vector2(0, offset * pitch);
                cell.SetEffects(Mathf.Clamp01(speed / 13f), step == nearest ? shine : 0, offset, size / pitch);
                cell.color = Color.Lerp(Color.white, new Color(0.61f, 0.50f, 0.42f, 0.72f), edge * edge);
            }
        }

        private float RectHeight => ((RectTransform)transform).rect.height;
    }
}
