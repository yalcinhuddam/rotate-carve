// Keep the motif anchored to the board while the grass bends and is cut.
float4 _BoardSize;
float4 _CutProjection;
float _CutLine, _LushGrass;
float4x4 _MotifProjection;
float _MotifMipBias;
#ifdef GRASS_COMPUTE
Texture2D<float4> _MotifTex, _CutTex;
SamplerState sampler_CutTex;
SamplerState sampler_MotifTex;
#else
sampler2D _MotifTex, _CutTex;
#endif
float _CanopyHeight, _KnifeHeight, _RotorRadius;
static const float WindScale = .60;

// The meadow keeps this base colour outside the motif at every height.
static const float3 LawnGreen = float3(.325, .545, .258);

// Fraction of each original stem left by a rotating cutter.
float FirstCutFraction()
{
    return lerp(.5, .42, _LushGrass);
}

float4 _Arms[24]; // Pivot and rotor centre in board units.
int _ArmCount;
float4 _Edges[24];
int _EdgeCount;
float _Bend;

float2 CutPoint(float2 root)
{
    return root * _CutProjection.z + _CutProjection.xy;
}

float CutMask(float2 projected)
{
    float2 uv = projected / _BoardSize.xy;
#ifdef GRASS_COMPUTE
    float mask = _CutTex.SampleLevel(sampler_CutTex, uv, 0).r;
#else
    float mask = tex2Dlod(_CutTex, float4(uv, 0, 0)).r;
#endif
    return all(uv == saturate(uv)) ? mask : 0;
}

float Cleared(float2 root)
{
    return max(step(root.y, _CutLine), CutMask(CutPoint(root)));
}

// Express a point at blade height in the same coordinates as the cut mask.
// This also keeps the contact patch under the knives near the screen edges.
float2 CanopyPoint(float2 root, float3 eye)
{
    float2 towardEye = eye.xy * float2(1, -1) - root;
    return root - towardEye * (_CanopyHeight / max(1, -eye.z - _CanopyHeight));
}

// Distance to the nearest housing and the outer edge of the spinning teeth.
float ArmContact(float2 p, out float rim)
{
    float gap = 100;
    rim = 100;
    for (int i = 0; i < _ArmCount; ++i)
    {
        float4 arm = _Arms[i];
        if (any(p > max(arm.xy, arm.zw) + 35) || any(p < min(arm.xy, arm.zw) - 35)) continue;
        float2 axis = arm.zw - arm.xy;
        float2 rel = p - arm.xy;
        float t = saturate(dot(rel, axis) / max(1, dot(axis, axis)));
        gap = min(gap, min(length(rel - axis * t) - 7, length(rel) - 11));
        rim = min(rim, length(p - arm.zw) - _RotorRadius);
    }
    return 1 - smoothstep(2, 15, min(gap, rim - 1));
}

float ArmContact(float2 p)
{
    float rim;
    return ArmContact(p, rim);
}

// The housing parts the upper leaves. The rotating teeth comb them lower.
// Move along the eye ray to preserve coverage when a tip grazes the metal.
float3 PressTip(float3 tip, float3 eye)
{
    if (-tip.z > _KnifeHeight - 8 && _ArmCount > 0)
    {
        float3 ray = (tip - eye) / max(1, tip.z - eye.z);
        float2 projected = (tip.xy - ray.xy * tip.z) * float2(1, -1);
        float rim;
        // Leave clearance for the upper bevel, which projects past the
        // footprint at steep camera angles.
        float contact = smoothstep(0, .48, ArmContact(projected, rim));
        if (contact > 0)
        {
            float height = _KnifeHeight + lerp(-8, 10, smoothstep(1, 6, rim));
            height = lerp(height, _KnifeHeight - 8, CutMask(projected));
            tip += ray * (max(0, -height - tip.z) * contact);
        }
    }
    return tip;
}

// The normal points into uncut grass. Bow the leaves ahead of the knife,
// then let the shorter ends spring back and catch the light behind it.
float3 CutterBend(float2 p)
{
    float2 bend = 0;
    float spring = 0;
    for (int i = 0; i < _EdgeCount; ++i)
    {
        float2 axis = _Edges[i].zw - _Edges[i].xy;
        float2 rel = p - _Edges[i].xy;
        float span = max(1, length(axis));
        float2 dir = axis / span;
        float2 normal = float2(-dir.y, dir.x);
        float along = clamp(dot(rel, dir), 0, span);
        float gap = length(rel - along * dir);
        float side = dot(rel, normal);
        float pressure = (1 - smoothstep(6, 27, gap)) * smoothstep(-4, 6, side);
        // The segment is reversed on a return stroke. Use the same trailing
        // distance in either direction and fade smoothly at the ends.
        float release = (1 - smoothstep(6, min(52, 14 + .30 * span), gap)) * (1 - smoothstep(-12, -2, side));
        bend += normal * (pressure - .29 * release);
        spring = max(spring, release);
    }
    // Overlapping cutters share the same leaves.
    bend *= rsqrt(max(1, dot(bend, bend)));
    return float3(bend, spring) * _Bend;
}

