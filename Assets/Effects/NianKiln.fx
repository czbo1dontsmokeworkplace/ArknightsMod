float uTime;
struct Surface
{
    float4 Position : POSITION0;
    float4 Tint : COLOR0;
    float2 UV : TEXCOORD0;
};
Surface Vertex(float4 position : POSITION0, float4 tint : COLOR0, float2 uv : TEXCOORD0)
{
    Surface o;
    o.Position = position;
    o.Tint = tint;
    o.UV = uv;
    return o;
}
float randomCell(float2 p)
{
    float3 q = frac(p.xyx * float3(.1031,.1030,.0973));
    q += dot(q,q.yzx+33.33);
    return frac((q.x+q.y)*q.z);
}
float noise(float2 p)
{
    float2 a = floor(p), b = frac(p);
    b *= b*(3.-2.*b);
    float x = lerp(randomCell(a),randomCell(a+float2(1,0)),b.x);
    float y = lerp(randomCell(a+float2(0,1)),randomCell(a+1.),b.x);
    return lerp(x,y,b.y);
}
// Row one ascends from the anvil. Row two tears open along a turbulent annulus.
float4 Kiln(Surface i) : COLOR0
{
    float2 p = frac(i.UV)*2.-1.;
    float ring = step(1.,i.UV.y);
    float t = uTime + floor(i.UV.x)*7.35;
    float2 wind = float2(.19*sin(t*2.4),t*2.15);
    float2 uv = p*float2(4.2,2.35) + wind;
    float sway = noise(uv*.65) - .5;
    uv.x += 1.7*sway;
    float n = .58*noise(uv) + .29*noise(uv*2.09+wind) + .13*noise(uv*4.26-wind);
    float h = .5-.5*p.y;
    float x = p.x + .26*sway*h;
    float root = length(float2(x*1.15, (p.y-.38)*2.8));
    float flame = 1.09-h-.84*abs(x) - .85*max(0.,p.y-.36)*3. + (n-.48)*1.44;
    flame += .22*saturate(1.-root);
    float radius = length(p);
    float rim = radius-.68 + (n-.5)*.33;
    float strike = .72-abs(rim)*5.2 + (n-.5)*.8;
    float heat = lerp(flame,strike,ring);
    float haze = lerp(exp(-root*2.),exp(-abs(rim)*10.),ring);
    float skin = smoothstep(.035,.15,heat);
    float vein = saturate(1.-abs(heat-.33)*12.);
    float3 copper = float3(1.,.22,.024);
    float3 coal = lerp(copper,i.Tint.rgb,.82);
    float3 fire = coal*(.18+.60*smoothstep(.09,.42,heat));
    fire = lerp(fire,float3(1.,.67,.19),smoothstep(.46,.74,heat));
    fire += float3(.31,.48,.64)*smoothstep(.65,.91,heat);
    float frame = max(abs(p.x),abs(p.y));
    float clipEdge = 1.-smoothstep(lerp(.67,.8,ring),.975,frame);
    clipEdge *= lerp(1.-smoothstep(.61,.96,-p.y),1.,ring);
    return float4((fire*skin + coal*(.26*vein+.45*haze))*clipEdge,0.);
}
technique NianKiln
{
    pass P0
    {
        VertexShader = compile vs_3_0 Vertex();
        PixelShader = compile ps_3_0 Kiln();
    }
}
