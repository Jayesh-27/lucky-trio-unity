using System;
using UnityEngine;
using UnityEngine.UI;

namespace LuckyTrio
{
    /// <summary>The four visible equations always use the same table as Spin.</summary>
    public sealed class PayoutBoard : MonoBehaviour
    {
        [Serializable]
        private class Row
        {
            public Symbol symbol;
            public Image[] icons;
            public Text award;
            public Image background;
            public RectTransform group;
        }

        [SerializeField] private Row[] rows;
        private int stake;
        private CabinetView current;
        private Row lit;
        private float flashTime = -10f;

        public void Refresh(CabinetView view, int bet)
        {
            if (current == view && stake == bet) return;
            current = view;
            stake = bet;
            flashTime = Time.unscaledTime;
            foreach (var row in rows)
            {
                foreach (var icon in row.icons) icon.sprite = view.ArtFor(row.symbol);
                row.award.text = (bet * Paytable.Multiplier(row.symbol)).ToString();
            }
        }

        public void Highlight(Symbol symbol)
        {
            foreach (var row in rows)
                if (row.symbol == symbol) lit = row;
        }

        public void Clear()
        {
            if (lit == null) return;
            lit.group.localScale = Vector3.one;
            lit.background.color = Color.clear;
            lit = null;
        }

        private void Update()
        {
            float sinceBet = Time.unscaledTime - flashTime;
            if (sinceBet < 0.6f)
            {
                float pop = Mathf.Sin(Mathf.PI * Mathf.Clamp01(sinceBet / 0.35f));
                foreach (var row in rows) row.award.rectTransform.localScale = Vector3.one * (1 + 0.15f * pop);
            }
            if (lit == null) return;
            float beat = 0.5f + 0.5f * Mathf.Cos(Time.unscaledTime * 10);
            lit.background.color = new Color(1, 0.63f, 0.15f, 0.18f + 0.24f * beat);
            lit.group.localScale = Vector3.one * (1.01f + 0.035f * beat);
        }
    }
}
