// Crazelyseon: lensed sky, depth-tested machinery and scattered light.
// Compile this legacy effect with the same fx_2_0 profile as EchoMatter.
float4 View;       // vanishing point, aspect, camera distance
float4 Clock;      // seconds, rotation, angular velocity, forward travel
float4 Drive;      // stage, anticipation, recoil, burst
float4 Transit;    // passage, finale, implosion, rupture
float2 Pixel;
float Horizon;
float2 Observer;
float4 CutPlane;
float2 Cut;
float4 Prism;       // aperture, turn, mirror pairs, handedness
float4 Lunar;       // disc formation, lunar frame height, initial radius, mirror mix
float2 BreakPoint;
sampler Source : register(s0);
sampler MoonSurface : register(s1);

struct Screen
{
    float4 Position : POSITION0;
    float2 UV : TEXCOORD0;
};
Screen Plane(float4 p : POSITION0, float2 uv : TEXCOORD0)
{
    Screen o;
    o.Position = p;
    o.UV = uv;
    return o;
}

float2 Rotate(float2 p, float a)
{
    float s, c;
    sincos(a,s,c);
    return float2(c*p.x - s*p.y, s*p.x + c*p.y);
}

float3 Hash(float2 cell)
{
    float3 p = frac(cell.xyx * float3(.1031,.1030,.0973));
    p += dot(p,p.yzx+33.33);
    return frac((p.xxy+p.yzz)*p.zyx);
}

float Turbulence(float2 p) { return tex2D(Source,p).r; }

float Stars(float2 p, float frequency, float size)
{
    float2 field = p * frequency;
    float3 seed = Hash(floor(field));
    float2 xy = frac(field) - .16 - seed.xy*.68;
    float power = pow(seed.z,10) * (.76+.24*sin(seed.y*120+Clock.x*1.8));
    float d = dot(xy,xy) / (size*size);
    return power * (exp(-d*1.9) + .08*exp(-d*.16));
}

// Fine trails in cylindrical coordinates. Angular cell counts are integers
// so the two ends of the azimuth meet even when the velocity changes.
float Flight(float2 p, float radius)
{
    float angle = atan2(p.y, p.x+1.e-6) * .15915494;
    float2 grid = float2(angle*428, log2(.1+radius)*2.3 - Clock.w*2.8);
    float3 seed = Hash(float2(floor(grid.x),31.0));
    float2 q = float2(frac(grid.x),frac((grid.y+seed.y*7)*.15)) - .5;
    q.x += (seed.x-.5)*.69;
    float etch = saturate(1-abs(q.x)*10) * saturate(1-abs(q.y)*12);
    return etch*etch * pow(seed.z,5) * smoothstep(.18,.72,radius);
}

