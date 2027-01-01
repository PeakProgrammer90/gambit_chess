using YourMoveStranger.Common;
using YourMoveStranger.Core;
using UnityEngine;

namespace YourMoveStranger.Match
{
    /// <summary>Lets the player hear what happens on the board.</summary>
    public sealed class MatchSounds : MonoBehaviour
    {
        private const float SecondsPerTick = 0.5f;

        [SerializeField] private SoundPlayer player;
        [SerializeField] private SoundSet sounds;
        [SerializeField] private ChessClock clock;

        private float untilTick;
        private bool tock;

        public void Bind(MatchSimulation match, PlayerHand hand)
        {
            match.TowerPlaced += OnTowerPlaced;
            match.TowerRemoved += (tower, captured) => OnTowerRemoved(match, tower, captured);
            match.TowerMoved += tower => player.Play(sounds.move, 1f, tower.Owner == null ? 1.4f : 0.5f);
            match.TowerHit += _ => player.Play(sounds.place);
            match.TowerFired += (tower, _) => player.Play(SoundOf(tower.Data));
            match.EnemySpawned += enemy => player.Play(enemy.Data.isBoss ? sounds.boss : sounds.move);
            match.EnemyMoved += enemy => player.Play(enemy.Data.isBoss ? sounds.stomp : sounds.move, enemy.Data.isBoss ? 0.7f : 1f);
            match.EnemyRemoved += (_, exit) => player.Play(exit == EnemyExit.StruckByKing ? sounds.check : sounds.topple);
            match.EnemyPromoted += (_, _) => player.Play(sounds.promote);
            match.RowStunned += _ => player.Play(sounds.freeze);
            match.PhaseChanged += OnPhaseChanged;
            hand.Refused += _ => player.Play(sounds.refuse);
        }

        public void Speak(string line, TableData speaker) => player.Speak(line, speaker, sounds.voiceVolume);

        public void HoldSpeech(bool isHeld) => player.HoldSpeech(isHeld);

        private void Update()
        {
            untilTick -= Time.deltaTime;

            if (clock.IsRunning && untilTick <= 0f)
            {
                untilTick = SecondsPerTick;
                tock = !tock;
                player.Play(sounds.tick, tock ? 0.8f : 1f);
            }
        }

        private SoundCue SoundOf(TowerData tower) => tower.attackMode switch
        {
            AttackMode.Bomb => sounds.bomb,
            AttackMode.AllInPattern when tower.attack.range == 1 => sounds.stomp,
            AttackMode.AllInPattern => sounds.line,
            _ => sounds.shot
        };

        private void OnTowerPlaced(Tower tower)
        {
            if (tower.Owner == null)
            {
                player.Play(sounds.buy);
            }

            player.Play(sounds.place, 1f, tower.Owner == null ? 1f : 0.5f);
        }

        private void OnTowerRemoved(MatchSimulation match, Tower tower, bool captured)
        {
            if (captured)
            {
                player.Play(sounds.topple);
            }
            else if (tower.Owner == null && match.Phase == MatchPhase.Build)
            {
                player.Play(sounds.buy, 0.8f);
            }
        }

        private void OnPhaseChanged(MatchPhase phase)
        {
            switch (phase)
            {
                case MatchPhase.Wave:
                    player.Play(sounds.press);
                    player.Play(sounds.wave);
                    break;
                case MatchPhase.Build:
                    player.Play(sounds.press);
                    break;
                case MatchPhase.Won:
                    player.Play(sounds.won);
                    break;
                case MatchPhase.Lost:
                    player.Play(sounds.lost);
                    break;
            }
        }
    }
}
