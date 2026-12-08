float4x4 uTransform;
float uTime;
struct Varying { float4 Clip : POSITION0; float4 Tint : COLOR0; float2 UV : TEXCOORD0; };
Varying Transform(float4 at : POSITION0, float4 tint : COLOR0, float2 uv : TEXCOORD0)
{
    Varying o; o.Clip = mul(at, uTransform); o.Tint = tint; o.UV = uv; return o;
}
float Hash(float2 p) { return frac(sin(dot(p, float2(37.75, 91.71))) * 23469.71); }
float Current(float2 p)
{
    float2 i = floor(p), f = frac(p); f = f*f*(3-2*f);
    return lerp(lerp(Hash(i), Hash(i+float2(1,0)), f.x),
        lerp(Hash(i+float2(0,1)), Hash(i+float2(1,1)), f.x), f.y);
}
float4 Shield(Varying i) : COLOR0
{
    float2 p = i.UV * 2 - 1;
    // The thin membrane follows a curved diamond-like hull; keep the wearer visible.
    float2 q = abs(p) - float2(.48,.49);
    float sd = length(max(q, 0)) + min(max(q.x, q.y), 0) - .26;
    float angle = atan2(p.y,p.x);
    float a = Current(p*3.56 + float2(uTime*.16,-uTime*.22));
    float b = Current(float2(p.x*6.5-p.y*3.1,p.y*4.8+p.x*2.7) + float2(-uTime*.21,a-uTime*.13));
    float weave = pow(saturate(1 - abs(.59*a+.41*b-.51)*12), 3);
    float folds = .5 + .5*sin(angle*3.0 + uTime*1.19 + b*2.1);
    float edge = exp(-abs(sd + (a-.5)*.019) * 55);
    float innerEdge = exp(-abs(sd+.035) * 31);
    float halo = exp(-abs(sd) * 14);
    float shell = smoothstep(-.60,-.09,sd) * (1-smoothstep(-.025,.04,sd));
    float surface = (.026 + weave * (.023+shell*.14)) * (1-smoothstep(-.02,.018,sd));
    float alpha = saturate(surface + edge*(.52+.34*folds) + innerEdge*.088 + halo*.085) * i.Tint.a;
    float3 rgb = lerp(float3(.035,.24,.55), float3(.14,.67,1), saturate(weave*.58 + edge*.52 + folds*.30));
    rgb = lerp(rgb, float3(.71,.92,1), saturate(edge*folds*.78));
    return float4(rgb*alpha, alpha);
}
technique HumanShield { pass BlueTide { VertexShader=compile vs_3_0 Transform(); PixelShader=compile ps_3_0 Shield(); } }
