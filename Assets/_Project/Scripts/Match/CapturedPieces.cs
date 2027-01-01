using System.Collections.Generic;
using YourMoveStranger.Core;
using UnityEngine;

namespace YourMoveStranger.Match
{
    /// <summary>Lines up beaten pieces on the table next to the board, as in a real chess game.</summary>
    public sealed class CapturedPieces : MonoBehaviour
    {
        private const int RowLength = 17;
        private const float Spacing = 0.8f;
        private const float PieceScale = 0.64f;

        [Tooltip("Direction in which further rows are added.")]
        [SerializeField] private Vector3 rowDirection = Vector3.left;
        [SerializeField, Min(1)] private int maxRows = 2;

        private readonly List<GameObject> pieces = new List<GameObject>();

        public bool IsEmpty => pieces.Count == 0;

        public void Add(PieceData data)
        {
            if (pieces.Count >= RowLength * maxRows)
            {
                return;
            }

            int row = pieces.Count / RowLength;
            int place = pieces.Count % RowLength;
            GameObject piece = Instantiate(data.prefab, transform);
            piece.transform.localPosition = Vector3.forward * (place * Spacing) + rowDirection * (row * Spacing);
            piece.transform.localRotation = Quaternion.Euler(0f, data.turn, 0f) * piece.transform.localRotation;
            piece.transform.localScale *= data.scale * PieceScale;

            foreach (Collider part in piece.GetComponentsInChildren<Collider>())
            {
                Destroy(part);
            }

            pieces.Add(piece);
        }

        public void Clear()
        {
            pieces.ForEach(Destroy);
            pieces.Clear();
        }
    }
}
