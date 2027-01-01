using System.Collections.Generic;
using YourMoveStranger.Core;
using UnityEngine;

namespace YourMoveStranger.Match
{
    /// <summary>Keeps one piece on screen for every unit in the rules, with its hits, landings and falls.</summary>
    public sealed class UnitViews : MonoBehaviour
    {
        [SerializeField] private BoardView board;
        [SerializeField] private BoardCamera boardCamera;
        [SerializeField] private ProjectileView projectiles;
        [SerializeField] private BurstEffects bursts;
        [SerializeField] private CapturedPieces beatenEnemies;
        [SerializeField] private CapturedPieces lostPieces;
        [SerializeField] private MatchTheme theme;

        private readonly Dictionary<Unit, UnitView> views = new Dictionary<Unit, UnitView>();

        public Vector3 GetPosition(Unit unit) => views[unit].transform.position;

        /// <summary>Clears the board and follows a new match.</summary>
        public void Bind(MatchSimulation match)
        {
            foreach (UnitView view in GetComponentsInChildren<UnitView>())
            {
                Destroy(view.gameObject);
            }

            views.Clear();
            beatenEnemies.Clear();
            lostPieces.Clear();

            match.TowerPlaced += Add;
            match.EnemySpawned += Add;
            match.TowerMoved += Move;
            match.EnemyMoved += Move;
            match.TowerRemoved += OnTowerRemoved;
            match.EnemyRemoved += (enemy, exit) => OnEnemyRemoved(match, enemy, exit);
            match.EnemyDamaged += OnEnemyDamaged;
            match.TowerFired += OnTowerFired;
            match.TowerHit += OnTowerHit;
            match.EnemyPromoted += OnEnemyPromoted;
            match.PhaseChanged += phase => OnPhaseChanged(match, phase);

            foreach (Tower tower in match.Towers)
            {
                Add(tower);
            }

            ShowCrown(match);
        }

        private void ShowCrown(MatchSimulation match)
        {
            if (views[match.King].GetComponentInChildren<KingCrown>() is KingCrown crown)
            {
                crown.Show(match.KingStrikes);
            }
        }

        private void Add(Unit unit)
        {
            UnitView view = UnitView.Create(unit, board.GetPosition(unit.Cell), transform, theme);
            view.Landed += OnLanded;
            views.Add(unit, view);
        }

        private void Move(Unit unit)
        {
            views[unit].MoveTo(board.GetPosition(unit.Cell));
        }

        private void Remove(Unit unit, Vector3 pushedTowards, Color chips)
        {
            UnitView view = views[unit];
            bursts.Chips(view.transform.position + Vector3.up * 0.5f, chips, 14);
            view.Topple(pushedTowards);
            views.Remove(unit);
        }

        private void OnLanded(UnitView view)
        {
            bool isBoss = view.Unit is Enemy enemy && enemy.Data.isBoss;
            bursts.Dust(view.transform.position, theme.dust, isBoss ? 16 : 5);

            if (isBoss)
            {
                boardCamera.Shake(0.12f);
            }
        }

        private void OnTowerRemoved(Tower tower, bool captured)
        {
            if (captured && tower.Owner == null)
            {
                lostPieces.Add(tower.Data);
                boardCamera.Shake(0.06f);
            }

            Remove(tower, Vector3.back, theme.ownChips);
        }

        private void OnEnemyRemoved(MatchSimulation match, Enemy enemy, EnemyExit exit)
        {
            beatenEnemies.Add(enemy.Data);

            if (exit == EnemyExit.StruckByKing)
            {
                boardCamera.Shake(0.2f);
                bursts.Chips(views[match.King].transform.position + Vector3.up * 1.8f, theme.ownChips, 8);
                ShowCrown(match);
            }

            Remove(enemy, Vector3.forward, theme.enemyChips);
        }

        private void OnPhaseChanged(MatchSimulation match, MatchPhase phase)
        {
            if (phase == MatchPhase.Lost)
            {
                boardCamera.Shake(0.25f);
                Remove(match.King, Vector3.back, theme.ownChips);
            }
        }

        private void OnEnemyDamaged(Enemy enemy)
        {
            UnitView view = views[enemy];
            view.ShowHealth(enemy.Health / enemy.MaxHealth, theme, boardCamera.transform.rotation);
            bursts.Chips(view.transform.position + Vector3.up * 0.6f, theme.enemyChips, 3);
        }

        private void OnTowerFired(Tower tower, IReadOnlyList<Enemy> targets)
        {
            // Only a piece that hits the squares next to it stomps, the others shoot.
            if (tower.Data.attackMode == AttackMode.AllInPattern && tower.Data.attack.range == 1)
            {
                views[tower].Hop();
                return;
            }

            Vector3 muzzle = views[tower].transform.position + Vector3.up * 0.5f;

            if (tower.Data.attackMode == AttackMode.Bomb)
            {
                projectiles.Throw(muzzle, views[targets[0]].transform);
                bursts.Dust(views[targets[0]].transform.position, theme.dust, 10);
                return;
            }

            foreach (Enemy enemy in targets)
            {
                projectiles.Fire(muzzle, views[enemy].transform);
            }
        }

        private void OnTowerHit(Tower tower)
        {
            views[tower].Hop();
            bursts.Chips(views[tower].transform.position + Vector3.up * 0.5f, theme.ownChips, 6);
        }

        private void OnEnemyPromoted(Enemy pawn, Enemy promoted)
        {
            Destroy(views[pawn].gameObject);
            views.Remove(pawn);
            Add(promoted);
            bursts.Dust(views[promoted].transform.position, theme.nextMove, 24);
            boardCamera.Shake(0.08f);
        }
    }
}
