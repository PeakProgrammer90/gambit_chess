using YourMoveStranger.Common;
using YourMoveStranger.Core;
using UnityEngine;

namespace YourMoveStranger.Match
{
    /// <summary>One place in the box next to the board. The piece in it rises when the player points at it or picks it.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class ShopSlot : MonoBehaviour
    {
        private const float PieceScale = 1.28f;
        private const float PointedHeight = 0.28f;
        private const float PickedHeight = 1.15f;
        private const float PickedTilt = -7f;
        private const float RiseTime = 0.09f;
        /// <summary>How much light is left on a piece that cannot be bought right now.</summary>
        private const float Dimmed = 0.4f;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [Tooltip("The plate in front of this place. Hidden while the place is empty.")]
        [SerializeField] private GameObject price;

        private MaterialPropertyBlock block;
        private Transform model;
        private Quaternion modelRotation;
        private float height;
        private float speed;
        private float target;
        private bool isBright;

        /// <summary>The piece for sale, or null.</summary>
        public TowerData Piece { get; private set; }

        /// <summary>Where the string of the paper tag is tied.</summary>
        public Vector3 Neck => transform.position + Vector3.up * (height + 0.75f);

        public void Fill(TowerData piece)
        {
            Piece = piece;
            price.SetActive(piece != null);
            GetComponent<Collider>().enabled = piece != null;

            if (model != null)
            {
                Destroy(model.gameObject);
            }

            if (piece == null)
            {
                return;
            }

            model = Instantiate(piece.prefab, transform).transform;
            model.localScale *= piece.scale * PieceScale;
            modelRotation = Quaternion.Euler(0f, piece.turn, 0f) * model.localRotation;
            model.localRotation = modelRotation;
            isBright = true;
            SteadyInk.Hold(model);

            foreach (Collider part in model.GetComponentsInChildren<Collider>())
            {
                Destroy(part);
            }
        }

        public void Show(bool isPointed, bool isPicked, bool canBuy)
        {
            target = isPicked ? PickedHeight : isPointed && canBuy ? PointedHeight : 0f;

            if (model != null && canBuy != isBright)
            {
                isBright = canBuy;
                Light();
            }
        }

        private void Update()
        {
            if (model == null)
            {
                return;
            }

            height = Mathf.SmoothDamp(height, target, ref speed, RiseTime);
            model.localPosition = Vector3.up * height;
            model.localRotation = Quaternion.Euler(0f, 0f, PickedTilt * height / PickedHeight) * modelRotation;
        }

        private void Light()
        {
            block ??= new MaterialPropertyBlock();

            foreach (Renderer part in model.GetComponentsInChildren<Renderer>())
            {
                Color color = part.sharedMaterial.GetColor(BaseColor) * (isBright ? 1f : Dimmed);
                part.GetPropertyBlock(block);
                block.SetColor(BaseColor, color);
                part.SetPropertyBlock(block);
            }
        }
    }
}
