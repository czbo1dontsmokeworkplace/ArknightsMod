using System;
using static ArknightsMod.Content.Items.Weapons.Endfield.EndfieldFx;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Endfield.Ardelia;

internal static class StarryBeachVisuals
{
    internal static readonly Color Pearl = new(255, 224, 240);
    private static readonly Color Rose = new(241, 111, 192);
    private static readonly Color Lilac = new(162, 100, 244);
    private static readonly Color Glass = new(116, 235, 220);
    private static readonly Color Ash = new(57, 32, 77);
    private static readonly Rectangle Halo = new(0, 0, 128, 128);
    private static readonly Rectangle Steam = new(128, 0, 128, 128);
    private static readonly Rectangle Rim = new(0, 128, 128, 128);
    private static readonly Rectangle Prism = new(128, 128, 128, 128);
    private const string Directory = "ArknightsMod/Content/Items/Weapons/Endfield/Ardelia/";

    private static Asset<Texture2D> material;
    private static Asset<Texture2D> dollyAtlas;
    private static Texture2D Material => (material ??= ModContent.Request<Texture2D>(Directory + "ShoreMaterials", AssetRequestMode.ImmediateLoad)).Value;
    private static Texture2D DollyAtlas => (dollyAtlas ??= ModContent.Request<Texture2D>(Directory + "ShoreDolly", AssetRequestMode.ImmediateLoad)).Value;

    internal static void Unload() => material = dollyAtlas = null;

    // White-alpha masks allow the soft layers and highlights to draw in Terraria's existing world batch.
    private static void Stamp(Rectangle frame, Vector2 screen, Vector2 scale, Color tint, float angle = 0, bool glow = false)
    {
        if (glow) tint.A = 0;
        Main.EntitySpriteDraw(Material, screen, frame, tint, angle, new Vector2(64f),
            scale / 128f, SpriteEffects.None);
    }

    private static void Dolly(Vector2 screen, int clock, Vector2 scale, Color tint, float rotation, bool flip, bool glow = false)
    {
        if (glow) tint.A = 0;
        Rectangle frame = new(clock / 5 % 4 * 32, 0, 32, 26);
        Main.EntitySpriteDraw(DollyAtlas, screen, frame, tint, rotation, new Vector2(16, 13),
            scale, flip ? SpriteEffects.FlipHorizontally : SpriteEffects.None);
    }

    internal static void Sparks(Vector2 center, Vector2 velocity, int count, float speed)
    {
        if (Main.dedServ) return;
        for (int i = 0; i < count; i++)
        {
            Vector2 kick = Main.rand.NextVector2CircularEdge(speed, speed) * Main.rand.NextFloat(.35f, 1f);
            Dust spark = Dust.NewDustPerfect(center, DustID.PinkTorch, kick + velocity * .06f,
                60, i % 4 == 0 ? Glass : Pearl, Main.rand.NextFloat(.45f, 1f));
            spark.noGravity = i % 3 != 0;
        }
    }

    internal static void Mark(Vector2 screen, bool corroded, bool exposed)
    {
        float time = (float)Main.GlobalTimeWrappedHourly;
        if (corroded)
        {
            Stamp(Steam, screen + new Vector2(-4, 2), new Vector2(29, 15), Ash * .76f, time);
            Stamp(Rim, screen, new Vector2(24, 11), Lilac * .92f, -.15f, glow: true);
            Stamp(Prism, screen - new Vector2(0, 4), new Vector2(12, 17), Rose * .75f, -.5f, glow: true);
        }
        if (exposed)
        {
            Stamp(Prism, screen + new Vector2(corroded ? 12 : 0, 0), new Vector2(13, 21),
                Glass * (.69f + .13f * MathF.Sin(time * 5f)), MathHelper.PiOver2, glow: true);
        }
    }

    private static readonly Color Honey = new(255, 198, 77);
    private static readonly Color Candy = new(255, 91, 204);
    private static readonly Color Plum = new(101, 45, 149);
    private static float Sat(float t) => Math.Clamp(t, 0f, 1f);
    private static float Ease(float t) => 1 - MathF.Pow(1 - Sat(t), 3);
    private static float Rand(int id)
    {
        uint n = unchecked((uint)id * 747796405u + 2891336453u);
        n = ((n >> (int)((n >> 28) + 4)) ^ n) * 277803737u;
        return ((n >> 22) ^ n) / 4294967296f;
    }