// Ground and blades share one projection. Coarser mip levels keep the
// broad colours while softening facial details in the tall grass.
float3 Motif(float2 p, float amount, float mip, float3 artTint)
{
    mip = max(0, mip + _MotifMipBias);
    float4 clipPos = mul(_MotifProjection, float4(p.x, -p.y, 0, 1));
    float2 uv = .5 + .5 * clipPos.xy / max(.001, clipPos.w);
    float inside = (clipPos.w > 0 && all(uv == saturate(uv))) ? 1 : 0;
#ifdef GRASS_COMPUTE
    float4 art = _MotifTex.SampleLevel(sampler_MotifTex, uv, mip);
#else
    float4 art = tex2Dlod(_MotifTex, float4(uv, 0, mip));
#endif
    return lerp(LawnGreen, art.rgb * artTint, art.a * amount * inside);
}

float3 MeadowColor(float2 p)
{
    // Vary the tint per rooted clump so soft, coloured tufts mingle with
    // plain grass. The average weight stays at 25% even while stems sway.
    float seed = frac(52.982 * frac(dot(p, float2(.06711, .00584))));
    float tint = max(0, 2 * seed - 1);
    return Motif(p, tint, 6, 1);
}

float3 MownField(float2 p)
{
    // Both campaign cuts use exactly the same texture sample and tint.
    float finalPass = step(p.y, _CutLine) * (1 - _LushGrass);
    float amount = lerp(lerp(.38, .84, finalPass), .56, _LushGrass);
    float mip = lerp(4.6, 3.85, _LushGrass + finalPass);
    float3 tint = lerp(1, float3(1.22, 1, 1.055), _LushGrass);
    return Motif(p, amount, mip, tint) * lerp(float3(.54, .68, .64), 1, finalPass);
}

// Occlusion from standing grass around the cut, stronger down-light.
float CutShade(float2 p)
{
    float shade = 1;
    if (_LushGrass > .5)
    {
        // A narrow contact shadow all around the cut and a wider penumbra
        // on the side facing away from the light.
        float open = Cleared(p + float2(6, 1)) + Cleared(p - float2(6, 1))
                   + Cleared(p + float2(-1, 6)) + Cleared(p - float2(-1, 6));
        float sun = .40 * Cleared(p - float2(4, 8)) + .32 * Cleared(p - float2(7, 16))
                  + .18 * Cleared(p - float2(14, 23)) + .10 * Cleared(p - float2(11, 32));
        shade = (.55 + .1125 * open) * (.46 + .54 * sun);
    }
    else
    {
        shade = .50 + .16 * Cleared(p - float2(3, 6)) + .12 * Cleared(p - float2(7, 14))
            + .08 * Cleared(p - float2(11, 22)) + .07 * Cleared(p + float2(6, 0))
            + .07 * Cleared(p + float2(0, 6));
    }
    return shade;
}

// Standing leaves catch extra side light where a cut opens up toward the sun.
float CanopyLight(float2 p, float variation)
{
    float exposed = .65 * Cleared(p - float2(5, 8)) + .35 * Cleared(p - float2(9, 17));
    return (1 + .43 * variation) * (1 + .20 * exposed);
}

float3 TallGradient(float3 tip, float t)
{
    float3 lower = tip * float3(.072, .16, .19);
    float3 upper = tip * float3(1.22, 1.22, 1.12) + float3(.10, .09, .043);
    return lerp(lower, upper, t * (1.14 - .14 * t));
}

// The same drifting gust bends nearby clumps, while individual stems
// keep their own orientation. Coordinates are in board units.
float2 MeadowGust(float2 p, float time)
{
    float wave = sin(dot(p, float2(.028, .019)) - time * 1.24 + .9 * sin(.042 * p.y));
    float curl = sin(dot(p, float2(-.037, .06)) + time * 1.65 + wave);
    return float2(6.2 * wave + 2.1 * curl, 3 * curl - 1.5 * wave);
}

float FinalHeight()
{
    return 6.5;
}

// Short stems expose their roots to more sky light. Compensate for the
// extra dark root area visible from above without changing the pigment.
float RootLight(float height)
{
    return .23 * (1 - smoothstep(FinalHeight(), 20, height));
}
