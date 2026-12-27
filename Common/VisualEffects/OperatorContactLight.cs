using System;
using System.Collections.Generic;
using ArknightsMod.Content.Items.Weapons.Charged;
using ArknightsMod.Content.Items.Weapons.Guard.Crusher;
using ArknightsMod.Content.Projectiles.Sniper.Crossbows;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace ArknightsMod.Common.VisualEffects;

// All fields are visual only. A short pulse survives even when the shot dies between two draws.
internal enum ContactStyle : byte
{
    None, Fire, Shrapnel, Signal, Violet, Prism, Ink, Solar, Dial, Frost, Abyss, Lava, Brand,
    Amethyst, Cards, Current, Cinder, Ember, Dune, Firework, Moon, Cross, Snow, Red, Eclipse,
    Gale, Jade, Draw, Dusk, Steel
}
public sealed class OperatorContactLight : ModSystem
{
    private readonly record struct Flash(ContactStyle Kind, Vector2 Point, float Angle, float Size,
        int Owner, int Target, ulong Born, int Life, bool Muzzle);
    private static readonly List<Flash> visible = new(128);
    // A full-charge holdout is retired immediately on recovery. Keep its wake in world space.
    private readonly record struct Sweep(CrusherKind Kind,Vector2 Center,float Angle,float Radius,int Facing,ulong Born);
    private static readonly List<Sweep> sweeps = new(32);
    internal static void RecordSweep(CrusherKind kind, Vector2 point, float aim, float radius, int facing)
    {
        if(!Main.dedServ && sweeps.Count<32) sweeps.Add(new(kind,point,aim,radius,facing,Main.GameUpdateCount));
    }
    private static void DrawSweep(Sweep sweep)
    {
        var (Kind,echoOrigin,echoAim,echoRadius,echoFacing,born)=sweep;
        float echoTime=1-(Main.GameUpdateCount-born)/38f;
        if(echoTime>0)
        {
            (Color shade,Color gleam)=Kind switch
            {
                CrusherKind.Ulpianus=>(new Color(9,62,154),new Color(76,226,255)),
                CrusherKind.Hoederer=>(new Color(174,38,15),new Color(255,152,50)),
                _=>(new Color(11,109,106),new Color(60,255,208))
            };
            float travel=1-echoTime;
            for(int k=0;k<3;k++)
                StrikeLight.Slash(echoOrigin,echoRadius*(1.06f+.15f*travel-.13f*k),
                    echoAim+echoFacing*(travel*.28f-.09f*k),shade,gleam,
                    MathF.Pow(echoTime,1.2f+k*1.3f)*(.70f-.13f*k));

            for(int i=0;i<3;i++)
            {
                float t=MathF.Pow(echoTime,1+i*.8f);
                ArtsPulse.Arc(echoOrigin,echoAim+echoFacing*i*.08f,echoRadius*(1-.12f*i),2.45f,
                    33-i*6,shade,gleam,t*.31f);
            }
        }
    }

