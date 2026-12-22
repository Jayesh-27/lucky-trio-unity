using UnityEngine;
using UnityEngine.UI;

namespace LuckyTrio
{
    /// <summary>Cabinet decoration is cosmetic. No effect can award credits or decide a stop.</summary>
    public sealed class CabinetLights : MonoBehaviour
    {
        [SerializeField] private Image[] lamps, glints, impacts, coins;
        [SerializeField] private RectTransform spinSurface;
        [SerializeField] private Image spinGlow;
        [SerializeField] private RectTransform lever, knob;
        [SerializeField] private Vector2 bankPosition;
        private readonly float[] lastImpact = { -2, -2, -2 };
        private float pressTime = -5;
        private float winTime = -5;
        private bool rolling;
        private bool hovering;
        private bool coinsInFlight;
        private float lightPhase;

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
                coinsInFlight = true;
                winTime = Time.unscaledTime;
            }
        }

        private void OnDisable() => hovering = false;

        private void Update()
        {
            float now = Time.unscaledTime;
            float elapsed = now - pressTime;
            float reward = now - winTime;
            bool winning = reward < 3.02f;
            float frequency = winning ? 15 : rolling ? 9 : 2.4f;
            lightPhase = Mathf.Repeat(lightPhase + Time.unscaledDeltaTime * frequency, 2 * Mathf.PI);
            for (int i = 0; i < lamps.Length; i++)
            {
                float phase = lightPhase - i * 0.89f;
                float intensity = Mathf.Pow(0.5f + 0.5f * Mathf.Cos(phase), 3);
                Alpha(lamps[i], intensity * (winning ? 1 : rolling ? 0.86f : 0.58f));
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
                float reveal = Mathf.Clamp01((reward - i * 0.51f) / 1.02f);
                float celebration = winning ? 0.48f * Mathf.Sin(Mathf.PI * reveal) : 0;
                Alpha(impacts[i], 0.52f * falloff * falloff + celebration);
            }

            float breath = 0.5f + 0.5f * Mathf.Sin(now * 3);
            Alpha(spinGlow, rolling ? 0 : hovering ? 0.56f : 0.12f + 0.15f * breath);
            float push = elapsed < 0.18f ? Mathf.Sin(Mathf.PI * elapsed / 0.18f) : 0;
            float lift = !rolling && hovering ? 0.028f : 0;
            spinSurface.localScale = Vector3.one * (1 + lift - 0.035f * push);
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
            if (coinsInFlight)
            {
                // Even if a tab was suspended, run the final cleanup pass once.
                AnimateCoins(reward);
                if (reward >= 3.02f) coinsInFlight = false;
            }
        }

        // A fixed pool flies from the payline into the balance. This avoids spawning
        // or destroying particle GameObjects in the WebGL player's hot loop.
        private void AnimateCoins(float seconds)
        {
            for (int i = 0; i < coins.Length; i++)
            {
                Image coin = coins[i];
                float t = (seconds - 1.23f - i * 0.038f) / 1.13f;
                bool visible = t > 0 && t < 1;
                if (coin.gameObject.activeSelf != visible) coin.gameObject.SetActive(visible);
                if (!visible) continue;

                Vector2 source = impacts[i % 3].rectTransform.anchoredPosition;
                float arc = 4 * t * (1 - t);
                Vector2 path = Vector2.Lerp(source, bankPosition, t * t);
                path += arc * new Vector2(170 * Mathf.Sin(i * 5.1f), 135 + (i * 61) % 200);
                RectTransform tr = coin.rectTransform;
                tr.anchoredPosition = path;
                float size = Mathf.Min(1, Mathf.Min(t * 9, (1 - t) * 7)) * (0.85f + 0.25f * arc);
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
