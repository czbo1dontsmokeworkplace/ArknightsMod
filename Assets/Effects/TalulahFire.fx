float4x4 WorldToClip;
float Time;
struct Surface
{
    float4 Position : POSITION0;
    float4 Tint : COLOR0;
    float2 UV : TEXCOORD0;
    float2 Data : TEXCOORD1;
};

Surface Transform(Surface input)
{
    input.Position = mul(float4(input.Position.xy, 0, 1), WorldToClip);
    return input;
}

float Hash(float2 p)
{
    p = frac(p * float2(.3183099, .3678794) + float2(.19, .71));
    p *= 19.0;
    return frac(p.x * p.y * (p.x + p.y));
}

float Noise(float2 p)
{
    float2 i = floor(p);
    float2 u = frac(p);
    u = u * u * (3 - 2 * u);
    return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), u.x),
        lerp(Hash(i + float2(0, 1)), Hash(i + 1), u.x), u.y);
}

float3 Flame(float heat)
{
    float3 ash = float3(.15, .018, .027);
    float3 ember = float3(.94, .125, .022);
    float3 gold = float3(1, .58, .15);
    float3 white = float3(1, .94, .73);
    float3 baseColor = lerp(ash, ember, saturate(heat * 2.15));
    baseColor = lerp(baseColor, gold, smoothstep(.46, .78, heat));
    return lerp(baseColor, white, smoothstep(.77, 1, heat));
}

float4 Composite(float heat, float alpha, float light, float opacity)
{
    float3 color = Flame(heat);
    return float4(color * alpha + float3(1, .44, .105) * light, alpha) * opacity;
}

float4 CutPS(Surface s) : COLOR0
{
    float u = s.UV.x;
    float v = s.UV.y;
    float time = Time * 3 + s.Data.x;
    float tail = (1 - u) * smoothstep(0, .07, u);
    float n = Noise(float2(u * 8 - time, v * 4.5 + .82));
    float threads = Noise(float2(u * 14 - time * 1.65, v * 9 + n * 1.7));
    float rail = exp2(-abs(v - .095 - n * .09) * 22);
    float inner = saturate(1 - v) * smoothstep(.08 + v * .28, .68, n + threads * .28);
    float fade = smoothstep(0, .06, v) * (1 - smoothstep(.90, 1, v));
    float alpha = saturate((rail * 1.1 + inner * .72) * tail * fade);
    return Composite(.30 + rail * .62 + threads * .17, alpha,
        rail * fade * tail * (.22 + s.Data.y * .20), s.Tint.a);
}

float4 BurstPS(Surface s) : COLOR0
{
    float2 q = s.UV * 2 - 1;
    float age = s.Data.x;
    float kind = floor(s.Data.y);
    float seed = frac(s.Data.y) * 12;
    float n = Noise(q * 5 + float2(seed, Time * -2.5));
    float detail = Noise(q * 10 + float2(seed + n, Time * -3.7));
    float r = length(q);
    float wave = lerp(.18, .89, sqrt(age));
    float ring = exp2(-abs(r - wave + (n - .5) * .22) * (18 + age * 16));
    float ray = pow(saturate(.5 + .5 * sin(atan2(q.y, q.x) * 9 + seed * 3 + detail * 2.5)), 6);
    float flash = 1 - smoothstep(.03, .34, age);
    float center = exp2(-r * (4 + age * 11)) * flash;
    float cloud = smoothstep(.22 + r * .53, .79, n * .66 + detail * .35) * (1 - smoothstep(.63, 1, r));
    float beam = exp2(-abs(q.x + sin(q.y * 6 + seed) * .035) * 17)
        * smoothstep(-1, -.6, q.y) * (1 - smoothstep(.1, .9, q.y)) * flash;
    float column = step(1.5, kind) * (1 - step(2.5, kind));
    float shelter = step(2.5, kind) * (1 - step(3.5, kind));
    float shape = cloud * (.56 + column * .2) + ring * (.57 - column * .28) + ray * ring * .29;
    float alpha = saturate(shape * (1 - shelter * .68) + center * .88 + beam * column);
    float heat = saturate(ring * .59 + center + flash * .25 + beam * column * .92 + detail * .12);
    return Composite(heat, alpha, center * .44 + beam * column * .38 + ring * flash * .12, s.Tint.a);
}

