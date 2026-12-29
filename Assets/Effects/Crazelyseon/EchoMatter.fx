sampler2D art : register(s0);
sampler2D Noise : register(s1);
float uHalfSpan, uTime, uOpacity, uRadius, uAngle, uGap, uLive;
float uFeather;
float3 uColor;
float4 uObserver;

// On a red impulse a white additive highlight washes the edge out to
// magenta. Keep a hot centreline with a narrower blue response.
float3 Highlight(float3 hue, float amount)
{
    float hot = smoothstep(.12,.87,hue.r - hue.b);
    return lerp(hue, float3(1, 1 - .39*hot, 1 - .72*hot), amount);
}

// Openings are reserved for damaging barriers. Work in world pixels so
// both ends of each passable gate stay visible at any encounter radius.
float4 Barrier(float r, float a, float span, float width)
{
    float theta = a-uAngle;
    float2 axis = float2(cos(theta),sin(theta));
    float away = (acos(saturate(abs(axis.x)))-uGap)*max(1,uRadius*span);
    float along = (r-uRadius)*span;
    float dist = abs(along);
    float cell = tex2D(Noise,axis*1.7 + float2(along*.015,.41*uTime)).r;
    float gas = tex2D(Noise,axis*5.0 - uTime*.36 + cell*.37 + along*.031).r;
    float heat = smoothstep(.17,.87,.5*cell+.5*gas);
    float veil = exp(-dist*.057)*(.24+.82*heat);
    float body = 1-smoothstep(width-3,width+1.5,dist);
    float current = exp(-abs(along+(cell-.5)*width)*.48);
    float light = current*(.44+.68*heat)+.39*veil;
    float aurora = exp(-abs(along+(10+17*heat))*.13)*heat;
    float tips = 1-smoothstep(.0,57,away);
    // Paired swept fins frame the actual gate. Both faces flare backwards
    // into the wall, never across the opening that is safe to fly through.
    float end = away-.72*dist;
    float bevel = exp(-abs(end)*.42)*exp(-dist*.033);
    float cap = saturate(1-abs(end-7)/9-dist/54);
    float3 color = uColor*(.16*body+veil*.81+aurora*.56) + Highlight(uColor,.47)*light;
    color += float3(.47,.90,1)*(bevel*1.36+.63*cap+.27*tips*body);
    color += float3(.72,.92,1)*exp(-abs(dist-width+1)*.84)*uLive;
    float ink = saturate(.84*body+.31*veil+cap+.54*bevel+.21*aurora);
    return float4(color,ink)*smoothstep(-.35,1.2,away)*(1-smoothstep(31,52,dist))*lerp(.64,1,uLive);
}

float4 Field(float2 p, float r, float a)
{
    if (uGap > 0) return Barrier(r,a,uHalfSpan,12);
    float theta = a - uAngle;
    // Closed interaction zones, mines and nursery footprints.
    float d = abs(r - uRadius) * max(1, uHalfSpan / 395);
    float noise = tex2D(Noise, float2(theta * 1.12 + uTime * .28, d * 13)).r;
    float roll = .66 + .34 * sin(theta * 2 - uTime * 2 + noise);
    float haze = exp(-d * 32) * (.18 + .30 * noise);
    float edge = exp(-d * d * 6800) * (.50 + .42 * roll);
    float rim = exp(-abs(d - .015) * 118) * (.26 + .28 * noise);
    float ink = 1 - smoothstep(.018, .049, d);
    float3 color = uColor * (haze * .56 + rim * .72) + lerp(uColor, 1, .48) * edge;
    color += float3(.62,.84,1)*edge*uLive;
    return float4(color, ink*.86 + haze*.47 + edge*.55) * lerp(.55, 1, uLive);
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
    float split = exp(-abs(surface - coreSize - .082 - .015*grain)*95) * (.19 + .61*crack);
    float3 light = uColor * (fog * .26 * (1 - core) + velvet * .21 + filaments + split);
    light += lerp(uColor,1,.67) * contour * (1.1 + .51*uLive);
    light += float3(.83,.95,1) * knot * uLive * exp(-abs(surface - coreSize)*53);
    light += float3(.004,.006,.010) * core + uColor * crack * grain * core * (.018 + uLive * .042);
    return float4(light, saturate(core * .97 + (fog * .62 + velvet * .30) * (1 - core)));
}

