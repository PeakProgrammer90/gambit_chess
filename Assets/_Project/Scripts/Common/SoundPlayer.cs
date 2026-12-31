using System.Collections;
using UnityEngine;

namespace GambitDefense.Common
{
    /// <summary>Plays sounds from a fixed number of sources, and lets the opponents murmur what they say.</summary>
    public sealed class SoundPlayer : MonoBehaviour
    {
        private const int Voices = 10;
        private const int LettersPerSyllable = 4;
        private const int MostSyllables = 11;
        private const float SyllableLength = 0.115f;

        private readonly AudioSource[] sources = new AudioSource[Voices];
        private int next;
        private Coroutine speech;

        private void Awake()
        {
            for (int i = 0; i < Voices; i++)
            {
                sources[i] = gameObject.AddComponent<AudioSource>();
                sources[i].playOnAwake = false;
            }
        }

        public void Play(SoundCue cue, float pitch = 1f, float loudness = 1f)
        {
            // A cue's last time survives in the asset, so a new session may start with a time from the future.
            bool tooSoon = Time.unscaledTime >= cue.LastPlayed && Time.unscaledTime < cue.LastPlayed + cue.shortestGap;

            if (cue.clips.Length == 0 || tooSoon)
            {
                return;
            }

            cue.LastPlayed = Time.unscaledTime;
            AudioSource source = sources[next];
            next = (next + 1) % Voices;
            source.clip = cue.clips[Random.Range(0, cue.clips.Length)];
            source.pitch = pitch * Random.Range(1f - cue.pitchSpread, 1f + cue.pitchSpread);
            source.volume = cue.volume * loudness;
            source.Play();
        }

        /// <summary>Murmurs a line. Longer lines take longer, and every opponent has their own pitch.</summary>
        public void Speak(string line, SoundCue murmur, float pitch)
        {
            if (speech != null)
            {
                StopCoroutine(speech);
            }

            speech = StartCoroutine(Murmur(line, murmur, pitch));
        }

        private IEnumerator Murmur(string line, SoundCue murmur, float pitch)
        {
            int syllables = Mathf.Clamp(line.Length / LettersPerSyllable, 1, MostSyllables);

            for (int i = 0; i < syllables; i++)
            {
                // The voice sinks towards the end of the line, and rises if it is a question.
                float progress = (float)i / syllables;
                float melody = line.EndsWith("?") ? 1f + 0.18f * progress : 1.06f - 0.14f * progress;
                Play(murmur, pitch * melody);
                yield return new WaitForSecondsRealtime(SyllableLength / Mathf.Lerp(1f, pitch, 0.6f) * Random.Range(0.85f, 1.3f));
            }
        }
    }
}
