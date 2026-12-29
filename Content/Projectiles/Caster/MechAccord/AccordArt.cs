using System;
using ArknightsMod.Content.Items.Weapons;
using ArknightsMod.Content.Items.Weapons.Caster;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace ArknightsMod.Content.Projectiles.Caster.MechAccord;

// Atlas coordinates, original Front clips at 30 fps. All positions below are world-space.
internal static class AccordArt
{
    private const string Root = "ArknightsMod/Content/Projectiles/Caster/MechAccord/Assets/";
    private static Texture2D Get(string path) => CasterMaterials.Get(Root + path);
    private const string Glow = "Goldenglow/star_02", Star = "Goldenglow/star_05", Ring = "Click/ray_43";
    private static readonly Color Rose = new(255, 68, 186, 0), Ice = new(60, 215, 255, 0),
        Honey = new(255, 173, 35, 0), White = new(255, 243, 250, 0);
    private static void Draw(string name, Vector2 at, Color c, float w, float h = 0, float angle = 0,
        int frame = -1, bool flip = false)
    {
        var t = Get(name);
        Rectangle src = frame < 0 ? t.Bounds : name == "Click/click_01" ? t.Frame(1,2,0,frame%2)
            : t.Frame(2,4,frame%2,frame/2%4);
        Main.EntitySpriteDraw(t, at - Main.screenPosition, src, c, angle, src.Size() * .5f,
            new Vector2(w/src.Width, (h == 0 ? w : h)/src.Height), flip ? SpriteEffects.FlipHorizontally : SpriteEffects.None);
    }
    private static void Span(string name, Vector2 a, Vector2 b, Color color, float height, int frame = -1)
    {
        Vector2 d = b - a;
        Draw(name, (a+b)*.5f, color, d.Length(), height, d.ToRotation(), frame);
    }