float4 Firmament(Screen i) : COLOR0
{
    float t = Clock.x;
    float passage = Transit.x, collapse = Transit.z, release = Transit.w;
    float flash = Drive.w;
    float2 screen = (i.UV*2 - 1) * float2(View.z,-1);
    float2 p = screen-View.xy;
    float r = max(.001,length(p));
    float2 n = p/r;
    float hole = Horizon;
    float rr = r / max(.006,hole);
    float rim = abs(rr-1);
    float angle = -.105 + .090*sin(Clock.y*.72) + .025*passage;
    float2 disk = Rotate(p,angle);
    float2 axis = disk/r;
    float2 uv = Rotate(p + n*hole*(.31/max(rr,.33)), .032*t + .46/(rr+.22));
    float lens = exp(-rim*2.2);
    uv += n*lens*.068;
    float2 gas = uv*.285 + float2(.016*t,-.013*t);
    float haze = Turbulence(gas*.69);
    gas += float2(haze,.85-haze)*.27;
    float clouds = Turbulence(gas) * .46 + Turbulence(gas.yx*2.6)*.30
                 + Turbulence(gas*6.7)*.16 + Turbulence(gas*18)*.08;
    float filaments = pow(saturate(1-abs(clouds-.55)*4.2),3);
    float veil = smoothstep(.30,.82,clouds);
    float3 blue = float3(.079,.32,1);
    float3 violet = float3(.55,.096,.97);
    float3 cold = lerp(blue,violet,saturate(.46-axis.x*.42+.29*axis.y));
    float3 band = lerp(cold,float3(1,.053,.017),flash*.94);
    float3 sky = float3(.003,.006,.022) + lerp(blue,violet,haze)*(.037 + .41*veil*veil + .061*filaments);
    float2 stars = Rotate(uv,-.044*t);
    float dust = Stars(stars,54,.088)*.63 + Stars(stars*.81+19,20,.055)*.92;
    sky += dust * lerp(float3(.60,.72,1),float3(.88,.65,1),haze);
    sky += band * Flight(p,r) * (.04 + .65*passage + .77*collapse + Drive.z*.65);

    // The stars, distant corona and their reflections can be sheared by a
    // slash. The actual lunar surface and gas are composited separately.
    float3 whiteHot = lerp(float3(.49,.80,1),float3(1,.41,.32),flash);
    float2 flare = Rotate(n,Clock.y*.35);
    float corona = Turbulence(flare*.58+rr*.072) + .42*Turbulence(flare*2.7+t*.04);
    float fire = exp(-rim*(6+corona*6))*corona + .16*lens;
    sky += band * fire * (.46+Drive.y*.47+Drive.z*.25);
    float2 spun = Rotate(n,-.33*t+.56*log2(.03+rim));
    float filament = Turbulence(spun*.62 + rr*.07) * .67 + Turbulence(spun*2.71-rr*.46) * .33;
    float fingers = pow(saturate(filament*1.32),3) * exp(-rim*3.7);
    float2 jet = Rotate(disk,.052*sin(Clock.y));
    float ghosts = exp(-abs(jet.y)*86) * exp(-abs(jet.x)*2.15);
    sky += (fingers*.76 + ghosts*.46) * band;
    sky *= smoothstep(.976,1.008,rr);
    sky += band * (.16*exp(-abs(rr-1.09-.031*corona)*91) + .085*exp(-abs(rr-.90)*112));
    sky += (.29*band + .57*whiteHot)*exp(-rim*96);
    sky += band * exp(-rim*23)*.38;

    // The pocket contracts to a point, then the outer sky peels away.
    float impact = length(screen-BreakPoint);
    float shock = abs(impact-3.75*sqrt(release));
    float broken = smoothstep(.0,.08,release);
    sky *= 1-.74*collapse;
    sky += broken * (band*.76*exp(-shock*5.2) + whiteHot*.83*exp(-shock*38));
    sky += whiteHot * exp(-impact*3.8) * broken * (1-smoothstep(.05,.58,release));
    sky *= (1-.22*smoothstep(1,2.04,length(screen))) * (.94+.06*Transit.y);
    sky *= .46+.54*smoothstep(.05,.35,length(screen-Observer));
    return float4(sky,1);
}

// A continuous image of the rotating gas. Faster shearing at the inner
// radius turns the broad bands at the tips into fine incandescent threads.
float Gas(float x, float h, float t)
{
    float2 p = float2(x*.16 + t/(1+.31*abs(x)), h*.31);
    float a = Turbulence(p*.67);
    float b = Turbulence(p*float2(1.19,2.8) + a*.42);
    float c = Turbulence(p*float2(1.83,9.4) + b*.32);
    float threads = saturate(1-abs(b*.9 + c*.54 + a*.46 - .95)*5.6);
    return (.16 + .68*b + .44*c + .84*threads*threads) * (.44 + a*.86);
}

