using UnityEngine;

namespace YourMoveStranger.Match
{
    public enum HintSubject
    {
        Wave,
        Material,
        Strikes,
        Clock,
        Beaten,
        Lost
    }

    /// <summary>Something on the table that is explained on the paper tag while the mouse rests on it.</summary>
    public sealed class TableHint : MonoBehaviour
    {
        [SerializeField] private HintSubject subject;

        public HintSubject Subject => subject;
    }
}