    // Drawing never consumes gameplay RNG. The star's individual arms and the curved
    // motion of the small fragments share a birth time, even on late network frames.
    private static void Stars(Vector2 center, int seed, float t, float radius, int count, float opacity, bool upward)
    {
        for (int i=0; i<count; i++)
        {
            int id = seed*397 + i*23;
            float angle = (i+Rand(id)*.82f)/count * (upward ? -MathF.PI : MathHelper.TwoPi);
            Vector2 dir = angle.ToRotationVector2();
            float size = Rand(id+1);
            float u = Sat((t-Rand(id+2)*.15f)*1.24f);
            if (u<=0 || u>=1) continue;
            Vector2 at = center + dir * (Ease(u) * (.4f+.60f*size) * radius);
            at.Y += u*u*radius*.31f;
            Color c = i%5==1 ? Honey : i%3==0 ? Pearl : Candy;
            float light = (1-u*u) * opacity;
            Streak(at-dir*radius*(.22f+.41f*size)*(1-u),at,c,3+size*10,light);
            if (i%2==0) Flash(at,new Vector2(17,24)*(.34f+size),c,light,angle+.4f);
        }
    }

    // Twisting two-colour ribbon. Each free end follows an ellipse in the local cast plane.
    private static void Ribbon(Vector2 at, Vector2 radius, float phase, float span, float tilt, float width, Color tint, float alpha)
    {
        if (alpha<.005f) return;
        Span<Vector2> path = stackalloc Vector2[31];
        for (int i=0;i<path.Length;i++)
        {
            float u = i/(float)(path.Length-1);
            float a = phase - span*u;
            Vector2 p = new Vector2(MathF.Cos(a),MathF.Sin(a)) * radius * (1-.24f*u);
            path[i] = at + p.RotatedBy(tilt);
        }
        Silk(path,width,tint,alpha,phase*.13f);
        Flash(path[0],new(26,17),Pearl,.7f*alpha,tilt);
    }

    private static void Spray(Vector2 at, int seed, float t, float radius, float alpha)
    {
        if (alpha<=0) return;
        for (int i=0;i<10;i++)
        {
            int id=seed+53*i;
            float u=(t+Rand(id))%1;
            float angle = Rand(id+1)*MathHelper.TwoPi;
            Vector2 pt=at + angle.ToRotationVector2() * new Vector2(radius,radius*.42f) * (.56f+.5f*u);
            pt.Y-=u*radius*.61f;
            float intensity=MathF.Sin(u*MathF.PI)*alpha;
            Flash(pt,new Vector2(9,15)*(.5f+Rand(id+2)), i%4==1?Honey:Pearl, intensity);
        }
    }

    private static void Attack(Projectile p, StarryBeachShot shot)
    {
        int age=shot.Age, delay=shot.Launch;
        bool heavy=shot.Beat==3;
        Vector2 at=p.Center;
        float t=Sat(age/(float)delay);
        if (age<=delay)
        {
            float phase=t*4.42f+shot.Lane*1.7f;
            float weight=heavy ? 1 : .62f;
            Flash(at,new(48,63),Pearl,t*.86f);
            Ribbon(at,new Vector2(41,15)*weight,phase,3.6f,-.36f,16*weight,Candy,t);
            if (heavy)
            {
                Vector2 origin = Main.player[p.owner].MountedCenter;
                Ribbon(origin,new(75,18),phase*1.6f,5.3f,-.29f,30,Candy,MathF.Sin(t*3.14f));
                Spray(at,p.identity,t,45,1);
            }
            return;
        }
        float power=heavy ? 1.6f : shot.Beat==2 ? .84f : 1;
        Trail(p,Candy,28*power,151*power,.94f);
        Glow(at,new Vector2(67,46)*power,Rose,.63f,p.velocity.ToRotation());
        Flash(at,new Vector2(57,36)*power,Pearl,heavy ? .48f : 1,-.12f);
        Vector2 dir=p.velocity.SafeNormalize(Vector2.UnitX);
        float turn=dir.ToRotation();
        for (int i=-1;i<=1;i+=2)
        {
            float phase=i*1.44f+age*.42f;
            Ribbon(at-dir*(22*power),new Vector2(28,9)*power,phase,2.6f,turn,8*power,
                i>0?Rose:Honey,.65f);
        }
        if(heavy) Spray(at,p.identity,age*.049f,52,.85f);
    }