    public override void Load()
    {
        if(!Main.dedServ) On_Main.DrawProjectiles+=Draw;
    }
    public override void Unload()
    {
        if(!Main.dedServ) On_Main.DrawProjectiles-=Draw;
        sweeps.Clear(); visible.Clear();
        StrikeLight.Release();
    }
    public override void OnWorldUnload() { visible.Clear(); sweeps.Clear(); }
    public override void PostUpdateDusts()
    {
        for(int i=sweeps.Count-1;i>=0;i--)
            if(Main.GameUpdateCount-sweeps[i].Born>=38) sweeps.RemoveAt(i);
        for(int i=visible.Count-1;i>=0;i--)
            if(Main.GameUpdateCount-visible[i].Born >= (ulong)visible[i].Life) visible.RemoveAt(i);
    }
    internal static void Emit(ContactStyle kind, Vector2 point, Vector2 axis, int owner, int target=-1, float factor=1)
    {
        if(Main.dedServ || kind==ContactStyle.None || visible.Count>=128 || !float.IsFinite(point.X+point.Y)) return;
        bool muzzle=target<0;
        ulong tick=Main.GameUpdateCount;
        for(int i=visible.Count-1;i>=0;i--)
        {
            var old=visible[i];
            if(tick-old.Born>7) break;
            if(old.Owner!=owner || old.Kind!=kind || old.Target!=target) continue;
            if(!muzzle || Vector2.DistanceSquared(old.Point,point)<625) return;
        }
        int life=muzzle?11:kind switch{
            ContactStyle.Abyss or ContactStyle.Ink or ContactStyle.Ember or ContactStyle.Dune=>24,
            ContactStyle.Current=>10, _=>17};
        float size=kind switch{
            ContactStyle.Abyss=>104, ContactStyle.Ember=>90, ContactStyle.Moon or ContactStyle.Cross=>74,
            ContactStyle.Current=>43,ContactStyle.Frost=>70,ContactStyle.Jade or ContactStyle.Cinder=>78,
            ContactStyle.Lava or ContactStyle.Fire=>85,ContactStyle.Gale=>48,_=>60 };
        visible.Add(new(kind,point,axis.ToRotation(),size*factor,owner,target,tick,life,muzzle));
        Lighting.AddLight(point,Palette(kind).ToVector3()*(muzzle?.42f:.82f));
    }
    private static Color Palette(ContactStyle kind)=>kind switch
    {
        ContactStyle.Fire=>new(255,77,35), ContactStyle.Shrapnel=>new(255,178,63),
        ContactStyle.Signal=>new(129,239,181), ContactStyle.Violet=>new(164,61,255),
        ContactStyle.Prism=>new(211,231,255), ContactStyle.Ink=>new(104,74,178),
        ContactStyle.Solar=>new(255,213,33), ContactStyle.Dial=>new(32,163,255),
        ContactStyle.Frost=>new(47,205,255), ContactStyle.Abyss=>new(0,165,255),
        ContactStyle.Lava=>new(255,96,12), ContactStyle.Brand=>new(255,142,56),
        ContactStyle.Amethyst=>new(195,50,255), ContactStyle.Cards=>new(36,127,255),
        ContactStyle.Current=>new(39,226,255),ContactStyle.Cinder=>new(255,66,16),
        ContactStyle.Ember=>new(255,104,23),ContactStyle.Dune=>new(242,161,53),
        ContactStyle.Firework=>new(77,245,172),ContactStyle.Moon or ContactStyle.Cross=>new(255,195,41),
        ContactStyle.Snow=>new(201,232,255),ContactStyle.Red or ContactStyle.Eclipse=>new(255,16,37),
        ContactStyle.Gale=>new(5,218,221),ContactStyle.Jade=>new(0,242,176),
        ContactStyle.Draw=>new(21,123,255),ContactStyle.Dusk=>new(166,47,255),
        _=>new(217,242,255)
    };
    private static void Draw(On_Main.orig_DrawProjectiles orig,Main self)
    {
        orig(self);
        if(Main.gameMenu || (visible.Count==0 && sweeps.Count==0) || Main.dedServ) return;
        var batch=Main.spriteBatch;
        batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.LinearClamp,DepthStencilState.None,
            RasterizerState.CullNone,null,Main.GameViewMatrix.TransformationMatrix);
        try {
            foreach(var sweep in sweeps) DrawSweep(sweep);
            foreach(var pulse in visible)
            {
                float t=(Main.GameUpdateCount-pulse.Born)/(float)pulse.Life;
                if (t>=1) continue;
                if (pulse.Muzzle) Launch(pulse,t);
                else Contact(pulse,t);
            }
        } finally {batch.End();}
    }

    private static void Launch(Flash e,float t)
    {
        float fade=1-t, s=e.Size*(.58f+t*.5f), a=e.Angle;
        Color c=Palette(e.Kind);
        Vector2 d=a.ToRotationVector2(),p=e.Point;
        float energy=fade*fade;
        switch(e.Kind)
        {
            case ContactStyle.Violet:
            case ContactStyle.Red:
            case ContactStyle.Eclipse:
            case ContactStyle.Amethyst:
                StrikeLight.Ring(p,s*.84f,a+MathHelper.PiOver2,.29f,c,fade);
                StrikeLight.Ray(p+d*s*.55f,a,s*1.8f,14,c,fade,true);
                StrikeLight.Ray(p+d*s*.37f,a,s*1.7f,6,c,energy);
                break;
            case ContactStyle.Fire:
            case ContactStyle.Shrapnel:
                for(int i=-2;i<=2;i++)
                {
                    float dir=a+i*.17f;
                    StrikeLight.Ray(p+dir.ToRotationVector2()*s*.55f,dir,s*(i==0?2.1f:1.4f),18,c,fade);
                }
                break;
            case ContactStyle.Ink:
                for(int i=0;i<5;i++)
                    StrikeLight.Fleck(p+(a+.37f*(i-2)).ToRotationVector2()*s*t,new(15,7),a+i*.2f,new(26,7,51),fade);
                break;
            case ContactStyle.Current:
                StrikeLight.Ring(p,8+16*t,t,.7f,c,fade*.75f);
                break;
            default:
                StrikeLight.Ring(p,s*.59f,a+MathHelper.PiOver2,.62f,c,fade);
                break;
        }
        StrikeLight.Star(p,s*.92f,a+.22f,c,energy*.84f);
    }

    private static void Contact(Flash e,float t)
    {
        Vector2 p=e.Point;
        float s=e.Size, a=e.Angle, fade=1-t, hot=MathF.Pow(fade,1.65f);
        float spread=1-fade*fade*fade;
        float r=s*(.24f+.45f*spread);
        Color c=Palette(e.Kind);
        switch(e.Kind)
        {
            case ContactStyle.Abyss:
                // Blue core, refracted rim, long asymmetrical white spikes, then a detached pressure wave.
                StrikeLight.Lens(p,r,new(0,88,187),MathF.Min(1,fade*1.6f),t*.33f);
                StrikeLight.Ring(p,r*1.02f,-.35f,1,new(60,240,255),fade);
                StrikeLight.Ring(p,s*(.4f+.62f*spread),.27f,.95f,c,fade*.59f);
                StrikeLight.Star(p,s*(.85f+.4f*spread),-.49f,new(0,190,255),MathF.Min(1,hot*1.7f));
                StrikeLight.Ray(p,-1.69f,s*1.93f,s*.14f,Color.White,fade*fade);
                Scatter(e,t,13,c);
                return;
            case ContactStyle.Ink:
                for(int i=0;i<14;i++)
                {
                    float angle=i*2.39996f+a;
                    float dist=s*(.2f+.86f*spread)*(.55f+.16f*(i%4));
                    Vector2 pos=p+angle.ToRotationVector2()*dist+new Vector2(0,t*t*28);
                    StrikeLight.Fleck(pos,new Vector2(i%3==0?38:19,9+i%4*4)*fade,angle,
                        i%3==0?new(50,15,74):new(15,7,32),Math.Min(1,fade*2));
                }
                StrikeLight.Fleck(p,new Vector2(s*1.2f,s*.8f),a,new(19,8,43),fade);
                break;
            case ContactStyle.Frost:
                for(int i=-1;i<=1;i++)
                {
                    float angle=a+i*.34f;
                    StrikeLight.Ray(p+angle.ToRotationVector2()*r*.82f,angle,s*1.55f,20*fade,c,fade,true);
                    StrikeLight.Ray(p+angle.ToRotationVector2()*r*.88f,angle,s*1.3f,11*fade,new(122,248,255),fade);
                }
                break;
            case ContactStyle.Cross:
                for(int i=-1;i<=1;i+=2)
                {
                    float cut=i*.60f;
                    float f=i==1?Math.Clamp(1.2f-t,0,1):fade;
                    StrikeLight.Ray(p,cut,2.35f*s,24,new(134,57,3),f,true);
                    StrikeLight.Ray(p,cut,2.16f*s,18,c,f);
                    StrikeLight.Ray(p,cut,2*s,9,Color.White,f);
                }
                break;
            case ContactStyle.Draw:
            case ContactStyle.Dusk:
            case ContactStyle.Cinder:
            case ContactStyle.Snow:
            case ContactStyle.Ember:
            case ContactStyle.Steel:
            case ContactStyle.Jade:
            case ContactStyle.Moon:
                float slash=e.Kind is ContactStyle.Draw or ContactStyle.Dusk?-.87f:.76f;
                StrikeLight.Ray(p,slash,s*1.97f,28*fade,c,fade,true);
                StrikeLight.Ray(p,slash,s*1.8f,13*fade,Color.White,hot);
                if(e.Kind is ContactStyle.Ember or ContactStyle.Jade)
                    StrikeLight.Ring(p,r,slash,.57f,c,fade);
                Scatter(e,t,9,c);
                break;
            case ContactStyle.Cards:
            case ContactStyle.Violet:
            case ContactStyle.Prism:
            case ContactStyle.Dial:
            case ContactStyle.Amethyst:
                StrikeLight.Lens(p,r,c,fade*.79f,a+t);
                StrikeLight.Ring(p,r*1.36f,-.33f,1,Color.Lerp(c,Color.White,.25f),hot);
                Scatter(e,t,e.Kind==ContactStyle.Prism?11:6,c);
                break;
            case ContactStyle.Current:
                c=Color.Lerp(c,new(121,57,255),t);
                StrikeLight.Ring(p,r,-t,.83f,c,fade*.7f);
                break;
            case ContactStyle.Gale:
                for(int i=0;i<3;i++)
                    StrikeLight.Ring(p+Vector2.UnitY*(i*8-9),r*(.58f+.32f*i),-.14f,.33f,c,fade);
                break;
            case ContactStyle.Eclipse:
            case ContactStyle.Red:
                StrikeLight.Ray(p,a,s*1.7f,17,e.Kind==ContactStyle.Red?c:new(32,1,10),fade,true);
                StrikeLight.Ray(p,a,s*1.53f,9,c,hot);
                Scatter(e,t,6,c);
                break;
            case ContactStyle.Firework:
                c=Color.Lerp(ArtsPulse.Gold,c,spread);
                for(int i=0;i<3;i++) StrikeLight.Ring(p,r*1.3f,t*2+i*1.05f,.56f,c,fade);
                Scatter(e,t,11,c);
                break;
            case ContactStyle.Dune:
                for(int i=0;i<10;i++)
                {
                    Vector2 dir=(2.4f*i).ToRotationVector2();
                    StrikeLight.Fleck(p+dir*r*1.5f,new Vector2(25,15)*fade,i,new(217,128,31),fade*.46f);
                }
                Scatter(e,t,17,c);
                break;
            default:
                Scatter(e,t,10,c);
                break;
        }
        float strength=e.Kind==ContactStyle.Current?.70f:1;
        StrikeLight.Star(p,s*(.85f+.28f*spread),a*.18f-.31f,c,hot*strength);
    }
    private static void Scatter(Flash e,float t,int count,Color color)
    {
        float fade=1-t;
        for(int i=0;i<count;i++)
        {
            float a=i*2.399963f+e.Angle*.41f+e.Target*.57f;
            float s=e.Size*(.69f+(i%5)*.2f);
            Vector2 pos=e.Point+a.ToRotationVector2()*s*(1-fade*fade);
            if(e.Kind is ContactStyle.Lava or ContactStyle.Dune or ContactStyle.Ember or ContactStyle.Fire)
                pos.Y-=t*(1-t)*s*1.33f;
            StrikeLight.Ray(pos,a,(s*.49f+5)*fade,3+i%4,i%3==0?Color.White:color,fade);
        }
    }
}

