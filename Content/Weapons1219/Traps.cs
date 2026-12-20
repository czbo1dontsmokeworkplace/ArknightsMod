using System;
using ArknightsMod.Players;
using ArknightsMod.Content.Items.Weapons;
using ArknightsMod.Content.Items.Material;
using ArknightsMod.Content.Tiles.Infrastructure;
using ArknightsMod.Content.OperatorSupport;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Weapons1219;


public sealed class FieldState : ModPlayer
{
    private readonly int[] stock = [0,8,3,8];
    internal int Rounds, Bonus;
    private bool pressed;
    private int castTime,castFamily;
    private Vector2 castTarget;
    private void Reach(Vector2 destination,int family)
    {
        castTime=7;
        castFamily=family;
        castTarget=destination;
    }
    public override void PreUpdate()
    {
        if(!Main.mouseRight)pressed=false;
    }
    internal void TryPlace(FieldWeapon item)
    {
        if(pressed)return;
        pressed=true;
        PlaceOrFire(item,Main.MouseWorld);
    }
    internal static int Cap(int f)=>f==2?4:10;
    internal int Count(int f)=>stock[f];
    public override void PostUpdate()
    {
        if(Player.HeldItem.ModItem is not DorothyResonator)Bonus=0;
        if(castTime<=0)return;
        castTime--;
        if(Player.HeldItem.ModItem is not FieldWeapon item || item.Family!=castFamily || Player.CCed)
        {castTime=0;return;}
        Vector2 dir=(castTarget-Player.MountedCenter).SafeNormalize(Vector2.UnitX*Player.direction);
        int face=dir.X<0?-1:1;
        Player.ChangeDir(face);
        Player.SetCompositeArmFront(true,Player.CompositeArmStretchAmount.Full,dir.ToRotation()-MathHelper.PiOver2);
    }
    public override void UpdateDead(){Bonus=Rounds=0;}
    internal void Supply(FieldWeapon item)
    {
        var w=Player.GetModPlayer<WeaponPlayer>();
        if(w.CurrentSkill?.Key.Item==item.Name)Refill(item,w);
    }
    private void Refill(FieldWeapon item, WeaponPlayer w)
    {
        int f=item.Family;
        if(stock[f]>=Cap(f) || w.StockCount<=0 || w.SkillRecoveryBlocked)return;
        stock[f]++; w.DelStockCount();
    }
    internal void AutoPlace(FieldWeapon item,NPC target)
    {
        float sign=Math.Sign(Player.Center.X-target.Center.X);
        // Only the autonomous operator needs to find a floor.
        Point tile=(target.Bottom+new Vector2(sign*(target.width*.5f+42),-12)).ToTileCoordinates();
        if(!WorldGen.InWorld(tile.X,tile.Y,12))return;
        for(int y=tile.Y;y<=tile.Y+7;y++)
        {
            if(!WorldGen.SolidOrSlopedTile(tile.X,y) && !(Main.tile[tile.X,y].HasUnactuatedTile && Main.tileSolidTop[Main.tile[tile.X,y].TileType]))continue;
            PlaceOrFire(item,new Vector2(tile.X*16+8,y*16-9));
            return;
        }
    }
    private void PlaceOrFire(FieldWeapon item,Vector2 at)
    {
        int f=item.Family,mode=Math.Max(1,item.Mode(Player));
        int owner=Player.whoAmI;
        if(owner!=Main.myPlayer || !Player.WithinRange(at,650))return;
        int live=0;
        foreach(var m in Main.ActiveProjectiles)
        {
            if(m.owner!=owner || m.ModProjectile is not FieldTrap trap || m.ai[0]!=f)continue;
            live++;
            if(f!=2 || !m.WithinRange(at,34))continue;
            if(!trap.Ready)return;
            Reach(m.Center,f);
            if(m.ai[1]==2)
            {
                foreach(var b in Main.ActiveProjectiles)
                    if(b.owner==owner && b.ModProjectile is FieldTrap other && b.ai[0]==2 && b.ai[1]==2 && other.Ready)
                        other.Prime(1);
            }
            else trap.Prime(1);
            return;
        }
        if(stock[f]<=0 || live>=Cap(f))return;
        Point tile=at.ToTileCoordinates();
        if(!WorldGen.InWorld(tile.X,tile.Y,12))return;
        // Place at the cursor, even in midair. A click on the floor rests on its surface.
        if(Collision.SolidCollision(at-new Vector2(9,8),18,16))
        {
            int floor=WorldGen.SolidOrSlopedTile(tile.X,tile.Y)?tile.Y:tile.Y+1;
            if(!WorldGen.SolidOrSlopedTile(tile.X,floor))return;
            at.Y=floor*16-9;
            if(Collision.SolidCollision(at-new Vector2(9,8),18,16) || !Player.WithinRange(at,650))return;
        }
        foreach(var n in Main.ActiveNPCs)
            if(FieldDraw.Hostile(n) && FieldDraw.Touches(n,at,14))return;
        foreach(var m in Main.ActiveProjectiles)
            if(m.ModProjectile is FieldTrap && m.WithinRange(at,32))return;
        int i=Projectile.NewProjectile(Player.GetSource_ItemUse(item.Item),at,Vector2.Zero,
            ModContent.ProjectileType<FieldTrap>(),Player.GetWeaponDamage(item.Item),1,owner,f,mode,
            FieldWeapon.Rank(Player.GetModPlayer<WeaponPlayer>()));
        if(i>=Main.maxProjectiles)return;
        stock[f]--;
        Reach(at,f);
        SoundEngine.PlaySound(SoundID.Item37 with {Volume=.55f},at);
    }
    internal void GravitySweep(Player p,int rank)
    {
        foreach(var n in Main.ActiveNPCs)
        {
            if(!FieldDraw.Hostile(n)|| n.boss || n.realLife>=0 || !n.WithinRange(p.Center,510))continue;
            bool air=n.noGravity;
            int time=FieldDraw.Ticks(Ranks.Stat(6,2,rank,air?"ground_bound":"levitate"));
            n.AddBuff(air?ModContent.BuffType<GroundBound>():ModContent.BuffType<GravityLift>(),time);
            FieldDraw.Burst(n.Center,6,46,1);
        }
    }
}