    private static void Rush(Projectile p, StarryBeachRush ride)
    {
        float time=ride.Age;
        Vector2 at=p.Center;
        float alpha=Sat((time+2)/5f);
        Trail(p,Rose,59,188,alpha);
        Glow(at,new(112,85),Candy,.69f);
        for(int i=-1;i<=1;i+=2)
        {
            Ribbon(at,new(44,22),time*.32f+i*1.48f,3.9f,.37f*i,18,i>0?Candy:Lilac,.9f*alpha);
            Vector2 start=at-new Vector2(0,11);
            Vector2 axis=p.velocity.SafeNormalize(Vector2.UnitX);
            Vector2 back=p.oldPos is {Length:>5} && p.oldPos[5]!=Vector2.Zero ? p.oldPos[5]+p.Size*.5f : at-axis*24f;
            Streak(back+new Vector2(0,i*13),start, i>0?Honey:Pearl,6,alpha);
        }
        Spray(at,p.identity,time*.045f,64,.89f);
    }

    private static void Plume(Vector2 at, float age, float radius, int seed)
    {
        if (age < 0)
        {
            float wind=Sat(1+age/46f);
            float impact=1-Sat((age+46)/12);
            Flash(at,new Vector2(182,103),Pearl,impact);
            if (impact>0) Stars(at,seed,1-impact,72,11,1,false);
            for(int i=0;i<6;i++)
            {
                float a=i*2.4f+wind*3.2f;
                Vector2 offset=a.ToRotationVector2()*new Vector2(22,14)*(1.26f-wind*.54f);
                Mist(at+offset,new Vector2(50,42)*(1+wind*.28f),wind,i%2==0 ? Rose : Plum,.62f,a);
            }
            Spray(at,seed,wind*1.2f,55,.65f);
            Flash(at,new Vector2(252,68),Candy,Sat((wind-.74f)*4));
            return;
        }
        float t=Sat(age/24);
        float rise=Ease(t*1.45f);
        float fade=1-t*t;
        Vector2 cap=at-Vector2.UnitY*radius*(.22f+.8f*rise);
        float flash=1-Sat(t*2.7f);
        // The column is brightest at ignition; the dark underside outlives it.
        Beam(at+new Vector2(0,5),cap-Vector2.UnitY*radius*.64f,Candy,radius*.92f,flash);
        Mist((at+cap)*.5f, new Vector2(.69f,1.31f)*radius, t, Plum,.95f*fade);
        for(int i=0;i<7;i++)
        {
            float x=(i-3)/3f;
            Vector2 pos=cap + new Vector2(x*radius*.69f*rise,radius*(x*x*.23f+Rand(seed+i)*.12f));
            float size=radius*(.8f+.37f*Rand(seed+47*i))*(.51f+.49f*rise);
            Mist(pos,new Vector2(size,size*.78f),t,Color.Lerp(Rose,Plum,Sat(.16f+t*1.4f)),fade,i*1.45f+t);
        }
        Ribbon(cap+Vector2.UnitY*radius*.12f,new Vector2(1.03f,.29f)*radius*rise,age*.37f,5.85f,-.07f,20,Rose,fade*.72f);
        Glow(at,new Vector2(3,1.38f)*radius,Candy,fade*.7f);
        Flash(at,new Vector2(5,2.8f)*radius,Pearl,flash);
        Stars(at,seed,t,radius*1.43f,25,1,true);
    }