float4 ProjectileMatter(float2 p, float r, float a, float form)
{
    float g = tex2D(Noise, float2(p.x * .73 - uTime * .46, p.y * 1.07 + uAngle)).r;
    float strands = tex2D(Noise, float2(p.x * 1.18 - uTime * .76, abs(p.y) * 1.65 + g * .16 + uAngle)).r;
    float dark, rim, halo, flare, border;
    if (form == 1)
    {
        float bend = length(float2(p.x + .29, p.y * .76)) - .42 + (g - .5) * .047;
        float cut = smoothstep(-.30, .14, p.x) * (1 - smoothstep(.76, .97, abs(p.y)));
        dark = (1 - smoothstep(.055, .134, abs(bend))) * cut;
        border = exp(-abs(abs(bend)-.079)*23) * cut;
        rim = exp(-abs(bend + .038) * 34) * cut;
        halo = exp(-abs(bend) * 8) * cut;
        flare = exp(-dot(p, p) * 12) * rim;
    }
    else if (form == 2)
    {
        float petals = .056 * sin(3 * a + uTime * 4 + uAngle * 5);
        float shell = r - .38 + petals + (g - .5) * .06;
        dark = 1 - smoothstep(-.038, .052, shell);
        border = exp(-abs(shell-.039)*21);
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
        border = exp(-abs(d-.46)*22);
        rim = exp(-abs(d - .40) * 24);
        float tail = exp(-abs(p.y) * (4.5 + 3 * abs(p.x))) * (1 - smoothstep(0, .55, p.x));
        halo = exp(-max(0, d - .31) * 8) + tail * (.38 + bar * .30) * (1 - smoothstep(.72, 1, -p.x));
        flare = exp(-dot(q - float2(.12, -.07), q - float2(.12, -.07)) * 17);
    }

    float live = lerp(.34, 1, uLive);
    float plasma = .54 + .46 * g;
    float rimLight = rim * plasma * live;
    float hot = flare * (.10 + uLive * .32);
    float3 color = uColor * (halo * .18 * plasma + rimLight * 1.24) + lerp(uColor, 1, .75) * hot;
    color += float3(.004,.006,.010) * dark + float3(.84,.96,1) * (1.25 * border * uLive);
    return float4(color, dark * (.56 + uLive * .42) + halo * .12 + rimLight * .34);
}

float4 Warning(float2 uv, float2 p)
{
    float focus = abs(p.y) / lerp(1, .36, uv.x);
    float edge = exp(-abs(focus - .40) * 13);
    float stream = tex2D(Noise, float2(uv.x * 7 - uTime * .9, p.y * 1.24)).r;
    float spine = (.17 + .15 * stream) * exp(-focus * 10);
    float falloff = clamp(85 / uHalfSpan, .09, .32);
    float ends = smoothstep(0, falloff, min(uv.x, 1 - uv.x));
    float fog = exp(-focus * 4.6) * (.21 + stream * .22);
    float light = edge * (.11 + stream * .23) + spine;
    float backing = 1 - smoothstep(.37,.84,focus);
    return float4(uColor * (fog + light * 1.24), backing * .45 + fog * .65 + light * .38) * ends;
}

