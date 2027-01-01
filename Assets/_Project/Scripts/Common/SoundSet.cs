using System;
using UnityEngine;

namespace YourMoveStranger.Common
{
    /// <summary>One sound with its variations, so that repeated actions never sound exactly the same.</summary>
    [Serializable]
    public sealed class SoundCue
    {
        public AudioClip[] clips = new AudioClip[0];
        [Range(0f, 1f)] public float volume = 0.6f;
        [Tooltip("How far the pitch may stray up or down.")]
        [Range(0f, 0.5f)] public float pitchSpread = 0.06f;
        [Tooltip("Seconds that have to pass before the sound may be heard again.")]
        [Min(0f)] public float shortestGap = 0.05f;

        [NonSerialized] internal float LastPlayed = float.NegativeInfinity;
    }

    /// <summary>Every sound of the game. The clips are cut out of real recordings by AudioSources/make_sounds.py.</summary>
    [CreateAssetMenu(menuName = "Your Move, Stranger/Sound Set")]
    public sealed class SoundSet : ScriptableObject
    {
        [Header("Pieces")]
        public SoundCue move;
        public SoundCue place;
        public SoundCue topple;
        public SoundCue shot;
        public SoundCue bomb;
        public SoundCue stomp;
        public SoundCue line;
        public SoundCue promote;

        [Header("Match")]
        public SoundCue tick;
        public SoundCue press;
        public SoundCue wave;
        public SoundCue boss;
        public SoundCue check;
        public SoundCue freeze;
        public SoundCue buy;
        public SoundCue refuse;
        public SoundCue won;
        public SoundCue lost;

        [Header("People")]
        [Tooltip("How loud the opponents whisper. Their voices are in the table data.")]
        [Range(0f, 1f)] public float voiceVolume = 0.5f;
        public SoundCue step;
        public SoundCue snowStep;
        public SoundCue stairStep;

        [Header("House")]
        public SoundCue doorAjar;
        public SoundCue doorOpen;
        public SoundCue doorClose;
        public SoundCue doorLocked;
        public SoundCue doorUnlocked;
        [Tooltip("Played on their own after long breaks.")]
        public SoundCue house;
    }
}
