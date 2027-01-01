#if DEMO_BUILD
namespace YourMoveStranger.Core
{
    /// <summary>Shortcuts for showing and testing the game. They are only in a demo build.</summary>
    public sealed partial class MatchSimulation
    {
        public void AddMaterial(int amount) => Material += amount;

        /// <summary>Ends the current wave, or leaves out the next one. The player gets the same material as for a wave that was won.</summary>
        public void SkipWave()
        {
            if (IsOver)
            {
                return;
            }

            for (int i = Phase == MatchPhase.Wave ? nextSpawn : 0; i < spawns.Count; i++)
            {
                Material += spawns[i].Enemy.reward;
            }

            ClearEnemies();
            FinishWave();
        }

        public void Win()
        {
            if (!IsOver)
            {
                ClearEnemies();
                WaveIndex = Table.waves.Count - 1;
                FinishWave();
            }
        }

        public void Lose()
        {
            if (!IsOver)
            {
                SetPhase(MatchPhase.Lost);
            }
        }

        private void ClearEnemies()
        {
            while (enemies.Count > 0)
            {
                RemoveEnemy(enemies[enemies.Count - 1], EnemyExit.Shot);
            }
        }
    }
}
#endif