    private static void Burst(Projectile p, StarryBeachBurst burst)
    {
        int age=burst.Age-burst.Impact;
        Vector2 at=p.Center;
        float r=Math.Max(36,burst.Radius);
        if (burst.Kind==StarryBeachBurstKind.Cloud)
        {
            if (burst.Age<18)
            {
                float u=burst.Age/18f;
                Vector2 start=Main.player[p.owner].MountedCenter;
                Vector2 point=at;
                Ribbon(start,new(13,50),u*7,5.86f,.21f,16,Candy,1-u);
                Streak(Vector2.Lerp(start,point,.56f),point,Rose,33);
                Flash(point,new(115,73),Pearl);
                Spray(point,p.identity,u,49,.85f);
            }
            else Plume(at,age,r,p.identity);
            return;
        }
        if (age<0)
        {
            float cast=Sat(burst.Age/(float)Math.Max(1,burst.Impact));
            Ribbon(at,new Vector2(r,r*.26f)*(1.25f-cast*.9f),cast*7,4.85f,-.24f,18,Candy,cast);
            Flash(at,new(136,39),Honey,cast);
            return;
        }
        bool small=burst.Kind is StarryBeachBurstKind.Hit or StarryBeachBurstKind.Comet;
        float t=Sat(age/(small ? 15f : 24f));
        if(t>=1) return;
        float wave=Ease(t), light=1-t, scale=small ? 49 : Math.Clamp(r,75,148);
        bool raise=burst.Kind!=StarryBeachBurstKind.Hit;
        Flash(at,new Vector2(3.12f,1.27f)*scale, Candy,1-Sat(t*2),-.056f);
        Flash(at,new Vector2(.75f,1.38f)*scale,Pearl,1-Sat(t*1.64f));
        Glow(at,new Vector2(2.55f,1.35f)*scale,Rose,light*.77f);
        Mist(at,new Vector2(2.34f,raise ? .67f : 1.42f)*scale*(.3f+.7f*wave),t,Plum,light*.66f);
        Stars(at,p.identity,t,scale,small ? 9 : 21,1,raise);
        if (!small)
        {
            for(int i=0;i<8;i++)
            {
                float angle=-MathF.PI*(i+.35f)/8;
                Vector2 offset=angle.ToRotationVector2()*scale*(.55f+.57f*Rand(p.identity+i))*wave;
                Streak(at+offset,at,i%4==1?Honey:Rose,27*light,light);
            }
            Ribbon(at,new Vector2(1.14f,.23f)*scale*wave,age*.24f,5.77f,.045f,13,Candy,light);
        }
    }

    private static float PartyOpacity(int age) => Sat(age/14f)*Sat((StarryBeachParty.Duration-age)/23f);

    private static Vector2 Cloud(StarryBeachParty party) =>
        Vector2.Lerp(party.Projectile.Center,party.CloudCenter,Ease(party.Age/17f));

    internal static void Storm(Vector2 at, int age, int seed, float gravity)
    {
        float alpha=PartyOpacity(age);
        float spread=Ease(age/27f);
        float phase=age*.125f;
        for (int i=0;i<7;i++)
        {
            float a=i*2.4f+age*.021f;
            Vector2 offset=a.ToRotationVector2()*new Vector2(62,30)*spread;
            Mist(at+offset,new Vector2(108,82)*(1+.17f*MathF.Sin(a*3)),.52f,
                i%2==0?Rose:Lilac,.53f*alpha,a+phase*.1f);
        }
        Glow(at,new Vector2(386,173)*spread,Candy,.65f*alpha);
        for(int i=0;i<3;i++)
        {
            float length=spread*(175+19*MathF.Sin(phase+i));
            Vector2 offset=new(0,-14+i*8);
            Ribbon(at+offset,new Vector2(length,21+i*3),phase+i*2.1f,4.5f,.04f-i*.035f,27-i*4,
                i==1?Pearl:Candy,alpha*(i==1?.74f:.88f));
            Spray(at+offset,seed+i,age*.025f,length,alpha*.72f);
        }
        // The flock spreads out of the cloud. The small sparks inherit the same
        // outward drift and downward acceleration as the falling comets.
        for (int i = 0; i < 26; i++)
        {
            int id = seed * 149 + i * 19;
            float t = (Rand(id) + age / (23f + 16f * Rand(id + 1))) % 1f;
            float side = (i & 1) == 0 ? -1 : 1;
            float drift = 32 + Rand(id + 2) * 84;
            float drop = 93 + Rand(id + 3) * 79;
            float opacity = alpha * MathF.Sin(MathF.PI * t) * .73f;
            float x = (48 + 98 * Rand(id + 4)) * spread + t * drift;
            Vector2 tip = at + new Vector2(side * x, gravity * (t * t * drop + 17));
            Vector2 velocity = new(side * drift, gravity * 2 * t * drop);
            Color color = i % 5 == 0 ? Honey : i % 3 == 0 ? Glass : Pearl;
            Streak(tip - velocity * .124f, tip, color, 3.2f, opacity);
            if ((i & 2) == 0)
                Flash(tip, new(12, 22), color, opacity, t * side * .7f);
        }
        if(age<27) Flash(at,new Vector2(370,142),Pearl,1-Sat(age/27f));
    }

