sampler uImage0 : register(s0);
float uTime;
float uOpacity;
float2 WaveCenter;
float Aspect;
float Pulse;
float WaterLine;
float4 OceanPressure(float4 position : SV_POSITION, float2 uv : TEXCOORD0) : COLOR0
{
    float strength = saturate(uOpacity);
    float2 wide = float2(Aspect, 1);
    float2 delta = (uv - WaveCenter) * wide;
    float radius = max(.001, length(delta));
    float phase = frac(uTime * .29);
    float ringDistance = (radius - phase * 1.8) * 17;
    float swell = exp(-ringDistance * ringDistance) * sin(phase * 3.14159);
    float deep = smoothstep(-.025, .25, uv.y - WaterLine);
    float crest = exp(-abs(uv.y - WaterLine) * 13);
    float current = sin(uv.y * 48 + uv.x * 11 - uTime * 1.08)
        * cos(uv.x * 10 + uv.y * 26 + uTime * .72);
    // Water receives only subtle refraction. A bright bullet or warning keeps a crisp edge.
    float2 offset = delta / radius / wide * swell * .0048 * Pulse
        + float2(current * .00155 * (deep + crest * .34), current * .00052 * deep);
    float4 untouched = tex2D(uImage0, uv);
    float4 sensed = tex2D(uImage0, clamp(uv + offset * strength, .001, .999));
    float bright = smoothstep(.48, .94, max(untouched.r, max(untouched.g, untouched.b)));
    sensed.rgb = lerp(sensed.rgb, untouched.rgb, bright * .57);
    float3 depthTint = sensed.rgb * lerp(float3(.78,.89,.97), float3(.69,.84,.93), deep * .70)
        + float3(.003,.012,.019) * (.7 + deep * .3);
    float3 subdued = lerp(sensed.rgb, depthTint, 1 - bright * .48);
    sensed.rgb = lerp(sensed.rgb, subdued, strength);
    return sensed;
}
technique Ocean { pass OceanPressure { PixelShader = compile ps_3_0 OceanPressure(); } }
