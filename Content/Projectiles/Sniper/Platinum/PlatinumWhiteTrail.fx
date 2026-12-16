float4x4 Transform;
float Time;
texture StreakTexture;
sampler2D Streak = sampler_state { Texture = <StreakTexture>; AddressU = Wrap; AddressV = Wrap; MinFilter = Linear; MagFilter = Linear; };
struct Vertex { float4 Pos : POSITION0; float4 Color : COLOR0; float2 UV : TEXCOORD0; };
Vertex VertexMain(Vertex input)
{
    input.Pos = mul(input.Pos, Transform);
    return input;
}
float4 PixelMain(Vertex input) : COLOR0
{
    float2 uv = saturate(input.UV);
    float lens = max(0, sin(uv.y * 3.14159265));
    float bloom = pow(lens, 5.6);
    float noise = tex2D(Streak, uv * 3.0 - float2(Time * 2.44, 0)).r;
    float streak = tex2D(Streak, uv * float2(2.0, 1.0) - float2(Time * 1.61, 0)).r;
    float rim = pow(lens, saturate((.1 - uv.x) * 10.0) * 20.0);
    float white = saturate((0.77 + streak * .24 + noise * bloom * .42) * bloom * pow(1.0 - uv.x, 1.6) * rim * input.Color.a);
    return float4(white, white, white, white);
}
technique Trail { pass TrailMain { VertexShader = compile vs_2_0 VertexMain(); PixelShader = compile ps_2_0 PixelMain(); } }
