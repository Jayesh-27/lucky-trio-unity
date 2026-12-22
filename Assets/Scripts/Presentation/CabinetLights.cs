using UnityEngine;
using UnityEngine.UI;

namespace LuckyTrio
{
    /// <summary>Cabinet decoration is cosmetic. No effect can award credits or decide a stop.</summary>
    public sealed class CabinetLights : MonoBehaviour
    {
        public const float ShowDuration = 5.6f;
        [SerializeField] private CelebrationGraphic show;
        [SerializeField] private Image crest;
        [SerializeField] private Image[] lamps, glints, impacts, coins;
        [SerializeField] private RectTransform spinSurface;
        [SerializeField] private Image spinGlow;
        [SerializeField] private RectTransform lever, knob;
        [SerializeField] private Vector2 bankPosition;
        private readonly float[] lastImpact = { -2, -2, -2 };
        private float pressTime = -5;
        private float winTime = -20;
        private bool rolling;
        private bool hovering;
        private float lightPhase;
        private CelebrationGraphic house;

        private void Awake()
        {
            show.Configure(lever != null, lamps);
            if (lever == null)
            {
                house = Instantiate(show, show.transform.parent, false);
                house.name = "Marquee and dust";
                house.transform.SetSiblingIndex(show.transform.GetSiblingIndex());
                house.Configure(false, lamps);
                house.gameObject.SetActive(true);
            }
            EndShow();
        }

        public void Begin()
        {
            pressTime = Time.unscaledTime;
            rolling = true;
            hovering = false;
        }

        public void Hover(bool active) => hovering = active;
        public void Strike(int index) => lastImpact[index] = Time.unscaledTime;

        public void Finish(bool win)
        {
            rolling = false;
            if (win)
            {
                show.gameObject.SetActive(true);
                crest.gameObject.SetActive(true);
                Alpha(crest, 0);
                show.RenderAt(0);
                winTime = Time.unscaledTime;
            }
        }

        private void OnDisable() => hovering = false;

        private void Update()
        {
            float now = Time.unscaledTime;
            float elapsed = now - pressTime;
            float reward = now - winTime;
            bool winning = reward < ShowDuration;
            float frequency = winning ? 15 : rolling ? 12 : 3.4f;
            lightPhase = Mathf.Repeat(lightPhase + Time.unscaledDeltaTime * frequency, 2 * Mathf.PI);
            if (house != null) house.SetAmbient(now, lightPhase);
            for (int i = 0; i < lamps.Length; i++)
            {
                float phase = lightPhase - i * 0.89f;
                float intensity = Mathf.Pow(0.5f + 0.5f * Mathf.Cos(phase), 3);
                Alpha(lamps[i], lever != null ? 0 : intensity * (winning || rolling ? 1 : 0.72f));
            }

            for (int i = 0; i < glints.Length; i++)
            {
                float t = Mathf.Repeat((winning ? reward * 3.8f : now * 0.48f) - i * 0.64f, 4);
                float pulse = t < 0.54f ? Mathf.Sin(t * Mathf.PI / 0.54f) : 0;
                Alpha(glints[i], pulse);
                if (pulse > 0)
                {
                    glints[i].rectTransform.localRotation = Quaternion.Euler(0, 0, t * 95);
                    glints[i].rectTransform.localScale = Vector3.one * pulse;
                }
            }

            for (int i = 0; i < impacts.Length; i++)
            {
                float falloff = Mathf.Clamp01(1 - (now - lastImpact[i]) / 0.22f);
                float reveal = Mathf.Clamp01((reward - i * 0.35f) / 0.60f);
                float celebration = winning ? 0.48f * Mathf.Sin(Mathf.PI * reveal) : 0;
                Alpha(impacts[i], 0.52f * falloff * falloff + celebration);
            }

            float breath = 0.5f + 0.5f * Mathf.Sin(now * 3);
            Alpha(spinGlow, rolling ? 0 : hovering ? 0.56f : 0.12f + 0.15f * breath);
            float push = elapsed < 0.18f ? Mathf.Sin(Mathf.PI * elapsed / 0.18f) : 0;
            float lift = !rolling && hovering ? 0.012f : 0;
            spinSurface.localScale = Vector3.one * (1 + lift - 0.025f * push);
            if (lever != null)
            {
                float pull = Mathf.SmoothStep(0, 1, elapsed / 0.25f) - Mathf.SmoothStep(0, 1, (elapsed - 0.3f) / 0.4f);
                float extension = 1 - pull * 0.96f;
                lever.localScale = new Vector3(1, extension, 1);
                // Foreshorten the rod around its base, keeping the ball round.
                knob.anchoredPosition = lever.anchoredPosition + Vector2.up *
                    (lever.rect.height * extension + knob.rect.height * 0.49f);
                knob.localScale = Vector3.one * (1 + pull * 0.13f);
            }
            if (winning)
            {
                show.RenderAt(reward);
                AnimateCrest(reward);
                AnimateCoins(reward);
            }
        }