float4 AuraPS(Surface s) : COLOR0
{
    float2 q = s.UV * 2 - 1;
    float r = length(q);
    float drift = s.Data.x * 4;
    float n = Noise(float2(q.x * 5 - drift, q.y * 4 + drift * .22));
    float arc = exp2(-abs(r - .69 + (n - .5) * .17) * 13);
    float tongues = smoothstep(.28, .81, n) * (1 - smoothstep(.62, .96, r));
    float bed = (1 - smoothstep(.06, .93, r)) * .36;
    float alpha = saturate(bed + arc * (.18 + tongues * .64) + tongues * .28);
    float heat = .20 + arc * .47 + tongues * .27 + s.Data.y * .11;
    return Composite(heat, alpha, arc * tongues * .14, s.Tint.a);
}

float3 CinderFire(float heat, float variety)
{
    float3 ember = lerp(float3(.30,.053,.024), float3(.93,.30,.09), smoothstep(.04,.57,heat));
    float3 gold = lerp(float3(1,.68,.35), float3(1,.53,.23), variety);
    ember = lerp(ember, gold, smoothstep(.37,.83,heat));
    return lerp(ember, float3(1,.96,.80), smoothstep(.80,1,heat));
}

float4 CinderWakePS(Surface s) : COLOR0
{
    float u = s.UV.x;
    float y = s.UV.y * 2 - 1;
    float flow = Time * 7 + s.Data.x;
    float n = Noise(float2(u * 9 - flow, y * 2.7 + s.Data.x));
    float wisps = Noise(float2(u * 19 - flow * 1.65, y * 6 + n));
    float taper = pow(saturate(1 - u), .82) * (1 - smoothstep(.67, 1, u));
    float width = max(.06, (.88 - u * .74) * lerp(.67, 1.12, n));
    float drift = (n - .5) * (.24 + u * .44);
    float axis = abs(y - drift);
    float envelope = 1 - smoothstep(width * .42, width, axis);
    float tongue = smoothstep(.18, .81, n * .72 + wisps * .44);
    float core = (1 - smoothstep(.03, width * .58, axis)) * tongue;
    float alpha = (envelope * (.29 + tongue * .53) + core * .22) * taper;
    float3 flame = CinderFire(.32 + core * .53 + tongue * .20, s.Data.y);
    return float4(flame * alpha, alpha) * s.Tint.a * smoothstep(.02, .22, u);
}

float4 CinderBodyPS(Surface s) : COLOR0
{
    float2 p = s.UV * 2 - 1;
    float seed = s.Data.x;
    float flow = Time * 4.9 + seed;
    float n = Noise(p * float2(4.8, 4.2) + float2(flow, seed));
    float small = Noise(p * float2(11, 8) + float2(flow * 1.55, n));
    float2 q = p - float2(.07, 0);
    float r = length(float2(q.x, q.y * 1.13)) + (n - .5) * .11;
    float front = smoothstep(-.54, .45, q.x);
    float shell = (1 - smoothstep(.74, .99, r)) * (1 - smoothstep(.63, .84, abs(q.y)));
    float rim = exp2(-abs(r - .71) * 28) * lerp(.32, .99, front);
    float roll = exp2(-abs(q.y + .23 * sin(q.x * 3.8 - flow * .60) - (n - .5) * .31) * 8.5);
    float fire = smoothstep(.21, .78, n * .66 + small * .53);
    float heat = saturate(.36 + rim * .49 + fire * .36 + roll * .26 + front * .08);
    float alpha = shell * saturate(.28 + fire * .46 + rim * .82 + roll * .28);
    float3 color = CinderFire(heat, s.Data.y);
    return float4(color * alpha + float3(.16,.071,.018) * rim * shell, alpha) * s.Tint.a;
}

