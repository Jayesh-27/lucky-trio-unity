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
        private float flashTime;
        private bool changing;

        public void Refresh(CabinetView view, int bet)
        {
            if (current == view && stake == bet) return;
            current = view;
            stake = bet;
            flashTime = Time.unscaledTime;
            changing = true;
            foreach (var row in rows)
            {
                foreach (var icon in row.icons) icon.sprite = view.ArtFor(row.symbol);
                int award = bet * Paytable.Multiplier(row.symbol);
                row.award.fontSize = award >= 10000 ? 36 : 43;
                row.award.text = award.ToString();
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
            lit.award.color = new Color32(255, 218, 131, 255);
            lit = null;
        }

        private void Update()
        {
            if (changing)
            {
                float progress = (Time.unscaledTime - flashTime) / 0.35f;
                changing = progress < 1;
                float pop = changing ? Mathf.Sin(Mathf.PI * progress) : 0;
                foreach (var row in rows) row.award.rectTransform.localScale = Vector3.one * (1 + 0.15f * pop);
            }
            if (lit == null) return;
            float beat = 0.5f + 0.5f * Mathf.Cos(Time.unscaledTime * 10);
            lit.background.color = new Color(1, 0.58f, 0.09f, 0.52f + 0.48f * beat);
            lit.award.color = Color.Lerp(new Color(1, .86f, .48f), Color.white, beat);
            lit.group.localScale = Vector3.one * (1.01f + 0.035f * beat);
        }
    }
}
