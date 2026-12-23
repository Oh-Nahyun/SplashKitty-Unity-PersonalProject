using UnityEngine;
using UnityEngine.Rendering;

namespace SplashKitty.InGame
{
    /// <summary>
    /// 햇살이 연못을 비스듬히 가로지르며 반짝이는 윤슬. 화면을 칸으로 나눠 켜진 칸의 빛 조각만 그림
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class SunGlint : MonoBehaviour
    {
        /// <summary>
        /// 셰이더 리소스 경로
        /// </summary>
        private const string ShaderPath = "Pond/SunGlint";

        /// <summary>
        /// 화면 밖에서 걸쳐 들어오는 빛 조각까지 그리려고 더 두는 칸 수
        /// </summary>
        private const int CellMargin = 2;

        /// <summary>
        /// 같은 정렬 순서의 물 표현 레이어보다 앞에 그리는 깊이 (유닛)
        /// </summary>
        private const float Depth = -0.01f;

        /// <summary>
        /// 빛 조각이 하나씩 자리 잡는 칸 크기 (유닛)
        /// </summary>
        private static readonly Vector2 CellSize = new(0.5f, 0.19f);

        private static readonly int CellSizeId = Shader.PropertyToID("_CellSize");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int TintId = Shader.PropertyToID("_Tint");

        /// <summary>
        /// 윤슬을 비추는 카메라
        /// </summary>
        private Camera _camera;

        /// <summary>
        /// 윤슬 머티리얼
        /// </summary>
        private Material _material;

        /// <summary>
        /// 칸마다 사각형 하나씩 담은 메시
        /// </summary>
        private Mesh _mesh;

        /// <summary>
        /// 메시가 덮고 있는 칸 범위
        /// </summary>
        private RectInt _cells;

        public void Build(Camera targetCamera, int sortingOrder)
        {
            Shader shader = Resources.Load<Shader>(ShaderPath);
            if (shader == null) return;

            _camera = targetCamera;
            _material = new Material(shader);
            _material.SetVector(CellSizeId, CellSize);
            _mesh = new Mesh { name = "SunGlint" };
            GetComponent<MeshFilter>().sharedMesh = _mesh;

            MeshRenderer meshRenderer = GetComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = _material;
            meshRenderer.sortingOrder = sortingOrder;
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
            CoverView();
        }

        /// <summary>
        /// 윤슬 색(알파는 세기)과 지역 색을 바꿈
        /// </summary>
        public void SetColor(Color color, Color tint)
        {
            if (!_material) return;

            _material.SetColor(ColorId, color);
            _material.SetColor(TintId, tint);
        }

        private void LateUpdate()
        {
            if (_mesh) CoverView();
        }

        private void OnDestroy()
        {
            if (_mesh) Destroy(_mesh);
            if (_material) Destroy(_material);
        }

        // 화면 비율이 바뀌어 덮어야 할 칸이 달라졌을 때만 메시를 다시 만듦
        private void CoverView()
        {
            Vector2 center = _camera.transform.position;
            Vector2 half = new(_camera.orthographicSize * _camera.aspect, _camera.orthographicSize);
            Vector2Int min = Vector2Int.FloorToInt((center - half) / CellSize) - Vector2Int.one * CellMargin;
            Vector2Int max = Vector2Int.CeilToInt((center + half) / CellSize) + Vector2Int.one * CellMargin;
            RectInt cells = new(min, max - min);

            if (cells.Equals(_cells)) return;

            _cells = cells;
            FillMesh();
        }

        // 자리와 크기는 셰이더가 정하므로 정점에는 칸 번호와 모서리만 담음
        private void FillMesh()
        {
            int count = _cells.width * _cells.height;
            Vector3[] vertices = new Vector3[count * 4];
            Vector2[] corners = new Vector2[count * 4];
            int[] indices = new int[count * 4];
            int i = 0;

            foreach (Vector2Int cell in _cells.allPositionsWithin)
            {
                for (int corner = 0; corner < 4; corner++, i++)
                {
                    vertices[i] = new Vector3(cell.x, cell.y);
                    corners[i] = new Vector2(corner is 0 or 3 ? -1f : 1f, corner < 2 ? -1f : 1f);
                    indices[i] = i;
                }
            }

            _mesh.Clear();
            _mesh.vertices = vertices;
            _mesh.uv = corners;
            _mesh.SetIndices(indices, MeshTopology.Quads, 0, false);
            _mesh.bounds = new Bounds(Vector2.Scale(_cells.center, CellSize), Vector2.Scale(_cells.size, CellSize));
            transform.position = Vector3.forward * Depth;
        }
    }
}
