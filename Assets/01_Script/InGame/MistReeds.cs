using UnityEngine;

namespace SplashKitty.InGame
{
    // 배경 오브젝트에 붙어 안개 호수 양쪽 가장자리에서 바람에 흔들리는 갈대숲
    public class MistReeds : MonoBehaviour
    {
        /// <summary>
        /// 갈대 포기 아틀라스 텍스처 이름
        /// </summary>
        private const string AtlasTexture = "MistReeds";

        /// <summary>
        /// 아틀라스 칸 크기 (px)
        /// </summary>
        private static readonly Vector2 CellSize = new(320f, 360f);

        /// <summary>
        /// 갈대 정렬 순서 (물 표현 레이어 위, 안개층과 고양이 아래)
        /// </summary>
        private const int ReedOrder = 5;

        /// <summary>
        /// 갈대 흔들림 (밑동은 그대로, 끝으로 갈수록 크게)
        /// </summary>
        private static readonly SwayArt.Settings Sway = new()
        {
            // 칸 위에서 240px 아래가 밑동
            Anchor = 1f - 240f / 360f,
            Reach = 240f / 360f,
            Amplitude = 0.028f,
            Speed = 1.3f,
            Wave = 2f,
        };

        /// <summary>
        /// 바람이 옆으로 번져 가는 정도 (배경 px당 위상)
        /// </summary>
        private const float PhasePerPixel = 0.004f;

        /// <summary>
        /// 갈대 포기마다 아틀라스 칸 (열, 행)과 배경 중심 기준 위치 (배경 px)
        /// 모두 물고기를 잡는 연못 타원 바깥 가장자리
        /// </summary>
        private static readonly (Vector2Int Cell, Vector2 Center)[] Layout =
        {
            (new Vector2Int(0, 0), new Vector2(-816f, 200.5f)),
            (new Vector2Int(1, 0), new Vector2(-776f, 110.5f)),
            (new Vector2Int(2, 0), new Vector2(-816f, 30.5f)),
            (new Vector2Int(3, 0), new Vector2(-766f, -49.5f)),
            (new Vector2Int(4, 0), new Vector2(-816f, -129.5f)),
            (new Vector2Int(5, 0), new Vector2(-726f, -159.5f)),
            (new Vector2Int(0, 1), new Vector2(-776f, -249.5f)),
            (new Vector2Int(1, 1), new Vector2(-646f, -249.5f)),
            (new Vector2Int(2, 1), new Vector2(-546f, -289.5f)),
            (new Vector2Int(3, 1), new Vector2(816f, 200.5f)),
            (new Vector2Int(4, 1), new Vector2(776f, 110.5f)),
            (new Vector2Int(5, 1), new Vector2(816f, 30.5f)),
            (new Vector2Int(0, 2), new Vector2(764f, -49.5f)),
            (new Vector2Int(1, 2), new Vector2(816f, -129.5f)),
            (new Vector2Int(2, 2), new Vector2(724f, -159.5f)),
            (new Vector2Int(3, 2), new Vector2(774f, -249.5f)),
            (new Vector2Int(4, 2), new Vector2(644f, -249.5f)),
            (new Vector2Int(5, 2), new Vector2(544f, -289.5f)),
        };

        /// <summary>
        /// 갈대 포기 렌더러
        /// </summary>
        private SpriteRenderer[] _clumps;

        public void Build()
        {
            Texture2D atlas = Resources.Load<Texture2D>("KittyMotion/" + AtlasTexture);
            _clumps = new SpriteRenderer[Layout.Length];

            for (int i = 0; i < Layout.Length; i++)
            {
                (Vector2Int cell, Vector2 center) = Layout[i];
                // 아틀라스 PNG는 위에서부터 행을 세지만 텍스처 좌표는 아래부터
                Rect rect = new(cell.x * CellSize.x, atlas.height - (cell.y + 1) * CellSize.y, CellSize.x, CellSize.y);
                SpriteRenderer clump = PondArt.Layer(transform, AtlasTexture, ReedOrder);
                SwayArt.Settings sway = Sway;

                clump.sprite = Sprite.Create(atlas, rect, Vector2.one * 0.5f, 1, 0, SpriteMeshType.FullRect);
                clump.transform.localPosition = center;
                // 바람이 한쪽에서 건너오듯 위치에 따라 위상을 엇갈림
                sway.Phase = center.x * PhasePerPixel + center.y * PhasePerPixel * 0.5f;
                SwayArt.Apply(clump, sway);
                _clumps[i] = clump;
            }
        }

        public void SetVisible(bool visible)
        {
            foreach (SpriteRenderer clump in _clumps)
            {
                clump.enabled = visible;
            }
        }
    }
}