public sealed class FieldTrap : ModProjectile
{
    public override string Texture=>"Terraria/Images/Item_"+ItemID.LandMine;
    int F=>(int)Projectile.ai[0];
    int Mode=>(int)Projectile.ai[1];
    int Rank=>(int)Projectile.ai[2];
    int Age=>(int)Projectile.localAI[0];
    int Delay=>F==2?FieldDraw.Ticks(8):12;
    internal bool Ready=>Age>=Delay && countdown==0;
    int countdown;
    public override void SetDefaults()
    {
        Projectile.width=26;Projectile.height=18; Projectile.timeLeft=600;
        Projectile.tileCollide=false;Projectile.ignoreWater=true;Projectile.penetrate=-1;
        Projectile.DamageType=DamageClass.Summon;
        Projectile.minionSlots=0;Projectile.netImportant=true;
    }
    public override bool? CanDamage()=>false;
    internal void Prime(int frames)
    {
        if(countdown==0)countdown=frames;
    }
    public override void AI()
    {
        Player player=Main.player[Projectile.owner];
        if(!player.active || player.dead){Projectile.Kill();return;}
        if(player.HeldItem.ModItem is FieldWeapon held && held.Family==F)Projectile.timeLeft=601;
        Projectile.localAI[0]++;
        if(Age==1)FieldDraw.Burst(Projectile.Center,F,20,1);
        if(Age==Delay)FieldDraw.Burst(Projectile.Center,F,24,1);
        if(Projectile.owner!=Main.myPlayer)return;
        if(countdown>0)
        {
            if(--countdown==0)Detonate(-1);
            return;
        }
        if(F==2 || !Ready)return;
        foreach(var n in Main.ActiveNPCs)
            if(FieldDraw.Hostile(n)&&FieldDraw.Touches(n,Projectile.Center,23))
            {
                Detonate(n.whoAmI);
                break;
            }
    }
    private void Detonate(int target)
    {
        var state=Main.player[Projectile.owner].GetModPlayer<FieldState>();
        int damage=(int)Math.Max(1,Projectile.damage*Ranks.Stat(F,Mode,Rank,"atk_scale")*
            (F==3?1+.02f*state.Bonus:1));
        if(F==3)
        {
            state.Bonus=Math.Min(12,state.Bonus+1);
            if(Mode==3)
                foreach(var m in Main.ActiveProjectiles)
                    if(m.owner==Projectile.owner && m.ModProjectile is FieldTrap other && m.ai[0]==3 &&
                       m.ai[1]==3 && m!=Projectile && m.WithinRange(Projectile.Center,FieldPulse.Radius(3,3)))
                        other.Prime(FieldDraw.Ticks(2));
        }
        FieldPulse.Spawn(Projectile,Projectile.Center,F,Mode,Rank,damage,
            F==1 || F==3&&Mode==1?target:-1);
        Projectile.Kill();
    }
    public override bool PreDraw(ref Color lightColor)
    {
        int id=F switch {1=>ItemID.LandMine,2=>ItemID.Detonator,_=>ItemID.MechanicalLens};
        Main.instance.LoadItem(id);
        Texture2D texture=TextureAssets.Item[id].Value;
        float fade=Math.Min(1,Projectile.timeLeft/36f);
        var c=FieldDraw.Hue(F);
        Vector2 at=Projectile.Center;
        float glow=Ready?.62f+.15f*MathF.Sin(Age*.09f):.23f;
        CombatLight.Spot(at,57,20,0,c,glow*fade);
        Main.EntitySpriteDraw(texture,at+new Vector2(0,9)-Main.screenPosition,null,
            Color.Lerp(lightColor,Color.White,.75f)*fade,0,new Vector2(texture.Width/2,texture.Height),
            27f/Math.Max(texture.Width,texture.Height),SpriteEffects.None);
        CombatLight.Arc(at+new Vector2(0,6),0,19,5,0,MathHelper.TwoPi*Math.Min(1,Age/(float)Delay),4,c,fade*.9f);
        if(Ready)CombatLight.Glint(at-new Vector2(0,7),0,13,c,glow*fade);
        return false;
    }
}
