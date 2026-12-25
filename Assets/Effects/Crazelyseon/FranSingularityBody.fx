sampler2D noiseTexture : register(s1);
float globalTime, tilt, energy, halfSpan, burst;
float2 observer;

// A cold accretion disk. One image runs across the foreground, and a
// second folds behind the event horizon into a pair of thin high arcs.
float4 PixelShaderFunction(float4 tint : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float2 p = uv * 2 - 1;
    float r = length(p);
    float2 n = p / max(r, .001);
    float a = atan2(p.y, p.x + .00001);
    float edge = .32 - energy * .043;
    float horizon = r - edge;
    float shadow = 1 - smoothstep(-.006,.008,horizon);
    float shear = .31 / max(.18, r) - globalTime * (.58 + energy * .36);
    float2 spiral = float2(n.x*cos(shear) - n.y*sin(shear), n.y*cos(shear) + n.x*sin(shear));
    float grain = tex2D(noiseTexture, spiral * (.63 + 1.4*r) + globalTime*.073).r;
    float plume = tex2D(noiseTexture, spiral * (1.2 + 2.2*r) + grain * .18).r;
    float fine = pow(saturate(.5+.5*cos(8*a + 8*shear + grain*4)),5);
    float jet = (fine*.64 + plume*.36) * (1 - smoothstep(.32,.92,r)) * (1 - shadow);

    float y = p.y - p.x * tilt;
    float axis = abs(y + .027 * sin(p.x * 6 + globalTime));
    float arc = abs(y) - .40 * exp(-p.x*p.x*7);
    float dist = min(axis, abs(arc) * 1.25);
    float flow = tex2D(noiseTexture, float2(p.x*.91 - globalTime*.45, dist*9 + grain*.42)).r;
    float veil = (1 - smoothstep(.47,.99,r)) * (.48 + .52*flow);
    float disk = exp(-dist*22) * veil * (1 - .90 * shadow);
    float slice = exp(-dist*108) * veil * (1 - .73 * shadow);
    float filament = exp(-abs(horizon-.038-grain*.025)*115) * (.17+.72*plume);
    float rim = exp(-abs(horizon)*150) * (.58 + .72*flow);
    float glow = exp(-abs(horizon)*19) * (1-shadow);
    // Blue inner accretion band, violet streamers and an unlit horizon.
    // Colour only the crest of the shock, leaving the cool stream visible.
    float3 blue = float3(.055,.34,1);
    float3 violet = float3(.48,.055,1);
    float3 hot = float3(1,.062,.018);
    float3 gas = lerp(blue, violet, smoothstep(.36,.86,grain*.65 + r*.72));
    float3 light = gas * (jet*.97 + disk*.94 + glow*.67);
    float3 edgeTint = lerp(float3(.085,.59,1), hot, burst);
    light += (edgeTint * (rim + slice) + lerp(violet, blue, plume) * filament) * (1.02 + energy*.57);
    light += float3(.63,.74,1) * pow(saturate(rim + slice), 3) * (.36 - .31*burst);
    float opacity = shadow + .69*glow + .74*disk + .83*jet + rim;
    float protect = smoothstep(32, 88, length(p * halfSpan - observer));
    return saturate(float4(light, opacity)) * tint * protect;
}

technique Technique1
{
    pass AutoloadPass
    {
        PixelShader = compile ps_3_0 PixelShaderFunction();
    }
}
