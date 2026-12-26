// The whole store in one picture. Which games exist follows from their count, so four billion of them cost nothing.
Shader "Vapor/Map"
{
    Properties
    {
        [PerRendererData] _MainTex("Texture", 2D) = "white" {}
        _Icons("Icons, 16 x 9", 2D) = "black" {}
        _Labels("Labels, 2 x 4", 2D) = "black" {}
        _Heat("Fresh from the oven", Float) = 0
        _NewHigh("Games after this one are new / 65536", Float) = 65535
        _NewLow("Games after this one are new % 65536", Float) = 65535
        _Glow("New games shine", Float) = 1
        _CountHigh("Count / 65536", Float) = 0
        _CountLow("Count % 65536", Float) = 0
        _Cell("First cell, part of it", Vector) = (0,0,0,0)
        _Side("Cells across", Float) = 8
        _Pixels("Pixels across", Float) = 800
        _Wide("Width of one cover / its height, 1 for the map", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            float4 _ClipRect; // of a scrolled list
            float _CountHigh, _CountLow, _Side, _Pixels, _Wide, _Glow, _Heat, _NewHigh, _NewLow; float4 _Cell; sampler2D _Icons, _Labels;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float2 at : TEXCOORD1; };
            v2f vert(appdata_base v) { v2f o; o.at = v.vertex.xy; o.pos = UnityObjectToClipPos(v.vertex); o.uv = float2(v.texcoord.x, 1 - v.texcoord.y); return o; }

            uint Mix(uint x) { x ^= x >> 16; x *= 0x7feb352du; x ^= x >> 15; x *= 0x846ca68bu; x ^= x >> 16; return x; }
            uint IdAt(uint2 c) { uint k = max(c.x, c.y); return c.x == k ? k * k + c.y : k * k + k + (k - c.x); }
            float3 Hue(float h) { return saturate(abs(frac(h + float3(0, 2 / 3.0, 1 / 3.0)) * 6 - 3) - 1); }

            static const float3 Empty = float3(.085, .06, .15);

            uint Pick(inout uint h, uint n) { h = Mix(h + 0x9E3779B9u); return h % n; }

            // The same as VaporDesign.cs: 2^28 designs, 16 variations of each
            struct Design { uint variation, noun, genre, pattern_, frame; float hue; };
            Design DesignOf(uint id)
            {
                Design d; const uint mask = 0xFFFFFFFu;
                uint n = (id >> 8) * 16u + (id & 15u); d.variation = (id >> 4) & 15u;
                d.hue = (Mix(n + 77u) & 1023u) / 1023.0 + (d.variation & 7u) / 8.0;
                n = (n + 0x5BD1E99u) & mask; n = (n * 0x9E3779B1u) & mask; n ^= n >> 14; n = (n * 0x846CA68Bu) & mask; n ^= n >> 13;
                d.noun = n % 64u; n /= 64u; d.genre = n % 64u; n /= 64u;
                d.noun += d.noun < 20u ? 0u : 28u; d.genre += d.genre < 20u ? 20u : 72u; // their cells in the icon sheet
                d.pattern_ = n % 8u; n /= 8u; d.frame = n % 3u;
                if (id == 0u) d.noun = d.genre = 40u;
                if (id == 1u) { d.noun = 11u; d.genre = 23u; }
                if (id == 0xFFFFFFFFu) d.noun = d.genre = 41u;
                return d;
            }

            // New colours for an old picture; black, grey and white stay
            float3 Turn(float3 c, float turn)
            {
                float s, k; sincos(turn * 6.2831853, s, k); const float3 grey = 0.57735;
                return saturate(c * k + cross(grey, c) * s + grey * dot(grey, c) * (1 - k));
            }

            // Puts one icon on a colour; f runs from the upper left corner of the cover
            float3 Icon(float3 col, uint icon, float2 f, float2 mid, float size, float px, float show, float turn, bool flip)
            {
                float2 p = (f - mid) / size + .5; if (flip) p.x = 1 - p.x;
                if (show <= 0 || any(p < 0) || any(p > 1)) return col;
                float2 uv = (float2(icon % 16u, icon / 16u) + p) / float2(16, 9);
                float4 t = tex2Dlod(_Icons, float4(uv.x, 1 - uv.y, 0, clamp(log2(128 / (px * size)), 0, 3.5)));
                #ifndef UNITY_COLORSPACE_GAMMA
                t.rgb = LinearToGammaSpace(t.rgb);
                #endif
                if (turn > 0) t.rgb = Turn(t.rgb, turn);
                return lerp(col, t.rgb, t.a * show);
            }

            // The sticker of a game, 8 for none. Three of them repeat a tag of the title in VaporGame.cs
            uint Label(uint id, uint h)
            {
                if (id == 0u) return 8u;
                if (id > (uint)_NewHigh * 65536u + (uint)_NewLow) return 0u;
                if (id == 1u || id == 0xFFFFFFFFu) return 8u;
                uint k = Mix(id); Pick(k, 16u);
                uint a = Pick(k, 16u), b = (a + 1u + Pick(k, 15u)) % 16u;
                if (a == 2u || b == 2u) return 2u;
                if (a == 1u || b == 1u) return 3u;
                if (a == 6u || b == 6u) return 5u;
                uint r = (h >> 20) & 15u;
                return r < 3u ? 1u : r == 3u ? 4u : r == 4u ? 6u : r == 5u ? 7u : 8u;
            }

            float3 Sticker(float3 col, uint label, float2 f, float px, float show)
            {
                float2 d = f - float2(.40, .13), size = float2(.7, .175);
                d = float2(d.x - d.y * .07, d.y + d.x * .07); // a little crooked
                float2 p = d / size + .5;
                if (show <= 0 || label > 7u || any(p < 0) || any(p > 1)) return col;
                float2 uv = (float2(label % 2u, label / 2u) + p) / float2(2, 4);
                float4 t = tex2Dlod(_Labels, float4(uv.x, 1 - uv.y, 0, clamp(log2(256 / (px * size.x)), 0, 3)));
                #ifndef UNITY_COLORSPACE_GAMMA
                t.rgb = LinearToGammaSpace(t.rgb);
                #endif
                return lerp(col, t.rgb, t.a * show);
            }

            float Pattern(float2 f, uint kind)
            {
                float2 d = f - .5;
                if (kind == 0u) return step(.5, frac(atan2(d.y, d.x) * 8 / 6.2831853)); // rays
                if (kind == 1u) return step(.5, frac((f.x + f.y) * 4)); // stripes
                if (kind == 2u) return step(length(frac(f * 5) - .5), .28); // dots
                if (kind == 3u) return step(.5, frac((floor(f.x * 6) + floor(f.y * 6)) * .5)); // checks
                if (kind == 4u) return step(.5, frac(length(d) * 6)); // rings
                if (kind == 5u) return step(.5, frac(f.y * 5 + abs(frac(f.x * 4) - .5))); // zigzag
                if (kind == 6u) return step(.8, max(frac(f.x * 6), frac(f.y * 6))); // grid
                return 0;
            }

            // One square of 2^level games: their average is a colour of its own
            float3 Look(float2 inCell, int2 cell, uint level, uint count, float px)
            {
                uint2 c = (uint2)cell >> level;
                uint id = IdAt(c << level);
                float2 f = level == 0 ? inCell : .5;
                float big = level == 0 ? smoothstep(7, 20, px) : 0;
                float edge = _Wide > 1 ? 0 : big * step(.465, max(abs(f.x - .5), abs(f.y - .5)));
                if (id > count) return Empty * (1 + .5 * edge);
                uint h = Mix(id * 2654435761u + level * 77u);
                float hue = (h & 1023u) / 1023.0, light = ((h >> 10) & 255u) / 255.0;
                Design d = DesignOf(id); bool flip = d.variation > 7u;
                if (level == 0) { hue = d.hue; light = flip ? .35 : .9; }
                float3 back = lerp(.55, Hue(hue + .14 * (f.y - .5)), .86) * (.62 + .38 * light);
                float3 col = back;
                if (id == 0) col = float3(.45, .3, .95);
                float age = (float)(count - id) / ((float)count + 1);
                col += _Glow * .35 * exp(-age * 45) * step(30, count);
                if (big > 0)
                {
                    bool special = d.noun == d.genre;
                    float2 q = flip ? float2(1 - f.x, f.y) : f;
                    col = lerp(col, lerp(col, 1, .22), Pattern(q, d.pattern_) * big);
                    if (!special && d.frame == 1u && _Wide <= 1) col = lerp(col, 1, .75 * big * step(.41, max(abs(f.x - .5), abs(f.y - .5))) * step(max(abs(f.x - .5), abs(f.y - .5)), .435));
                    if (!special && d.frame == 2u) col = lerp(col, Hue(hue + .5) * .75, big * step(.72, f.y));
                    col = Icon(col, d.noun, f, special ? .5 : float2(.48, .45), .8, px, big, special ? 0 : (d.variation & 7u) / 8.0, flip && !special);
                    if (!special)
                    {
                        col = Icon(col, d.genre, f, float2(.76, .76), .38, px, smoothstep(26, 44, px), 0, false);
                    }
                    col = Sticker(col, Label(id, h), f, px, smoothstep(55, 75, px));
                }
                col = lerp(col, float3(1, .62, .2), _Heat * .55);
                return lerp(col, Empty * .6, edge);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                #ifdef UNITY_UI_CLIP_RECT
                clip(UnityGet2DClipping(i.at, _ClipRect) - .5);
                #endif
                uint count = (uint)_CountHigh * 65536u + (uint)_CountLow;
                if (_Wide > 1) // one wide cover: the background goes on to the right of the picture
                {
                    float3 one = Look(float2(i.uv.x * _Wide, i.uv.y), int2(_Cell.xy), 0, count, _Pixels);
                    #ifndef UNITY_COLORSPACE_GAMMA
                    one = GammaToLinearSpace(one);
                    #endif
                    return fixed4(one, 1);
                }
                float2 p = _Cell.zw + i.uv * _Side;
                int2 cell = int2(_Cell.xy) + int2(floor(p));
                if (any(cell < 0) || any(cell > 65535)) return fixed4(.03, .045, .07, 1);
                float px = _Pixels / _Side, l = max(0, log2(3 / px));
                uint low = (uint)floor(l);
                float3 col = Look(frac(p), cell, low, count, px);
                UNITY_BRANCH if (l > 0) col = lerp(col, Look(frac(p), cell, low + 1, count, px), frac(l)); // covers and the zoomed map need only one level
                #ifndef UNITY_COLORSPACE_GAMMA
                col = GammaToLinearSpace(col);
                #endif
                return fixed4(col, 1);
            }
            ENDCG
        }
    }
}
