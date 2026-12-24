// A black, silver and violet star field drawn behind the combat layer.
sampler2D atlas : register(s0);
float4 Scene;     // aspect, time, opacity, phase
float4 Drift;     // camera parallax, pixel size, transition

float field(float2 p, float cells, float threshold, float radius, float t)
{
    float2 g = p * cells;
    float4 r = tex2D(atlas, (floor(g) + .5) / 256);
    float2 d = (frac(g) - .12 - .76 * r.rg) / cells;
    float l = dot(d,d);
    float flicker = .68 + .32 * sin(t * (.7 + r.b) + r.a * 105.0);
    float size = radius * (.62 + .84*r.b);
    float glow = size * size / (l + size * size);
    return step(threshold,r.a) * flicker * glow * (glow + .27);
}

float4 Night(float4 color:COLOR0, float2 uv:TEXCOORD0):COLOR0
{
    float t=Scene.y;
    float2 p=(uv-.5)*float2(Scene.x,1);
    float2 pan=Drift.xy;
    float2 q=p+pan;
    float3 n=tex2D(atlas,q*.4 + float2(t*.003,0)).rgb;
    float2 warp=float2(n.g-.5,n.r-.5);
    float3 gas=tex2D(atlas, q*float2(.45,1.12) + warp*.21 - float2(t*.007,t*.002)).rgb;
    float band=abs(p.y+.17+p.x*.24+.15*warp.y+.07*(gas.g-.5));
    float veil=1/(1+band*band*43);
    float pockets=saturate((gas.g-.42)*1.7+.43*gas.b-.15*n.g);
    float3 dust=lerp(float3(.10,.12,.19),float3(.19,.145,.24),Scene.w);
    float3 sky=float3(.004,.006,.016)+dust*(.022 + veil*pockets*(.39+.84*n.r));
    float size=max(.00089,Drift.z*.74);
    float stars=field(q+float2(.0017*t,0),50,.72,size,t)
             + field(p+pan*1.55+float2(-.0028*t,.0008*t),21,.77,size*1.66,t);
    float bandstars=field(q+float2(.002*t,-.002*t),96,.83,size*.79,t);
    sky+=float3(.78,.86,1)*(stars*(.52+.62*veil)+bandstars*veil*.74);
    // An eclipse opens over the arena as the shell breaks. Keep it well above the player.
    float2 c=p-float2(.29*Scene.x,-.29)+pan*.01;
    float d=length(c);
    float r=.057+.009*Scene.w+.006*Drift.w;
    float rim=abs(d-r);
    float halo=1/(1+rim*85);
    sky=lerp(sky,float3(.003,.003,.009),1-smoothstep(r-size*2,r,d));
    sky+=float3(.61,.64,.79)*(.19*halo+.65*halo*halo*halo)*
        (.44+gas.b*.5+.4*Drift.w)*(.72+.24*Scene.w);
    float alpha=(.97-.36*smoothstep(.45,.91,uv.y))*(.98+.02*Scene.w);
    return float4(sky*alpha,alpha)*Scene.z;
}
technique FurnaceNight { pass Firmament { PixelShader = compile ps_3_0 Night(); } }
