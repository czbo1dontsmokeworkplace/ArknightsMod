using System;
using System.Linq;
using ArknightsMod.Players;
using ArknightsMod.Systems.Gameplay.Skill;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Sniper.Ranged1218;

internal static class RangedFx1218
{
    internal static readonly Color[] Colors = [new(245,103,49),new(109,194,239),new(231,142,93),new(194,235,255),new(249,191,102),new(255,131,187),new(102,204,189),new(249,109,82)];
    private static readonly Texture2D[] WeaponTextures = new Texture2D[8];
    private static readonly Texture2D[,] Textures = new Texture2D[8,7];
    internal static readonly string Art = "ArknightsMod/Content/Items/Weapons/Sniper/Ranged1218/Art/";
    internal static Vector2 Aim(Player p) => (Main.MouseWorld-p.MountedCenter).SafeNormalize(Vector2.UnitX*p.direction);
    internal static void Sound(string basename,Vector2 at,float volume=.65f)
    {
        if(Main.dedServ||string.IsNullOrEmpty(basename))return;
        string path="ArknightsMod/Sounds/Weapons1218/"+basename;
        if(ModContent.HasAsset(path)) SoundEngine.PlaySound(new SoundStyle(path){Volume=volume,MaxInstances=3},at);
    }
    internal static void Draw(int route,int art,Vector2 at,Vector2 dim,float angle,Color color,float progress=-1f)
    {
        if(Main.dedServ||dim.X<=0||dim.Y<=0||!float.IsFinite(dim.X)||!float.IsFinite(dim.Y)||!float.IsFinite(angle)||!float.IsFinite(at.X)||!float.IsFinite(at.Y))return;
        dim=Vector2.Min(dim,new Vector2(960,300));
        Texture2D t=Textures[route,art]??=ModContent.Request<Texture2D>(Art+$"A{route}_{art}",ReLogic.Content.AssetRequestMode.ImmediateLoad).Value;
        var (cols,rows)=Grid(route,art);
        Rectangle? src=null;
        if(cols*rows>1)
        {
            int n=progress<0f?(art==0?0:(int)(Main.GameUpdateCount/4)%(cols*rows)):
                Math.Clamp((int)(progress*cols*rows),0,cols*rows-1);
            int w=t.Width/cols,h=t.Height/rows;
            src=new Rectangle(n%cols*w,n/cols*h,w,h);
        }
        Vector2 size=src.HasValue?src.Value.Size():t.Size();
        Main.EntitySpriteDraw(t,at-Main.screenPosition,src,color,angle,size*.5f,dim/size,SpriteEffects.None);
    }
    private static (int,int) Grid(int route,int art)=>(route,art) switch
    {
        (0,4) or (2,4) or (6,4)=>(4,4),
        (2,0) or (4,0) or (6,2)=>(2,2),
        (2,2)=>(3,3),(3,5)=>(1,3),(5,4)=>(1,4),(6,0)=>(1,2),
        _=>(1,1)
    };
    internal static void DrawWeapon(int route,Vector2 at,Vector2 dim,float angle,Color color)
    {
        if(Main.dedServ)return;
        Texture2D tx=WeaponTextures[route]??=ModContent.Request<Texture2D>(Art+"Weapon"+route,ReLogic.Content.AssetRequestMode.ImmediateLoad).Value;
        Main.EntitySpriteDraw(tx,at-Main.screenPosition,null,color,angle,tx.Size()*.5f,dim/tx.Size(),SpriteEffects.None);
    }
    // Grip and muzzle share a single pivot so recoil cannot detach the sprite from the firing hand.
    private static Player.CompositeArmStretchAmount Extension(float recoil) =>
        recoil>3 ? Player.CompositeArmStretchAmount.ThreeQuarters : Player.CompositeArmStretchAmount.Full;
    internal static void Brace(Player owner,float angle,float recoil)
    {
        owner.SetCompositeArmFront(true,Extension(recoil),angle*owner.gravDir-MathHelper.PiOver2);
    }
    internal static Vector2 Grip(Player owner,float angle,float recoil) =>
        FirearmMount.Hand(owner,angle,Extension(recoil));
    private static FirearmMount Mount(int route) => route switch
    {
        0 => new(18, 29, 54, 18, 48f / 55),
        1 => new(13, 22, 65, 10, 54f / 65),
        2 => new(17, 22, 64, 9, 61f / 64),
        3 => new(14, 15, 54, 13, 45f / 55),
        _ => new(26, 22, 65, 8, 49f / 66)
    };
    internal static Vector2 Bore(Player owner, Vector2 dir, int route) =>
        Mount(route).Tip(Grip(owner, dir.ToRotation(), 0), dir.ToRotation(), (dir.X < 0 ? -1 : 1) * owner.gravDir < 0);
    internal static Vector2 RosaBore(Player owner,Vector2 dir) => Bore(owner,dir,1);
    internal static void Held(Player owner,int route,Vector2 aim,float lift,float recoil,float tension=0)
    {
        var tex=WeaponTextures[route]??=ModContent.Request<Texture2D>(Art+"Weapon"+route,ReLogic.Content.AssetRequestMode.ImmediateLoad).Value;
        float sign=aim.X<0?-1:1, angle=aim.ToRotation()-sign*owner.gravDir*lift;
        bool flip=sign*owner.gravDir<0;
        var mount=Mount(route);
        Vector2 pivot=Grip(owner,angle,recoil);
        Vector2 forward=angle.ToRotationVector2();
        Vector2 side=new(-forward.Y,forward.X);
        if(route is 0 or 3) BowLimbs(pivot,forward,side,route==0,tension);
        Main.EntitySpriteDraw(tex,pivot-Main.screenPosition,null,Color.White,angle,mount.Origin(tex,flip),mount.Scale,
            flip?SpriteEffects.FlipVertically:SpriteEffects.None);
        if(route==1) Reel(pivot+forward*8+side*(flip?-3:3),angle+tension*3f);
    }
    private static void Bar(Vector2 a,Vector2 b,float width,Color color)
    {
        Vector2 v=b-a;
        Main.EntitySpriteDraw(TextureAssets.MagicPixel.Value,a-Main.screenPosition,new Rectangle(0,0,1,1),color,
            v.ToRotation(),new Vector2(0,.5f),new Vector2(v.Length()+.45f,width),SpriteEffects.None);
    }
    private static void BowLimbs(Vector2 grip,Vector2 forward,Vector2 side,bool heavy,float tension)
    {
        var edge=new Color(36,28,39);
        var plate=heavy?new Color(172,37,36):new Color(118,129,149);
        var bright=heavy?new Color(251,88,56):new Color(203,227,242);
        Vector2 block=grip+forward*(heavy?23:18);
        Vector2 notch=block-forward*(8+14*tension);
        for(int sign=-1;sign<=1;sign+=2)
        {
            Vector2 up=side*sign;
            Vector2 hinge=block-forward*(4+3*tension)+up*(heavy?15:9);
            Vector2 end=hinge-forward*(8+tension*4)+up*(heavy?10:5);
            Bar(end,notch,1.2f,new Color(205,202,208));
            float size=heavy?5:3;
            Bar(block,hinge,size+2,edge); Bar(hinge,end,size+1,edge);
            Bar(block,hinge,size,plate); Bar(hinge,end,size-1,plate);
            Bar(block+forward*2,hinge+forward*2,1.25f,bright);
            Bar(hinge+forward, end+forward,1,bright);
            Bar(end-forward*2,end+forward*3,3.3f,edge);
            Bar(hinge-up,hinge+up,2.3f,new Color(251,192,89));
        }
    }
    private static void Reel(Vector2 center,float angle)
    {
        Color brass=new(232,180,51);
        Vector2 prev=center+angle.ToRotationVector2()*7;
        for(int i=1;i<=12;i++)
        {
            Vector2 next=center+(angle+i*MathHelper.TwoPi/12).ToRotationVector2()*7;
            Bar(prev,next,2,brass);
            if(i%3==0)Bar(next,center,1.3f,brass);
            prev=next;
        }
        Bar(center-Vector2.UnitX,center+Vector2.UnitX,3,Color.White);
    }
    internal static void Tether(int route,int art,Vector2 a,Vector2 b,float width,Color color)
    {
        Vector2 v=b-a;float dist=v.Length();
        if(!float.IsFinite(dist)||dist<.05f)return;
        // Camera jumps, teleports or reused slots must not stretch the last cable/trail across the screen.
        const float MaxRibbon=960f;
        if(dist>MaxRibbon)
        {
            if(dist>MaxRibbon+80f)return;
            a=b-v*(MaxRibbon/dist);
            color*=1f-(dist-MaxRibbon)/80f;dist=MaxRibbon;
        }
        Draw(route,art,(a+b)*.5f,new(dist,MathF.Min(width,65f)),v.ToRotation(),color);
    }
    internal static Color Glow(Color c,float power) { c.A=0;return c*power; }
    internal static NPC Find(Vector2 center,float range,bool heavy=false,int avoid=-1,Vector2? origin=null)
    {
        NPC result=null; float best=float.MaxValue;
        foreach(NPC n in Main.ActiveNPCs)
        {
            if(n.whoAmI==avoid||!n.CanBeChasedBy()||Vector2.DistanceSquared(n.Center,center)>range*range)continue;
            if(origin is Vector2 o&&!Collision.CanHitLine(o,1,1,n.Center,1,1))continue;
            float w=WeightClass(n);
            float score=Vector2.DistanceSquared(n.Center,center)-(heavy?w*(range*range+1f):0f);
            if(score<best){best=score;result=n;}
        }
        return result;
    }
    internal static int WeightClass(NPC n)=>n.boss?3:n.knockBackResist<=.25f?2:n.knockBackResist<=.6f?1:0;
    internal static int Epoch(NPC n)=>n.GetGlobalNPC<RangedToken1218>().Epoch;
    internal static int Dmg(int damage,float scale)=>Math.Max(1,(int)MathF.Round(damage*scale));
    internal static void Flash(IEntitySource s,int owner,Vector2 at,int route,int mode,float angle)
        =>Projectile.NewProjectile(s,at,Vector2.Zero,ModContent.ProjectileType<RangedFxPulse1218>(),0,0,owner,route,mode,angle);
}
public sealed class RangedToken1218:GlobalNPC
{
    private static int next;
    public override bool InstancePerEntity=>true;
    internal int Epoch;
    public override void OnSpawn(NPC npc,IEntitySource source){Epoch=unchecked(++next);MarkTime=RootTime=SluggishTime=ColdshotSlow=0;}
    internal int MarkTime,RootTime,SluggishTime,ColdshotSlow;
    public override void PostAI(NPC npc)
    {
        if(ColdshotSlow<=0)return;
        ColdshotSlow--;
        if(npc.boss || npc.knockBackResist<=.01f || npc.realLife>=0)return;
        // Scale the displacement once. Do not multiply the AI's velocity every tick.
        Vector2 back=npc.velocity*-.8f;
        if(npc.noGravity==false)back.Y=0;
        if(npc.noTileCollide || !Collision.SolidCollision(npc.position+back,npc.width,npc.height))
            npc.position+=back;
    }
    public override void ResetEffects(NPC npc)
    {
        if(MarkTime>0)MarkTime--;
        if(RootTime>0){RootTime--; if(!npc.boss && npc.knockBackResist>.01f) npc.velocity.X=0;}
        if(SluggishTime>0){SluggishTime--; if(!npc.boss && npc.knockBackResist>.01f) npc.velocity*=.78f;}
    }
    public override bool PreAI(NPC npc)
    {
        if(RootTime<=0||npc.boss||npc.knockBackResist<=.01f)return true;
        npc.velocity=Vector2.Zero;return false;
    }
    public override void ModifyIncomingHit(NPC npc,ref NPC.HitModifiers modifiers)
    {
        if(MarkTime>0)modifiers.Defense*=.7f;
    }
}
public abstract class RangedRoute1218:ExpansionWeaponBase
{
    protected abstract int Route {get;}
    protected abstract int Icon {get;}
    protected abstract int[] Attack {get;}
    protected override int[] EliteDamage=>Attack;
    public override string Texture=>RangedFx1218.Art+"Weapon"+Route;
    protected virtual int Interval=>24;
    protected virtual int Rarity=>ItemRarityID.Orange;
    public override void SetDefaults()
    {
        Item.width=36;Item.height=28;Item.damage=Attack[0];Item.DamageType=DamageClass.Ranged;Item.noMelee=Item.noUseGraphic=true;
        Item.useStyle=ItemUseStyleID.Shoot;Item.useTime=Item.useAnimation=Interval;Item.shoot=ModContent.ProjectileType<SiegeShot1218>();
        Item.shootSpeed=17;Item.knockBack=3;Item.autoReuse=true;Item.rare=Rarity;Item.value=Item.sellPrice(gold:4);
    }
    internal int Active(Player p)
    {
        WeaponPlayer w=p.GetModPlayer<WeaponPlayer>();
        return w.SkillActive&&w.CurrentSkill?.Key.Item==Name?w.Skill:-1;
    }
    internal bool HasSkill(Player p,int skill)
    {
        WeaponPlayer w=p.GetModPlayer<WeaponPlayer>();return !w.SkillRecoveryBlocked&&w.CurrentSkill?.Key.Item==Name&&w.Skill==skill&&w.StockCount>0&&!w.SkillActive;
    }
    internal static void Spend(WeaponPlayer w)
    {
        w.DelStockCount();w.SkillTimer=0;
    }
    internal static void Activate(WeaponPlayer w,bool automaticEnd)
    {
        Spend(w);w.CurrentSkill.AutoUpdateActive=automaticEnd;w.SkillActive=true;
    }
    internal static void AwardAttackCharge(Player p)
    {
        WeaponPlayer w=p.GetModPlayer<WeaponPlayer>();
        if(p.HeldItem.ModItem is RangedRoute1218 item && w.CurrentSkill?.Key.Item==item.Name &&
            w.CurrentSkill.ChargeType==SkillChargeType.Attack&&!w.SkillActive)
            w.OffensiveRecovery();
    }
    internal void Recipe(int baseItem,int ingredient,int count,int station=TileID.Anvils)
        =>CreateRecipe().AddIngredient(baseItem).AddIngredient(ingredient,count).AddTile(station).Register();
}
public sealed class RangedFxPulse1218:ModProjectile
{
    public override string Texture=>"Terraria/Images/Projectile_0";
    public override void SetDefaults(){Projectile.width=Projectile.height=2;Projectile.timeLeft=27;Projectile.tileCollide=false;Projectile.hide=false;}
    public override bool? CanDamage()=>false;
    public override bool ShouldUpdatePosition()=>false;
    public override bool PreDraw(ref Color lightColor)
    {
        int r=(int)Projectile.ai[0],mode=(int)Projectile.ai[1];
        float t=1f-Projectile.timeLeft/27f,angle=Projectile.ai[2],opacity=(1f-t)*(1f-t);
        Vector2 c=Projectile.Center;Color col=RangedFx1218.Colors[r];
        Vector2 axis=angle.ToRotationVector2(), side=new(-axis.Y,axis.X);
        if(r==2){ColdshotLight.Pulse(c,angle,mode,t);return false;}
        float u=1-opacity;
        if(mode==0)
        {
            if(r>=5)
                CombatLight.Arc(c,angle,18+21*u,13+12*u,-1.55f,3.1f,5,col,.65f*opacity);
            else
            {
                float length=r==0?46:r==1?39:r==2?31:r==3?27:36;
                CombatLight.Spot(c+axis*8,length+14,16,angle,col,opacity*.66f);
                CombatLight.Beam(c,c+axis*length*(1-t),4,Color.White,opacity*.9f);
                for(int i=-1;i<=1;i+=2)
                    CombatLight.Beam(c+axis*3,c+axis*(length*.47f)+side*(i*(5+u*12)),2.7f,col,opacity*.82f);
            }
        }
        else
        {
            float radius=(mode>=3?60:28)*(.34f+.81f*u);
            if(mode>=4 && r==4)
            {
                if(mode==6)
                {
                    for(int j=0;j<4;j++)
                        CombatLight.Arc(c,.44f*j+.54f,radius,radius*.49f,j*1.2f,3.8f,4,col,.94f*opacity);
                }
                else
                {
                    int rays=mode==8?7:4;
                    for(int j=0;j<rays;j++)
                    {
                        Vector2 ray=axis.RotatedBy((j-(rays-1)*.5f)*.49f);
                        float d=radius*(j%2==0?.82f:1.22f);
                        CombatLight.Beam(c+ray*(d*.46f),c+ray*d,4,col,opacity);
                        CombatLight.Glint(c+ray*d,angle,.24f*d,col,opacity);
                    }
                }
                CombatLight.Glint(c,angle+.28f,radius*1.52f,col,opacity);
            }
            else if(r==1 || r==3) // Harpoon teeth and a separate cold fracture.
            {
                for(int j=0;j<3;j++)
                {
                    Vector2 dir=axis.RotatedBy((j-1)*.66f);
                    CombatLight.Beam(c+dir*4,c+dir*radius,4-j*.53f,col,opacity*.91f);
                    CombatLight.Beam(c+dir*radius,c+dir*radius*.69f+side*4,2,Color.White,opacity*.63f);
                }
            }
            else if(r==0||r==2||r==4)
            {
                CombatLight.Arc(c,angle,radius*.5f,radius,-1.9f,3.8f,6,col,opacity*.84f);
                CombatLight.Glint(c,angle+.32f,radius*1.35f,col,opacity*.81f);
            }
            else
            {
                for(int j=0;j<(r==7?3:2);j++)
                    CombatLight.Arc(c,angle+t*3+j*2.4f,radius,radius*(r==6?.41f:.8f),-.85f,2.4f,4,col,opacity*.85f);
            }
            RangedFx1218.Draw(r,mode>=3?4:2,c,new Vector2(radius*1.4f,radius),angle+t*.7f,RangedFx1218.Glow(col,opacity*.46f),t);
        }
        return false;
    }
}

