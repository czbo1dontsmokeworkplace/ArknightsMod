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
    // The broken diadem is part of the distant sky. All lengths below are
    // relative to screen height so the fine engravings survive UI scaling.
    float2 c=p-float2(-.052*Scene.x,-.346)+pan*.01;
    float d=length(c);
    float2 dir=c/max(d,.0001);
    float a=atan2(c.y,c.x+.00001);
    float open=Drift.w;
    float r=.052+.012*Scene.w+.012*open;
    float rim=d-r;
    float halo=1/(1+abs(rim)*82);
    float cloud=tex2D(atlas,dir*.28+float2(t*.014,.36)).r;
    float3 silver=float3(.65,.76,1);
    float3 coal=float3(1,.17,.076);
    float3 glow=lerp(silver,coal,saturate(Scene.w*.36+open*.56));
    float lit=1-smoothstep(.01,.21,d);
    float rays=pow(saturate(.5+.5*cos(a*7+t*.32)),9);
    float shafts=pow(saturate(.5+.5*cos(a*35-t*.53+cloud*3)),5);
    sky+=glow*(halo*.16+.042*lit+(.29+.33*open)*lit*(rays+.30*shafts)*cloud);
    sky=lerp(float3(.004,.004,.014),sky,smoothstep(-size*2,0,rim));
    sky+=float3(.83,.85,1)*exp(-abs(rim)*.99/size)*(.36+.7*cloud);
    float2 slant=float2(c.x*.965-c.y*.262,c.y*.965+c.x*.262);
    float orbit=length(slant*float2(.53,1.73));
    float lip=exp(-abs(orbit-r*1.53)/size);
    float dashed=smoothstep(-.45,.18,cos(12*a-t*.23));
    float scroll=exp(-abs(d-r*1.38)/size)*dashed;
    float pin=exp(-(abs(d-r*1.38)+abs(sin(3.5*a+t*.16))*.022)*.29/size);
    sky+=silver*(scroll*.24+pin*.9)*(.54+.31*Scene.w+.42*open);
    sky+=glow*(lip*.42+exp(-abs(orbit-r*1.53)*185)*.08)
         *smoothstep(-.27,.1,slant.y/max(r,.01)+smoothstep(r,r+.02,d));
    // Sparse cinders rise through the lower sky. The foreground, player,
    // and all warning strokes are drawn later, at their original positions.
    float fire=field(float2(p.x+pan.x*2+.005*sin(t*1.1+p.y*12),p.y+t*.022+pan.y),14,.84,size*1.15,t);
    sky+=coal*fire*smoothstep(-.23,.34,p.y)*(.55+.57*Scene.w+.4*open);
    float alpha=(.97-.36*smoothstep(.45,.91,uv.y))*(.98+.02*Scene.w);
    return float4(sky*alpha,alpha)*Scene.z;
}
technique FurnaceNight { pass Firmament { PixelShader = compile ps_3_0 Night(); } }
