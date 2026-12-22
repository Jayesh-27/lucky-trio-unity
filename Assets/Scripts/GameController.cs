using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LuckyTrio
{
    /// <summary>Coordinates input, reels and settlement. Coordinates the cabinet and virtual-credit session.</summary>
    public sealed class GameController : MonoBehaviour
    {
        // The fullscreen control lives outside the Unity canvas. Notify it only
        // when opening or closing a modal, including the refill dialog.
#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void LuckyTrioSetModal(int open);
#endif
        private static void SetBrowserModal(bool open)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            LuckyTrioSetModal(open ? 1 : 0);
#endif
        }

        private enum Phase { Ready, Spinning, Reward, Rules, Depleted }
        [SerializeField] private PayoutBoard board;
        [SerializeField] private CabinetView view;
        [SerializeField] private CabinetAudio sound;
        [SerializeField] private Button payouts, mute, close, refill;
        [SerializeField] private Graphic muteGlow;
        [SerializeField] private GameObject muteSlash;
        [SerializeField] private CanvasGroup rules, outOfCredits;
        [SerializeField] private Text[] prizeLabels;
        [SerializeField] private Image[] prizeIcons;

        private SlotSession game;
        private Phase phase;
        private Spin spin;
        private float started;
        private float panelOpened;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            game = new SlotSession(new System.Random(System.Guid.NewGuid().GetHashCode()));
            view.Bind(Play, AdjustBet);
            payouts.onClick.AddListener(OpenRules);
            close.onClick.AddListener(CloseRules);
            refill.onClick.AddListener(Refill);
            mute.onClick.AddListener(ToggleSound);
            muteGlow.canvasRenderer.SetAlpha(0);
            var hover = mute.gameObject.AddComponent<EventTrigger>();
            AddSoundHover(hover, EventTriggerType.PointerEnter, 1f);
            AddSoundHover(hover, EventTriggerType.PointerExit, 0f);
            rules.gameObject.SetActive(false);
            outOfCredits.gameObject.SetActive(false);
            ResetDisplay();
        }

        private void ResetDisplay()
        {
            view.Display(Symbol.Cherries, Symbol.Seven, Symbol.Bell);
            view.Show("MATCH 3 TO WIN");
            Ready();
        }

        private void Update()
        {
            if (phase == Phase.Spinning)
            {
                view.Advance(Time.unscaledTime - started, sound);
                if (view.Stopped) Land();
            }
            else if (phase == Phase.Reward)
            {
                float elapsed = Time.unscaledTime - started;
                float progress = Mathf.SmoothStep(0, 1, (elapsed - 1.45f) / 3.2f);
                int counted = Mathf.RoundToInt(spin.Payout * progress);
                view.Pulse(elapsed, counted);
                view.SetCredits(game.Credits - spin.Payout + counted);
                if (elapsed >= CabinetLights.ShowDuration) FinishReward();
            }
            else if (phase == Phase.Rules || phase == Phase.Depleted)
            {
                bool showingRules = phase == Phase.Rules;
                CanvasGroup panel = showingRules ? rules : outOfCredits;
                float t = Mathf.Clamp01((Time.unscaledTime - panelOpened) / 0.22f);
                panel.alpha = 1 - (1 - t) * (1 - t);
                panel.transform.GetChild(0).localScale = Vector3.one * (1 - 0.1f * Mathf.Pow(1 - t, 3));
            }
        }

        private void Play()
        {
            if (phase != Phase.Ready || !game.TryBegin(out spin)) return;
            BeginSpin();
        }

        private void BeginSpin()
        {
            phase = Phase.Spinning;
            started = Time.unscaledTime;
            SetNavigation(false);
            view.SetCredits(game.Credits);
            view.Begin(spin);
            sound.StartReels();
        }

        private void Land()
        {
            // Animation and credits read the same immutable result. Never infer a
            // payout from a sprite name or a floating-point transform.
            for (int i = 0; i < 3; i++)
                Debug.Assert(view.Center(i) == spin[i], "Reel stopped off its target");
            if (!game.Settle(spin)) return;
            view.Finish(spin.Payout);
            view.SetBet(game.Bet);
            board.Refresh(view, game.Bet);
            if (spin.Payout > 0)
            {
                BeginReward();
            }
            else if (game.Empty)
            {
                OpenPanel(outOfCredits, Phase.Depleted);
            }
            else Ready();
        }

        private void BeginReward()
        {
            board.Highlight(spin[0]);
            sound.Celebrate();
            phase = Phase.Reward;
            started = Time.unscaledTime;
        }

        private void FinishReward()
        {
            board.Clear();
            view.EndShow();
            Ready();
        }

        private void Ready()
        {
            SetBrowserModal(false);
            phase = Phase.Ready;
            view.SetCredits(game.Credits);
            view.SetBet(game.Bet);
            board.Refresh(view, game.Bet);
            SetNavigation(true);
            view.SetControls(true);
        }

        private void SetNavigation(bool enabled)
        {
            payouts.interactable = enabled;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        private void AdjustBet(int direction)
        {
            if (phase != Phase.Ready) return;
            if (!game.ChangeBet(direction))
            {
                view.Show("MIN BET ONLY");
                return;
            }
            sound.Chime();
            view.SetBet(game.Bet);
            board.Refresh(view, game.Bet);
            view.Show("BET " + game.Bet);
        }

        private void AddSoundHover(EventTrigger hover, EventTriggerType type, float alpha)
        {
            var entry = new EventTrigger.Entry { eventID = type };
            entry.callback.AddListener(_ => muteGlow.CrossFadeAlpha(alpha, .14f, true));
            hover.triggers.Add(entry);
        }

        private void ToggleSound()
        {
            sound.Toggle();
            muteSlash.SetActive(sound.Muted);
        }

        private void OpenPanel(CanvasGroup panel, Phase next)
        {
            SetBrowserModal(true);
            phase = next;
            panelOpened = Time.unscaledTime;
            SetNavigation(false);
            view.SetControls(false);
            panel.alpha = 0;
            panel.gameObject.SetActive(true);
        }

        private void OpenRules()
        {
            if (phase != Phase.Ready) return;
            sound.Click();
            for (int i = 0; i < prizeLabels.Length; i++)
            {
                prizeLabels[i].text = "+" + (game.Bet * Paytable.Multiplier((Symbol)i));
                prizeIcons[i].sprite = view.ArtFor((Symbol)i);
            }
            OpenPanel(rules, Phase.Rules);
        }

        private void CloseRules()
        {
            if (phase != Phase.Rules) return;
            sound.Click();
            rules.gameObject.SetActive(false);
            Ready();
        }

        private void Refill()
        {
            if (phase != Phase.Depleted || !game.Refill()) return;
            sound.Chime();
            outOfCredits.gameObject.SetActive(false);
            ResetDisplay();
        }
    }
}
