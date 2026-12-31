using System.Collections.Generic;
using UnityEngine;

namespace GambitDefense.Core
{
    /// <summary>All opponents in the order they are played. Beating one opens the next.</summary>
    [CreateAssetMenu(menuName = "Gambit Defense/Tournament")]
    public sealed class TournamentData : ScriptableObject
    {
        public List<TableData> tables = new List<TableData>();
    }
}
