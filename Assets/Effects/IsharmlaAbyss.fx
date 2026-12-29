// Open water with moving caustics and shafts of light.
// The four noise channels are seamless at different spatial frequencies.
sampler2D waves : register(s0);
float4 View;       // aspect, time, surface, horizontal parallax
float Dusk;
float4 Mood;       // energy, exposure, fade, vertical parallax

float glint(float x) { return 1/(1+x*x); }
float dust(float2 p, float size, float t) {
    float2 grid = p*size;
    float4 cell = tex2D(waves,(floor(grid)+.5)/256);
    float2 f = frac(grid) - .2 - .6*cell.rg;
    return step(.858,cell.a)*glint(dot(f,f)*430)*(.55+.45*sin(t*1.4+cell.a*51));
}

float4 Abyss(float4 color:COLOR0,float2 uv:TEXCOORD0):COLOR0 {
    float t = View.y, power = Mood.x;
    float2 p = (uv-.5)*float2(View.x,1);
    float2 wind = float2(View.w + .011*t,Mood.w - .006*t);
    float4 vapor = tex2D(waves,p*float2(.34,.45)+wind);
    float4 foam = tex2D(waves,p*float2(.56,1.7)-wind*.72);
    float cloud = dot(vapor.rgb,float3(.52,.32,.16))*.69 + .31*foam.r;
    float depth = saturate(uv.y);
    float intensity = 1-depth;
    float3 sea = lerp(float3(.012,.089,.205),float3(.019,.285,.392),intensity*intensity);
    sea += float3(.018,.124,.165)*cloud*(.52+.48*intensity);

    // Long, oblique shafts scatter throughout the water column.
    float angle = (p.x+.29*p.y+.11)/(1.32+p.y*.53);
    float3 beams = tex2D(waves,float2(angle*1.17+wind.x*.37,t*.008)).rgb;
    float shafts = pow(saturate(dot(beams,float3(.49,.34,.17))),3);
    float rays = tex2D(waves,float2(angle*2.13+wind.x*.48,.33-t*.005)).g;
    float falloff = (.24+.76*intensity)*(.61+.86*cloud);
    sea += (float3(.14,.64,.72)+float3(.07,.13,.08)*power)*shafts*falloff*(.58+.86*rays);

    // Two layers of broken, moving surface reflections.
    float surface = p.y+.348+(cloud-.5)*.073 - (View.z-.35)*.093;
    float2 fold = float2(p.x*.46+wind.x*.65, .032/(.072+abs(surface))+t*.017);
    float4 water = tex2D(waves,fold+foam.rg*.041);
    float strands = glint((water.r+water.g*.54+water.b*.22-.87)*32);
    float surf = glint(surface*8.5);
    sea += float3(.16,.55,.59)*(strands+.30*water.r)*surf*(.37+cloud)*(.48+.43*power);
    float3 wash = tex2D(waves,fold*float2(1.7,.71)+vapor.gb*.06-wind*.42).rgb;
    float lace = glint((wash.r+.56*wash.g+.14*wash.b-.84)*24);
    sea += float3(.20,.61,.65)*lace*surf*surf*(.12+.36*water.g);
    float3 stream = tex2D(waves,p*float2(.41,1.49)+.19*vapor.gb-wind*.72).rgb;
    float current = glint((stream.r+.39*stream.g-.71)*6);
    sea += float3(.009,.073,.131)*current*(.16+.67*depth)*(.5+foam.g);
    float plankton = dust(p+wind*.44,28,t)*.62 + dust(p+wind*.87,13,t)*.52;
    sea += float3(.34,1,.95)*plankton;
    // Twilight keeps the horizon blue. Let the high-frequency caustics
    // recede behind the silhouette, retaining a few softly lit particles.
    float3 twilight = lerp(float3(.005,.018,.072),float3(.036,.115,.243),intensity*intensity);
    twilight += float3(.018,.043,.082)*cloud + float3(.08,.30,.46)*plankton;
    sea = lerp(sea, twilight + sea*float3(.075,.105,.16), Dusk);
    sea *= 1-.79*Mood.y;
    return float4(saturate(sea),1)*Mood.z;
}
technique Depths { pass Water { PixelShader = compile ps_3_0 Abyss(); } }
