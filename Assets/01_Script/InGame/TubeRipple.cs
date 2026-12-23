using UnityEngine;
using UnityEngine.Rendering;

namespace SplashKitty.InGame
{
    /// <summary>
    /// 튜브 둘레의 물이 일렁이며 반투명한 선이 퍼지는 물결
    /// </summary>
    internal static class TubeRipple
    {
        /// <summary>
        /// 물결 셰이더 리소스 경로
        /// </summary>
        private const string ShaderPath = "Pond/TubeRipple";

        /// <summary>
        /// 물결 정렬 순서 (물고기와 물 표면보다 위, 연잎과 고양이보다 아래)
        /// </summary>
        private const int RippleOrder = 5;

        /// <summary>
        /// 같은 정렬 순서의 꽃잎, 물보라보다 먼저 그려지도록 카메라에서 밀어 두는 거리
        /// </summary>
        private const float BackDepth = 1f;

        /// <summary>
        /// 고양이 위치에서 물결 중심까지 높이 (튜브 좌표)
        /// </summary>
        private const float Lift = 51f;

        /// <summary>
        /// 동료용 작은 튜브에 맞춘 물결 크기 비율
        /// </summary>
        private const float SmallTubeScale = .88f;

        /// <summary>
        /// 고양이마다 물결 모양이 달라지도록 씨앗을 벌리는 간격
        /// </summary>
        private const float SeedStep = 3f;

        /// <summary>
        /// 씨앗이 되풀이되기까지의 고양이 수
        /// </summary>
        private const int SeedCount = 16;

        /// <summary>
        /// 물결을 그리는 사각형 크기 (튜브 좌표, 바깥 반지름 192와 세로 비율 .62를 덮음)
        /// </summary>
        private static readonly Vector2 QuadSize = new(400f, 260f);

        private static readonly int SizeId = Shader.PropertyToID("_Size");
        private static readonly int SeedId = Shader.PropertyToID("_Seed");

        /// <summary>
        /// 모든 물결이 함께 쓰는 머티리얼
        /// </summary>
        private static Material _material;

        /// <summary>
        /// 셰이더가 모양을 그릴 빈 사각형
        /// </summary>
        private static Sprite _quad;

        /// <summary>
        /// 다음 고양이가 받을 씨앗 번호
        /// </summary>
        private static int _nextSeed;

        public static void Attach(Transform cat, bool isSmallTube)
        {
            if (!Prepare()) return;

            SpriteRenderer ripple = PondArt.Layer(cat, "TubeRipple", 0);
            float scale = isSmallTube ? SmallTubeScale : 1f;
            PondArt.Place(ripple, _quad, QuadSize.x * scale, QuadSize.y * scale);
            ripple.transform.localPosition = Vector3.up * Lift;
            ripple.transform.position += Vector3.forward * BackDepth;
            ripple.sharedMaterial = _material;

            // 고양이 묶음에서 빼내, 모든 고양이보다 먼저 물 위에 그림
            SortingGroup group = ripple.gameObject.AddComponent<SortingGroup>();
            group.sortAtRoot = true;
            group.sortingOrder = RippleOrder;

            MaterialPropertyBlock block = new();
            ripple.GetPropertyBlock(block);
            block.SetFloat(SeedId, _nextSeed * SeedStep);
            ripple.SetPropertyBlock(block);
            _nextSeed = (_nextSeed + 1) % SeedCount;
        }

        private static bool Prepare()
        {
            if (!_material)
            {
                Shader shader = Resources.Load<Shader>(ShaderPath);
                if (!shader) return false;

                _material = new Material(shader);
                _material.SetVector(SizeId, QuadSize);
            }

            if (!_quad)
            {
                Texture2D texture = Texture2D.whiteTexture;
                _quad = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), Vector2.one * .5f, 1, 0,
                    SpriteMeshType.FullRect);
            }

            return true;
        }
    }
}
