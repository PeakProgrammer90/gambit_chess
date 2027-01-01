using GambitDefense.Core;
using UnityEngine;

namespace GambitDefense.Common
{
    /// <summary>What the player has achieved. Kept between sessions.</summary>
    public static class PlayerProgress
    {
        private const string BeatenKey = "GambitDefense.BeatenTables";

        /// <summary>How many tables have been beaten. The table with this index is the next open one.</summary>
        public static int BeatenTables => SavedValues.GetInt(BeatenKey, 0);

        public static void Reset()
        {
            SavedValues.Delete(BeatenKey);
            SavedValues.Save();
        }

        public static void RecordWin(int tableIndex)
        {
            if (tableIndex < BeatenTables)
            {
                return;
            }

            SavedValues.SetInt(BeatenKey, tableIndex + 1);
            SavedValues.Save();
        }
    }
}