    // Sampled rotations of C_Weapon_B_a for Attack, Skill_1 and Skill_2.
    private static readonly float[] Normal=[2.0700f,1.9351f,1.6576f,1.3022f,0.9039f,0.4850f,0.0661f,-0.3322f,-0.6876f,-0.9651f,-1.1000f,-0.5550f,0.5034f,1.7238f,2.9466f,4.0050f,4.5500f,4.1501f,3.3877f,2.4489f,1.4711f,0.5323f,-0.2301f,-0.6300f,-0.5724f,-0.4605f,-0.3154f,-0.1319f,0.0661f,0.2766f,0.4970f,0.7200f,0.9430f,1.1634f,1.3739f,1.5719f,1.7554f,1.9005f,2.0124f,2.0700f];
    private static readonly float[] SkillA=[2.0700f,1.9351f,1.6576f,1.3022f,0.9039f,0.4850f,0.0661f,-0.3322f,-0.6876f,-0.9651f,-1.1000f,-0.5550f,0.5034f,1.7238f,2.9466f,4.0050f,4.5500f,4.1501f,3.3877f,2.4489f,1.4711f,0.5323f,-0.2301f,-0.6300f,-0.5724f,-0.4605f,-0.3154f,-0.1319f,0.0661f,0.2766f,0.4970f,0.7200f,0.9430f,1.1634f,1.3739f,1.5719f,1.7554f,1.9005f,2.0124f,2.0700f];
    private static readonly float[] SkillB=[-59.0621f,-59.0712f,-59.0909f,-59.1185f,-59.1505f,-59.185f,-59.2209f,-59.2574f,-59.2936f,-59.0838f,-58.8765f,-58.6756f,-58.4859f,-58.3127f,-58.1647f,-58.0594f,-58.0108f,-58.1315f,-58.3674f,-58.6636f,-58.9891f,-59.3187f,-59.6262f,-59.8762f,-60.006f,-59.9846f,-59.9407f,-59.8837f,-59.8155f,-59.739f,-59.6597f,-59.5766f,-59.4935f,-59.4103f,-59.3308f,-59.254f,-59.1854f,-59.128f,-59.0837f,-59.0621f];
    internal readonly record struct CastPose(Vector2 Hand, Vector2 Tip, float Rotation, float Height);
    internal static CastPose Pose(MechAccordHeldStaff held, Player player)
    {
        float t = held.Phase;
        Vector2 offset = new(10,-9);
        float angle = .12f, height = 69;
        if (held.Kind == UnitKind.Click)
        {
            Vector3 v = ClickReviewTrack.At(held.Mode, t * (held.Mode == 2 ? 68 : 90));
            offset += new Vector2(v.X,v.Y)*.55f;
            angle += v.Z;
        }
        else if (held.Kind == UnitKind.Rockrock)
        {
            var pose = RockrockTracks.At(held.Mode >= 2 ? 3 : 0,t*39);
            offset += new Vector2(pose.X,pose.Y)*.65f;
            angle += pose.Angle;
        }
        else if (held.Mode == 3 || held.ExitAge > 0 && !held.Casting)
        {
            int age = held.ModeAge;
            Vector3 v = held.Mode != 3 ? GoldenglowShineTracks.Sample(2,(40-held.ExitAge)*.5f) :
                age < 20 ? GoldenglowShineTracks.Sample(0,age*.5f) :
                GoldenglowShineTracks.Sample(1,(age-20)%240*.5f);
            offset = new Vector2(26 + v.X, -12 + v.Y);
            angle = v.Z;
        }
        else
        {
            float[] track = held.Mode switch { 1 => SkillA, 2 => SkillB, _ => Normal };
            float frame = t*(track.Length-1);
            int i = (int)frame;
            float a = MathHelper.Lerp(track[i], track[Math.Min(i+1,track.Length-1)],frame-i);
            angle -= MathHelper.ToRadians(a-track[13]);
        }
        Vector2 mirror = new(player.direction, player.gravDir);
        Vector2 hand = player.MountedCenter + offset * mirror;
        // Both pixel staves are authored diagonally, with the grip near the lower left.
        if (held.Kind != UnitKind.Click) angle -= MathHelper.PiOver4;
        angle *= mirror.X * mirror.Y;
        Vector2 tip = held.Kind switch
        {
            UnitKind.Goldenglow => new(24, -34),
            UnitKind.Rockrock => new(37, -37),
            _ => new(0, -height * .46f)
        };
        return new(hand, hand + (tip * mirror).RotatedBy(angle), angle, height);
    }

    internal static void Staff(MechAccordHeldStaff held, Player player)
    {
        CastPose pose = Pose(held, player);
        bool click = held.Kind == UnitKind.Click;
        var t = click ? Get("Click/Staff") : Terraria.GameContent.TextureAssets.Item[player.HeldItem.type].Value;
        Vector2 origin = held.Kind switch
        {
            UnitKind.Goldenglow => new(.28f, .75f),
            UnitKind.Rockrock => new(.24f, .76f),
            _ => new(.5f, .72f)
        };
        VerticalStaffBase.DrawHeldStaff(player,t,pose.Hand,Color.White,Vector2.Zero,pose.Rotation,origin,click ? pose.Height/t.Height : 1f);
        float time = Main.GameUpdateCount*.09f;
        Vector2 tip = pose.Tip;
        if (held.Kind == UnitKind.Goldenglow)
        {
            Draw(Glow,tip,Rose*.9f,38+MathF.Sin(time)*5);
            Draw(Star,tip,White,15,15,time*.6f);
            if (held.Mode < 2) return;
            for (int i=0;i<3;i++)
            {
                float a = time*.55f + i*MathHelper.TwoPi/3;
                Vector2 point = tip + new Vector2(MathF.Cos(a)*29, MathF.Sin(a)*12);
                Draw("Goldenglow/char_gdglow_06", point, White*.8f,36,16,a);
                Draw(Star,point,Rose,10,11,-a);
                if (held.Mode == 3)
                    Span("Goldenglow/char_gdglow_02",tip,point,White,28,held.ModeAge/2+i);
            }
        }
        else if (held.Kind == UnitKind.Click)
        {
            Draw("Click/click_05",tip,Honey,14);
            if (held.Mode > 0) Draw(Ring,tip,Ice*.8f,20+4*MathF.Sin(time));
        }
        else
        {
            Draw("Rockrock/rockr_08",tip,White,held.Mode == 4 ? 50 : 24);
            if (held.Mode >= 2) Draw("Rockrock/rockr_03",tip,Honey,26,26,time*.35f);
        }
    }

