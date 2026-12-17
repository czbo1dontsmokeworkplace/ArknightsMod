sampler2D Noise : register(s1);
float uTime, uOpacity, uRadius, uAngle, uGap, uLive;
float3 uColor;

float4 Field(float2 p, float r, float a)
{
    float theta = a - uAngle;
    float gap = acos(saturate(abs(cos(theta))));
    float solid = uGap <= 0 ? 1 : smoothstep(uGap, uGap + .024, gap);
    float d = abs(r - uRadius);
    float noise = tex2D(Noise, float2(theta * 1.12 + uTime * .28, d * 13)).r;
    float roll = .55 + .45 * sin(theta * 14 - uTime * 4 + noise * 3);
    float haze = exp(-d * 32) * (.18 + .30 * noise);
    float edge = exp(-d * d * 6800) * (.50 + .42 * roll);
    float rim = exp(-abs(d - .015) * 118) * (.26 + .28 * noise);
    float3 color = uColor * (haze + rim * .57) + lerp(uColor, 1, .42) * edge;
    return float4(color, haze * .53 + edge * .65 + rim * .28) * solid * lerp(.40, 1, uLive);
}

float4 Core(float2 p, float r, float a, float knot)
{
    float noise = tex2D(Noise, p * .87 + float2(uTime * .071, -uTime * .038)).r;
    float curl = a + (2.5 + knot * 5) * r - uTime * (.55 + knot * 1.58);
    float turb = tex2D(Noise, float2(curl * .49 + uTime * .14, r * 1.72)).r;
    float grain = turb * .74 + noise * .26;
    float fog = (1 - smoothstep(.31, .92, r + (grain - .5) * .34)) * (.25 + .55 * grain);
    float facet = max(abs(p.y), dot(abs(p), float2(.89, .53)));
    float surface = lerp(facet + (noise - .5) * .035, r, knot);
    float coreSize = lerp(.39, .43, knot);
    float core = 1 - smoothstep(coreSize - .012, coreSize + .020, surface);
    float velvet = exp(-abs(surface - coreSize - .05) * 22) * (.32 + .68 * grain);
    float crack = pow(saturate(.38 + .64 * sin(curl * (4 + knot * 3) + noise * 5)), 4);
    float filaments = velvet * crack * (.32 + uLive * .50);
    float contour = exp(-abs(surface - coreSize) * 105) * (.16 + uLive * .27 + .28 * grain);
    float3 light = uColor * (fog * .36 * (1 - core) + velvet * .24 + filaments + contour);
    light += float3(.025, .012, .049) * core + uColor * crack * grain * core * (.04 + uLive * .11);
    return float4(light, saturate(core * .97 + (fog * .62 + velvet * .30) * (1 - core)));
}

float4 ProjectileMatter(float2 p, float r, float a, float form)
{
    float g = tex2D(Noise, float2(p.x * .73 - uTime * .46, p.y * 1.07 + uAngle)).r;
    float strands = tex2D(Noise, float2(p.x * 1.18 - uTime * .76, abs(p.y) * 1.65 + g * .16 + uAngle)).r;
    float dark, rim, halo, flare;
    if (form == 1)
    {
        float bend = length(float2(p.x + .29, p.y * .76)) - .42 + (g - .5) * .047;
        float cut = smoothstep(-.30, .14, p.x) * (1 - smoothstep(.76, .97, abs(p.y)));
        dark = (1 - smoothstep(.055, .134, abs(bend))) * cut;
        rim = exp(-abs(bend + .038) * 34) * cut;
        halo = exp(-abs(bend) * 8) * cut;
        flare = exp(-dot(p, p) * 12) * rim;
    }
    else if (form == 2)
    {
        float petals = .056 * sin(3 * a + uTime * 4 + uAngle * 5);
        float shell = r - .38 + petals + (g - .5) * .06;
        dark = 1 - smoothstep(-.038, .052, shell);
        rim = exp(-abs(shell) * 25);
        halo = exp(-max(0, shell) * 8);
        flare = exp(-dot(p - float2(.10, -.05), p - float2(.10, -.05)) * 24) * (.67 + .33 * strands);
    }
    else
    {
        float bar = step(2.5, form);
        float2 q = float2((p.x - bar * .28) * lerp(1.71, 1.12, bar), p.y * (1.35 + .43 * p.x));
        float d = length(q) + (g - .5) * .062;
        dark = 1 - smoothstep(.29, .51, d);
        rim = exp(-abs(d - .40) * 24);
        float tail = exp(-abs(p.y) * (4.5 + 3 * abs(p.x))) * (1 - smoothstep(0, .55, p.x));
        halo = exp(-max(0, d - .31) * 8) + tail * (.38 + bar * .30) * (1 - smoothstep(.72, 1, -p.x));
        flare = exp(-dot(q - float2(.12, -.07), q - float2(.12, -.07)) * 17);
    }

    float live = lerp(.34, 1, uLive);
    float plasma = .54 + .46 * g;
    float rimLight = rim * plasma * live;
    float hot = flare * (.11 + uLive * .67);
    float3 color = uColor * (halo * .20 * plasma + rimLight * .64 + dark * .09) + lerp(uColor, 1, .75) * hot;
    color += float3(.034, .018, .055) * dark;
    return float4(color, dark * (.48 + uLive * .38) + halo * .12 + rimLight * .34);
}

