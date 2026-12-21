using UnityEngine;
using static UnityEngine.Mathf;

namespace SplashKitty.InGame
{
    // Both rigs use the same local coordinates as the prototype's 206-unit tube.
    public sealed class PawStrikeView : MonoBehaviour
    {
        private const float RestHeight = 33;
        private float _travel;
        public float ContactX => 34 + 14 * _travel / 58f;
        public float ContactY => RestHeight - _travel;

        private readonly SpriteRenderer[] _arms = new SpriteRenderer[2];
        private readonly SpriteRenderer[] _paws = new SpriteRenderer[2];
        private readonly Sprite[] _frames = new Sprite[64];

        public static float Extension(float phase) => Pow(Clamp01((phase - .47f) / .53f), 2);
        public static float Recovery(float since) => Clamp01(1 - (since - .05f) * 4.1f);

        public void Initialize(int skin, int armOrder, int pawOrder, float travel)
        {
            _travel = travel;
            for (int i = 0; i < 2; i++)
            {
                _arms[i] = PondArt.Layer(transform, "Sleeve", armOrder);
                _paws[i] = PondArt.Layer(transform, "Paw", pawOrder);
                _arms[i].flipX = _paws[i].flipX = i == 0;
            }
            SetSkin(skin);
        }

        public void SetSkin(int skin)
        {
            for (int i = 0; i < _frames.Length; i++)
                _frames[i] = PondArt.Get("Arm" + skin, i);
            for (int i = 0; i < 2; i++)
            {
                PondArt.Place(_arms[i], _frames[0], 64, 112);
                PondArt.Place(_paws[i], PondArt.Get("Paw" + skin), 32, 32);
            }
        }

        public void Pose(float side, float reach, float lift, float flick)
        {
            for (int i = 0; i < 2; i++)
            {
                int s = i * 2 - 1;
                float extend = s == side ? reach * (_travel / 58f) : 0;
                float shake = s == side ? flick : 0;
                float x = 34 + extend * 14 + shake * 6;
                float y = -RestHeight + extend * 58 - (s == side ? lift * 12 : 0)
                    + Sin(Time.time * 2 + s) * 1.3f;
                // The baked sleeves span canvas y = -47 to +27. Keep the shoulder fixed.
                _arms[i].sprite = _frames[RoundToInt(InverseLerp(-47, 27, y) * 63)];
                _arms[i].transform.localPosition = new Vector2(s * (40 + shake * 3), 12);
                _paws[i].transform.localPosition = new Vector2(s * x, -y);
                _paws[i].transform.localRotation = PondArt.Rotation(s * (-.18f * extend + shake * .4f));
            }
        }
    }
}
