using UnityEngine;

namespace YourMoveStranger.Hub
{
    /// <summary>
    /// The room goes on towards the camera here, which only screens wider than 16:9 can see.
    /// While the camera moves through a wall it would be in the way, so it goes dark and slides out of the picture.
    /// </summary>
    public sealed class RoomFront : MonoBehaviour
    {
        private const float UsualAspect = 16f / 9f;
        private const float FadeLength = 0.25f;
        private const float SlideLength = 0.4f;
        private const float SlideWay = 6f;
        /// <summary>How far from the middle of the room the camera still is inside it for sure.</summary>
        private const float Inside = 2f;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int Cuts = Shader.PropertyToID("_Cuts");

        [SerializeField] private HubCamera hubCamera;

        private MaterialPropertyBlock block;
        private Renderer[] parts;
        private Camera view;
        private Vector3 place;
        /// <summary>From 0 to 1 it slides into the picture, from 1 to 2 it gets its colours.</summary>
        private float state;
        private float shown = -1f;

        private bool IsInRoom => !hubCamera.IsPassing && Mathf.Abs(hubCamera.transform.position.x - transform.position.x) < Inside;

        private void Awake()
        {
            block = new MaterialPropertyBlock();
            parts = GetComponentsInChildren<Renderer>();
            view = hubCamera.GetComponent<Camera>();
            place = transform.localPosition;
        }

        private void OnEnable() => state = hubCamera.IsPassing ? 0f : 2f;

        private void LateUpdate()
        {
            state = Mathf.MoveTowards(state, IsInRoom ? 2f : 0f, Time.deltaTime / (state < 1f ? SlideLength : FadeLength));
            Show(view.aspect > UsualAspect + 0.01f ? state : 0f);
        }

        private void Show(float amount)
        {
            if (Mathf.Approximately(amount, shown))
            {
                return;
            }

            shown = amount;
            float colour = Mathf.Clamp01(amount - 1f);
            transform.localPosition = place + Vector3.back * (SlideWay * (1f - Mathf.Clamp01(amount)));

            foreach (Renderer part in parts)
            {
                part.enabled = amount > 0f;

                for (int i = 0; i < part.sharedMaterials.Length; i++)
                {
                    // The ink in the cuts is not quite black, so it has to fade as well.
                    block.SetColor(BaseColor, part.sharedMaterials[i].GetColor(BaseColor) * colour);
                    block.SetFloat(Cuts, part.sharedMaterials[i].GetFloat(Cuts) * colour);
                    part.SetPropertyBlock(block, i);
                }
            }
        }
    }
}
