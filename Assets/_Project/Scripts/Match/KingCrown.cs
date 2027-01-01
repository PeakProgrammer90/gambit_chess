using UnityEngine;

namespace YourMoveStranger.Match
{
    /// <summary>The points on the king's crown, one for each time he can still strike.</summary>
    public sealed class KingCrown : MonoBehaviour
    {
        [SerializeField] private GameObject[] points;

        public void Show(int strikesLeft)
        {
            for (int i = 0; i < points.Length; i++)
            {
                points[i].SetActive(i < strikesLeft);
            }
        }
    }
}