// Bowl, inner shadow and raised lip under the same grazing key light.
float Craters(float2 p)
{
    float3 cell = Hash(floor(p));
    float2 q = (frac(p)-.25-.5*cell.xy)/(.07+.135*cell.z);
    float d = length(q);
    float lit = dot(q,float2(-.78,.63));
    float bowl = (1-smoothstep(.65,1,d))*(-.42-.54*lit);
    float edge = exp(-abs(d-1)*12)*(.30+.56*lit);
    return (bowl+edge)*smoothstep(.17,.71,cell.z);
}

// Render once after the depth-tested rings and optional mirrored sky. RGB
// contains emitted light, alpha the fraction of background occluded by rock
// and by the black lens. The lunar disc remains single in every mirror.
float4 Midnight(Screen i) : COLOR0
{
    float2 screen = (i.UV*2-1)*float2(View.z,-1);
    float2 p = screen - View.xy;
    float size = max(.012,Horizon);
    float2 q = p/size;
    float r = max(.0001,length(q));
    float open = Lunar.x*(1-Transit.z);
    float flare = Drive.w;
    float collapse = Transit.z;
    float spin = -.105 + .090*sin(Clock.y*.72) + .025*Transit.x;
    float2 plane = Rotate(q,spin);
    float x = plane.x, y = plane.y;
    float t = Clock.x*.24 + Clock.w*.21;
    float3 violet = float3(.47,.077,1);
    float3 blue = float3(.026,.39,1);
    float3 tint = lerp(blue,violet,saturate(.46 - x*.18 + .23*y));
    float3 hot = lerp(tint,float3(1,.075,.05),flare*.95);
    float3 plasma = lerp(float3(.47,.86,1),float3(1,.55,.33),flare);
    float radial = abs(r-1);
    float2 ray = q/r;
    float vapor = Turbulence(Rotate(ray,-Clock.y)*.59 + r*.15);
    float opacity = smoothstep(.15,.97,open);
    float lens = (1-smoothstep(.973,1.03,r))*opacity;
    float3 col = float3(.003,.004,.020)*lens;

    // A waxing blue limb and fine relief under grazing light. Read the
    // world's full lunar frame without changing its phase or the calendar.
    float inner = lerp(Lunar.z/size, .764 + .038*Drive.y, open);
    float2 local = q/max(inner,.15);
    float d = length(local);
    float z = sqrt(saturate(1-dot(local,local)));
    float2 uv = local*float2(.5,-.5)+.5;
    float4 rock = tex2D(MoonSurface,clamp(uv,.008,.992)*float2(1,Lunar.y));
    float2 stone = local*.56+float2(.36,-.39) + z*.055;
    float grit = Turbulence(stone*.67)*.51+Turbulence(stone*2.34)*.31+Turbulence(stone*7.4)*.18;
    float2 terrain = local/(.74+.26*z);
    float relief = Craters(terrain*3.53+4.8)*.36 + Craters(terrain*10.6+3.2)*.18;
    float lunar = saturate(dot(rock.rgb,float3(.26,.60,.14)) + (grit-.52)*.74 + relief);
    float light = saturate(.27 + .85*dot(float3(local,z),float3(-.78,.56,.17)));
    float grazing = pow(saturate(1-z),2.2);
    float3 silver = lerp(float3(.105,.14,.36),float3(.63,.76,.98),light);
    float3 face = silver * (.105+.78*lunar*lunar) * (.51+.49*light);
    face += hot*(.015+.071*grit+.38*grazing) + plasma*grazing*.57;
    float fill = (1-smoothstep(.981,1.015,d))*lerp(rock.a,1,open);
    col = lerp(col,lerp(rock.rgb*float3(.8,.88,1),face,open),fill);
    col += (plasma*.6 + hot*.54)*exp(-abs(d-1)*53)*(.42+.58*open);
    col += tint*exp(-abs(d-1)*3.2)*.18;

    // Refracted back of the disc arches behind the pole. The near side
    // crosses the lower hemisphere and masks the moon at the bright edge.
    float lobe = exp(-x*x*.52);
    float lift = 1.24*lobe;
    float front = y + .30*lobe;
    float rear = y - lift;
    float foot = y + lift*.90;
    float width = .064+.036*abs(x);
    float ripple = Turbulence(float2(x*.36+t*.54,y*.58))-.5;
    float streak = (front + ripple*width*.80)/width;
    float upstream = (rear + ripple*width*.43)/width;
    float near = exp(-abs(streak)*.89) * Gas(x,streak,t);
    float far = exp(-abs(upstream)*.91) * Gas(x,upstream,-.78*t);
    float under = exp(-abs(foot/width)*1.55)*(.27+.66*vapor);
    float sweep = exp(-abs(x)*.34) * (1-smoothstep(2,6.7,abs(x)));
    float emerge = smoothstep(.02,.52,open) * (1-smoothstep(.1+open*5,1.4+open*6,r));
    float power = emerge * (1-.72*collapse) * (1-.38*Lunar.w);
    float gas = (near + (far*.95 + under*.49)*smoothstep(.86,1.02,r)) * sweep;
    float core = exp(-abs(front)*116)*sweep;
    float halo = exp(-radial*6.6)*(.21+.58*vapor);
    float rim = exp(-radial*78) + .27*exp(-abs(r-1.068-.024*vapor)*129);
    float halo2 = exp(-abs(front)*5.4)*sweep;
    float arm = exp(-abs(y)*75)*smoothstep(1.13,2.2,abs(x))*sweep;
    col += power * (hot*(gas*1.1+halo+halo2*.29+rim*.41) +
        plasma*(gas*gas*.78 + core*.82 + rim*.71 + arm*.53));
    float obscured = max(max(lens,fill),power*saturate(gas*.82+halo*.56));
    float readable = .53+.47*smoothstep(.10,.44,length(screen-Observer));
    return float4(col*readable,obscured);
}