float4 Rift(float2 p, float r, float a)
{
    float g = tex2D(Noise, float2(a * .61 + uTime * .48, r * 1.65)).r;
    float d = r - .49 + (g - .5) * .10 - .035 * sin(a * 7 - uTime * 4);
    float throat = 1 - smoothstep(-.05, .07, d);
    float current = exp(-abs(d) * 11) * (.18 + .82 * g);
    float rim = exp(-abs(d + .03) * 27);
    float spine = exp(-abs(p.x + (g - .5) * .31) * 15) * throat * uLive;
    float3 color = float3(.003,.005,.009) * throat + uColor * (current * .64 + rim * .61 + spine * .72);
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
    // A cage can almost touch the edge of this quad. Keep its cardinal
    // sections as bright as the diagonals, even at its maximum radius.
    float border = 1 - smoothstep(.978, 1, max(abs(p.x), abs(p.y)));
    return saturate(Field(p, length(p), Angle(p))) * uOpacity * border * tint;
}
// Unbounded plasma flowing down a gravitational well. Sample the noise
// with a direction vector rather than a wrapped angle, avoiding a seam.
// The currents narrow as they approach the core and dissolve at the tips.
float4 InfallPixel(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float2 p = uv*2-1;
    float r = max(.0001,length(p));
    float2 n = p/r;
    float z = log2(.053+r);
    float pull = uTime*.68 + z*.84;
    float twist = .49*z - uTime*.29 + uAngle;
    float2 axis = float2(cos(twist),sin(twist));
    float2 v = float2(dot(n,axis),dot(n,float2(-axis.y,axis.x)));
    float wind = tex2D(Noise,v*.91+float2(.19*pull,-.12*pull)).r;
    float2 d = v + float2(-v.y,v.x)*(.57*(wind-.5));
    float dust = tex2D(Noise,d*2.42 + pull*.29).r;
    float silk = tex2D(Noise,d*5.46 + float2(-.41,.29)*pull + dust*.29).r;
    float shine = tex2D(Noise,d*17.34+pull*.64+wind*.57).r;
    float stream = .47*wind+.38*dust+.15*silk;
    float wings = .5+.5*cos(3*Angle(v)+3.8*wind + .78*sin(z*2.7));
    float body = smoothstep(.27,.79,stream)*(.26+.74*wings);
    float fire = pow(saturate(1-abs(dust*.61+silk*.39-.55)*8.5),4);
    float filaments = (.14+.86*shine)*fire*(.17+.83*wings);
    float tips = .48 + .21*wind + .30*wings + .082*(dust-.52);
    float envelope = smoothstep(.044,.148,r) * (1-smoothstep(.14,tips,r));
    float heat = exp(-r*4.2)*(.82+.51*uRadius);
    float3 gas = lerp(uColor*.69+float3(.01,.14,.38),float3(.58,.095,1),saturate(.21+.43*v.x+.55*silk));
    float3 light = gas * ((.50+heat)*body + filaments*(.42+.79*heat));
    light += float3(.59,.78,1)*heat*filaments*silk;
    float safe = smoothstep(28,105,length(p*uObserver.zw - uObserver.xy));
    return float4(light,.12*body) * tint * (uOpacity*envelope*safe);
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

// The real endpoint is one feather length inside the quad. Keep the rim
// readable there and dissolve the mist independently on both ends.
float BeamFalloff(float2 p, float grain)
{
    float depth = (1 - abs(p.x)) / max(.001, uFeather);
    float ends = smoothstep(0, 2.14 + .56 * (grain - .5), depth);
    return ends * (1 - smoothstep(.83, 1, abs(p.y)));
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
    float flow = .21 + .45 * field;
    float filament = exp(-abs(p.y + (warp - .5) * uRadius * .86) * 32);
    float wisp = exp(-abs(p.y + (grains - .5) * uRadius * 1.35) * 23) * matter;
    float3 c = float3(.004,.006,.010)*matter + uColor * (.17 * halo + matter * (.009 + field * .044));
    c += lerp(uColor,1,.48) * (rim * (.65 + .29*flow) + wisp * field * .21) * (.72 + .38*uAngle);
    c += uLive * (Highlight(uColor,.36) * (filament*.94 + rim*1.21) + uColor * (.48*halo + .14*flow*matter));
    float seams = tex2D(Noise, float2(uv.x*29 - uTime*.82, p.y*.72 + warp*.28)).r;
    float scuff = smoothstep(.40,.63,grains*.32 + seams*.68);
    float flame = exp(-abs(edge - .22*scuff)*15) * scuff;
    c += uColor * uLive * uGap * (scuff * (.66*matter + .36*halo) + wisp*.55 + flame*.82);
    float alpha = saturate(matter * (.51 + uLive*.45) + rim * .61 + .24 * halo);
    return float4(c,alpha) * BeamFalloff(p, grains) * uOpacity * tint;
}

// The two strands stay on the collision boundaries. Only the vapour and
// the narrow thread travelling through the cut drift in the cross direction.
float4 CutPixel(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float2 p = uv * 2 - 1;
    float2 drift = float2(uv.x * 2.8 - uTime * .43, p.y * .79 + uTime * .21);
    float fog = tex2D(Noise, drift).r;
    float grain = tex2D(Noise, drift * float2(2.3, 1.81) + float2(uTime * 1.54, fog * .48)).r;
    float current = smoothstep(.15, .83, fog * .54 + grain * .46);
    float edge = abs(p.y) - uRadius;
    float sheet = 1 - smoothstep(-.09, .025, edge);
    float rim = exp(-abs(edge) * 71);
    float veil = exp(-abs(edge) * 8) * (.18 + .82 * current);
    float moving = exp(-abs(p.y - .46 * (fog - .5) - .16 * (grain - .5)) * 31);
    float pulse = .71 + .29 * uAngle;
    float3 light = lerp(uColor, 1, .29);
    float3 c = uColor * (sheet * (.085 + .20 * current) + .48 * veil + .17 * moving * current);
    c += light * rim * (.68 + .27 * current);
    // The rails stay fixed. Scratch the interior like torn foil and hold
    // its pattern over the contact frames. The last flash frays into fibres.
    float2 scratchUV = float2(uv.x * 7.6, p.y * 1.7);
    float n = tex2D(Noise, scratchUV + float2(uTime*.12, fog * .62)).r;
    float fleck = tex2D(Noise, scratchUV * float2(1.8,4.3) + grain*.17).r;
    float furrow = abs(p.y + (n-.5) * .14 + (fleck-.5) * .043);
    float torn = smoothstep(.45, .61, n*.64 + fleck*.36);
    float flash = 1 - smoothstep(.04,.50,uGap);
    float dry = smoothstep(.29,.92,uGap);
    float ink = 1 - smoothstep(.11,.42,furrow + (n-.5)*.4);
    float streak = exp(-furrow * (30 - flash*15 + dry*20));
    float foil = exp(-abs(furrow - (.11 + n*.17)) * 39) * torn;
    float3 slash = uColor * (veil*.36 + .20*moving + (.29 + .59*flash) * ink * (.16+.84*torn));
    slash += Highlight(uColor,.35) * (streak * (1.15 + .62*torn + flash) + foil + rim*1.27);
    slash *= lerp(1, .13+.87*torn, dry);
    c += light * sheet * torn * (.035 + uAngle*.13) * smoothstep(.48,.72,fleck);
    float alpha = sheet * lerp(.14 + .12 * current, .47 + .40*ink, uLive) + rim * .41 + veil * .19;
    return float4(lerp(c, slash, uLive), saturate(alpha)) * pulse *
        BeamFalloff(p, grain) * uOpacity * tint;
}

// A front of sheared, backlit flakes. Phase comes from the attack rather
// than the wall clock, so pausing or skipping a render never rolls new noise.
float4 RupturePixel(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float2 p = uv * 2 - 1;
    float r = length(p);
    float2 n = p / max(.003, r);
    float age = uRadius;
    float blast = 1 - smoothstep(.03,.40,age);
    float2 offset = float2(uAngle, uAngle*.72);
    float coarse = tex2D(Noise, n*.72 + p*.46 + offset).r;
    float grit = tex2D(Noise, p*3.2 + n*1.74 + offset).r;
    float comb = tex2D(Noise, n*3.56 - p*.61 + offset).r;
    float grain = tex2D(Noise, p*7.52 + offset).r;
    float star = pow(abs(n.x),12) + pow(abs(n.y),18)*.56;
    float rays = smoothstep(.44,.79,comb*.66 + coarse*.34);
    float travel = 1 - (1-age)*(1-age)*(1-age);
    float front = (.18 + .57*travel) * (.85 + (coarse-.5)*.48 + (grit-.5)*.12);
    float d = r - front;
    float lip = exp(-abs(d)*86) + .63*exp(-abs(d+.042+.021*grit)*122);
    float chip = smoothstep(.46,.57,grit*.49 + grain*.21 + comb*.30);
    float spray = exp(-abs(d)*12) * (rays + chip*.46);
    float plume = saturate(1-r/(.13 + .44*rays + .39*star + .14*blast));
    float strokes = plume * (.19 + .81*chip) * (rays + star);
    float needle = exp(-abs(p.y)*67) * (1-smoothstep(.24,.96,abs(p.x)));
    float core = exp(-r*r*(44 + 109*age));
    float soot = exp(-abs(d+.06) * 10) * (.34 + .66*chip);
    float3 light = Highlight(uColor,.39);
    float3 c = uColor * (lip*(.12 + chip*.78) + spray*.76 + strokes*.7);
    c += light * (strokes*1.5 + core*1.7 + needle*(.41 + blast*.68)) * (.26 + .98*blast);
    c += lerp(uColor, float3(.18,.45,1),uLive * (1 - blast)) * chip * exp(-abs(d-.022)*97);
    float clear = smoothstep(17,73,length(p*uObserver.zw - uObserver.xy));
    return Finish(float4(c, soot*.84 + .46*core + spray*.21), tint, float2(r,0)) * lerp(.18,1,clear);
}

// A pointed, two-facet chip. The dark face keeps its edge against a bright beam.
float4 SplinterPixel(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float y = uv.y*2-1;
    float edge = min(uv.x*1.47, (1-uv.x)*3.1);
    float mask = saturate((edge - abs(y)) * 6);
    float face = smoothstep(-.26,.08,y-.26*uv.x);
    float shine = exp(-abs(y-edge+.15)*10) + smoothstep(.63,.94,uv.x);
    return float4(lerp(tint.rgb*.032, tint.rgb, face) + shine*.87, .89) * (mask*tint.a);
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
    float3 corona = lerp(uColor, float3(.04,.58,1), .86);
    float3 c = float3(.004,.006,.010)*membrane + uColor*(tail*.88 + 1.20*border) + corona*1.28*inner;
    c += lerp(uColor,1,.37)*sparks*(.36+.62*uLive);
    float alpha = saturate(.76*membrane + .42*border + .40*tail + .44*inner);
    return Finish(float4(c,alpha), tint, float2(r, 0));
}

// The resonance wave has a 13-pixel half-width and 58 pixels of padding.
float4 OrbitPixel(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float2 p = uv * 2 - 1;
    return Barrier(length(p),Angle(p),58/max(.01,1-uRadius),13) * tint * uOpacity;
}

// Invert the radial easing used in SpiralAt. All six or eight lanes are
// evaluated in one pass so each path remains continuous at low zoom.
float4 SpiralMapPixel(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float2 p = uv*2-1;
    // DrawSpiralMap includes 43 world pixels of empty padding around the path.
    float outer = uHalfSpan - 43;
    float radius = length(p)*uHalfSpan;
    float distance = saturate((outer-radius)/(outer-uRadius));
    float t = distance;
    [unroll]
    for(int i=0;i<3;i++)
    {
        float k = .34*t + .66*t*t*(3-2*t);
        float slope = .34 + 3.96*t*(1-t);
        t = saturate(t - (k-distance)/slope);
    }
    float a = Angle(p) - uAngle*(.44*t+1.41*t*t);
    float slope = (outer-uRadius)*(.34+3.96*t*(1-t));
    float winding = radius*(.44+2.82*t)/slope;
    float d = abs(cos(a*uGap*.5))*radius*2/uGap * rsqrt(1+winding*winding);
    float seed = tex2D(Noise,p*.8 + float2(-uTime*.08,uTime*.11)).r;
    float crest = .12 + .18*seed;
    float current = exp(-abs(t-uLive)*24) * smoothstep(.0,.03,uLive);
    float dark = exp(-d*.13)*.72;
    float trail = exp(-d*.48)*(.54+.41*seed) + exp(-d*.12)*(.19 + .24*seed);
    float spine = exp(-d*.31)*crest;
    float mask = smoothstep(uRadius-5,uRadius+2,radius) * (1-smoothstep(outer-3,outer+9,radius));
    float fade = lerp(.19,1,smoothstep(uLive-.20,uLive+.08,t));
    float3 c = uColor*trail + lerp(uColor,1,.6)*(spine + .76*current*dark);
    return float4(c, dark + trail*.22) * tint * uOpacity * mask * fade;
}

// Recover the painted blue and violet channels on the black body. Shift
// the few persistent warm accents to violet so red still signals a burst.
float4 SilhouettePixel(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float4 source = tex2D(art, uv);
    float value = dot(source.rgb, float3(.24,.51,.25));
    float warm = saturate(source.r - max(source.g, source.b));
    float3 cold = source.rgb + warm * float3(-.32, .045, .83);
    float3 graded = saturate(cold * (.67 + .58 * value) + float3(.03,.065,.12) * value);
    return float4(graded, source.a) * tint;
}

// The leading pressure ridge opens into uneven arcs. A wake peels
// away behind it instead of drawing a continuous, collidable-looking ring.
float4 ShockFrontPixel(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float2 p = uv * 2 - 1;
    float r = length(p);
    float2 ray = p / max(r, .001);
    float dist = r * uObserver.z - uRadius;
    float clearance = smoothstep(36, 108, length(p * uObserver.zw - uObserver.xy));
    float2 eddy = float2(ray.x * ray.x - ray.y * ray.y, 2 * ray.x * ray.y);
    float flow = tex2D(Noise, ray * .72 + eddy * .14 + uTime * .13).r;
    float sweep = .62 + .21 * cos(eddy.y * 8 + ray.x * 3) + .17 * sin(ray.y * 21 + uTime * 7);
    // Preserve the pressure impulse without tracing a wire ellipse.
    float eddies = tex2D(Noise,ray*4.56 + eddy*.44 + dist*.009 - uTime*.28).r;
    float crest = dist + (flow-.5)*(28+uTime*42) + (eddies-.5)*28;
    float edge = exp(-abs(crest)*.12);
    float mist = exp(-abs(crest + 4)*.044);
    float wake = exp(-abs(crest + 16 + 75*uTime + eddies*37)*.053);
    float cracks = smoothstep(.18,.86,eddies*.68 + flow*.35 + sweep*.17);
    float glint = edge * (.26+.65*flow)*cracks + wake*.61*cracks;
    float shade = exp(-abs(crest + 12) * .046);
    // A compressed dark lip splits into short radial streamers at release.
    // Anchor the fans to the ray, so the same jets unfold across frames.
    float jets = tex2D(Noise, ray * 3.65 + eddy * .57).r;
    float lift = smoothstep(.42, .81, jets) * (.34 + .66 * cracks);
    float fan = exp(-abs(crest + 42) * .015) * smoothstep(0, 60, -crest);
    float steam = lift * fan * (1 - smoothstep(.37, .96, uTime));
    float lip = exp(-abs(crest + 19) * .028);
    float snap = uLive * (1 - smoothstep(.07, .32, uTime));
    float3 wakeColor = lerp(float3(.13,.34,1), float3(.54,.08,1), flow);
    float3 col = Highlight(uColor,.16) * glint * (1.12 + .63 * snap)
               + uColor * (.75 * mist + .30 * snap * lip)
               + wakeColor * steam * (.90 + uLive);
    float alpha = saturate(shade * .96 + edge + lip * (.56 + uLive) + fan * .46);
    return float4(col, alpha) * (uOpacity * (.25 + .75 * sweep) * clearance * (1-smoothstep(55,86,dist))) * tint;
}

// One strip in world pixels. Positive X always runs from the pilot to the
// selected device, including when the far end is outside the viewport.
float4 DeviceGuidePixel(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float lengthPx = 2 * uHalfSpan;
    float x = uv.x * lengthPx;
    float y = abs(uv.y - .5) * 72;
    float ends = smoothstep(30, 61, x) * smoothstep(20, 57, lengthPx - x);
    float lane = 1 - smoothstep(12, 31, y);
    float flow = x - uTime * 84;
    float crest = .5 + .5 * cos(flow * .03141593 - uTime * 2.4);
    float rail = exp(-abs(y - 19) * .78);
    float3 col = float3(.012,.12,.29) * lane + uColor * (.21 + .22 * crest) * rail;
    float alpha = lane * .58;

    // Rounded chevrons outlined in navy stay legible over the moon and
    // bright attacks. Keep enough contrast between successive peaks.
    float cell = (frac(flow / 40 + .5) - .5) * 40;
    float2 rel = float2(cell - 6, y);
    float2 wing = float2(-12, 12);
    float dist = length(rel - wing * saturate(dot(rel, wing) / dot(wing, wing)));
    float edge = 1 - smoothstep(4.3, 6.4, dist);
    float arrow = 1 - smoothstep(2.4, 3.8, dist);
    col += uColor * exp(-dist * .18) * (.18 + .34 * crest);
    col = lerp(col, float3(.006,.052,.15), edge * .92);
    col = lerp(col, lerp(uColor, float3(.93,1,1), crest * crest) * (.78 + .28 * crest), arrow);
    return float4(col, max(alpha, edge * .94)) * (ends * uOpacity) * tint;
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
    pass Silhouette { PixelShader = compile ps_3_0 SilhouettePixel(); }
    pass Cut { PixelShader = compile ps_3_0 CutPixel(); }
    pass Rupture { PixelShader = compile ps_3_0 RupturePixel(); }
    pass Splinter { PixelShader = compile ps_3_0 SplinterPixel(); }
    pass Infall { PixelShader = compile ps_3_0 InfallPixel(); }
    pass ShockFront { PixelShader = compile ps_3_0 ShockFrontPixel(); }
    pass DeviceGuide { PixelShader = compile ps_3_0 DeviceGuidePixel(); }
}
