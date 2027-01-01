using YourMoveStranger.Common;
using UnityEngine;

namespace YourMoveStranger.Hub
{
    /// <summary>Footsteps and voices in the rooms of the cabin.</summary>
    public sealed class HubSounds : MonoBehaviour
    {
        [SerializeField] private SoundPlayer player;
        [SerializeField] private SoundSet sounds;
        [SerializeField] private PersonView walker;

        private void OnEnable() => walker.Stepped += OnStepped;
        private void OnDisable() => walker.Stepped -= OnStepped;

        public void Speak(HubTable table) => player.Speak(table.Line, table.Table, sounds.voiceVolume);
        public void HoldSpeech(bool isHeld) => player.HoldSpeech(isHeld);
        public void OpenDoor() => player.Play(sounds.doorOpen);
        public void Creak() => player.Play(sounds.doorAjar, 0.9f, 0.7f);
        public void CloseDoor() => player.Play(sounds.doorClose);
        public void TryDoor() => player.Play(sounds.doorLocked);
        public void UnlockDoor() => player.Play(sounds.doorUnlocked);
        public void SitDown() => player.Play(sounds.place, 0.7f);

        private void OnStepped() => player.Play(sounds.step);
    }
}