    internal static void Unit(MechAccordHeldStaff held, Projectile p, float flash)
    {
        int tick = (int)(Main.GameUpdateCount%240);
        Vector2 at = p.Center;
        bool left = p.spriteDirection < 0;
        float angle = p.ai[1] > 0 ? p.rotation - MathHelper.PiOver2 : p.rotation;
        if (held.Kind == UnitKind.Goldenglow)
        {
            Draw(Glow,at,new Color(138, 125, 255, 0)*(.38f+flash*.55f),34);
            if (flash > 0)
            {
                Draw(Ring, at, White * flash, 64 - flash * 48);
                Draw(Star, at, White * flash, 28, 47, angle);
            }
            var beacon = Terraria.GameContent.TextureAssets.Projectile[p.type].Value;
            Main.EntitySpriteDraw(beacon, at - Main.screenPosition, null, Color.White,
                angle, beacon.Size() * .5f, p.scale, SpriteEffects.None);
            Vector2 tail = at - Vector2.UnitY.RotatedBy(angle)*9;
            Draw(Star,tail,White*.65f,9,9,tick*.08f);
            if (held.Released)
            {
                Draw("Goldenglow/char_gdglow_05",at + new Vector2(10,-8),Rose,11,14,.2f);
                Span("Goldenglow/char_gdglow_02",tail,at - p.velocity*2 + new Vector2(8,15),White,19,tick/2);
            }
        }
        else if (held.Kind == UnitKind.Click)
        {
            Draw("Click/click_01",at-new Vector2(0,10),Color.White,34,17,0,tick,left);
            Draw("Click/click_02",at,Color.White,36,36,0,-1,left);
            Vector2 lens = at + new Vector2(left ? -6 : 6,-2);
            Draw("Click/click_05",lens,held.Released ? Ice : Honey,9+flash*14);
            if (held.Released) Draw("Click/click_06",at + new Vector2(0,14),new Color(233,83,255,0),23,12);
        }
        else
        {
            int d = p.spriteDirection;
            float tilt = p.ai[1] > 0 ? Math.Clamp(MathHelper.WrapAngle(p.rotation - (left ? MathHelper.Pi : 0)),-.7f,.7f) : p.rotation;
            Vector2 hub = at + new Vector2(-6*d,-5).RotatedBy(tilt);
            Draw("Rockrock/flipbook_67",hub-new Vector2(0,5),Color.White,38,19,tilt,tick,left);
            Draw("Rockrock/rockr_02",at,Color.White,37,37,tilt,-1,left);
            Draw("Rockrock/rockr_05",hub,Color.White,19,19,tilt,-1,left);
            Draw("Rockrock/rockr_08",at + new Vector2(10*d,5).RotatedBy(tilt),White,16+flash*13);
            if (held.Mode == 4)
            {
                Draw("Rockrock/rockr_03",at,Honey,47,47,tick*MathHelper.TwoPi/60);
                Draw("Rockrock/rockr_06",at,White,58,30,tick*.1f,tick/2);
            }
        }
    }

    private static void Discharge(Vector2 start, Vector2 end, float angle, Color arc, float fade, int age, int seed)
    {
        // Piecewise arcs stay anchored at both ends. The soft secondary filament unwinds first.
        int count = Math.Clamp((int)(start.Distance(end)/42),1,24);
        Vector2 normal = Vector2.UnitY.RotatedBy(angle);
        Vector2 from = start;
        for (int i=1;i<=count;i++)
        {
            Vector2 to = Vector2.Lerp(start,end,i/(float)count);
            if (i < count) to += normal * (MathF.Sin(seed*5+i*17+age/3*9)*3.2f);
            Span("Goldenglow/char_gdglow_02",from,to,arc*fade,21,i+age/2);
            Span("Goldenglow/shangdian_14",from,to,arc*fade,11);
            Span("Goldenglow/shangdian_13",from,to,White*(fade*fade),8);
            if (i%3==1) Draw(Star,to,White*fade,10,10,age*.2f);
            from=to;
        }
    }

