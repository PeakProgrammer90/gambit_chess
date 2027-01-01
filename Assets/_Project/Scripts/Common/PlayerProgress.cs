using YourMoveStranger.Core;
using UnityEngine;

namespace YourMoveStranger.Common
{
    /// <summary>What the player has achieved. Kept between sessions.</summary>
    public static class PlayerProgress
    {
        private const string BeatenKey = "YourMoveStranger.BeatenTables";

        /// <summary>How many tables have been beaten. The table with this index is the next open one.</summary>
        public static int BeatenTables => SavedValues.GetInt(BeatenKey, 0);

        /// <summary>Beating an opponent opens the door to the next one. In a demo build every door is open.</summary>
        public static bool IsExitOpen(int tableIndex)
        {
#if DEMO_BUILD
            return true;
#else
            return tableIndex < BeatenTables;
#endif
        }

#if DEMO_BUILD
        /// <summary>The cabin then starts in the room of the table with this index.</summary>
        public static void Pretend(int beatenTables) => SavedValues.SetInt(BeatenKey, beatenTables);
#endif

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
