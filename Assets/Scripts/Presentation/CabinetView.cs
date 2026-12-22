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

        public string Message => marquee.Message;
        public Sprite ArtFor(Symbol symbol) => reels[0].ArtFor(symbol);
        public bool Stopped => reels[0].Stopped && reels[1].Stopped && reels[2].Stopped;
        public Symbol Center(int reel) => reels[reel].Center;

        public void Bind(Action play, Action<int> adjust)
        {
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
            Show(preview ? "PREVIEW WIN" : win ? "WIN +" + award : "NO MATCH");
        }

        public void Pulse(float seconds)
        {
            for (int i = 0; i < reels.Length; i++)
            {
                float t = Mathf.Clamp01((seconds - i * 0.51f) / 1.02f);
                float sine = Mathf.Sin(t * Mathf.PI);
                reels[i].Celebrate(0.095f * sine * sine, t < 1 ? t : 0);
            }
        }
    }
}
