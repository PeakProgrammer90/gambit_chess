using System.Collections.Generic;
using UnityEngine;

namespace YourMoveStranger.Core
{
    /// <summary>All opponents in the order they are played. Beating one opens the next.</summary>
    [CreateAssetMenu(menuName = "Your Move, Stranger/Tournament")]
    public sealed class TournamentData : ScriptableObject
    {
        public List<TableData> tables = new List<TableData>();
    }
}
