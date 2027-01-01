using UnityEngine;

namespace YourMoveStranger.Common
{
    /// <summary>Lets the house be heard now and then: boards, a knock, steps overhead. Long and uneven breaks, so nobody gets used to it.</summary>
    public sealed class HouseNoises : MonoBehaviour
    {
        [SerializeField] private SoundSet sounds;
        [SerializeField] private AudioSource source;
        [Tooltip("Shortest and longest break in seconds.")]
        [SerializeField] private Vector2 breaks = new Vector2(11f, 34f);

        private float untilNext;

        private void OnEnable() => untilNext = Random.Range(breaks.x * 0.5f, breaks.y * 0.6f);

        private void Update()
        {
            untilNext -= Time.unscaledDeltaTime;

            if (untilNext > 0f || sounds.house.clips.Length == 0)
            {
                return;
            }

            AudioClip clip = sounds.house.clips[Random.Range(0, sounds.house.clips.Length)];
            source.panStereo = Random.Range(-0.85f, 0.85f);
            source.pitch = Random.Range(1f - sounds.house.pitchSpread, 1f + sounds.house.pitchSpread);
            source.PlayOneShot(clip, sounds.house.volume * Random.Range(0.35f, 1f));
            untilNext = clip.length + Random.Range(breaks.x, breaks.y);
        }
    }
}
