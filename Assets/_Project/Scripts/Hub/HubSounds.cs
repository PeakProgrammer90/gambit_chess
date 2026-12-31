using GambitDefense.Common;
using UnityEngine;

namespace GambitDefense.Hub
{
    /// <summary>Footsteps and voices in the tournament hall.</summary>
    public sealed class HubSounds : MonoBehaviour
    {
        [SerializeField] private SoundPlayer player;
        [SerializeField] private SoundSet sounds;
        [SerializeField] private PersonView walker;

        private void OnEnable() => walker.Stepped += OnStepped;
        private void OnDisable() => walker.Stepped -= OnStepped;

        public void Speak(HubTable table) => player.Speak(table.Line, sounds.murmur, table.Table.voicePitch);
        public void SitDown() => player.Play(sounds.place, 0.7f);

        private void OnStepped() => player.Play(sounds.step);
    }
}
