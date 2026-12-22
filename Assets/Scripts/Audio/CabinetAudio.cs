using UnityEngine;

namespace LuckyTrio
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class CabinetAudio : MonoBehaviour
    {
        [SerializeField] private AudioClip press, bet, roll, theatreRoll, stop, win;
        private AudioSource speaker;
        public bool Muted => speaker.mute;

        private void Awake()
        {
            speaker = GetComponent<AudioSource>();
            // Keep relative cue levels while trimming only this machine's mix.
            speaker.volume *= 0.75f;
        }

        public void Toggle()
        {
            speaker.mute = !speaker.mute;
            if (!Muted) Click();
        }
        public void StartReels(bool theatre)
        {
            speaker.PlayOneShot(press, 0.68f);
            speaker.PlayOneShot(theatre ? theatreRoll : roll, 0.66f);
        }
        public void Click() => speaker.PlayOneShot(press, 0.44f);
        public void Chime() => speaker.PlayOneShot(bet, 0.48f);
        public void Land() => speaker.PlayOneShot(stop, 0.9f);
        public void Celebrate() => speaker.PlayOneShot(win, 0.8f);
    }
}