        public void EndShow()
        {
            winTime = -20;
            show.gameObject.SetActive(false);
            crest.gameObject.SetActive(false);
            foreach (var coin in coins) coin.gameObject.SetActive(false);
        }

        private void AnimateCrest(float seconds)
        {
            // The three strikes, coin shower and closing chord share the fanfare's clock.
            float entrance = 1 - Mathf.Clamp01(seconds / 0.38f);
            float zoom = 1 - entrance * entrance * (3 * entrance - 2);
            float accent = 0;
            for (int beat = 0; beat < 3; beat++)
                accent += Pulse(seconds - beat * 0.35f, 0.32f);
            float burst = Pulse(seconds - 1.19f, 0.49f) + Pulse(seconds - 4.68f, 0.63f);
            float fade = Mathf.Clamp01((ShowDuration - seconds) / 0.33f);
            float y = lever != null ? 161 : 133;
            var sign = crest.rectTransform;
            sign.anchoredPosition = new Vector2(836, -y + 225 * entrance * entrance + 4 * Mathf.Sin(seconds * 6));
            sign.localScale = Vector3.one * (zoom + 0.06f * accent + 0.1f * burst + 0.02f * Mathf.Sin(seconds * 9));
            sign.localRotation = Quaternion.Euler(0, 0, 1.6f * Mathf.Sin(seconds * 6));
            Alpha(crest, fade * (1 - entrance));
        }

        private static float Pulse(float elapsed, float length) =>
            Mathf.Sin(Mathf.PI * Mathf.Clamp01(elapsed / length));

        // A fixed pool flies from the payline into the balance. This avoids spawning
        // or destroying particle GameObjects in the WebGL player's hot loop.
        private void AnimateCoins(float seconds)
        {
            for (int i = 0; i < coins.Length; i++)
            {
                Image coin = coins[i];
                float age = seconds - 1.23f - i * 0.053f;
                float t = age < 1.4f ? age / 1.1f : (age - 1.4f) / 1.16f;
                bool visible = t > 0 && t < 1;
                if (coin.gameObject.activeSelf != visible) coin.gameObject.SetActive(visible);
                if (!visible) continue;

                Vector2 source = impacts[i % 3].rectTransform.anchoredPosition;
                float arc = 4 * t * (1 - t);
                Vector2 path = Vector2.Lerp(source, bankPosition, t * t);
                path += arc * new Vector2(215 * Mathf.Sin(i * 5.1f + (age < 1.4f ? 0 : 3.1f)), 135 + (i * 61) % 200);
                RectTransform tr = coin.rectTransform;
                tr.anchoredPosition = path;
                float size = Mathf.Min(1, Mathf.Min(t * 9, (1 - t) * 7)) * (0.90f + (0.25f + i % 4 * 0.15f) * arc);
                tr.localScale = size * new Vector3(0.13f + 0.87f * Mathf.Abs(Mathf.Cos(i + t * 11)), 1, 1);
                tr.localRotation = Quaternion.Euler(0, 0, t * 220 + i * 37);
            }
        }

        private static void Alpha(Graphic graphic, float value)
        {
            graphic.canvasRenderer.SetAlpha(value);
        }
    }
}