float4 EruptionPS(Surface s) : COLOR0
{
    float x = s.UV.x * 2 - 1;
    float h = s.UV.y;
    float age = s.Data.x;
    float time = Time * 6.7;
    float n = Noise(float2(x * 7.6 + s.Data.y, h * 9 - time));
    float detail = Noise(float2(x * 19 + n, h * 13 - time * 1.56));
    float front = smoothstep(.03,.49,age);
    float upper = 1 - smoothstep(.52,.96,h + (n - .5) * .26);
    float width = (1 - h) * (.57 + .29 * n) + .05;
    float center = abs(x - (n - .5) * .24 * h);
    float body = 1 - smoothstep(width * .23,width,center);
    float tongues = smoothstep(.29 + h * .37,.83,n * .61 + detail * .56);
    float spear = exp2(-center * (10 + 8 * h)) * (1 - smoothstep(.13,.60,age));
    float flare = exp2(-length(float2(x * (1.25 + 2 * age), (h - .05) * 5.4)) * 6.7);
    float baseRim = exp2(-abs(length(float2(x,h * 7.5)) - lerp(.18,.80,front)) * 19) * (1 - h);
    float ash = body * (1 - tongues) * front * .63;
    float plume = (body * tongues * .86 + spear * .76) * upper;
    float heat = saturate(.36 + tongues * .42 + spear * .50 + flare * .77 - age * .24);
    float4 result = Composite(heat, saturate(ash + plume + flare * .90 + baseRim * .48),
        spear * upper * .42 + flare * .7 + baseRim * (.22 - front * .11), s.Tint.a);
    return result * (1 - smoothstep(.83,1,abs(x))) * smoothstep(0,.045,h);
}

float4 CinderBlastPS(Surface s) : COLOR0
{
    float2 p = s.UV * 2 - 1;
    float r = length(p);
    float age = s.Data.x;
    float seed = s.Data.y;
    float n = Noise(p * 6 + float2(seed, age * -2));
    float detail = Noise(p * 11 + float2(seed * .37, n));
    float front = lerp(.28, .91, 1 - (1 - age) * (1 - age));
    float ring = exp2(-abs(r - front + (n - .5) * .18) * (23 + age * 13));
    float flash = (1 - smoothstep(.05, .29, age)) * (1 - smoothstep(.08, .62, r));
    float lobes = smoothstep(.24, .85, n * .61 + detail * .57);
    float fire = lobes * (1 - smoothstep(front * .58, front + .14, r)) * (1 - smoothstep(.15, .70, age));
    float sparks = pow(saturate(.5 + .5 * sin(atan2(p.y, p.x) * 6 + seed)), 12) * ring;
    float heat = saturate(.36 + flash * .65 + ring * .42 + sparks * .28 + lobes * .17 - age * .30);
    float alpha = saturate(flash * .94 + fire * .74 + ring * (.59 + sparks * .31));
    float fade = (1 - smoothstep(.30, 1, age)) * (1 - smoothstep(.87, 1, r));
    float3 color = CinderFire(heat, .12);
    return float4(color * alpha + float3(.33,.19,.067) * (flash + sparks * .40), alpha) * fade * s.Tint.a;
}

technique Cut { pass P { VertexShader = compile vs_3_0 Transform(); PixelShader = compile ps_3_0 CutPS(); } }
technique Burst { pass P { VertexShader = compile vs_3_0 Transform(); PixelShader = compile ps_3_0 BurstPS(); } }
technique Aura { pass P { VertexShader = compile vs_3_0 Transform(); PixelShader = compile ps_3_0 AuraPS(); } }
technique MeteorWake { pass P { VertexShader = compile vs_3_0 Transform(); PixelShader = compile ps_3_0 CinderWakePS(); } }
technique MeteorBody { pass P { VertexShader = compile vs_3_0 Transform(); PixelShader = compile ps_3_0 CinderBodyPS(); } }
technique Eruption { pass P { VertexShader = compile vs_3_0 Transform(); PixelShader = compile ps_3_0 EruptionPS(); } }
technique MeteorBlast { pass P { VertexShader = compile vs_3_0 Transform(); PixelShader = compile ps_3_0 CinderBlastPS(); } }