    internal static void DrawStormBody(Vector2 at, int age, bool flip)
    {
        at -= Main.screenPosition;
        float alpha = PartyOpacity(age);
        float wobble = MathF.Sin(age * .13f);
        Vector2 body = new Vector2(3.92f + .12f * wobble, 3.63f - .12f * wobble) * Ease(age / 16f);
        Dolly(at, age, body * 1.055f, Pearl * (.8f * alpha), .055f * wobble, flip, true);
        Dolly(at, age, body, Color.White * (.95f * alpha), .055f * wobble, flip);
        Stamp(Halo, at - new Vector2(13, 14), new Vector2(106, 55), Rose * (.26f * alpha), glow: true);
    }

    private static float ShadowAlpha(StarryBeachShadow shadow) =>
        Sat(shadow.Age/8f) * Sat(shadow.Projectile.timeLeft/29f);

    internal static void Effect(Projectile p)
    {
        switch (p.ModProjectile)
        {
            case StarryBeachShot shot:
                Attack(p,shot);
                break;
            case StarryBeachRush ride:
                Rush(p,ride);
                break;
            case StarryBeachBurst burst:
                Burst(p,burst);
                break;
            case StarryBeachParty party:
                Storm(Cloud(party), party.Age, p.identity, Main.player[p.owner].gravDir);
                break;
            case StarryBeachComet:
                Trail(p,(p.identity & 3) == 0 ? Glass : Candy,34,132,.9f);
                Vector2 tail = p.Center - p.velocity * 2.6f;
                Streak(tail, p.Center, Pearl, 7, .74f);
                Glow(p.Center,new(59,59),Rose,.8f);
                Flash(p.Center,new(59,25),Pearl,.8f,p.rotation);
                break;
            case StarryBeachShadow shadow:
                float alpha=ShadowAlpha(shadow);
                Vector2 bottom=p.Bottom;
                Glow(bottom,new(84,25),Rose,.76f*alpha);
                Mist(bottom,new(74,18),.59f,Candy,.65f*alpha);
                Flash(p.Center+new Vector2(9,-4),new(20,28),Pearl,alpha*(.61f+.36f*MathF.Sin(shadow.Age*.115f)));
                break;
        }
    }

    internal static void Draw(Projectile p)
    {
        Vector2 center=p.Center-Main.screenPosition;
        switch(p.ModProjectile)
        {
            case StarryBeachShot shot when shot.Beat==3:
                Dolly(center,shot.Age,new Vector2(1.14f*Ease(shot.Age/12f)),Color.White,
                    Math.Clamp(p.velocity.Y*.024f,-.5f,.55f)*Main.player[p.owner].direction,p.velocity.X<0);
                break;
            case StarryBeachRush ride:
                int side=ride.Echo ? Math.Sign(p.velocity.X) : Main.player[p.owner].direction;
                float stride=MathF.Sin(ride.Age*.44f)*.068f;
                Vector2 scale=new Vector2(1.78f+stride,1.49f-stride);
                float lean=side*Math.Clamp((ride.Echo?p.velocity.Y:Main.player[p.owner].velocity.Y)*.028f,-.45f,.48f);
                Dolly(center,ride.Age,scale,Color.White,lean,side<0);
                break;
            case StarryBeachParty party:
                DrawStormBody(Cloud(party), party.Age, Main.player[p.owner].direction < 0);
                break;
            case StarryBeachComet comet:
                Dolly(center,comet.Age,new Vector2(.80f),Color.White,p.velocity.Y*.027f,p.velocity.X<0);
                break;
            case StarryBeachShadow shadow:
                float fade=ShadowAlpha(shadow);
                float bob=MathF.Sin(shadow.Age*.085f+p.identity)*2;
                Stamp(Rim,center+new Vector2(0,11),new Vector2(48,14),Rose*(.81f*fade),glow:true);
                Dolly(center+new Vector2(0,bob),shadow.Age+p.identity%15,new Vector2(.78f),Pearl*fade,0,p.identity%2==0);
                break;
        }
    }
}
