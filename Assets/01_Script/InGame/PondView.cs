using SplashKitty.Core;
using SplashKitty.Data;
using UnityEngine;

namespace SplashKitty.InGame
{
    public readonly struct PondArea
    {
        /// <summary>
        /// 타원 중심 월드 위치
        /// </summary>
        public readonly Vector2 Center;

        /// <summary>
        /// 타원 가로, 세로 반지름 (유닛)
        /// </summary>
        public readonly Vector2 Radii;

        public PondArea(Vector2 center, Vector2 radii)
        {
            Center = center;
            Radii = radii;
        }

        public float NormalizedDistance(Vector2 point)
        {
            float dx = (point.x - Center.x) / Radii.x;
            float dy = (point.y - Center.y) / Radii.y;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        public Vector2 RandomPoint(float margin, float randomA, float randomB)
        {
            float distance = Mathf.Sqrt(randomA) * margin;
            float angle = randomB * Mathf.PI * 2f;
            Vector2 offset = new(Mathf.Cos(angle) * Radii.x * distance, Mathf.Sin(angle) * Radii.y * distance);
            return Center + offset;
        }

        public Vector2 PointOnRim(float angleDeg, float offset)
        {
            float rad = angleDeg * Mathf.Deg2Rad;
            Vector2 rimOffset = new(Mathf.Cos(rad) * (Radii.x + offset), Mathf.Sin(rad) * (Radii.y + offset));
            return Center + rimOffset;
        }
    }

    public class PondView : MonoBehaviour
    {
        /// <summary>
        /// 배경 일러스트 정렬 순서
        /// </summary>
        private const int BackgroundOrder = -40;

        /// <summary>
        /// 임시 연못 테두리 정렬 순서
        /// </summary>
        private const int RimOrder = -30;

        /// <summary>
        /// 임시 연못 물 정렬 순서
        /// </summary>
        private const int WaterOrder = -20;

        /// <summary>
        /// 임시 연못 반사광 정렬 순서
        /// </summary>
        private const int ShineOrder = -19;

        /// <summary>
        /// 물 표현 레이어 정렬 순서 (물고기 위, 연잎과 고양이 튜브 아래)
        /// </summary>
        private const int WaterSurfaceOrder = 4;

        /// <summary>
        /// 물 표현 셰이더 리소스 경로
        /// </summary>
        private const string WaterSurfaceShaderPath = "Pond/WaterSurface";

        /// <summary>
        /// 기본 연못 배경 텍스처 이름
        /// </summary>
        private const string DefaultBackground = "PondWater";

        /// <summary>
        /// 벚꽃 개울 배경 텍스처 이름
        /// </summary>
        private const string SakuraBackground = "SakuraStream";

        /// <summary>
        /// 안개 호수 배경 텍스처 이름
        /// </summary>
        private const string MistBackground = "MistLake";

        /// <summary>
        /// 기본 연못 물빛 (물고기를 덮는 색과 진하기)
        /// </summary>
        private static readonly Color DefaultWaterTint = new(0.06f, 0.52f, 0.56f, 0.24f);

        /// <summary>
        /// 기본 연못 물 밑 빛 그물 색과 밝기
        /// </summary>
        private static readonly Color DefaultWaterHighlight = new(0.86f, 1f, 0.96f, 0.22f);

        /// <summary>
        /// 벚꽃 개울 물빛 (동네 연못과 같은 결로 조금 더 맑게)
        /// </summary>
        private static readonly Color SakuraWaterTint = new(0.1f, 0.6f, 0.6f, 0.18f);

        /// <summary>
        /// 벚꽃 개울 물 밑 빛 그물 색과 밝기 (동네 연못과 비슷한 세기)
        /// </summary>
        private static readonly Color SakuraWaterHighlight = new(0.92f, 1f, 0.96f, 0.22f);

        /// <summary>
        /// 안개 호수 물빛 (푸른 라벤더로 옅게 덮음)
        /// </summary>
        private static readonly Color MistWaterTint = new(0.3f, 0.36f, 0.56f, 0.2f);

        /// <summary>
        /// 안개 호수 물 밑 빛 그물 색과 밝기 (안개에 가려 은은하게)
        /// </summary>
        private static readonly Color MistWaterHighlight = new(0.94f, 0.94f, 1f, 0.16f);

        /// <summary>
        /// 기본 연못 윤슬 색과 세기 (배경에 그려진 크림색 붓 자국에 맞춤)
        /// </summary>
        private static readonly Color DefaultSunGlint = new(1f, 0.93f, 0.64f, 0.56f);

        /// <summary>
        /// 벚꽃 개울 윤슬 색과 세기 (꽃잎에 어울리는 살구빛)
        /// </summary>
        private static readonly Color SakuraSunGlint = new(1f, 0.9f, 0.8f, 0.56f);

        /// <summary>
        /// 안개 호수 윤슬 색과 세기 (안개에 가려 옅은 라벤더빛)
        /// </summary>
        private static readonly Color MistSunGlint = new(0.93f, 0.94f, 1f, 0.45f);

        /// <summary>
        /// 테두리 색에 섞는 검정 비율
        /// </summary>
        private const float RimDarken = 0.35f;

        /// <summary>
        /// 반사광 알파
        /// </summary>
        private const float ShineAlpha = 0.08f;

        /// <summary>
        /// 반사광 크기의 연못 반지름 배율
        /// </summary>
        private const float ShineSizeRatio = 1.2f;

        /// <summary>
        /// 테두리가 물보다 큰 정도 (유닛)
        /// </summary>
        private static readonly Vector2 RimPadding = new(0.5f, 0.4f);

        /// <summary>
        /// 반사광 위치의 연못 반지름 비율
        /// </summary>
        private static readonly Vector2 ShineOffsetRatio = new(-0.25f, 0.3f);

        /// <summary>
        /// 배경 일러스트 렌더러
        /// </summary>
        private SpriteRenderer _background;

        /// <summary>
        /// 물고기 위를 덮는 물빛, 일렁이는 빛 레이어
        /// </summary>
        private SpriteRenderer _waterSurface;

        /// <summary>
        /// 물 위에서 반짝이는 윤슬 레이어
        /// </summary>
        private SunGlint _sunGlint;

        /// <summary>
        /// 벚꽃 개울에서 물 위를 떠내려가는 꽃잎
        /// </summary>
        private SakuraPetals _petals;

        /// <summary>
        /// 안개 호수 가장자리를 흘러가는 안개층
        /// </summary>
        private MistFog _fog;

        /// <summary>
        /// 안개 호수 가장자리에서 흔들리는 갈대숲
        /// </summary>
        private MistReeds _reeds;

        /// <summary>
        /// 안개 호수 버드나무에서 떨어지는 잎
        /// </summary>
        private WillowLeaves _willowLeaves;

        /// <summary>
        /// 지금 적용된 연못 꾸밈 이름
        /// </summary>
        private string _style = string.Empty;

        /// <summary>
        /// 배경 위에 떠다니는 연잎, 연꽃 장식
        /// </summary>
        private PondDecor _decor;

        /// <summary>
        /// 임시 연못 테두리 렌더러
        /// </summary>
        private SpriteRenderer _rim;

        /// <summary>
        /// 임시 연못 물 렌더러
        /// </summary>
        private SpriteRenderer _water;

        /// <summary>
        /// 임시 연못 반사광 렌더러
        /// </summary>
        private SpriteRenderer _shine;

        /// <summary>
        /// 배경색을 바꿀 카메라
        /// </summary>
        private Camera _camera;

        public void Initialize(PondArea area, Camera targetCamera, Sprite backgroundSprite)
        {
            _camera = targetCamera;
            if (backgroundSprite != null)
            {
                CreateBackground(backgroundSprite);
            }
            else
            {
                CreateFallbackPond(area);
            }
        }

        private void CreateBackground(Sprite sprite)
        {
            GameObject go = new("Background");
            go.transform.SetParent(transform, false);
            _background = go.AddComponent<SpriteRenderer>();
            _background.sprite = sprite;
            _background.sortingOrder = BackgroundOrder;
            _decor = go.AddComponent<PondDecor>();
            _decor.Build(_style);
            CreateWaterSurface(go.transform, sprite);
            FitToCameraView(go.transform, sprite);
        }

        // 배경과 같은 크기로 겹쳐 두면 화면 맞춤과 세로 회전을 그대로 따라감
        private void CreateWaterSurface(Transform parent, Sprite sprite)
        {
            Shader shader = Resources.Load<Shader>(WaterSurfaceShaderPath);
            if (shader == null) return;

            GameObject go = new("WaterSurface");
            go.transform.SetParent(parent, false);
            _waterSurface = go.AddComponent<SpriteRenderer>();
            _waterSurface.sprite = sprite;
            _waterSurface.sharedMaterial = new Material(shader);
            _waterSurface.sortingOrder = WaterSurfaceOrder;
        }

        /// <summary>
        /// 물 위에 햇살이 길을 내며 반짝이는 윤슬을 얹음
        /// </summary>
        public void ShowSunGlint()
        {
            if (_background == null || _sunGlint) return;

            GameObject go = new("SunGlint");
            go.transform.SetParent(transform, false);
            _sunGlint = go.AddComponent<SunGlint>();
            _sunGlint.Build(_camera, WaterSurfaceOrder);
            _sunGlint.SetColor(DefaultSunGlint, _background.color);
        }

        private void FitToCameraView(Transform target, Sprite sprite)
        {
            float viewHeight = _camera.orthographicSize * 2f;
            float viewWidth = viewHeight * _camera.aspect;
            Vector3 spriteSize = sprite.bounds.size;
            bool portrait = viewHeight > viewWidth;
            Vector3 cameraPosition = _camera.transform.position;

            target.position = new Vector3(cameraPosition.x, cameraPosition.y, 0f);
            target.localRotation = Quaternion.Euler(0, 0, portrait ? -90 : 0);
            target.localScale = new Vector3((portrait ? viewHeight : viewWidth) / spriteSize.x,
                (portrait ? viewWidth : viewHeight) / spriteSize.y, 1);
        }

        private void LateUpdate()
        {
            if (_background) FitToCameraView(_background.transform, _background.sprite);
        }

        private void CreateFallbackPond(PondArea area)
        {
            Vector2 waterSize = area.Radii * 2f;

            transform.position = area.Center;
            _rim = CreateLayer("Rim", waterSize + RimPadding, RimOrder);
            _water = CreateLayer("Water", waterSize, WaterOrder);
            _shine = CreateLayer("Shine", area.Radii * ShineSizeRatio, ShineOrder);
            _shine.transform.localPosition = Vector2.Scale(area.Radii, ShineOffsetRatio);
        }

        private SpriteRenderer CreateLayer(string layerName, Vector2 size, int sortingOrder)
        {
            GameObject go = new(layerName);
            go.transform.SetParent(transform, false);
            go.transform.localScale = new Vector3(size.x, size.y, 1f);

            SpriteRenderer layer = go.AddComponent<SpriteRenderer>();
            layer.sprite = ProceduralSprites.Circle;
            layer.sortingOrder = sortingOrder;
            return layer;
        }

        // 배경과 같은 지역 색 (물고기 등 연못 위 요소를 같은 분위기로 물들일 때 사용)
        public Color Tint => _background ? _background.color : Color.white;

        // 지금 지역의 물빛 (등장 연출의 물속 색)
        public Color WaterColor
        {
            get
            {
                Color tint = Tint;
                Color water = _waterSurface ? _waterSurface.sharedMaterial.GetColor("_Tint") : DefaultWaterTint;

                return new Color(water.r * tint.r, water.g * tint.g, water.b * tint.b);
            }
        }

        public void ApplyRegion(RegionRow region)
        {
            if (_background != null)
            {
                Color tint = GetBackgroundTint(region);

                ApplyStyle(region.pondStyle ?? string.Empty);
                _background.color = tint;
                _decor.SetTint(tint);
                // 물빛과 빛 그물도 배경과 같은 지역 색으로 물듦
                if (_waterSurface) _waterSurface.color = new Color(tint.r, tint.g, tint.b, 1f);
                if (_sunGlint) _sunGlint.SetColor(GetSunGlintColor(_style), tint);
            }
            else
            {
                ApplyFallbackPondColors(ColorUtil.Parse(region.waterColor));
            }

            if (_camera != null)
            {
                _camera.backgroundColor = ColorUtil.Parse(region.groundColor);
            }
        }

        // 지역마다 배경 그림, 모서리 장식, 꽃잎, 안개, 갈대, 버들잎 연출을 바꿔 끼움
        private void ApplyStyle(string style)
        {
            if (style == _style) return;

            _style = style;
            bool sakura = style == PondDecor.SakuraStyle;
            bool mist = style == PondDecor.MistStyle;
            Sprite sprite = PondArt.Get(sakura ? SakuraBackground : mist ? MistBackground : DefaultBackground);
            _background.sprite = sprite;
            if (_waterSurface)
            {
                _waterSurface.sprite = sprite;
                _waterSurface.sharedMaterial.SetColor("_Tint", sakura ? SakuraWaterTint : mist ? MistWaterTint : DefaultWaterTint);
                _waterSurface.sharedMaterial.SetColor("_Highlight",
                    sakura ? SakuraWaterHighlight : mist ? MistWaterHighlight : DefaultWaterHighlight);
            }
            _decor.Build(style);

            if (sakura && !_petals)
            {
                _petals = _background.gameObject.AddComponent<SakuraPetals>();
                _petals.Build();
            }
            if (_petals) _petals.SetVisible(sakura);

            if (mist && !_fog)
            {
                _fog = _background.gameObject.AddComponent<MistFog>();
                _fog.Build();
            }
            if (_fog) _fog.SetVisible(mist);

            if (mist && !_reeds)
            {
                _reeds = _background.gameObject.AddComponent<MistReeds>();
                _reeds.Build();
            }
            if (_reeds) _reeds.SetVisible(mist);

            if (mist && !_willowLeaves)
            {
                _willowLeaves = _background.gameObject.AddComponent<WillowLeaves>();
                _willowLeaves.Build();
            }
            if (_willowLeaves) _willowLeaves.SetVisible(mist);
        }

        private static Color GetSunGlintColor(string style) => style switch
        {
            PondDecor.SakuraStyle => SakuraSunGlint,
            PondDecor.MistStyle => MistSunGlint,
            _ => DefaultSunGlint,
        };

        private static Color GetBackgroundTint(RegionRow region)
        {
            if (string.IsNullOrEmpty(region.backgroundTint)) return Color.white;

            return ColorUtil.Parse(region.backgroundTint);
        }

        private void ApplyFallbackPondColors(Color water)
        {
            _water.color = water;
            _rim.color = Color.Lerp(water, Color.black, RimDarken);
            _shine.color = Color.white.WithAlpha(ShineAlpha);
        }
    }
}