float4 Warning(float2 uv, float2 p)
{
    float focus = abs(p.y) / lerp(1, .36, uv.x);
    float edge = exp(-abs(focus - .40) * 13);
    float stream = tex2D(Noise, float2(uv.x * 7 - uTime * .9, p.y * 1.24)).r;
    float nodes = pow(saturate(.50 + .50 * sin(uv.x * 53 - uTime * 12)), 9);
    float ends = smoothstep(0, .04, uv.x) * (1 - smoothstep(.61, 1, uv.x));
    float fog = exp(-focus * 4.6) * (.21 + stream * .22);
    float light = edge * (.11 + stream * .23) + nodes * exp(-focus * 10) * .45;
    return float4(uColor * (fog + light * .9), fog * .65 + light * .38) * ends;
}

float4 Rift(float2 p, float r, float a)
{
    float g = tex2D(Noise, float2(a * .61 + uTime * .48, r * 1.65)).r;
    float d = r - .49 + (g - .5) * .10 - .035 * sin(a * 7 - uTime * 4);
    float throat = 1 - smoothstep(-.05, .07, d);
    float current = exp(-abs(d) * 11) * (.18 + .82 * g);
    float rim = exp(-abs(d + .03) * 27);
    float spine = exp(-abs(p.x + (g - .5) * .31) * 15) * throat * uLive;
    float3 color = float3(.025, .012, .051) * throat + uColor * (current * .64 + rim * .61 + spine * .72);
    return float4(color, throat * .84 + current * .27 + rim * .28);
}

float Angle(float2 p) { return atan2(p.y, p.x + .00001); }

float4 Finish(float4 output, float4 tint, float2 p)
{
    float border = 1 - smoothstep(.87, 1, max(abs(p.x), abs(p.y)));
    return saturate(output) * uOpacity * border * tint;
}

float4 BodyPixel(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float2 p = uv * 2 - 1;
    return Finish(Core(p, length(p), Angle(p), 0), tint, p);
}
float4 RingPixel(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float2 p = uv * 2 - 1;
    return Finish(Field(p, length(p), Angle(p)), tint, p);
}
float4 KnotPixel(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float2 p = uv * 2 - 1;
    return Finish(Core(p, length(p), Angle(p), 1), tint, p);
}
float4 ShardPixel(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float2 p = uv * 2 - 1;
    return Finish(ProjectileMatter(p, length(p), Angle(p), 0), tint, p);
}
float4 CrescentPixel(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float2 p = uv * 2 - 1;
    return Finish(ProjectileMatter(p, length(p), Angle(p), 1), tint, p);
}
float4 OrbPixel(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float2 p = uv * 2 - 1;
    return Finish(ProjectileMatter(p, length(p), Angle(p), 2), tint, p);
}
float4 EchoPixel(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float2 p = uv * 2 - 1;
    return Finish(ProjectileMatter(p, length(p), Angle(p), 3), tint, p);
}
float4 WarningPixel(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float2 p = uv * 2 - 1;
    return Finish(Warning(uv, p), tint, p);
}
float4 RiftPixel(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float2 p = uv * 2 - 1;
    return Finish(Rift(p, length(p), Angle(p)), tint, p);
}