// Resolve actual projectile variants at the moment of emission/impact, never the currently held item.
public sealed class WeaponLightEvents : GlobalProjectile
{
    public override bool InstancePerEntity => true;
    private bool classic;
    private ContactStyle Profile(Projectile p)
    {
        if (classic || p.ModProjectile?.Mod != Mod) return ContactStyle.None;
        int id=(int)p.ai[0];
        return p.ModProjectile.Name switch
        {
            "FiammettaGrenade" or "FiammettaMortarShell" or "FiammettaScorchingShell" or "FiammettaExplosion"=>ContactStyle.Fire,
            "MeteoriteShell" or "MeteoriteBurst" or "MeteoriteFragment"=>ContactStyle.Shrapnel,
            "ChargedOperatorShot" or "ChargedOperatorLaser" or "ChargedOperatorImpact" or "DreadnoughtSwing" =>
                (ChargedOperatorKind)id switch {
                    ChargedOperatorKind.Ambriel=>ContactStyle.Frost,
                    ChargedOperatorKind.Andreana=>ContactStyle.Ink,
                    ChargedOperatorKind.Firewatch=>ContactStyle.Signal,
                    ChargedOperatorKind.Matoimaru=>ContactStyle.Steel,_=>ContactStyle.None },
            "CrossbowBolt" when id==(int)CrossbowKind.Provence=>ContactStyle.Violet,
            "CrossbowBolt" when id==(int)CrossbowKind.Schwarz=>p.ai[1]==3?ContactStyle.Eclipse:ContactStyle.Red,
            "PhalanxWave" when id==1=>ContactStyle.Dune,
            "PhalanxWave" when id==2=>ContactStyle.Prism,
            "LinGlassShard"=>ContactStyle.Prism,
            "AstraSwordSlash"=>ContactStyle.Solar,
            "MostimaDetonation"=>ContactStyle.Dial,
            "CrusherHeldBlade" or "CrusherWave" or "CrusherUpheaval"=>(CrusherKind)(id%4) switch{
                CrusherKind.Ulpianus=>ContactStyle.Abyss,CrusherKind.Hoederer=>ContactStyle.Ember,
                CrusherKind.WindChimes=>ContactStyle.Jade,_=>ContactStyle.None },
            "UlpianusAnchorExplosion" or "UlpianusAnchorThrow"=>ContactStyle.Abyss,
            "SkyfireImpact" or "SkyfireMeteor"=>ContactStyle.Lava,
            "SurtrLaevatain_Proj" or "LaevatainTwilightPillar"=>ContactStyle.Brand,
            "TyphonAstralShot" when id is 0 or 2=>ContactStyle.Amethyst,
            "GitanoBurst"=>ContactStyle.Cards,
            "DelayedArts"=>id==1?ContactStyle.Cards:id==2?ContactStyle.Firework:ContactStyle.Lava,
            "TalulahSwing" or "TalulahImpact"=>ContactStyle.Cinder,
            "LeonhardtDetonation"=>ContactStyle.Firework,
            "HellagurOdachiSwing"=>p.ai[1]==2?ContactStyle.Cross:ContactStyle.Moon,
            "LordThornsSwing" when id==7=>ContactStyle.Snow,
            "SilverAshMacaw"=>ContactStyle.Snow,
            "HoolheyakWindBolt" or "HoolheyakSmallVortex" or "HoolheyakTravelingCyclone"=>ContactStyle.Gale,
            "UtageKatanaSwing"=>p.ai[1]==4?ContactStyle.Dusk:ContactStyle.Draw,
            _=>ContactStyle.None
        };
    }
    public override void OnSpawn(Projectile p,IEntitySource source)
    {
        if(Main.dedServ || p.ModProjectile?.Mod!=Mod || (uint)p.owner>=Main.maxPlayers) return;

        classic = source switch
        {
            EntitySource_ItemUse use => global::ArknightsMod.Content.Projectiles.OperatorGrip.Mode(use.Item) != global::ArknightsMod.Content.Projectiles.Grip.None,
            EntitySource_Parent { Entity: Projectile parent } => parent.GetGlobalProjectile<WeaponLightEvents>().classic,
            _ => global::ArknightsMod.Content.Projectiles.OperatorGrip.Mode(Main.player[p.owner].HeldItem) != global::ArknightsMod.Content.Projectiles.Grip.None
        };
        if (classic) return;
        // The tactical actor queues these projectiles during the wind-up.
        if (DeferredMuzzle(p) && global::ArknightsMod.Content.OperatorSupport.OperatorWeaponRuntime.Performance(p.owner) != null)
            return;
        EmitMuzzle(p);
    }
    internal static bool DeferredMuzzle(Projectile p) => p.ModProjectile?.Name is
        "FiammettaGrenade" or "FiammettaMortarShell" or "FiammettaScorchingShell" or "TyphonAstralShot";
    internal void EmitMuzzle(Projectile p)
    {
        string type=p.ModProjectile.Name;
        if(type is not ("FiammettaGrenade" or "FiammettaMortarShell" or "FiammettaScorchingShell"
            or "MeteoriteShell" or "ChargedOperatorShot" or "CrossbowBolt" or "TyphonAstralShot"
            or "DelayedArts" or "HoolheyakWindBolt" or "PhalanxWave"
            or "MostimaDetonation" or "AstraSwordSlash")) return;
        var kind=Profile(p);
        if(kind==ContactStyle.None) return;
        Player owner=Main.player[p.owner];
        Vector2 point=p.Center,axis=p.velocity;
        if(type is "DelayedArts" or "MostimaDetonation" or "PhalanxWave")
        {
            axis=(p.Center-owner.MountedCenter).SafeNormalize(new Vector2(owner.direction,-1));
            point=owner.MountedCenter+(type=="PhalanxWave"?
                (kind==ContactStyle.Dune?new Vector2(42*owner.direction,-35):new Vector2(0,-45)):axis*36);
        }
        OperatorContactLight.Emit(kind,point,axis,p.owner);
    }
    public override void OnHitNPC(Projectile p,NPC target,NPC.HitInfo hit,int damageDone)
    {
        if(Main.dedServ || damageDone<=0) return;
        var kind=Profile(p);
        if(kind==ContactStyle.None) return;
        Vector2 point=target.Hitbox.ClosestPointInRect(p.Center);
        if(target.width<85 && target.height<120) point=Vector2.Lerp(target.Center,point,.26f);
        OperatorContactLight.Emit(kind,point,p.velocity,p.owner,target.whoAmI);
    }
}
