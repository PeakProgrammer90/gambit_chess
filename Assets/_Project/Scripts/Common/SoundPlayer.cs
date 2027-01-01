using System.Collections;
using GambitDefense.Core;
using UnityEngine;

namespace GambitDefense.Common
{
    /// <summary>Plays sounds from a fixed number of sources, and lets the opponents whisper what they say.</summary>
    public sealed class SoundPlayer : MonoBehaviour
    {
        private const int Voices = 12;
        private const float SecondsPerLetter = 0.045f;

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
            AudioSource source = TakeSource();
            source.clip = cue.clips[Random.Range(0, cue.clips.Length)];
            source.pitch = pitch * Random.Range(1f - cue.pitchSpread, 1f + cue.pitchSpread);
            source.volume = cue.volume * loudness;
            source.Play();
        }

        /// <summary>Whispers a line in somebody's voice. Longer lines take longer, unless the speaker trails off before the end.</summary>
        public void Speak(string line, TableData speaker, float loudness)
        {
            if (speech != null)
            {
                StopCoroutine(speech);
            }

            if (speaker.voice.Length > 0 && line.Trim('.').Length > 0)
            {
                float seconds = line.Length * SecondsPerLetter;
                seconds = speaker.longestWhisper > 0f ? Mathf.Min(seconds, speaker.longestWhisper) : seconds;
                speech = StartCoroutine(Whisper(seconds, speaker.voice, loudness * speaker.voiceLoudness));
            }
        }

        private IEnumerator Whisper(float seconds, AudioClip[] voice, float loudness)
        {
            int last = -1;

            while (seconds > 0f)
            {
                int pick = Random.Range(0, voice.Length);
                pick = pick == last ? (pick + 1) % voice.Length : pick;
                last = pick;
                AudioSource source = TakeSource();
                source.clip = voice[pick];
                source.pitch = Random.Range(0.96f, 1.04f);
                source.volume = loudness * Random.Range(0.75f, 1f);
                source.Play();
                // The next breath starts before the last one has ended.
                float wait = voice[pick].length * 0.72f;
                seconds -= wait;
                yield return new WaitForSecondsRealtime(wait);
            }
        }

        private AudioSource TakeSource()
        {
            AudioSource source = sources[next];
            next = (next + 1) % Voices;
            return source;
        }
    }
}
