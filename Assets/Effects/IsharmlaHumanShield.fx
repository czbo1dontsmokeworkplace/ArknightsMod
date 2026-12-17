// Standalone azure force field. Perlin modulates the membrane, never its silhouette.
sampler2D grain : register(s0);
float uTime;
float4 Shell(float4 color:COLOR0, float2 uv:TEXCOORD0):COLOR0
{
    float2 pos = (uv-.5)*2;
    float d = length(pos);
    float edge = .787 + .038*sin(uTime*3);
    float cloud = tex2D(grain,frac(uv+float2(0,uTime*.7))).r;
    float ripples = tex2D(grain,frac(uv*1.71+float2(-.13,.29)*uTime)).g;
    float membrane = pow(saturate(d/edge),3.4) * (.19 + .33*cloud + .21*ripples);
    float rim = exp2(-abs(d-edge)*34);
    float halo = exp2(-abs(d-edge)*11);
    float3 water = lerp(float3(.026,.115,.52),float3(.013,.72,1),d);
    float alpha = saturate(membrane*(1-smoothstep(edge-.02,edge+.05,d))+rim*.47+halo*.15);
    float3 glow = water*(alpha+halo*.32) + float3(.41,.72,.96)*rim;
    return float4(glow,alpha)*color.a*(1-smoothstep(.925,.999,d));
}
technique HumanShield { pass BlueTide { PixelShader = compile ps_3_0 Shell(); } }
