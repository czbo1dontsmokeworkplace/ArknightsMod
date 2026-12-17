sampler uImage0 : register(s0);
float uOpacity;
float4 OceanPressure(float4 position : SV_POSITION, float2 uv : TEXCOORD0) : COLOR0
{
    float4 untouched = tex2D(uImage0, uv);
    // Retain blue current detail in the blackout, including the dark flanks.
    float cool = max(untouched.b, untouched.g);
    float light = smoothstep(.67, .94, cool) * smoothstep(.44, .83, max(untouched.g, untouched.r));
    float ocean = smoothstep(.025,.32,untouched.b) * smoothstep(.02,.19,untouched.b - untouched.r);
    light = max(light, ocean);
    float3 shadow = untouched.rgb * float3(.095,.135,.19) + float3(.002,.005,.017);
    return float4(lerp(untouched.rgb, lerp(shadow, untouched.rgb, light), saturate(uOpacity)), untouched.a);
}
technique Ocean { pass OceanPressure { PixelShader = compile ps_3_0 OceanPressure(); } }