struct Metal
{
    float4 Position : POSITION0;
    float3 Point : TEXCOORD0;
    float3 Normal : TEXCOORD1;
    float2 UV : TEXCOORD2;
    float4 Finish : COLOR0;
};
Metal Project(float4 p : POSITION0, float3 normal : NORMAL0, float4 color : COLOR0, float2 uv : TEXCOORD0)
{
    Metal o;
    float dist = View.w - p.z;
    float2 projected = p.xy * View.w + View.xy * dist;
    o.Position = float4(projected.x/View.z,projected.y,dist*1.003-.064,dist);
    o.Point = p.xyz;
    o.Normal = normal;
    o.UV = uv;
    o.Finish = color;
    return o;
}

float4 Obsidian(Metal i) : COLOR0
{
    float3 eye = normalize(float3(0,0,View.w) - i.Point);
    float3 normal = normalize(i.Normal);
    normal *= (dot(normal,eye)<0 ? -1 : 1);
    float3 light = normalize(float3(-.58,.66,.56)-i.Point*.34);
    float3 reflected = reflect(-eye,normal);
    float face = saturate(dot(normal,light));
    float edge = pow(1-saturate(dot(normal,eye)),3);
    float spec = pow(saturate(dot(reflected,light)),23);
    float shine = pow(saturate(1-abs(reflected.y+.32*reflected.x-.25)),10);
    float seed = Turbulence(i.Point.xy*.61 + i.Point.z*.29);
    float sweep = .5+.5*cos(5*i.Point.x + 3*i.Point.y + 2*i.Point.z + Clock.y*4);
    float dist = View.w-i.Point.z;
    float fog = smoothstep(0,5,dist-2.55);
    float4 finish = i.Finish; // reflectance, emission, hue and etching
    float3 cold = lerp(float3(.085,.36,1),float3(.61,.102,.94),finish.b);
    float3 color = lerp(cold,float3(1,.046,.015),Drive.w);
    float3 spirit = lerp(float3(.50,.81,1),float3(1,.35,.28),Drive.w);
    // Continuous grooves run along the metal. No repeated cuts in the
    // tangent direction, even on the inner circumference seen in a mirror.
    float border = min(i.UV.y,1-i.UV.y);
    float bevel = 1-smoothstep(.0,.105,border);
    float groove = exp(-abs(border-.19)*43);
    float trace = (bevel*.62 + groove*.57)*finish.a;
    float polished = (.061+.15*face + .28*shine + .21*edge) * (.43+.80*seed);
    float3 surface = float3(.005,.007,.021) + (cold*polished + spirit*(spec*.82 + shine*.17))*finish.r;
    float lit = (finish.g+trace) * (.65+.30*sweep + .20*Drive.y + .48*Drive.z);
    surface += color * lit + spirit * lit*lit*.55;
    surface += color * .084 * pow(1-saturate(length(i.Point.xy)*.78),2);
    surface *= .87 - .51*fog + .16*Transit.x;
    float2 pixel = i.Point.xy*View.w/max(.064,dist) + View.xy;
    surface *= .22+.78*smoothstep(.08,.39,length(pixel-Observer));
    surface *= .56 + .44*smoothstep(.35,1.2,dist);
    return float4(surface,1);
}

