using UnityEngine;
using System.Collections.Generic;

namespace SplashKitty.InGame
{
    // Art is measured in the HTML canvas's local units, with Y inverted at the view boundary.
    internal static class PondArt
    {
        private static readonly Dictionary<string, Sprite> Cache = new();

        /// <summary>
        /// 셰이더가 모양을 그릴 빈 사각형
        /// </summary>
        private static Sprite _blank;

        public static Sprite Blank
        {
            get
            {
                if (_blank) return _blank;
                Texture2D texture = Texture2D.whiteTexture;
                _blank = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), Vector2.one * .5f, 1, 0,
                    SpriteMeshType.FullRect);
                return _blank;
            }
        }

        public static Sprite Get(string name, int frame = -1)
        {
            string key = frame < 0 ? name : name + ":" + frame;
            if (Cache.TryGetValue(key, out var sprite) && sprite) return sprite;
            Texture2D texture = Resources.Load<Texture2D>("KittyMotion/" + name);
            Rect rect = new(0, 0, texture.width, texture.height);
            if (frame >= 0)
            {
                rect.size /= 8;
                rect.position = Vector2.Scale(rect.size, new Vector2(frame % 8, 7 - frame / 8));
            }
            sprite = Sprite.Create(texture, rect, Vector2.one * .5f, 1, 0, SpriteMeshType.FullRect);
            Cache[key] = sprite;
            return sprite;
        }

        public static Sprite GetLower(string name, float fraction)
        {
            string key = name + ":lower:" + fraction;
            if (Cache.TryGetValue(key, out var sprite) && sprite) return sprite;
            Texture2D texture = Resources.Load<Texture2D>("KittyMotion/" + name);
            Rect rect = new(0, 0, texture.width, texture.height * fraction);
            sprite = Sprite.Create(texture, rect, new Vector2(.5f, .5f / fraction), 1, 0, SpriteMeshType.FullRect);
            Cache[key] = sprite;
            return sprite;
        }

        public static SpriteRenderer Layer(Transform parent, string label, int order)
        {
            var layer = new GameObject(label).AddComponent<SpriteRenderer>();
            layer.transform.SetParent(parent, false);
            layer.sortingOrder = order;
            return layer;
        }

        public static void Place(SpriteRenderer layer, Sprite sprite, float width, float height)
        {
            layer.sprite = sprite;
            layer.transform.localScale = new Vector3(width / sprite.rect.width, height / sprite.rect.height, 1);
        }

        public static Quaternion Rotation(float radians) => Quaternion.Euler(0, 0, -radians * Mathf.Rad2Deg);
    }
}
