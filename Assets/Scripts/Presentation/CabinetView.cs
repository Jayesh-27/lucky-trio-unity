using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace LuckyTrio
{
    public sealed class CabinetView : MonoBehaviour
    {
        [SerializeField] private ReelView[] reels;
        [SerializeField] private Text credits, bet;
        [SerializeField] private Marquee marquee;
        [SerializeField] private Button spin, decrease, increase, lever;
        [SerializeField] private CabinetLights lights;
        private int lastCredits = -1;
        private int lastCounted;

        public string Message => marquee.Message;
        public Sprite ArtFor(Symbol symbol) => reels[0].ArtFor(symbol);
        public bool Stopped => reels[0].Stopped && reels[1].Stopped && reels[2].Stopped;
        public Symbol Center(int reel) => reels[reel].Center;

        public void Bind(Action play, Action<int> adjust)
        {
            if (spin.targetGraphic is RawImage) spin.gameObject.AddComponent<SpinFace>();
            spin.onClick.AddListener(() => play());
            if (lever != null) lever.onClick.AddListener(() => play());
            decrease.onClick.AddListener(() => adjust(-1));
            increase.onClick.AddListener(() => adjust(1));
            EventTrigger hover = spin.gameObject.AddComponent<EventTrigger>();
            BindHover(hover, EventTriggerType.PointerEnter, true);
            BindHover(hover, EventTriggerType.PointerExit, false);
        }

        private void BindHover(EventTrigger trigger, EventTriggerType type, bool active)
        {
            var entry = new EventTrigger.Entry { eventID = type };
            entry.callback.AddListener(_ => lights.Hover(active));
            trigger.triggers.Add(entry);
        }

        public void Display(Symbol left, Symbol middle, Symbol right)
        {
            reels[0].Display(0, left);
            reels[1].Display(1, middle);
            reels[2].Display(2, right);
        }

        public void SetControls(bool enabled)
        {
            spin.interactable = decrease.interactable = increase.interactable = enabled;
            if (lever != null) lever.interactable = enabled;
        }

        public void SetCredits(int amount)
        {
            if (lastCredits == amount) return;
            lastCredits = amount;
            credits.text = amount.ToString("N0", CultureInfo.InvariantCulture);
        }

        public void SetBet(int amount) => bet.text = amount.ToString(CultureInfo.InvariantCulture);
        public void Show(string message) => marquee.Show(message);

        public void Begin(Spin result, bool preview)
        {
            SetControls(false);
            Show(preview ? "PREVIEW SPIN" : "GOOD LUCK");
            lights.Begin();
            for (int i = 0; i < reels.Length; i++) reels[i].StartSpin(result[i]);
        }

        public void Advance(float seconds, CabinetAudio sound)
        {
            for (int i = 0; i < reels.Length; i++)
            {
                if (!reels[i].Advance(seconds)) continue;
                sound.Land();
                lights.Strike(i);
            }
        }

        public void Finish(int award, bool preview = false)
        {
            bool win = preview || award > 0;
            lights.Finish(win);
            lastCounted = -1;
            Show(preview ? "PREVIEW WIN" : win ? "WINNER!" : "NO MATCH");
        }

        public void Pulse(float seconds, int counted, bool preview)
        {
            if (!preview && counted > 0 && lastCounted != counted)
            {
                Show("WON +" + counted);
                lastCounted = counted;
            }
            float settle = Mathf.Clamp01((CabinetLights.ShowDuration - seconds) / 0.4f);
            float beat = Mathf.Sin(Mathf.PI * Mathf.Clamp01((seconds - 4.62f) / 0.52f));
            marquee.rectTransform.localScale = Vector3.one * (1 + 0.12f * beat);
            for (int i = 0; i < reels.Length; i++)
            {
                float local = seconds - i * 0.35f;
                float bounce = Mathf.Sin(Mathf.PI * Mathf.Clamp01(local / 0.64f));
                float ripple = 0.5f - 0.5f * Mathf.Cos(8.6f * local);
                float glow = local < 0 ? 0 : Mathf.Repeat(local / 0.79f, 1.65f);
                float size = 0.17f * bounce + 0.065f * ripple + 0.09f * beat;
                reels[i].Celebrate(size * settle, glow < 1 && settle > 0 ? glow : 0);
            }
        }

        public void EndShow()
        {
            foreach (var reel in reels) reel.Celebrate(0, 0);
            marquee.rectTransform.localScale = Vector3.one;
            lights.EndShow();
        }
    }
}