float3 LightAt(float2 uv, float2 offset)
{
    float3 rgb = tex2D(Source,uv+Pixel*offset).rgb;
    return max(0,rgb-.095);
}

float4 Scatter(Screen i) : COLOR0
{
    float2 p = i.UV;
    float3 a = LightAt(p,float2(0,0)) * 2;
    a += LightAt(p,float2(-2,-2)) + LightAt(p,float2(2,-2)) + LightAt(p,float2(-2,2)) + LightAt(p,float2(2,2));
    a += .75*(LightAt(p,float2(-5,0)) + LightAt(p,float2(5,0)) + LightAt(p,float2(0,-5)) + LightAt(p,float2(0,5)));
    a += .60*(LightAt(p,float2(-7,-7)) + LightAt(p,float2(7,-7)) + LightAt(p,float2(-7,7)) + LightAt(p,float2(7,7)));
    return float4(a*.082,0);
}

// Offset two (or four) receding slabs along the actual blade. The seam
// reveals the unlit void; only this sky is sampled, never the game image.
float4 Sever(Screen i) : COLOR0
{
    float2 screen = (i.UV*2-1)*float2(View.z,-1);
    float2 p = screen-CutPlane.xy;
    float2 u = CutPlane.zw;
    float2 v = float2(-u.x,u.y);
    float2 normal = float2(-u.y,u.x);
    float2 mirror = float2(-v.y,v.x);
    float2 s = float2(dot(p,normal),dot(p,mirror));
    float2 side = sign(s)*float2(1,Cut.y);
    float force = Cut.x*(1-.25*Cut.y);
    float2 shift = (u*side.x + v*side.y)*.23 + (normal*side.x + mirror*side.y)*.054;
    float inner = min(abs(s.x),lerp(10,abs(s.y),Cut.y));
    float2 q = p-shift*force;
    q *= 1. - force*(.09 + .09*inner);
    q = Rotate(q, .057*force*(side.x-side.y));
    float2 sampleUV = (q+CutPlane.xy)/float2(View.z,-1)*.5+.5;
    float2 offset = (normal*side.x+mirror*side.y)*.003*force;
    float3 back = tex2D(Source,sampleUV).rgb;
    float3 edge = tex2D(Source,sampleUV+offset).rgb;
    float3 col = lerp(back,edge,float3(.04,.26,.72));
    float d = inner-force*.05;
    float3 hot = lerp(float3(.23,.33,1),float3(1,.092,.014),Drive.w);
    float rim = exp(-abs(d)*154);
    float glow = exp(-abs(d)*28);
    float fade = 1-smoothstep(.8,2.15,length(p));
    col *= lerp(1,.08+.92*smoothstep(0,.017,d),Cut.x*fade);
    col += (hot*(rim*.62+glow*.27) + rim*rim*.24)*Cut.x*fade;
    return float4(col,1);
}

