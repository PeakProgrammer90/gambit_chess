using YourMoveStranger.Core;
using UnityEngine;

namespace YourMoveStranger.Match
{
    /// <summary>Builds the 3D board in the size the table asks for. a1 lies at this object's position.</summary>
    public sealed class BoardView : MonoBehaviour
    {
        /// <summary>Height of the wooden slab, so the board's underside rests on the table.</summary>
        public const float SlabHeight = 0.4f;

        private const float TileHeight = 0.12f;
        private const float FrameWidth = 0.55f;
        private const float FrameLift = 0.06f;
        private const float InlayWidth = 0.07f;

        [SerializeField] private Mesh tileMesh;
        [SerializeField] private Material lightTile;
        [SerializeField] private Material darkTile;
        [SerializeField] private Material frame;
        [SerializeField] private Material inlay;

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
                    AddTile(column, row);
                }
            }

            float width = board.Columns;
            float length = board.Rows;
            float centerX = (width - 1f) / 2f;
            float centerZ = (length - 1f) / 2f;
            float frameHeight = SlabHeight + FrameLift;
            float frameY = FrameLift - frameHeight / 2f;
            float frameX = width / 2f + FrameWidth / 2f;
            float frameZ = length / 2f + FrameWidth / 2f;
            float inlayX = width / 2f + InlayWidth / 2f;
            float inlayZ = length / 2f + InlayWidth / 2f;

            AddCube("Slab", new Vector3(centerX, -(SlabHeight + TileHeight) / 2f, centerZ), new Vector3(width, SlabHeight - TileHeight, length), frame);

            foreach (int side in new[] { -1, 1 })
            {
                AddCube("Frame", new Vector3(centerX + side * frameX, frameY, centerZ), new Vector3(FrameWidth, frameHeight, length + FrameWidth * 2f), frame);
                AddCube("Frame", new Vector3(centerX, frameY, centerZ + side * frameZ), new Vector3(width, frameHeight, FrameWidth), frame);
                AddCube("Inlay", new Vector3(centerX + side * inlayX, FrameLift, centerZ), new Vector3(InlayWidth, 0.02f, length + InlayWidth * 2f), inlay);
                AddCube("Inlay", new Vector3(centerX, FrameLift, centerZ + side * inlayZ), new Vector3(width, 0.02f, InlayWidth), inlay);
            }

            // The seam between the player's half and the opponent's half.
            AddCube("Seam", new Vector3(centerX, 0.004f, board.BuildRows - 0.5f), new Vector3(width, 0.02f, InlayWidth), inlay);
        }

        public Vector3 GetPosition(Vector2Int cell) => transform.TransformPoint(new Vector3(cell.x, 0f, cell.y));

        /// <summary>The square under the pointer, or null. A piece that stands in front of it makes no difference.</summary>
        public Vector2Int? GetCell(Ray ray, Board board)
        {
            if (!new Plane(transform.up, transform.position).Raycast(ray, out float distance))
            {
                return null;
            }

            Vector3 local = transform.InverseTransformPoint(ray.GetPoint(distance));
            Vector2Int cell = new Vector2Int(Mathf.RoundToInt(local.x), Mathf.RoundToInt(local.z));
            return board.Contains(cell) ? cell : null;
        }

        private void AddTile(int column, int row)
        {
            GameObject tile = new GameObject($"{(char)('a' + column)}{row + 1}");
            tile.transform.SetParent(tiles, false);
            tile.transform.localPosition = new Vector3(column, -TileHeight / 2f, row);
            // Turning the tiles varies the wood grain, so no two neighbours look the same.
            tile.transform.localRotation = Quaternion.Euler(0f, (column * 7 + row * 3) % 4 * 90f, 0f);
            tile.AddComponent<MeshFilter>().sharedMesh = tileMesh;
            MeshRenderer wood = tile.AddComponent<MeshRenderer>();
            wood.sharedMaterial = (column + row) % 2 == 0 ? darkTile : lightTile;
            // The tiles lie flush in their frame. Nobody would see their shadows, but all of them would be drawn.
            wood.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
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
