using GambitDefense.Core;
using UnityEngine;

namespace GambitDefense.Match
{
    /// <summary>Builds the 3D board in the size the table asks for. a1 lies at this object's position.</summary>
    public sealed class BoardView : MonoBehaviour
    {
        private const float TileHeight = 0.1f;
        private const float FrameWidth = 0.4f;
        private const float FrameHeight = 0.15f;

        [SerializeField] private Material lightTile;
        [SerializeField] private Material darkTile;
        [SerializeField] private Material frame;

        private Transform tiles;

        public void Build(Board board)
        {
            if (tiles != null)
            {
                Destroy(tiles.gameObject);
            }

            tiles = new GameObject("Tiles").transform;
            tiles.SetParent(transform, false);

            for (int row = 0; row < board.Rows; row++)
            {
                for (int column = 0; column < board.Columns; column++)
                {
                    Material material = (column + row) % 2 == 0 ? darkTile : lightTile;
                    AddCube($"{(char)('a' + column)}{row + 1}", new Vector3(column, -TileHeight / 2f, row),
                        new Vector3(1f, TileHeight, 1f), material);
                }
            }

            float centerX = (board.Columns - 1) / 2f;
            float centerZ = (board.Rows - 1) / 2f;
            float y = -TileHeight + FrameHeight / 2f;
            float side = board.Rows + FrameWidth * 2f;
            AddCube("Frame left", new Vector3(-0.5f - FrameWidth / 2f, y, centerZ), new Vector3(FrameWidth, FrameHeight, side), frame);
            AddCube("Frame right", new Vector3(board.Columns - 0.5f + FrameWidth / 2f, y, centerZ), new Vector3(FrameWidth, FrameHeight, side), frame);
            AddCube("Frame bottom", new Vector3(centerX, y, -0.5f - FrameWidth / 2f), new Vector3(board.Columns, FrameHeight, FrameWidth), frame);
            AddCube("Frame top", new Vector3(centerX, y, board.Rows - 0.5f + FrameWidth / 2f), new Vector3(board.Columns, FrameHeight, FrameWidth), frame);
            AddCube("Midline", new Vector3(centerX, 0.005f, board.BuildRows - 0.5f), new Vector3(board.Columns, 0.01f, 0.08f), frame);
        }

        public Vector3 GetPosition(Vector2Int cell) => transform.TransformPoint(new Vector3(cell.x, 0f, cell.y));

        /// <summary>The square under a screen point, also when the point lies on a piece standing on it.</summary>
        public bool TryGetCell(Camera view, Vector2 screenPoint, Board board, out Vector2Int cell)
        {
            Ray ray = view.ScreenPointToRay(screenPoint);

            if (Physics.Raycast(ray, out RaycastHit hit) && hit.collider.GetComponentInParent<UnitView>() is UnitView unit)
            {
                cell = unit.Unit.Cell;
                return true;
            }

            cell = default;

            if (!new Plane(transform.up, transform.position).Raycast(ray, out float distance))
            {
                return false;
            }

            Vector3 local = transform.InverseTransformPoint(ray.GetPoint(distance));
            cell = new Vector2Int(Mathf.RoundToInt(local.x), Mathf.RoundToInt(local.z));
            return board.Contains(cell);
        }

        private void AddCube(string cubeName, Vector3 position, Vector3 size, Material material)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = cubeName;
            Destroy(cube.GetComponent<Collider>());
            cube.transform.SetParent(tiles, false);
            cube.transform.localPosition = position;
            cube.transform.localScale = size;
            cube.GetComponent<MeshRenderer>().sharedMaterial = material;
        }
    }
}
