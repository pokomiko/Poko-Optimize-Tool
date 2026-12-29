using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PokoOptimizedTool
{
    /// <summary>
    /// One way in which a normal map changes the color of a surface: the border of a shade, a shine, a rim light, or a picture that follows the view.
    /// How wrong a normal map is says little, what counts is what light makes of it. So the maps are compared by these colors.
    /// </summary>
    internal sealed class PokoRelief
    {
        internal enum Light { Shade, Picture, Rim, Shine, SoftShine }

        public Light Kind;
        /// <summary>How strong the normal map is for this light.</summary>
        public float Scale = 1;
        /// <summary>The light starts at the first value and is complete at the second one.</summary>
        public float Low, High = 1;
        /// <summary>Exponent of the angle, or the roughness of a soft shine.</summary>
        public float Power = 1;
        /// <summary>Brightness without this light, and what the light adds to it.</summary>
        public float Dark, Amount;
        public Texture2D Picture;
        public Vector4 Place = new Vector4(1, 1, 0, 0);
        /// <summary>The picture is read at this mip level.</summary>
        public float Level;
        /// <summary>Says where the light shows, at the same place as the normal map. Null when it is everywhere or not known.</summary>
        public Texture2D Mask;
        /// <summary>The colors that get darker in a shade, at the same place too. The darker they are the less there is to see. Null when they are not known.</summary>
        public Texture2D Under;
        /// <summary>Four directions, seen from the surface: where the light comes from, or from where somebody looks.</summary>
        public Vector4[] Looks;

        /// <summary>Equal for lights that only differ in their strength.</summary>
        public (Light, int, int, int, int, Texture2D, Vector4, int, Texture2D, Texture2D, Vector3Int) Key =>
            (Kind, Mathf.RoundToInt(Scale * 20), Mathf.RoundToInt(Low * 40), Mathf.RoundToInt(High * 40), Mathf.RoundToInt(Mathf.Log(Mathf.Max(Power, .001f), 1.15f)), Picture, Place, Mathf.RoundToInt(Level * 2), Mask, Under, Vector3Int.RoundToInt(Looks[0] * 40));

        /// <summary>Four directions around the surface that all have this angle to it.</summary>
        static Vector4[] Around(float cos, float from)
        {
            cos = Mathf.Clamp(cos, -1, 1);
            var sin = Mathf.Sqrt(1 - cos * cos);
            var looks = new Vector4[4];
            for (var i = 0; i < 4; i++) { var a = (from + i * 90) * Mathf.Deg2Rad; looks[i] = new Vector4(Mathf.Cos(a) * sin, Mathf.Sin(a) * sin, cos, 0); }
            return looks;
        }

        static (float low, float high) Range(float border, float blur)
        {
            var low = Mathf.Clamp01(border - blur * .5f);
            // no border is sharper than a pixel on the screen
            return (low, Mathf.Max(low + .02f, Mathf.Clamp01(border + blur * .5f)));
        }

        /// <summary>The border between light and shade. The light comes from where this border lies on the flat surface, there a wrong direction moves it the furthest.</summary>
        /// <param name="lit">Brightness on the bright side of the border.</param>
        public static PokoRelief Shade(float scale, float border, float blur, float lit, float dark, Texture2D under = null)
        {
            var (low, high) = Range(border, blur);
            return new PokoRelief { Kind = Light.Shade, Scale = scale, Low = low, High = high, Dark = Mathf.Min(lit, dark), Amount = Mathf.Abs(lit - dark), Under = under, Looks = Around(low + high - 1, 45) };
        }

        /// <summary>Light, or a shade, where the surface looks to the side.</summary>
        public static PokoRelief Rim(float scale, float border, float blur, float power, float dark, float amount)
        {
            var (low, high) = Range(border, blur);
            power = Mathf.Clamp(power, .1f, 50);
            var facing = 1 - Mathf.Pow((low + high) * .5f, 1 / power);
            // the more a surface looks to the side the narrower it gets, and what is on it with it
            return new PokoRelief { Kind = Light.Rim, Scale = scale, Low = low, High = high, Power = power, Dark = dark, Amount = amount * Mathf.Sqrt(Mathf.Clamp01(facing)), Looks = Around(facing, 45) };
        }

        /// <summary>A drawn shine with a border.</summary>
        public static PokoRelief Shine(float scale, float border, float blur, float power, float amount)
        {
            var (low, high) = Range(border, blur);
            return new PokoRelief { Kind = Light.Shine, Scale = scale, Low = low, High = high, Power = power, Dark = Gray, Amount = amount, Looks = Around(Mathf.Pow((low + high) * .5f, 1 / power), 45) };
        }

        /// <summary>A shine as real surfaces have it.</summary>
        /// <param name="roughness">Zero for a mirror.</param>
        public static PokoRelief SoftShine(float scale, float roughness, float amount)
        {
            roughness = Mathf.Clamp(roughness, .03f, 1);
            amount *= .25f;
            // the place where it is neither full nor gone
            var wide = Mathf.Sqrt(amount / .3f) * roughness - roughness * roughness;
            return new PokoRelief { Kind = Light.SoftShine, Scale = scale, Power = roughness, Dark = Gray, Amount = amount, Looks = Around(Mathf.Sqrt(1 - Mathf.Clamp(wide, roughness * roughness / 3, .75f)), 45) };
        }

        /// <summary>A matcap, looked at from the eight sides where it changes the most.</summary>
        /// <param name="blend">0 covers, 1 adds, 2 screens, 3 multiplies.</param>
        public static IEnumerable<PokoRelief> Matcap(float scale, Texture2D picture, Vector4 place, float level, float amount, int blend, Texture2D mask)
        {
            var a = Mathf.Clamp01(amount);
            float dark = blend == 3 ? 1 - a : blend == 0 ? Gray * (1 - a) : Gray, more = blend == 2 ? amount * (1 - Gray) : blend == 1 ? amount : a;
            var looks = Borders(picture, place, level);
            for (var i = 0; i < looks.Count; i += 4)
                yield return new PokoRelief { Kind = Light.Picture, Scale = scale, Picture = picture, Place = place, Level = level, Dark = dark, Amount = more, Mask = mask, Looks = looks.GetRange(i, 4).ToArray() };
        }

        /// <summary>The directions in which a matcap has its sharpest borders, eight that are not close together.</summary>
        static List<Vector4> Borders(Texture2D t, Vector4 place, float level)
        {
            const int Grid = 48;
            var mip = Mathf.Clamp(Mathf.FloorToInt(level), 0, t.mipmapCount - 1);
            while (mip + 1 < t.mipmapCount && Math.Min(t.width, t.height) >> mip > 128) mip++;
            int w = Math.Max(1, t.width >> mip), h = Math.Max(1, t.height >> mip);
            var found = new List<Vector4>();
            if ((long)w * h <= 1 << 20)
            {
                var px = PokoPixels.Decode(t, mip);
                float One(int x, int y) { var p = px[(y % h + h) % h * w + (x % w + w) % w]; return (p.r * .3f + p.g * .5f + p.b * .2f) / 255; }
                float At(float u, float v)
                {
                    float x = (u * place.x + place.z) * w - .5f, y = (v * place.y + place.w) * h - .5f;
                    int a = Mathf.FloorToInt(x), b = Mathf.FloorToInt(y);
                    return Mathf.Lerp(Mathf.Lerp(One(a, b), One(a + 1, b), x - a), Mathf.Lerp(One(a, b + 1), One(a + 1, b + 1), x - a), y - b);
                }
                var steps = new List<(float step, Vector4 look)>();
                for (var i = 0; i < Grid * Grid; i++)
                {
                    float u = (i % Grid + .5f) / Grid, v = (i / Grid + .5f) / Grid, x = u * 2 - 1, y = v * 2 - 1, z = 1 - x * x - y * y;
                    if (z > .1f) steps.Add((Mathf.Abs(At(u + .5f / Grid, v) - At(u - .5f / Grid, v)) + Mathf.Abs(At(u, v + .5f / Grid) - At(u, v - .5f / Grid)), new Vector4(x, y, Mathf.Sqrt(z), 0)));
                }
                foreach (var (_, look) in steps.OrderByDescending(s => s.step))
                {
                    if (found.All(f => (f - look).sqrMagnitude > .1f)) found.Add(look);
                    if (found.Count == 8) break;
                }
            }
            if (found.Count < 8) { found.Clear(); found.AddRange(Around(.94f, 45)); found.AddRange(Around(.76f, 0)); }
            return found;
        }

        /// <summary>Light is seen best on a rather dark surface.</summary>
        const float Gray = .2f;
    }
}
