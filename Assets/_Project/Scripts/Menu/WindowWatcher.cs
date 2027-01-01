using UnityEngine;

namespace YourMoveStranger.Menu
{
    /// <summary>Somebody who stands at the window for a while, and is gone as soon as the mouse comes near.</summary>
    public sealed class WindowWatcher : MonoBehaviour
    {
        [SerializeField] private GameObject figure;
        [Tooltip("Shortest and longest time at the window, in seconds.")]
        [SerializeField] private Vector2 stay = new Vector2(6f, 15f);
        [SerializeField] private Vector2 away = new Vector2(9f, 24f);
        [Tooltip("Distance of the mouse, as a part of the screen's height.")]
        [SerializeField] private float shyness = 0.14f;

        private float untilChange;

        /// <param name="pointer">In pixels of the camera's picture.</param>
        public void Tick(Vector2 pointer, Camera view)
        {
            untilChange -= Time.deltaTime;
            bool isNear = Vector2.Distance(pointer, view.WorldToScreenPoint(figure.transform.position)) < shyness * view.pixelHeight;

            if (figure.activeSelf ? isNear || untilChange <= 0f : !isNear && untilChange <= 0f)
            {
                figure.SetActive(!figure.activeSelf);
                Vector2 range = figure.activeSelf ? stay : away;
                untilChange = Random.Range(range.x, range.y);
            }
        }

        private void Awake()
        {
            figure.SetActive(false);
            untilChange = Random.Range(away.x, away.y) * 0.5f;
        }
    }
}
