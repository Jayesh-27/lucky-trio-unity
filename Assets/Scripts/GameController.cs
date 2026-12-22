using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LuckyTrio
{
    /// <summary>Coordinates input, reels and settlement. Both skins share one session.</summary>
    public sealed class GameController : MonoBehaviour
    {
        // The fullscreen control lives outside the Unity canvas. Notify it only
        // when opening or closing a modal, including preview and refill paths.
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
        [SerializeField] private Button testSwitch, testBadge;
        private Button winButton;
        private Text countdown;
        private bool localPreview;
        [SerializeField] private Text modeLabel, oddsLabel;

        [SerializeField] private CabinetView theatre, classic;
        [SerializeField] private CabinetAudio sound;
        [SerializeField] private Button switchSkin, help, mute, close, refill, previewWin;
        [SerializeField] private Text switchLabel;
        [SerializeField] private GameObject muteSlash;
        [SerializeField] private CanvasGroup rules, outOfCredits;
        [SerializeField] private Text[] prizeLabels;
        [SerializeField] private Image[] prizeIcons;

        private SlotSession game;
        private SlotSession regular;
        private SlotSession testing;
        private CabinetView view;
        private Phase phase;
        private Spin spin;
        private bool preview;
        private Symbol[] previousLine;
        private string previousMessage;
        private float started;
        private float panelOpened;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            regular = new SlotSession(new System.Random(System.Guid.NewGuid().GetHashCode()));
            testing = new SlotSession(new System.Random(System.Guid.NewGuid().GetHashCode()), true);
            game = StartInTestMode() ? testing : regular;
            testSwitch.onClick.AddListener(ToggleTest);
            testBadge.onClick.AddListener(ToggleTest);
            var stage = board.transform.parent;
            localPreview = Application.isEditor || Debug.isDebugBuild ||
                (System.Uri.TryCreate(Application.absoluteURL, System.UriKind.Absolute, out var address)
                 && address.IsLoopback);
            countdown = testBadge.GetComponentInChildren<Text>(true);
            countdown.fontSize = 26;
            winButton = Instantiate(testBadge, stage);
            winButton.name = "Spin for win";
            winButton.transform.SetSiblingIndex(testBadge.transform.GetSiblingIndex());
            var winRect = (RectTransform)winButton.transform;
            winRect.anchoredPosition = new Vector2(1538, -156);
            winRect.sizeDelta = new Vector2(249, 69);
            var winLabel = winButton.GetComponentInChildren<Text>(true);
            winLabel.rectTransform.anchoredPosition = new Vector2(124.5f, -33);
            winLabel.text = "SPIN TO WIN";
            winButton.onClick.AddListener(SpinToWin);
            theatre.Bind(Play, AdjustBet);
            classic.Bind(Play, AdjustBet);
            switchSkin.onClick.AddListener(SwitchSkin);
            help.onClick.AddListener(OpenRules);
            close.onClick.AddListener(CloseRules);
            previewWin.onClick.AddListener(PreviewWin);
            refill.onClick.AddListener(Refill);
            mute.onClick.AddListener(ToggleSound);
            rules.gameObject.SetActive(false);
            outOfCredits.gameObject.SetActive(false);
            classic.gameObject.SetActive(false);
            theatre.gameObject.SetActive(true);
            view = theatre;
            ResetDisplay();
        }

        private static bool StartInTestMode()
        {
            if (!System.Uri.TryCreate(Application.absoluteURL, System.UriKind.Absolute, out var url))
                return false;
            return System.Array.IndexOf(url.Query.TrimStart('?').Split('&'), "test=1") >= 0;
        }

        private void ToggleTest()
        {
            if (phase != Phase.Ready && phase != Phase.Rules) return;
            sound.Click();
            rules.gameObject.SetActive(false);
            game = game.TestMode ? regular : testing;
            ResetDisplay();
        }

        private void ResetDisplay()
        {
            view.Display(Symbol.Cherries, Symbol.Seven, Symbol.Bell);
            testBadge.gameObject.SetActive(game.TestMode);
            winButton.gameObject.SetActive(localPreview || game.TestMode);
            modeLabel.text = game.TestMode ? "NORMAL PLAY" : "TEST MODE";
            oddsLabel.text = game.TestMode
                ? "Test mode   /   Every third spin wins   /   Separate credits"
                : "1 in 6 wins   /   Virtual credits only";
            view.Show(game.TestMode ? "TEST MODE" : "MATCH 3 TO WIN");
            Ready();
        }

        private void SpinToWin()
        {
            if (phase != Phase.Ready) return;
            // A local shortcut always switches wallets before any stake is taken.
            if (!game.TestMode && localPreview) ToggleTest();
            if (!game.TryTestWin(out spin)) return;
            BeginSpin();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.M)) ToggleSound();
            if (phase == Phase.Ready)
            {
                if (Input.GetKeyDown(KeyCode.T)) ToggleTest();
                else if (game.TestMode && Input.GetKeyDown(KeyCode.W)) SpinToWin();
                else if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)) Play();
                else if (Input.GetKeyDown(KeyCode.LeftArrow)) AdjustBet(-1);
                else if (Input.GetKeyDown(KeyCode.RightArrow)) AdjustBet(1);
                else if (Input.GetKeyDown(KeyCode.Tab)) SwitchSkin();
                else if (Input.GetKeyDown(KeyCode.I)) OpenRules();
            }
            else if (phase == Phase.Spinning)
            {
                view.Advance(Time.unscaledTime - started, sound);
                if (view.Stopped) Land();
            }
            else if (phase == Phase.Reward)
            {
                float elapsed = Time.unscaledTime - started;
                float progress = Mathf.SmoothStep(0, 1, (elapsed - 1.45f) / 3.2f);
                int counted = Mathf.RoundToInt(spin.Payout * progress);
                view.Pulse(elapsed, counted, preview);
                if (!preview) view.SetCredits(game.Credits - spin.Payout + counted);
                if (elapsed >= CabinetLights.ShowDuration) FinishReward();
            }
            else
            {
                bool showingRules = phase == Phase.Rules;
                CanvasGroup panel = showingRules ? rules : outOfCredits;
                float t = Mathf.Clamp01((Time.unscaledTime - panelOpened) / 0.22f);
                panel.alpha = 1 - (1 - t) * (1 - t);
                panel.transform.GetChild(0).localScale = Vector3.one * (1 - 0.1f * Mathf.Pow(1 - t, 3));
                if (showingRules && (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.I))) CloseRules();
                else if (!showingRules && Input.GetKeyDown(KeyCode.Return)) Refill();
            }
        }

        private void Play()
        {
            if (phase != Phase.Ready || !game.TryBegin(out spin)) return;
            BeginSpin();
        }

        private void PreviewWin()
        {
            if (phase != Phase.Rules) return;
            previousLine = new[] { view.Center(0), view.Center(1), view.Center(2) };
            previousMessage = view.Message;
            rules.gameObject.SetActive(false);
            SetBrowserModal(false);
            preview = true;
            // Practice uses the same animation and a fixed line, outside the credit session.
            spin = new Spin(0, Symbol.Cherries, Symbol.Cherries, Symbol.Cherries);
            BeginSpin();
        }

        private void BeginSpin()
        {
            phase = Phase.Spinning;
            started = Time.unscaledTime;
            SetNavigation(false);
            view.SetCredits(game.Credits);
            view.Begin(spin, preview);
            sound.StartReels(view == theatre);
        }

        private void Land()
        {
            // Animation and credits read the same immutable result. Never infer a
            // payout from a sprite name or a floating-point transform.
            for (int i = 0; i < 3; i++)
                Debug.Assert(view.Center(i) == spin[i], "Reel stopped off its target");
            if (preview)
            {
                view.Finish(0, true);
                BeginReward();
                return;
            }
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
            if (preview)
            {
                view.Display(previousLine[0], previousLine[1], previousLine[2]);
                view.Show(previousMessage);
                preview = false;
            }
            Ready();
        }

        private void Ready()
        {
            SetBrowserModal(false);
            phase = Phase.Ready;
            if (game.TestMode) countdown.text = "TEST  WIN IN " + game.SpinsToWin;
            view.SetCredits(game.Credits);
            view.SetBet(game.Bet);
            board.Refresh(view, game.Bet);
            SetNavigation(true);
            view.SetControls(true);
        }

        private void SetNavigation(bool enabled)
        {
            help.interactable = switchSkin.interactable = testBadge.interactable = winButton.interactable = enabled;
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

        private void SwitchSkin()
        {
            if (phase != Phase.Ready) return;
            sound.Click();
            CabinetView previous = view;
            previous.gameObject.SetActive(false);
            view = previous == theatre ? classic : theatre;
            view.gameObject.SetActive(true);
            view.Display(previous.Center(0), previous.Center(1), previous.Center(2));
            view.Show(previous.Message);
            switchLabel.text = view == theatre ? "CLASSIC" : "THEATRE";
            Ready();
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
