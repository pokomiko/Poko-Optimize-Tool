// Works on textures for Poko Optimized Tool: makes smaller versions and measures what is lost. Only used inside the editor.
Shader "Hidden/PokoOptimizedTool/Texture"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        CGINCLUDE
        #pragma target 4.5
        #pragma editor_sync_compilation
        #include "UnityCG.cginc"

        Texture2D<float4> _Source, _Small, _Difference, _Plain;
        Texture2D<float> _Keen;                 // how much of the correction every tile gets
        Texture2D<float> _Mask;                 // 1 for every pixel that a surface shows
        SamplerState sampler_linear_repeat, sampler_linear_clamp;
        float4 _Size, _SmallSize;               // width, height and one divided by them
        int _SmallLevel;                        // mip level of the small version
        int _Kind;                              // 0 plain values, 1 colors (sRGB), 2 normal map, 3 normal map as light shows it
        int _Blend;                             // 1 when alpha makes the surface see-through
        int _Masked;                            // 0 when every pixel counts
        int _Opaque;                            // 1 when the alpha of the source has no meaning
        int _Last, _Most;
        float4 _Clamp;                          // 1 when the texture does not repeat in this direction
        float4 _Channels;                       // 1 for every channel that can be seen
        float4 _Move, _Cell, _KeenScale;
        float _Strength;
        float _Cutoff;                          // alpha below this is not drawn and has no other meaning, negative when there is no such limit
        int _OnlyRed;                           // 1 when red is only compared with a limit
        int _Stretched;                         // 1 when the pixels at the border cover everything beside the texture
        int _Effect;                            // what shows a normal map: 0 shade, 1 picture that follows the view, 2 rim light, 3 shine with a border, 4 soft shine
        float4 _Looks[4];                       // where the light comes from or from where somebody looks, four at once
        float4 _Step;                           // where the light starts and where it is complete, exponent of the angle, strength of the normal map
        float4 _Tone;                           // brightness without the light, what the light adds, mip level of the picture
        float4 _Place;                          // tiling of the picture
        Texture2D<float4> _Picture;
        Texture2D<float4> _Mean;                // the normal map with one pixel for every tile

        #define TILE 16

        float3 ToSrgb(float3 c) { c = max(c, 0); return c <= .0031308 ? c * 12.92 : 1.055 * pow(c, 1 / 2.4) - .055; }
        float3 ToLinear(float3 c) { c = max(c, 0); return c <= .04045 ? c / 12.92 : pow((c + .055) / 1.055, 2.4); }

        float Light(float3 n, float3 d)
        {
            float c = dot(n, d), light;
            if (_Effect == 1)
            {
                // the surface as it lies in the view
                float3 side = normalize(float3(d.z, 0, -d.x)), up = cross(d, side);
                float2 uv = (n.x * side + n.y * up + n.z * d).xy * .5 + .5;
                light = dot(_Picture.SampleLevel(sampler_linear_repeat, uv * _Place.xy + _Place.zw, _Tone.z).rgb, float3(.3, .5, .2));
            }
            else if (_Effect == 4)
            {
                float r = _Step.z * _Step.z, q = saturate(c) * saturate(c) * (r - 1) + 1;
                light = r / (q * q);
            }
            else
            {
                float v = _Effect == 0 ? c * .5 + .5 : pow(max(1e-5, _Effect == 2 ? 1 - abs(c) : c), _Step.z);
                light = saturate((v - _Step.x) / (_Step.y - _Step.x));
            }
            return light;
        }

        float3 Direction(float2 xy)
        {
            xy *= _Step.w;
            return normalize(float3(xy, sqrt(1 - saturate(dot(xy, xy)))));
        }

        static float3 Facing = float3(0, 0, 1); // where the surface of the present tile looks on the whole

        void Face(int2 tile) { if (_Kind == 3) Facing = Direction(_Mean.Load(int3(tile, 0)).xy * 2 - 1); }

        /// A normal map the way light shows it, as four shades of gray. The light goes along with the tile, so a slope is in the worst place as well as a plain.
        float4 Lit(float2 xy)
        {
            float3 n = Direction(xy), both = Facing + float3(0, 0, 1);
            n += float3(0, 0, 2 * dot(n, Facing)) - both * dot(n, both) / (1 + Facing.z);
            float4 s = saturate(_Tone.x + _Tone.y * float4(Light(n, _Looks[0].xyz), Light(n, _Looks[1].xyz), Light(n, _Looks[2].xyz), Light(n, _Looks[3].xyz)));
            return float4(ToSrgb(s.xyz), ToSrgb(s.www).x);
        }

        /// The value as the eye judges it. X of a normal map can be in red or in alpha.
        float4 Shown(float4 c)
        {
            float2 xy = float2(c.r * c.a, c.g) * 2 - 1;
            float4 shown = c;
            if (_Kind == 3) shown = Lit(xy);
            else if (_Kind == 2) shown = float4(xy, 0, 0);
            else if (_Kind == 1) shown.rgb = ToSrgb(c.rgb);
            return shown;
        }

        float4 Stored(float4 s)
        {
            if (_Kind == 2) return float4(s.xy * .5 + .5, sqrt(saturate(1 - dot(s.xy, s.xy))) * .5 + .5, 1);
            return _Kind == 1 ? float4(ToLinear(s.rgb), s.a) : s;
        }

        int2 Inside(int2 p, int2 size)
        {
            int2 around = ((p % size) + size) % size, held = clamp(p, 0, size - 1);
            return int2(_Clamp.x ? held.x : around.x, _Clamp.y ? held.y : around.y);
        }

        float4 Judged(float4 c)
        {
            if (_Cutoff >= 0) c.a = c.a >= _Cutoff ? 1 : 0;
            if (_Blend) c.rgb *= c.a;
            return c * _Channels;
        }

        float4 Source(int2 p) { float4 c = _Source.Load(int3(Inside(p, (int2)_Size.xy), 0)); return _Opaque ? float4(c.rgb, 1) : c; }
        bool Seen(int2 p) { return !_Masked || _Mask.Load(int3(Inside(p, (int2)_Size.xy), 0)) > 0; }

        /// The small version the way the graphics card enlarges it.
        float4 Enlarged(float2 uv)
        {
            float2 half1 = _SmallSize.zw * .5;
            uv = float2(_Clamp.x ? clamp(uv.x, half1.x, 1 - half1.x) : uv.x, _Clamp.y ? clamp(uv.y, half1.y, 1 - half1.y) : uv.y);
            return _Small.SampleLevel(sampler_linear_repeat, uv, _SmallLevel);
        }

        /// The source the way the graphics card shows it between its pixels.
        float4 Between(float2 uv)
        {
            float2 half1 = _Size.zw * .5;
            uv = float2(_Clamp.x ? clamp(uv.x, half1.x, 1 - half1.x) : uv.x, _Clamp.y ? clamp(uv.y, half1.y, 1 - half1.y) : uv.y);
            float4 c = _Source.SampleLevel(sampler_linear_repeat, uv, 0);
            return _Opaque ? float4(c.rgb, 1) : c;
        }

        /// Average of the pixels that one small pixel stands for, colors in linear light. Red is -1 when nobody sees any of them.
        float4 Area(int2 at, bool all)
        {
            float2 f = _Size.xy * _SmallSize.zw, lo = at * f, hi = lo + f;
            int2 from = (int2)floor(lo + .001), to = (int2)ceil(hi - .001);
            float4 sum = 0; float weight = 0, alpha = 0, n = 0;
            [loop] for (int y = from.y; y < to.y; y++)
                [loop] for (int x = from.x; x < to.x; x++)
                {
                    int2 p = int2(x, y);
                    if (!all && !Seen(p)) continue;
                    float4 c = Source(p);
                    // pixels at the border only count with the part that lies inside
                    float2 part = min(p + 1, hi) - max(p, lo);
                    float k = part.x * part.y;
                    n += k;
                    if (_Kind == 2) { float2 v = Shown(c).xy; sum.xyz += float3(v, sqrt(saturate(1 - dot(v, v)))) * k; continue; }
                    float w = _Blend ? max(c.a, 1.0 / 512) * k : k;
                    sum.rgb += c.rgb * w; weight += w; alpha += c.a * k;
                }
            if (n == 0) return float4(-1, 0, 0, 0);
            if (_Kind == 2) return Stored(float4(normalize(sum.xyz + float3(0, 0, 1e-5)).xy, 0, 0));
            return float4(sum.rgb / weight, alpha / n);
        }

        /// How bright the source is for the eye, and how much that changes around a pixel.
        float Bright(int2 p) { float4 a = Judged(Shown(Source(p))); return _Kind == 2 ? a.x + a.y : _Kind == 3 ? (a.x + a.y) * .7 : dot(a, float4(.299, .587, .114, .3)); }
        static const int2 Beside[8] = { int2(2, 0), int2(-2, 0), int2(0, 2), int2(0, -2), int2(1, 1), int2(-1, 1), int2(1, -1), int2(-1, -1) };
        float2 Ground(int2 p)
        {
            float l = Bright(p), lo = l, hi = l;
            [unroll] for (int k = 0; k < 8; k++) { float s = Bright(p + Beside[k]); lo = min(lo, s); hi = max(hi, s); }
            return float2(l, hi - lo);
        }

        struct Point2 { float4 pos : SV_POSITION; };
        Point2 vert(appdata_img v) { Point2 o; o.pos = UnityObjectToClipPos(v.vertex); return o; }
        ENDCG

        // 0: smaller version
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(Point2 i) : SV_Target { return Area((int2)i.pos.xy, false); }
            ENDCG
        }

        // 1: pixels beside the used areas take the color of their neighbours, so nothing from the background gets mixed in
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(Point2 i) : SV_Target
            {
                int2 at = (int2)i.pos.xy;
                float4 c = _Small.Load(int3(at, 0));
                if (c.r >= 0) return c;
                if (_Last) return Area(at, true);
                float4 sum = 0; float n = 0;
                [loop] for (int y = -1; y <= 1; y++)
                    [loop] for (int x = -1; x <= 1; x++)
                    {
                        float4 q = _Small.Load(int3(Inside(at + int2(x, y), (int2)_SmallSize.xy), 0));
                        if (q.r >= 0) { sum += q; n++; }
                    }
                return n > 0 ? sum / n : c;
            }
            ENDCG
        }

        // 2: brings the small version closer to the original, so it looks the same when it is enlarged again
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(Point2 i) : SV_Target
            {
                int2 at = (int2)i.pos.xy;
                float2 f = _Size.xy * _SmallSize.zw, center = (at + .5) * f;
                f = max(f, 1);
                int2 from = (int2)floor(center - f + .001), to = (int2)ceil(center + f - .001);
                float4 sum = 0, lo = 1e9, hi = -1e9, kept = _Small.Load(int3(at, 0)); float all = 0, seen = 0;
                [loop] for (int y = from.y; y < to.y; y++)
                    [loop] for (int x = from.x; x < to.x; x++)
                    {
                        int2 p = int2(x, y);
                        if (!Seen(p)) continue;
                        float2 t = saturate(1 - abs((p + .5 - center) / f));
                        float w = t.x * t.y;
                        if (w <= 0) continue;
                        float4 a = Shown(Source(p)), b = Shown(Enlarged((p + .5) * _Size.zw)), d = a - b;
                        float k = _Blend ? w * max(a.a, 1.0 / 512) : w;
                        sum += float4(d.rgb * k, d.a * w); all += w; seen += k;
                        lo = min(lo, a); hi = max(hi, a);
                    }
                if (all == 0) return kept;
                float4 now = Shown(kept) + _Strength * float4(sum.rgb / seen, sum.a / all);
                now = clamp(now, lo, hi);
                if (_Kind == 2) { float l = length(now.xy); if (l > 1) now.xy /= l; }
                return Stored(now);
            }
            ENDCG
        }

        // 3: takes back a part of the correction; where a surface shows more pixels than the eye can see the plain average is right
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(Point2 i) : SV_Target
            {
                int3 at = int3((int2)i.pos.xy, 0);
                float keen = _Keen.SampleLevel(sampler_linear_clamp, i.pos.xy * _SmallSize.zw * _KeenScale.xy, 0);
                // at the rim of a part the average only knows one side, so there only the corrected color is right
                float2 f = _Size.xy * _SmallSize.zw;
                int2 from = (int2)floor(at.xy * f + .001), to = (int2)ceil((at.xy + 1) * f - .001);
                if (_Masked)
                    [loop] for (int y = from.y; y < to.y; y++)
                        [loop] for (int x = from.x; x < to.x; x++) if (!Seen(int2(x, y))) keen = 1;
                return Stored(lerp(Shown(_Plain.Load(at)), Shown(_Small.Load(at)), keen));
            }
            ENDCG
        }

        // 4: difference between the enlarged small version and the original
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 Lost(float2 uv, float4 was)
            {
                float4 now = Shown(Enlarged(uv));
                // where the edge is gets judged on its own (12), here only the colors of what is drawn count
                if (_Cutoff >= 0) now.a = was.a;
                return Judged(now) - Judged(was);
            }
            float4 frag(Point2 i) : SV_Target
            {
                int2 p = (int2)i.pos.xy;
                if (!Seen(p) || _OnlyRed) return 0;
                Face(p / TILE);
                float4 center = Lost((p + .5) * _Size.zw, Shown(Source(p)));
                if (all(_SmallSize.xy <= _Size.xy)) return center;
                // a larger version also has pixels between those of the source, and they can be wrong as well
                float4 most = center; float top = 0, sum = 0, n = 0;
                [loop] for (int y = 0; y < 4; y++)
                    [loop] for (int x = 0; x < 4; x++)
                    {
                        float2 at = (float2(x, y) - 1.5) / 4;
                        int2 side = int2(x < 2 ? -1 : 1, y < 2 ? -1 : 1);
                        if (!Seen(p + int2(side.x, 0)) || !Seen(p + int2(0, side.y)) || !Seen(p + side)) continue;
                        float2 uv = (p + .5 + at) * _Size.zw;
                        float4 d = Lost(uv, Shown(Between(uv))), a = abs(d);
                        float v = max(max(a.r, a.g), max(a.b, a.a));
                        sum += v * v; n++;
                        if (v > top) { top = v; most = d; }
                    }
                return top > 0 ? most * sqrt(sum / n) / top : center;
            }
            ENDCG
        }

        // 5: per tile: strength of the difference as the eye sees it up close, largest differences, contrast of the original, raw difference.
        // The second one is that of a spot that nothing beside it hides. Below zero it is that of a pixel at the border that is drawn out to a stripe.
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float Visible(float4 d) { float3 c = abs(d.rgb); return max(max(max(c.r, c.g), c.b), abs(d.a)); }
            float _Hides;                       // how well the contrast around a pixel hides a wrong color, up to one
            Texture2D<float2> _Ground;          // the ground of every pixel, when it was worked out before (14)
            int _Grounded;
            float4 frag(Point2 i) : SV_Target
            {
                int2 o = (int2)i.pos.xy * TILE, end = min(o + TILE, (int2)_Size.xy);
                float soft = 0, raw = 0, most = 0, side = 0, mean = 0, square = 0, n = 0;
                Face((int2)i.pos.xy);
                [loop] for (int y = o.y; y < end.y; y++)
                    [loop] for (int x = o.x; x < end.x; x++)
                    {
                        if (!Seen(int2(x, y))) continue;
                        float2 p = float2(x, y) + .5;
                        // a small blur stands for the eye, which hardly sees single pixels
                        float4 e = (_Difference.SampleLevel(sampler_linear_clamp, (p + float2(-.5, -.5)) * _Size.zw, 0) + _Difference.SampleLevel(sampler_linear_clamp, (p + float2(.5, -.5)) * _Size.zw, 0)
                                  + _Difference.SampleLevel(sampler_linear_clamp, (p + float2(-.5, .5)) * _Size.zw, 0) + _Difference.SampleLevel(sampler_linear_clamp, (p + float2(.5, .5)) * _Size.zw, 0)) * .25;
                        float v = Visible(e), q = Visible(_Difference.Load(int3(x, y, 0)));
                        soft += v * v; raw += q * q;
                        float2 g;
                        [branch] if (_Grounded) g = _Ground.Load(int3(x, y, 0)); else g = Ground(int2(x, y));
                        most = max(most, v / (1 + g.y * 10 * _Hides));
                        mean += g.x; square += g.x * g.x; n++;
                        // the last pixels of a texture that does not repeat are drawn out to stripes beside it
                        float2 edge = float2(x == 0 || x == (int)_Size.x - 1 ? 1 : 0, y == 0 || y == (int)_Size.y - 1 ? 1 : 0);
                        if (_Stretched && dot(edge, _Clamp.xy) > 0) side = max(side, q * 2);
                    }
                if (n == 0) return 0;
                return float4(sqrt(soft / n), side > 0 ? -max(most, side) : most, sqrt(max(0, square / n - mean * mean / (n * n))), sqrt(raw / n)) * 255;
            }
            ENDCG
        }

        // 6: writes the result with 8 bits
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            int _Packs;                             // 1 without alpha, 2 as a normal map in DXT5: X in alpha and Y in green
            float4 frag(Point2 i) : SV_Target
            {
                float4 c = _Small.Load(int3((int2)i.pos.xy, _SmallLevel));
                return _Packs == 2 ? float4(1, c.g, 1, c.r) : _Packs == 1 ? float4(c.rgb, 1) : c;
            }
            ENDCG
        }

        // 7: draws the UV triangles of a mesh
        Pass
        {
            CGPROGRAM
            #pragma vertex uv
            #pragma fragment frag
            Point2 uv(float3 v : POSITION)
            {
                Point2 o;
                o.pos = float4((v.xy * _Move.xy + _Move.zw) * 2 - 1, .5, 1);
                #if UNITY_UV_STARTS_AT_TOP
                o.pos.y = -o.pos.y;
                #endif
                return o;
            }
            float4 frag(Point2 i) : SV_Target { return 1; }
            ENDCG
        }

        // 8: one pixel more around the used areas, because the filter mixes it in
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(Point2 i) : SV_Target
            {
                float m = 0;
                [loop] for (int y = -1; y <= 1; y++)
                    [loop] for (int x = -1; x <= 1; x++) m = max(m, _Mask.Load(int3(Inside((int2)i.pos.xy + int2(x, y), (int2)_Size.xy), 0)));
                return m;
            }
            ENDCG
        }

        // 9: smallest or largest value of every cell
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(Point2 i) : SV_Target
            {
                float2 at = floor(i.pos.xy);
                int2 from = (int2)floor(at * _Cell.xy), to = max(from + 1, (int2)ceil((at + 1) * _Cell.xy));
                float4 r = _Most ? 0 : 1;
                [loop] for (int y = from.y; y < to.y; y++)
                    [loop] for (int x = from.x; x < to.x; x++)
                    {
                        if (!Seen(int2(x, y))) continue;
                        float4 v = Shown(Source(int2(x, y)));
                        if (_Kind == 2) v = float4(v.xy * .5 + .5, 0, 1);
                        r = _Most ? max(r, v) : min(r, v);
                    }
                return r;
            }
            ENDCG
        }

        // 10: an image file in the size of the texture that was made from it
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(Point2 i) : SV_Target
            {
                int2 at = (int2)i.pos.xy;
                float4 c = Area(at, true);
                // Unity gives invisible pixels the color of their neighbours, the file can have anything there
                if (_Blend && c.a < 2.0 / 255) c.rgb = _Small.Load(int3(at, 0)).rgb;
                return c;
            }
            ENDCG
        }

        // 11: larger version, with the values the graphics card would show between the pixels
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(Point2 i) : SV_Target
            {
                float2 uv = i.pos.xy * _SmallSize.zw, half1 = _Size.zw * .5;
                uv = float2(_Clamp.x ? clamp(uv.x, half1.x, 1 - half1.x) : uv.x, _Clamp.y ? clamp(uv.y, half1.y, 1 - half1.y) : uv.y);
                return _Source.SampleLevel(sampler_linear_repeat, uv, 0);
            }
            ENDCG
        }

        // 12: per tile: how far an edge moves that is made by a limit for the alpha (or for red in a mask), in pixels on the screen
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            Texture2D<float2> _Spread;          // pixels on the screen for one pixel of the texture in every tile
            float _Limit;
            int _Red;
            float Over(float4 c) { return (_Red ? c.r : c.a) - _Limit; }
            float Old(int2 p) { return Over(Source(p)); }
            float New(int2 p) { return Over(Enlarged((p + .5) * _Size.zw)); }
            float4 frag(Point2 i) : SV_Target
            {
                int2 o = (int2)i.pos.xy * TILE, end = min(o + TILE, (int2)_Size.xy);
                float2 spread = _Spread.Load(int3((int2)i.pos.xy, 0));
                float most = 0;
                [loop] for (int y = o.y; y < end.y; y++)
                    [loop] for (int x = o.x; x < end.x; x++)
                    {
                        int2 p = int2(x, y);
                        if (!Seen(p)) continue;
                        float a = Old(p), a2 = New(p);
                        [loop] for (int k = 0; k < 2; k++)
                        {
                            int2 next = p + (k ? int2(0, 1) : int2(1, 0)), side = k ? int2(1, 0) : int2(0, 1);
                            if (!Seen(next)) continue;
                            float b = Old(next), b2 = New(next);
                            // where one of them has its edge, the value of the other one and the slope tell how far away the other edge is
                            bool old = (a < 0) != (b < 0), now = (a2 < 0) != (b2 < 0);
                            if (old)
                            {
                                float t = a / (a - b), across = lerp(Old(p + side) - Old(p - side), Old(next + side) - Old(next - side), t) * .5;
                                most = max(most, abs(lerp(a2, b2, t)) / max(length((k ? float2(across, b - a) : float2(b - a, across)) / spread), 1e-5));
                            }
                            else if (now)
                            {
                                float t = a2 / (a2 - b2), across = lerp(New(p + side) - New(p - side), New(next + side) - New(next - side), t) * .5;
                                most = max(most, abs(lerp(a, b, t)) / max(length((k ? float2(across, b2 - a2) : float2(b2 - a2, across)) / spread), 1e-5));
                            }
                        }
                    }
                return min(most, 1000);
            }
            ENDCG
        }

        // 13: a texture the way it looks with the blur that is set in a material
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            SamplerState sampler_Source, sampler_trilinear_repeat;
            float _Blur;
            int _Wide;                          // 1 when the blur is a width in units of the UV, otherwise it is the number of the mip level
            int _Own;                           // 1 when the shader uses the filter of the texture
            float4 frag(Point2 i) : SV_Target
            {
                float2 uv = i.pos.xy * _SmallSize.zw;
                if (_Wide) return _Source.SampleGrad(sampler_trilinear_repeat, uv, _Blur, _Blur);
                return _Own ? _Source.SampleLevel(sampler_Source, uv, _Blur) : _Source.SampleLevel(sampler_trilinear_repeat, uv, _Blur);
            }
            ENDCG
        }

        // 14: the ground of every pixel. It only depends on the source, which gets compared with many other versions
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float2 frag(Point2 i) : SV_Target
            {
                int2 p = (int2)i.pos.xy;
                if (!Seen(p)) return 0;
                Face(p / TILE);
                return Ground(p);
            }
            ENDCG
        }
    }
}
