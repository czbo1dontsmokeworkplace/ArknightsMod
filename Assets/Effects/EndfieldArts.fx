// Packed material maps: flowing smoke, fracture edges, turbulence and cell identity.
// Every pass uses premultiplied coverage plus emitted light. No scene capture.
float4x4 Transform;
float Clock;
texture Field;
sampler Noise = sampler_state { Texture=<Field>; MinFilter=Linear; MagFilter=Linear; MipFilter=Linear; AddressU=Wrap; AddressV=Wrap; };
struct V {float3 p:POSITION0; float4 c:COLOR0; float2 uv:TEXCOORD0;};
struct P {float4 p:POSITION0; float4 c:COLOR0; float3 uv:TEXCOORD0;};
P VS(V a) {
 P o; o.p=mul(float4(a.p.xy,0,1),Transform); o.c=a.c; o.uv=float3(a.uv,a.p.z); return o;
}
float4 Glow(P s):COLOR0 {
 float2 p=s.uv.xy*2-1;
 float r=dot(p,p);
 return float4(s.c.rgb*s.c.a*exp2(-6*r)*saturate(1-r),0);
}
float4 Flash(P s):COLOR0 {
 float2 p=abs(s.uv.xy*2-1);
 float r=dot(p,p);
 float cut=saturate(1-r);
 float crossRay=exp2(-p.y*(24+80*p.x)-p.x*2.1)+exp2(-p.x*(32+95*p.y)-p.y*3.5);
 float heat=exp2(-r*64);
 return float4((s.c.rgb*(exp2(-6*r)*.65+crossRay)+heat*(.69+s.c.rgb*.42))*cut*s.c.a,0);
}
float4 Flow(P s):COLOR0 {
 float2 uv=s.uv.xy; float t=uv.x, a=uv.y*2-1;
 float4 n=tex2D(Noise,float2(t*.92+Clock*.72,uv.y*.21+s.uv.z));
 float along=a+(n.r-.5)*(.14+.41*t);
 float pulse=tex2D(Noise,float2(t*.52+Clock*.96,uv.y*.4)).b;
 float rise=1-t;
 float haze=exp2(-6*a*a);
 float core=exp2(-105*along*along);
 float curl=exp2(-350*pow(abs(along+.45*t-.23-.1*sin(t*9+Clock*13)),2));
 float veil=haze*(.32+n.r*.5+pulse*.26);
 float cut=(1-t*t)*saturate(1-abs(a))*s.c.a;
 float3 light=s.c.rgb*(veil+curl*(.6+n.r))+lerp(s.c.rgb,1,.54)*core*(.68+.57*rise);
 return float4(light*cut,veil*cut*.44);
}
float4 Arc(P s):COLOR0 {
 float2 uv=s.uv.xy; float a=abs(uv.y*2-1);
 float v=tex2D(Noise,float2(uv.x*.54+Clock*1.54,s.uv.z)).r;
 float env=.76+.43*v;
 float glare=exp2(-7*a*a)*(.39+v*.47);
 float core=1-smoothstep(.045,.185,a*env);
 return float4((s.c.rgb*glare+lerp(s.c.rgb,1,.80)*core*1.18)*s.c.a,core*.57*s.c.a);
}
float4 Beam(P s):COLOR0 {
 float y=s.uv.x, a=s.uv.y*2-1;
 float2 coord=float2(y*.51-Clock*1.8,a*.68);
 float4 n=tex2D(Noise,coord);
 float flow=tex2D(Noise,coord*float2(.4,1.6)+float2(-Clock,0)).b;
 float power=exp2(-a*a*6);
 float l=abs(a+.13*(flow-.5));
 float rim=exp2(-abs(l-.33-n.r*.15)*64)*n.r;
 float body=1-smoothstep(.045,.22+n.b*.09,l);
 float3 rgb=s.c.rgb*(rim+.71*power+power*n.r*flow)+lerp(s.c.rgb,1,.76)*body;
 float ends=smoothstep(0,.028,min(y,1-y));
 return float4(rgb*s.c.a,s.c.a*(body*.7+.11*power))*ends;
}
float4 Ice(P s):COLOR0 {
 float u=s.uv.x, v=s.uv.y*2-1;
 float seed=s.uv.z;
 float shoulder=.20+seed*.19;
 float crystal=min(u/shoulder,(1-u)/(1-shoulder));
 float edge=abs(v)/max(.001,crystal);
 float cut=saturate((1-edge)*12)*s.c.a;
 float2 p=float2(u*.48+seed,v*.17+seed*.68);
 float4 n=tex2D(Noise,p);
 float spine=(.48-seed)*.67*crystal;
 float seam=v-spine;
 float plane=step(0,seam);
 float spec=exp2(-abs(seam)*24)+.79*smoothstep(.68,1,edge);
 float wedge=step(0,abs(seam)*.52+u-shoulder);
 float3 base=lerp(s.c.rgb*.26,lerp(s.c.rgb,1,.36),.18+.48*plane+.32*n.a);
 float glint=exp2(-abs(u-v*.23+seed*.3-frac(Clock*.92+seed)*1.55)*20);
 float3 lit=base*(.58+.4*wedge+.14*n.b)+lerp(s.c.rgb,1,.74)*(spec+.68*glint+.33*n.g);
 return float4(lit*cut,cut*.88);
}
float4 Cloud(P s):COLOR0 {
 float2 p=s.uv.xy*2-1; float t=s.uv.z;
 float2 uv=p*(.48-.21*t)+float2(.22,Clock*.1+t*.16);
 float4 flow=tex2D(Noise,uv);
 float4 detail=tex2D(Noise,uv*1.7+flow.r*.19+float2(-Clock*.12,0));
 float r=length(p);
 float cloud=r+(flow.r-.5)*.37+(detail.b-.5)*.25;
 float rim=exp2(-abs(cloud-.57)*26);
 float fill=saturate((.74-cloud)*4);
 float fade=s.c.a*saturate((1-r)*6);
 float3 pigment=s.c.rgb*(.24+flow.r*.87+detail.b*.46);
 float3 plume=pigment*fill+lerp(s.c.rgb,1,.38)*(rim*.69+detail.b*fill*.10);
 return float4(plume*fade,fill*.89*fade);
}
float4 Frost(P s):COLOR0 {
 float2 p=s.uv.xy*2-1; float t=s.uv.z;
 float4 f=tex2D(Noise,p*(.49-.22*t)+.33);
 float4 n=tex2D(Noise,p*.6+f.r*.18+float2(0,Clock*.08));
 float r=length(p);
 float cut=saturate((1-r)*4)*s.c.a;
 float cloud=r+(n.r-.5)*.38;
 float rim=exp2(-abs(cloud-(.31+.47*t))*14);
 float body=saturate((.87-cloud)*2.1);
 float fracture=f.g*f.g*(.3+n.b*.86);
 float cold=body*(.26+.73*n.r+.39*f.a);
 return float4((s.c.rgb*(cold+rim*.66)+lerp(s.c.rgb,1,.5)*(fracture*body+.6*rim*n.b))*cut,cold*cut*.74);
}
float4 Plasma(P s):COLOR0 {
 float2 p=s.uv.xy*2-1; float t=s.uv.z;
 float r=length(p); float2 dir=p/max(.004,r);
 float4 rays=tex2D(Noise,dir*.45-r*.08+Clock*.032);
 float4 n=tex2D(Noise,p*(.46-.19*t)+rays.r*.1);
 float dist=r+(.5-rays.b)*.42+(.5-n.r)*.21;
 float focus=.2+.55*t;
 float pulse=exp2(-abs(dist-focus)*11);
 float scatter=saturate((focus+.27-dist)*2.45);
 float core=exp2(-r*r*13)*(1-t);
 float shaft=exp2(-abs(rays.r-.43)*29);
 float cut=s.c.a*saturate(1-r*r);
 float3 c=s.c.rgb*(.59*pulse+scatter*(.19+n.r*.49+shaft*.7))+lerp(s.c.rgb,1,.68)*(core+1.6*shaft*pulse);
 return float4(c*cut,scatter*cut*.49);
}
technique EndfieldArts {
 pass Mist { VertexShader=compile vs_3_0 VS(); PixelShader=compile ps_3_0 Cloud(); }
 pass Freeze { VertexShader=compile vs_3_0 VS(); PixelShader=compile ps_3_0 Frost(); }
 pass PlasmaBurst { VertexShader=compile vs_3_0 VS(); PixelShader=compile ps_3_0 Plasma(); }
 pass Bloom { VertexShader=compile vs_3_0 VS(); PixelShader=compile ps_3_0 Glow(); }
 pass Stream { VertexShader=compile vs_3_0 VS(); PixelShader=compile ps_3_0 Flow(); }
 pass Column { VertexShader=compile vs_3_0 VS(); PixelShader=compile ps_3_0 Beam(); }
 pass Spark { VertexShader=compile vs_3_0 VS(); PixelShader=compile ps_3_0 Arc(); }
 pass Facet { VertexShader=compile vs_3_0 VS(); PixelShader=compile ps_3_0 Ice(); }
 pass Flare { VertexShader=compile vs_3_0 VS(); PixelShader=compile ps_3_0 Flash(); }
}