float2 ReflectUV(float2 p)
{
    // Mirrored addressing avoids long clamped lines at extreme aspect ratios.
    float2 uv = (p+View.xy)/float2(View.z,-1)*.5+.5;
    return 1-abs(frac(uv*.5)*2-1);
}

float4 Kaleidoscope(Screen i) : COLOR0
{
    float2 p = (i.UV*2-1)*float2(View.z,-1);
    float t = Prism.y;
    float r = max(.0001,length(p));
    float motor = (t-.5)*Prism.w;
    // Fold azimuth into alternating reflected wedges, exactly one period
    // per mirror pair. The image in the mirrors is this frame's 3D scene.
    float arc = 6.28318531/Prism.z;
    float theta = atan2(p.y,p.x+1.e-7) - motor*1.33;
    float angle = abs(frac(theta/arc+.5)-.5)*arc;
    float2 wedge = r*float2(cos(angle),sin(angle));
    // Two nonparallel end mirrors close the sides of the triangular cell.
    // Moving the crystal relative to them opens a second crown at the rim.
    float2 m = float2(.8660254,.5);
    float plane = dot(wedge,m) - (.78 + .19*t);
    wedge -= 2*max(0,plane)*m;
    float2 other = float2(.5,-.8660254);
    wedge -= 2*min(0,dot(wedge,other)+.11)*other;
    float2 ray = Rotate(wedge*float2(1.30,1.68) + float2(.28+.13*t,-.18),
                        motor*.81+.16+Prism.z*.08);
    float2 uv = ReflectUV(ray);
    float2 refract = Rotate(wedge,.23) * float2(.0021,-.0027);
    float3 face = tex2D(Source,uv).rgb;
    face.r = tex2D(Source,uv+refract).r;
    face.b = tex2D(Source,uv-refract).b;
    float2 secondary = Rotate(float2(1.21,-.17)-wedge*float2(1.12,1.62), -motor*.92-.55);
    float3 rear = tex2D(Source,ReflectUV(secondary)).rgb;
    float3 pattern = face*1.14 + rear*.71;
    float seam = min(angle,arc*.5-angle)*r;
    float3 edge = lerp(float3(.25,.50,1),float3(.72,.28,1),saturate(angle*2/arc));
    edge = lerp(edge,float3(1,.15,.056),Drive.w);
    float crystal = exp(-seam*237)*.105 + exp(-abs(plane)*164)*.17;
    float light = .058*exp(-seam*28);
    pattern += edge*(crystal+light)*(.39+dot(pattern,float3(.36,.89,.54)));
    pattern *= (.35+.65*smoothstep(.04,.44,length(p-Observer))) * (1-.22*smoothstep(1,2.1,r));
    float radius = Prism.x*max(2.37,length(float2(View.z,1)));
    float opening = Prism.x * (1-smoothstep(radius,radius+.68,r));
    return float4(lerp(tex2D(Source,i.UV).rgb,pattern,opening),1);
}

technique EventHorizon
{
    pass Sky
    {
        VertexShader = compile vs_3_0 Plane();
        PixelShader = compile ps_3_0 Firmament();
    }
    pass Machine
    {
        VertexShader = compile vs_3_0 Project();
        PixelShader = compile ps_3_0 Obsidian();
    }
    pass Radiance
    {
        VertexShader = compile vs_3_0 Plane();
        PixelShader = compile ps_3_0 Scatter();
    }
    pass SplitSky
    {
        VertexShader = compile vs_3_0 Plane();
        PixelShader = compile ps_3_0 Sever();
    }
    pass Mirrors
    {
        VertexShader = compile vs_3_0 Plane();
        PixelShader = compile ps_3_0 Kaleidoscope();
    }
    pass Moon
    {
        VertexShader = compile vs_3_0 Plane();
        PixelShader = compile ps_3_0 Midnight();
    }
}
