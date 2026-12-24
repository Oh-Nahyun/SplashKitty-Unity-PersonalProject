Shader "SplashKitty/CalicoGaze"
{
    Properties
    {
        [PerRendererData] _MainTex ("Portrait", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Gaze ("Gaze", Vector) = (0,0,0,0)
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
        Cull Off
        ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment GazeFrag
            #include "UnitySprites.cginc"
            float4 _Gaze;
            fixed4 GazeFrag(v2f i) : SV_Target
            {
                // Source pixel coordinates, measured from the lower left of each idle portrait.
                bool calico = _Gaze.z > .5;
                float2 size = calico ? float2(578,508) : float2(571,503);
                float2 p = i.texcoord * size;
                float side = p.x < 289.0 ? -1.0 : 1.0;
                // Keep the float literals: as ints, WebGL packs them into denormals that the GPU flushes to 0.
                float2 center = calico ? float2(side < 0 ? 212.0 : 391.0,189.0)
                                       : float2(side < 0 ? 211.0 : 388.0,187.0);
                float2 delta = p - center;
                fixed4 base = SpriteFrag(i);
                // Convert the prototype's 400-unit face to the cropped 627px source tile.
                const float scale = 627.0 / 400.0;
                float2 cropOffset = calico ? float2(-1,-5) : float2(1,1);
                float2 eye = calico ? float2(7 + side*65.5,-41)
                                    : float2(9.5 + side*64.6,-39.5);
                float2 relative = (p - size*.5 + cropOffset) / scale - eye;
                float aperture = length(relative / float2(28.2,27.7));
                if (aperture > 1.02 && dot(delta,delta) > 33*33) return base;

                // Replace the old pupil with an unobstructed sample of the same golden iris.
                float2 iris = center + float2(side*(42 + delta.x*.11),delta.y*.68);
                i.texcoord = iris / size;
                fixed4 background = lerp(SpriteFrag(i),base,smoothstep(31,33,length(delta)));

                // Translate the entire painted pupil and highlight together, without warping.
                // Unity's +Y is up. Clip at the iris rather than limiting either eye's travel.
                float2 offset = _Gaze.xy * float2(9.1,8) - float2(side*3.8,1);
                float2 local = (relative - offset) * scale;
                i.texcoord = (center + local) / size;
                float radius = calico ? 29.5 : 29;
                float pupil = 1 - smoothstep(radius-1,radius+1,length(local));
                return lerp(background,SpriteFrag(i),pupil * (1-smoothstep(.98,1.02,aperture)));
            }
            ENDCG
        }
    }
}