    internal static void Shot(UnitKind kind, Vector2 start, Vector2 end, int mode, bool blast, int age, int seed)
    {
        float a = (end-start).ToRotation();
        float fade = Math.Clamp(1-age/14f,0,1);
        float k = Math.Clamp(age/18f,0,1);
        float radius = 1-(1-k)*(1-k);
        if (kind == UnitKind.Goldenglow)
        {
            age = Math.Max(0, age);
            if (age < 12) Discharge(start, end, a, new Color(119, 105, 255, 0), fade, age, seed);
            float size = blast ? 2.45f : 1;
            Draw(Glow,end,Ice*(fade*.64f),72*size);
            Draw(Glow,end,White*(fade*.52f),31*size);
            Draw(Ring,end,Color.Lerp(White,Ice,k)*fade,(18+radius*62)*size);
            Draw(Star,end,White*fade,34*size,48*size,seed+age*.07f);
            for (int i=0;i<(blast?14:6);i++)
            {
                float angle = seed+i*2.4f;
                Vector2 pos = end + angle.ToRotationVector2()*(8+radius*(22+i%4*9))*size;
                Draw(blast && i%2==0 ? "Goldenglow/char_gdglow_07" : Star,pos,
                    (i%2==0 ? Ice : White)*(1-k), (15-6*k)*size, (19-8*k)*size,angle+k);
                if (blast && i%3==0) Span("Goldenglow/char_gdglow_02",end,pos,White*fade,54,age/2+i);
            }
        }
        else if (kind == UnitKind.Click)
        {
            Color lens = mode == 2 ? new Color(217,83,255,0) : Honey;
            if (age < 0)
            {
                Vector2 point = Vector2.Lerp(start,end,(age+6)/6f);
                Draw("Click/click_03",point,lens,55,27,a+MathHelper.Pi);
                Draw("Click/click_05",point,White,17);
                Draw("Click/click_05",start,Honey,22);
                return;
            }
            if (age < 6) Discharge(start, end, a, lens, 1f - age / 6f, age, seed);
            Draw(Ring,end,lens*fade,18+radius*46);
            Draw(Ring,end,Ice*fade,13+radius*30);
            Draw("Click/click_05",end,White*fade,31);
            for (int i=0;i<5;i++)
            {
                float dir=seed+i*MathHelper.TwoPi/5;
                Draw("Click/click_03",end+dir.ToRotationVector2()*(8+radius*30),Honey*fade,23,14,dir);
            }
        }
        else
        {
            Color heat = mode == 4 ? new Color(255,100,8,0) : new Color(255,222,41,0);
            if (age < 0)
            {
                Vector2 point=Vector2.Lerp(start,end,(age+6)/6f);
                Draw("Rockrock/rockr_12",point,new Color(47,32,26),68,19,a);
                Draw("Rockrock/rockr_10",point,heat,65,17,a);
                Draw("Rockrock/rockr_09",start,heat,29,30,a);
                return;
            }
            if (age < 6) Discharge(start, end, a, heat, 1f - age / 6f, age, seed);
            Draw("Rockrock/rockr_08",end,White*fade,mode==4 ? 85 : 56);
            Draw("Rockrock/rockr_03",end,heat*fade,21+radius*54,21+radius*54,k*.8f);
            for (int i=0;i<(mode==4?7:4);i++)
            {
                float dir = a+seed+i*2.4f;
                Vector2 point = end+dir.ToRotationVector2()*(14+radius*42);
                Span("Rockrock/rockr_12",end,point,new Color(32,24,20)*fade,17);
                Span("Rockrock/rockr_06",end,point,White*fade,38,i+age/2);
                Draw("Rockrock/rockr_10",point,heat*fade,28,9,dir);
            }
        }
    }
}
