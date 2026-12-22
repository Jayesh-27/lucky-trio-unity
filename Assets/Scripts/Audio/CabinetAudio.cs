using UnityEngine;

namespace LuckyTrio
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class CabinetAudio : MonoBehaviour
    {
        [SerializeField] private AudioClip press, bet, roll, stop, win, soundOn;
        private AudioSource speaker;
        public bool Muted => speaker.mute;

        private void Awake()
        {
            speaker = GetComponent<AudioSource>();
            // Bring up the cabinet cues while leaving headroom for the fanfare.
            speaker.volume *= 0.84f;
        }

        public void Toggle()
        {
            speaker.mute = !speaker.mute;
            if (!Muted) speaker.PlayOneShot(soundOn, 0.32f);
        }
        public void StartReels()
        {
            speaker.PlayOneShot(press, 0.68f);
            speaker.PlayOneShot(roll, 0.56f);
        }
        public void Click() => speaker.PlayOneShot(press, 0.44f);
        public void Chime() => speaker.PlayOneShot(bet, 0.48f);
        public void Land() => speaker.PlayOneShot(stop, 0.9f);
        public void Celebrate() => speaker.PlayOneShot(win, 0.8f);
    }
}
