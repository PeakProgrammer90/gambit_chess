using YourMoveStranger.Common;
using YourMoveStranger.Core;
using UnityEngine;

namespace YourMoveStranger.Match
{
    /// <summary>One piece on the board: drops in, moves, stomps, shows its health and topples when beaten.</summary>
    public sealed class UnitView : MonoBehaviour
    {
        private const float DropLength = 0.28f;
        private const float DropHeight = 2.2f;
        private const float MoveLength = 0.24f;
        private const float HopLength = 0.28f;
        private const float SquashLength = 0.16f;
        private const float DeathLength = 0.55f;
        private const float BarWidth = 0.8f;
        private const float BaseWidth = 0.9f;
        private const float UsualScale = 2.1f;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        private Transform model;
        private Transform healthFill;
        private GameObject healthBar;
        private GameObject felt;
        private Vector3 modelScale;
        private Vector3 from;
        private Vector3 to;
        private float arc;
        private float dropAge;
        private float moveAge = MoveLength;
        private float hopAge = HopLength;
        private float squashAge = SquashLength;
        private float deathAge = -1f;
        private Vector3 fallAxis;

        public Unit Unit { get; private set; }

        /// <summary>Raised when the piece touches the board after dropping in, moving or stomping.</summary>
        public event System.Action<UnitView> Landed;

        public static UnitView Create(Unit unit, Vector3 position, Transform parent, MatchTheme theme)
        {
            PieceData data = unit.Piece;
            UnitView view = new GameObject(data.prefab.name).AddComponent<UnitView>();
            view.Unit = unit;
            view.transform.SetParent(parent, false);
            view.transform.position = position;
            view.from = view.to = position;
            view.model = Instantiate(data.prefab, view.transform).transform;
            view.model.localScale *= data.scale;
            view.modelScale = view.model.localScale;
            view.model.localRotation = Quaternion.Euler(0f, data.turn, 0f) * view.model.localRotation;
            view.AddFelt(theme.pieceBase, unit is Tower ? theme.ownBase : theme.enemyBase, BaseWidth * Mathf.Max(1f, data.scale / UsualScale));
            SteadyInk.Hold(view);
            view.model.localPosition = Vector3.up * DropHeight;
            return view;
        }

        public void MoveTo(Vector3 position)
        {
            from = transform.position;
            to = position;
            arc = Unit.Piece.leapHeight;
            moveAge = 0f;
        }

        public void Hop()
        {
            hopAge = 0f;
        }

        public void ShowHealth(float ratio, MatchTheme theme, Quaternion facing)
        {
            if (healthBar == null)
            {
                healthBar = new GameObject("Health");
                healthBar.transform.SetParent(transform, false);
                Collider body = model.GetComponentInChildren<Collider>();
                float top = body.bounds.max.y - model.position.y;
                healthBar.transform.localPosition = Vector3.up * (top + 0.25f);
                CreateBar(theme.healthBar, theme.healthBack, new Vector3(BarWidth + 0.08f, 0.2f, 1f), 0f);
                healthFill = CreateBar(theme.healthBar, theme.healthFill, new Vector3(BarWidth, 0.12f, 1f), -0.01f);
            }

            healthBar.transform.rotation = facing;
            healthFill.localScale = new Vector3(BarWidth * ratio, 0.12f, 1f);
            healthFill.localPosition = new Vector3(-BarWidth * (1f - ratio) / 2f, 0f, -0.01f);
        }

        /// <summary>Knocks the piece over, away from the given direction, and removes it.</summary>
        public void Topple(Vector3 pushedTowards)
        {
            deathAge = 0f;
            felt.SetActive(false);
            fallAxis = Vector3.Cross(Vector3.up, pushedTowards.normalized);

            if (healthBar != null)
            {
                healthBar.SetActive(false);
            }

            foreach (Collider part in GetComponentsInChildren<Collider>())
            {
                part.enabled = false;
            }
        }

        private void Update()
        {
            float height = 0f;

            if (Advance(ref dropAge, DropLength, out float drop))
            {
                Land();
            }

            height += DropHeight * (1f - drop * drop);

            if (Advance(ref moveAge, MoveLength, out float move))
            {
                Land();
            }

            transform.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, move))
                                 + Vector3.up * (arc * Mathf.Sin(move * Mathf.PI));

            if (Advance(ref hopAge, HopLength, out float hop))
            {
                Land();
            }

            height += 0.55f * Mathf.Sin(hop * Mathf.PI);
            Advance(ref squashAge, SquashLength, out float squash);
            float flat = 0.18f * Mathf.Sin(squash * Mathf.PI);
            model.localPosition = Vector3.up * height;
            model.localScale = Vector3.Scale(modelScale, new Vector3(1f + flat * 0.5f, 1f - flat, 1f + flat * 0.5f));

            if (deathAge >= 0f)
            {
                Fall();
            }
        }

        /// <summary>Returns true in the one frame in which the timer reaches its end.</summary>
        private static bool Advance(ref float age, float length, out float progress)
        {
            bool wasRunning = age < length;
            age = Mathf.Min(length, age + Time.deltaTime);
            progress = age / length;
            return wasRunning && age >= length;
        }

        private void Land()
        {
            squashAge = 0f;
            Landed?.Invoke(this);
        }

        private void Fall()
        {
            deathAge += Time.deltaTime;
            float progress = Mathf.Clamp01(deathAge / DeathLength);
            float fall = Mathf.Clamp01(progress / 0.6f);
            transform.rotation = Quaternion.AngleAxis(88f * fall * fall, fallAxis);
            transform.localScale = Vector3.one * (1f - Mathf.InverseLerp(0.65f, 1f, progress));

            if (progress >= 1f)
            {
                Destroy(gameObject);
            }
        }

        /// <summary>A round piece of felt that shows from afar whose piece this is.</summary>
        private void AddFelt(Material material, Color color, float width)
        {
            felt = CreateQuad(transform, material, color).gameObject;
            felt.transform.localPosition = Vector3.up * 0.045f;
            felt.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            felt.transform.localScale = new Vector3(width, width, 1f);
        }

        private Transform CreateBar(Material material, Color color, Vector3 size, float depth)
        {
            Transform bar = CreateQuad(healthBar.transform, material, color);
            bar.localPosition = new Vector3(0f, 0f, depth);
            bar.localScale = size;
            return bar;
        }

        private static Transform CreateQuad(Transform parent, Material material, Color color)
        {
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(quad.GetComponent<Collider>());
            quad.transform.SetParent(parent, false);
            MeshRenderer meshRenderer = quad.GetComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = material;
            meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            MaterialPropertyBlock block = new MaterialPropertyBlock();
            block.SetColor(BaseColor, color);
            meshRenderer.SetPropertyBlock(block);
            return quad.transform;
        }
    }
}
