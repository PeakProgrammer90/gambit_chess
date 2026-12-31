using GambitDefense.Core;
using UnityEngine;

namespace GambitDefense.Match
{
    /// <summary>One piece on the board: glides to its square, hops, shows its health and disappears.</summary>
    public sealed class UnitView : MonoBehaviour
    {
        private const float MoveLength = 0.2f;
        private const float HopLength = 0.25f;
        private const float DeathLength = 0.2f;
        private const float BarWidth = 0.8f;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        private Transform model;
        private Transform healthFill;
        private GameObject healthBar;
        private Vector3 from;
        private Vector3 to;
        private float arc;
        private float moveAge = MoveLength;
        private float hopAge = HopLength;
        private float deathAge = -1f;

        public Unit Unit { get; private set; }

        public static UnitView Create(Unit unit, GameObject prefab, float scale, float turn, Vector3 position, Transform parent)
        {
            UnitView view = new GameObject(prefab.name).AddComponent<UnitView>();
            view.Unit = unit;
            view.transform.SetParent(parent, false);
            view.transform.position = position;
            view.from = view.to = position;
            view.model = Instantiate(prefab, view.transform).transform;
            view.model.localScale *= scale;
            view.model.localRotation = Quaternion.Euler(0f, turn, 0f) * view.model.localRotation;
            return view;
        }

        public void MoveTo(Vector3 position, float jumpHeight)
        {
            from = transform.position;
            to = position;
            arc = jumpHeight;
            moveAge = 0f;
        }

        public void Hop()
        {
            hopAge = 0f;
        }

        public void ShowHealth(float ratio, Material material, Quaternion facing)
        {
            if (healthBar == null)
            {
                healthBar = new GameObject("Health");
                healthBar.transform.SetParent(transform, false);
                float top = model.GetComponentInChildren<Collider>().bounds.max.y - transform.position.y;
                healthBar.transform.localPosition = Vector3.up * (top + 0.15f);
                healthBar.transform.rotation = facing;
                CreateBar(material, new Color(0.12f, 0.08f, 0.08f), new Vector3(BarWidth + 0.08f, 0.18f, 1f), 0f);
                healthFill = CreateBar(material, new Color(0.9f, 0.25f, 0.2f), new Vector3(BarWidth, 0.1f, 1f), -0.01f);
            }

            healthFill.localScale = new Vector3(BarWidth * ratio, 0.1f, 1f);
            healthFill.localPosition = new Vector3(-BarWidth * (1f - ratio) / 2f, 0f, -0.01f);
        }

        public void Disappear()
        {
            deathAge = 0f;

            foreach (Collider part in GetComponentsInChildren<Collider>())
            {
                part.enabled = false;
            }
        }

        private void Update()
        {
            moveAge = Mathf.Min(MoveLength, moveAge + Time.deltaTime);
            float progress = moveAge / MoveLength;
            transform.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, progress))
                                 + Vector3.up * (arc * Mathf.Sin(progress * Mathf.PI));

            hopAge = Mathf.Min(HopLength, hopAge + Time.deltaTime);
            model.localPosition = Vector3.up * (0.3f * Mathf.Sin(hopAge / HopLength * Mathf.PI));

            if (deathAge < 0f)
            {
                return;
            }

            deathAge += Time.deltaTime;
            transform.localScale = Vector3.one * Mathf.Clamp01(1f - deathAge / DeathLength);

            if (deathAge >= DeathLength)
            {
                Destroy(gameObject);
            }
        }

        private Transform CreateBar(Material material, Color color, Vector3 size, float depth)
        {
            GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(bar.GetComponent<Collider>());
            bar.transform.SetParent(healthBar.transform, false);
            bar.transform.localPosition = new Vector3(0f, 0f, depth);
            bar.transform.localScale = size;
            MeshRenderer meshRenderer = bar.GetComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = material;
            meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            MaterialPropertyBlock block = new MaterialPropertyBlock();
            block.SetColor(BaseColor, color);
            meshRenderer.SetPropertyBlock(block);
            return bar.transform;
        }
    }
}