// A crack across the same world-space capsule used for collision. The two
// light rims are fixed to the edges, even as the material billows between them.
float4 FracturePixel(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float2 p = uv * 2 - 1;
    float y = abs(p.y);
    float edge = y - uRadius;
    float warp = tex2D(Noise, float2(uv.x * 4 - uTime * .83, p.y + uTime * .36)).r;
    float grains = tex2D(Noise, float2(uv.x * 16 + uTime * .32, p.y * 2 - uTime * .63)).r;
    float field = smoothstep(.11, .86, warp * .56 + grains * .44);
    float matter = 1 - smoothstep(-.02, .02, edge);
    float rim = exp(-abs(edge) * 41);
    float halo = exp(-abs(edge) * 7) * field;
    float flow = pow(saturate(.5 + .5 * sin(uv.x * 57 - uTime * 15 + field * 2)), 6);
    float filament = exp(-abs(p.y + (warp - .5) * uRadius * .86) * 32);
    float arrow = smoothstep(.88,1,cos(uv.x*60 - uTime*12 + y*7)) * matter;
    float3 c = float3(.035,.012,.068)*matter + uColor * (.22 * halo + matter * (.036 + field * .16));
    c += lerp(uColor,1,.48) * (rim * (.53 + .31*flow) + arrow*.32) * (.56 + .5*uAngle);
    c += uLive * (lerp(uColor,1,.68) * (filament*.93 + rim*.47) + uColor * (.68*halo + .35*flow*matter));
    float alpha = saturate(matter * (.45 + uLive*.45) + rim * .61 + .24 * halo);
    // Short caps make the full path readable at either end.
    return float4(c,alpha) * (1-smoothstep(.89,1,y)) * uOpacity * tint;
}

// Broken organic iris: a black negative center, sheared lobes, glinting tips.
float4 MandorlaPixel(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float2 p = uv * 2 - 1;
    float r = length(p);
    float a = Angle(p) - uAngle;
    float rip = tex2D(Noise, p * .85 + float2(uTime * .129, -uTime * .081)).r;
    float warp = a + 1.10*r - .26 * rip;
    float waves = .5 + .5*cos(warp*uGap + .42*sin(2*a + uTime));
    float lobe = r - uRadius - pow(waves,3) * (.10 + .14*uLive) - (rip-.5)*.078;
    float membrane = (1-smoothstep(.0,.05,lobe)) * smoothstep(uRadius-.05,uRadius+.025,r);
    float border = exp(-abs(lobe)*47) * (.34 + .66*rip);
    float dust = tex2D(Noise,float2(r*1.36-uTime*.42, cos(warp)*2.3 + uTime*.19)).r;
    float tail = exp(-abs(lobe-.05)*11.5) * dust;
    float sparks = pow(saturate(waves),12) * exp(-abs(lobe) * 14);
    float inner = exp(-abs(r-uRadius)*75) * (.41+.59*dust);
    float3 c = float3(.016,.008,.05)*membrane + uColor*(tail*.63 + border + .68*inner);
    c += lerp(uColor,1,.70)*sparks*(.36+.62*uLive);
    float alpha = saturate(.76*membrane + .42*border + .40*tail + .44*inner);
    return Finish(float4(c,alpha), tint, p);
}

// An expanding broken membrane. Constant 58-pixel padding lets the pass
// express radial distance in world pixels for the whole 12–363px expansion.
float4 OrbitPixel(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float2 p = uv * 2 - 1;
    float r = length(p);
    float a = Angle(p) - uAngle;
    float d = (r - uRadius) * 58 / max(.01,1 - uRadius);
    float aperture = abs(cos(a));
    float sector = 1-smoothstep(cos(uGap+.024),cos(uGap),aperture);
    float gate = exp(-abs(aperture - cos(uGap+.024))*52);
    float n = tex2D(Noise,float2(cos(a)*2.4 + sin(a)*.4 - uTime*.29,d*.037-uTime*.49)).r;
    float compress = abs(d);
    float edge = exp(-abs(compress - 12)*.64);
    float fog = exp(-compress*.069) * (.27 + .73*n);
    float inner = 1-smoothstep(8,14,compress);
    float ring = exp(-abs(d + (n-.5)*7)*.72);
    float thread = pow(saturate(.5+.5*cos(a*34 + uTime*5 + d*.16)),8);
    float3 c = uColor*(fog*.82 + edge*.63 + thread*.34*inner)
             + lerp(uColor,1,.44)*ring*(.29 + .54*uLive)
             + float3(.76,.89,1)*gate*exp(-compress*.03);
    float alpha = saturate(inner*.68 + edge*.55 + fog*.35 + gate*inner*.42);
    return float4(c,alpha) * tint * uOpacity * sector * (1-smoothstep(34,56,compress));
}

// Invert the radial easing used in SpiralAt. All six or eight lanes are
// evaluated in one pass so each path remains continuous at low zoom.
float4 SpiralMapPixel(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float2 p = uv*2-1;
    float radius = length(p)*476;
    float distance = saturate((433-radius)/(433-uRadius));
    float t = distance;
    [unroll]
    for(int i=0;i<3;i++)
    {
        float k = .34*t + .66*t*t*(3-2*t);
        float slope = .34 + 3.96*t*(1-t);
        t = saturate(t - (k-distance)/slope);
    }
    float a = Angle(p) - uAngle*(.44*t+1.41*t*t);
    float slope = (433-uRadius)*(.34+3.96*t*(1-t));
    float winding = radius*(.44+2.82*t)/slope;
    float d = abs(cos(a*uGap*.5))*radius*2/uGap * rsqrt(1+winding*winding);
    float seed = tex2D(Noise,p*.8 + float2(-uTime*.08,uTime*.11)).r;
    float crest = pow(saturate(.50 + .50*cos(t*27-uTime*13)), 7);
    float current = exp(-abs(t-uLive)*24) * smoothstep(.0,.03,uLive);
    float dark = exp(-d*.13)*.72;
    float trail = exp(-d*.48)*(.54+.41*seed) + exp(-d*.12)*(.19 + .24*seed);
    float bead = exp(-d*.31)*crest;
    float mask = smoothstep(uRadius-5,uRadius+2,radius) * (1-smoothstep(430,442,radius));
    float fade = lerp(.19,1,smoothstep(uLive-.20,uLive+.08,t));
    float3 c = uColor*trail + lerp(uColor,1,.6)*(bead + .76*current*dark);
    return float4(c, dark + trail*.22) * tint * uOpacity * mask * fade;
}

technique Technique1
{
    pass Core { PixelShader = compile ps_3_0 BodyPixel(); }
    pass Ring { PixelShader = compile ps_3_0 RingPixel(); }
    pass Knot { PixelShader = compile ps_3_0 KnotPixel(); }
    pass Shard { PixelShader = compile ps_3_0 ShardPixel(); }
    pass Crescent { PixelShader = compile ps_3_0 CrescentPixel(); }
    pass Orb { PixelShader = compile ps_3_0 OrbPixel(); }
    pass Echo { PixelShader = compile ps_3_0 EchoPixel(); }
    pass Warning { PixelShader = compile ps_3_0 WarningPixel(); }
    pass Rift { PixelShader = compile ps_3_0 RiftPixel(); }
    pass Fracture { PixelShader = compile ps_3_0 FracturePixel(); }
    pass Mandorla { PixelShader = compile ps_3_0 MandorlaPixel(); }
    pass Orbit { PixelShader = compile ps_3_0 OrbitPixel(); }
    pass SpiralMap { PixelShader = compile ps_3_0 SpiralMapPixel(); }
}
