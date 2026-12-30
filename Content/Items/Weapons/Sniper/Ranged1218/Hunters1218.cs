using System;
using System.IO;
using Terraria.ModLoader.IO;
using ArknightsMod.Common.UI.HeadBars;
using ArknightsMod.Content.Items.Weapons.Sniper.Exusiai;
using ArknightsMod.Players;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Sniper.Ranged1218;

public sealed class HunterState1218 : ModPlayer
{
    // Sandbeast deployment is player-wide. Ammo and reload belong to the item.
    internal int RayZoneCooldown;
    internal int VolleySlot = -1;
    internal bool RayKill;
    public override void PostUpdate()
    {
        if (RayZoneCooldown > 0) RayZoneCooldown--;
    }
    public override void UpdateDead()
    {
        RayZoneCooldown = 0;
        RayKill = false;
    }
}

internal sealed class HunterMagazine
{
    internal int Loaded = -1, LoadTick, Duration, Rest, Extra, Bonus;
    internal ulong ColdshotReadyAt;
    internal bool Filling => Duration > 0;
    internal float Progress => Filling ? LoadTick / (float)Duration : 0f;
    internal HunterMagazine Copy() => (HunterMagazine)MemberwiseClone();

    internal void Restore(int rounds, int tick, int duration, int bonus, int extra, int capacity)
    {
        Extra = Math.Clamp(extra, 0, 2);
        Bonus = Math.Clamp(bonus, 0, 2);
        Loaded = Math.Clamp(rounds, 0, capacity + Extra);
        Duration = Math.Clamp(duration, 0, 72);
        if (Loaded == 0 && Duration == 0) Duration = Hunter1218.Cycle;
        LoadTick = Math.Clamp(tick, 0, Math.Max(0, Duration - 1));
    }
}

public abstract class Hunter1218 : RangedRoute1218
{
    private HunterMagazine chamber = new();
    private ulong lastTick = ulong.MaxValue;
    internal int Capacity => 8;
    internal int Index => Route;
    internal const int Cycle = 48;
    private int ReloadTime(Player p) => Route == 2 && Active(p) == 1 ? 72 :
        Route == 4 && Active(p) == 2 ? 12 : Cycle;
    internal static int Gap(int route, int mode) => mode == 5 ? 10 : 16;
    protected override int Interval => 10;
    public override bool AltFunctionUse(Player p) => Route == 4;
    internal bool Reloading => chamber.Filling;
    internal HunterMagazine Magazine(Player p)
    {
        if (chamber.Loaded < 0) chamber.Loaded = Capacity;
        return chamber;
    }

    public override ModItem Clone(Item item)
    {
        var copy = (Hunter1218)base.Clone(item);
        copy.chamber = chamber.Copy();
        copy.lastTick = ulong.MaxValue;
        return copy;
    }
    public override void SaveData(TagCompound tag)
    {
        base.SaveData(tag);
        tag["HunterRounds"] = chamber.Loaded < 0 ? Capacity : chamber.Loaded;
        tag["HunterTick"] = chamber.LoadTick;
        tag["HunterDuration"] = chamber.Duration;
        tag["HunterBonus"] = chamber.Bonus;
        tag["HunterExtra"] = chamber.Extra;
    }
    public override void LoadData(TagCompound tag)
    {
        base.LoadData(tag);
        chamber = new();
        chamber.Restore(tag.ContainsKey("HunterRounds") ? tag.GetInt("HunterRounds") : Capacity,
            tag.GetInt("HunterTick"), tag.GetInt("HunterDuration"), tag.GetInt("HunterBonus"),
            tag.GetInt("HunterExtra"), Capacity);
    }
    public override void NetSend(BinaryWriter w)
    {
        base.NetSend(w);
        w.Write((byte)(chamber.Loaded < 0 ? Capacity : chamber.Loaded));
        w.Write((byte)chamber.LoadTick);
        w.Write((byte)chamber.Duration);
        w.Write((byte)chamber.Bonus);
        w.Write((byte)chamber.Extra);
    }
    public override void NetReceive(BinaryReader r)
    {
        base.NetReceive(r);
        chamber.Restore(r.ReadByte(), r.ReadByte(), r.ReadByte(), r.ReadByte(), r.ReadByte(), Capacity);
    }

    private void BeginReload(Player p)
    {
        chamber.Duration = ReloadTime(p);
        chamber.LoadTick = 0;
        p.GetModPlayer<VectorReloadPlayer>().Bind(this);
    }
    public override void UpdateInventory(Player p)
    {
        if (p.whoAmI != Main.myPlayer || p.dead || lastTick == Main.GameUpdateCount) return;
        lastTick = Main.GameUpdateCount;
        if (chamber.Rest > 0) chamber.Rest--;
        if (!Reloading || !ReferenceEquals(p.HeldItem.ModItem, this)) return;
        p.GetModPlayer<VectorReloadPlayer>().Bind(this);
        if (chamber.Rest > 0) return;
        if (++chamber.LoadTick < chamber.Duration) return;
        chamber.Extra = chamber.Bonus;
        chamber.Loaded = Capacity + chamber.Extra;
        chamber.LoadTick = chamber.Duration = chamber.Bonus = 0;
        string sound = Route == 2 ? Active(p) == 1 ? "p_atk_huntrgnrladh" : "p_atk_huntrgnrlad" :
            Route == 3 ? "p_atk_sncrbwrld" : Active(p) == 2 ? "p_atk_sndshotgun_sreload" :
            Active(p) == 1 ? "p_atk_sndshotgun_hreload" : "p_atk_sndshotgun_nreload";
        RangedFx1218.Sound(sound, p.Center, .58f);
    }

    public override bool CanUseItem(Player p)
    {
        if (Reloading || ArknightsKeybinds.SkillActivatePressed(p)) return false;
        if (p.altFunctionUse == 2) return Route == 4 && p.GetModPlayer<HunterState1218>().RayZoneCooldown == 0;
        var mag = Magazine(p);
        return mag.Loaded > 0 && !mag.Filling && mag.Rest == 0 &&
            p.ownedProjectileCounts[ModContent.ProjectileType<HunterVolley1218>()] == 0;
    }

    public override void HoldItem(Player p)
    {
        base.HoldItem(p);
        if (p.selectedItem == 58) UpdateInventory(p);
        if (p.whoAmI != Main.myPlayer || p.dead || p.CCed || p.noItems) return;
        var st = p.GetModPlayer<HunterState1218>();
        var mag = Magazine(p);
        var w = p.GetModPlayer<WeaponPlayer>();
        var src = p.GetSource_ItemUse(Item);
        Vector2 aim = RangedFx1218.Aim(p);
        if (p.ownedProjectileCounts[ModContent.ProjectileType<HunterStance1218>()] == 0)
            Projectile.NewProjectile(src, p.MountedCenter, aim, ModContent.ProjectileType<HunterStance1218>(), 0, 0, p.whoAmI, Route);
        if (Reloading) return;
        if (Route == 4 && st.RayKill && Active(p) != 2) { w.TryAddSP(10); st.RayKill = false; }
        if (w.CurrentSkill?.Key.Item == Name)
        {
            if (Route == 4 && HasSkill(p, 1)) Activate(w, false);
            else if (ArknightsKeybinds.SkillActivatePressed(p) && HasSkill(p, w.Skill))
            {
                if (Route == 2) Activate(w, true);
                if ((Route == 3 && w.Skill == 1) || (Route == 4 && w.Skill == 0))
                {
                    Spend(w);
                    HunterVolley1218.Start(src, p, Route, 5, Route == 3 ? 2 : 1,
                        p.GetWeaponDamage(Item), Item.knockBack, aim);
                }
                if (Route == 4 && w.Skill == 2)
                {
                    Activate(w, true);
                    mag.Rest = 0;
                    if (mag.Loaded < Capacity) BeginReload(p);
                }
                RangedFx1218.Flash(src, p.whoAmI, p.MountedCenter + aim * 22, Route, 2, aim.ToRotation());
            }
        }
    }

    public override bool Shoot(Player p, EntitySource_ItemUse_WithAmmo src, Vector2 position, Vector2 velocity, int type, int damage, float kb)
    {
        if (p.whoAmI != Main.myPlayer || Reloading) return false;
        var st = p.GetModPlayer<HunterState1218>();
        if (p.altFunctionUse == 2)
        {
            if (Route == 4 && st.RayZoneCooldown == 0)
            {
                Vector2 d = Main.MouseWorld - p.Center;
                if (d.LengthSquared() > 850 * 850) d = d.SafeNormalize(Vector2.UnitX) * 850f;
                Projectile.NewProjectile(src, p.Center + d, Vector2.Zero, ModContent.ProjectileType<RaySandZone1218>(),
                    0, 0, p.whoAmI, Active(p) == 1 ? 1 : 0, MathF.Abs(d.X) < 1 ? p.direction : MathF.Sign(d.X));
                st.RayZoneCooldown = Active(p) == 1 ? 540 : 900;
            }
            return false;
        }
        var mag = Magazine(p);
        if (mag.Loaded <= 0 || mag.Rest > 0 || mag.Filling) return false;
        int mode = Active(p) + 1;
        if (Route == 3 && HasSkill(p, 0)) { Spend(p.GetModPlayer<WeaponPlayer>()); mode = 1; }
        // 冰酿的首发及停火一秒后的第一枪享受满阶天赋。只在持有者实际开火时计时。
        if (Route == 2)
        {
            if (Main.GameUpdateCount >= mag.ColdshotReadyAt)
                damage = RangedFx1218.Dmg(damage, 1.30f);
            mag.ColdshotReadyAt = Main.GameUpdateCount + 60;
        }
        mag.Loaded--;
        mag.LoadTick = 0;
        mag.Rest = Cycle;
        if (mag.Loaded == 0) BeginReload(p);
        HunterVolley1218.Start(src, p, Route, mode, 1, damage, kb,
            velocity.SafeNormalize(Vector2.UnitX * p.direction));
        return false;
    }
}

// Keep the same grip between shots. Only the owner creates rounds.
public sealed class HunterStance1218 : ModProjectile
{
    public override string Texture => "Terraria/Images/Projectile_0";
    private int Route => (int)Projectile.ai[0];
    private float progress;
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 2;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.timeLeft = 3;
    }
    public override bool? CanDamage() => false;
    public override bool ShouldUpdatePosition() => false;
    private bool Firing(Player p)
    {
        // ownedProjectileCounts is a tick behind on the last recoil frame.
        // Check the live slot to let the stance resume on that exact frame.
        int i = p.GetModPlayer<HunterState1218>().VolleySlot;
        return Main.projectile.IndexInRange(i) && Main.projectile[i] is { active: true } shot &&
            shot.owner == p.whoAmI && shot.ModProjectile is HunterVolley1218 && (int)shot.ai[0] == Route;
    }
    public override void AI()
    {
        Player p = Main.player[Projectile.owner];
        if (!p.active || p.dead || p.noItems || p.CCed || p.HeldItem.ModItem is not Hunter1218 gun || gun.Index != Route)
        { Projectile.Kill(); return; }
        Projectile.timeLeft = 3;
        Projectile.Center = p.MountedCenter;
        if (p.whoAmI == Main.myPlayer)
        {
            Vector2 aim = RangedFx1218.Aim(p);
            var mag = gun.Magazine(p);
            float load = mag.Progress;
            if (Vector2.DistanceSquared(aim, Projectile.velocity) > .0025f || Math.Abs(load - Projectile.ai[1]) > .09f ||
                (load == 0) != (Projectile.ai[1] == 0))
            {
                Projectile.velocity = aim;
                Projectile.ai[1] = load;
                Projectile.netUpdate = true;
            }
            progress = load;
        }
        else progress = MathHelper.Lerp(progress, Projectile.ai[1], .5f);
        if (Firing(p)) return;
        int sign = Projectile.velocity.X < 0 ? -1 : 1;
        p.ChangeDir(sign);
        float lift = MathF.Sin(progress * MathHelper.Pi);
        Projectile.rotation = Projectile.velocity.ToRotation() - sign * p.gravDir * (.32f * lift);
        RangedFx1218.Brace(p,Projectile.rotation,lift*2);
        p.SetCompositeArmBack(true, lift > .5f ? Player.CompositeArmStretchAmount.Quarter : Player.CompositeArmStretchAmount.ThreeQuarters,
            Projectile.rotation - MathHelper.PiOver2 + (.13f + .47f * lift) * sign);
    }
    public override bool PreDraw(ref Color lc)
    {
        Player p = Main.player[Projectile.owner];
        if (Firing(p) || p.HeldItem.ModItem is not Hunter1218 gun || gun.Index != Route) return false;
        float lift = MathF.Sin(progress * MathHelper.Pi);
        var aim = Projectile.velocity.SafeNormalize(Vector2.UnitX * p.direction);
        RangedFx1218.Held(p, Route, aim, .32f * lift, lift * 2, 1 - lift);
        if (progress > .1f && progress < .8f)
        {
            Vector2 axis = Projectile.rotation.ToRotationVector2();
            Vector2 port = p.MountedCenter + axis * 15 + Vector2.UnitY * p.gravDir * (2 + 13 * (1 - progress));
            CombatLight.Beam(port - axis * 5, port + axis * 4, 3, RangedFx1218.Colors[Route], lift);
        }
        return false;
    }
}


public sealed class ColdshotHunter:Hunter1218
{
    protected override int Route=>2;
    protected override int Icon=>ItemID.OnyxBlaster;
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 141;
    }
    protected override int Rarity=>ItemRarityID.LightRed;
    public override void AddRecipes()=>Recipe(ItemID.OnyxBlaster,ItemID.FrostCore,1,TileID.MythrilAnvil);
}
public sealed class SnowhunterRepeater:Hunter1218
{
    protected override int Route=>3;
    protected override int Icon=>ItemID.IceBow;
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 144;
    }
    protected override int Rarity=>ItemRarityID.Pink;
    public override void AddRecipes()=>Recipe(ItemID.IceBow,ItemID.SoulofMight,12,TileID.MythrilAnvil);
}
public sealed class RayHunter:Hunter1218
{
    protected override int Route=>4;
    protected override int Icon=>ItemID.TacticalShotgun;
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.damage = 214;
    }
    protected override int Rarity=>ItemRarityID.Lime;
    public override void AddRecipes()=>Recipe(ItemID.TacticalShotgun,ItemID.ShroomiteBar,10,TileID.MythrilAnvil);
}
public sealed class HunterGauge1218 : WeaponHeadBar
{
    protected override bool TryGetBar(out HeadBarRequest request)
    {
        request = default;
        if (Player.HeldItem.ModItem is not Hunter1218 gun) return false;
        var mag = gun.Magazine(Player);
        float amount = mag.Filling ? mag.Progress : mag.Loaded / (float)(gun.Capacity + mag.Extra);
        Color color = mag.Filling ? new Color(212, 62, 31) : RangedFx1218.Colors[gun.Index];
        request = new HeadBarRequest(amount, new HeadBarStyle(new Color(16, 18, 27, 224), color,
            mag.Filling ? new Color(255, 171, 90) : Color.Lerp(color, Color.White, .73f)) { FillSmoothing = 1 });
        return true;
    }
}

public sealed class HunterVolley1218:ModProjectile
{
    public override string Texture=>"Terraria/Images/Projectile_0";
    int Route=>(int)Projectile.ai[0];int Mode=>(int)Projectile.ai[1];
    int Count=>(int)Projectile.ai[2];int age;
    internal static void Start(IEntitySource src,Player p,int route,int mode,int count,int damage,float kb,Vector2 aim)
        =>Projectile.NewProjectile(src,p.MountedCenter,aim,ModContent.ProjectileType<HunterVolley1218>(),damage,kb,p.whoAmI,route,mode,count);
    public override void SetDefaults(){Projectile.width=Projectile.height=2;Projectile.tileCollide=false;Projectile.timeLeft=150;}
    public override bool? CanDamage()=>false;
    public override bool ShouldUpdatePosition()=>false;
    internal static string Fire(int r,int m)=>r switch
    {
        2=>m==2?"p_atk_huntrgn_h":"p_atk_huntrgn_n",
        3=>m==5?"p_atk_sncrbw_h":m==1?"p_atk_sncrbwfr_d":"p_atk_sncrbwfr_n",
        _=>m==5?"p_atk_sndshotgun_d":m==3?"p_atk_sndshotgun_s":m==2?"p_atk_sndshotgun_h":"p_atk_sndshotgun_n"
    };
    public override void AI()
    {
        Player p=Main.player[Projectile.owner];
        if(!p.active||p.dead||p.HeldItem.ModItem is not Hunter1218 item||item.Index!=Route){Projectile.Kill();return;}
        p.GetModPlayer<HunterState1218>().VolleySlot = Projectile.whoAmI;
        Vector2 aim=Projectile.velocity.SafeNormalize(Vector2.UnitX*p.direction);
        if(Projectile.owner==Main.myPlayer)
        {
            aim=RangedFx1218.Aim(p);Projectile.velocity=aim;
            if(age%6==0)Projectile.netUpdate=true;
        }
        p.ChangeDir(aim.X < 0 ? -1 : 1);
        Projectile.rotation=aim.ToRotation();
        int gap=Hunter1218.Gap(Route,Mode);int lead=Route==4?Mode==5?7:8:Route==3&&Mode==1?7:3;
        Projectile.Center=RangedFx1218.Bore(p,aim,Route);
        if(age>=lead&&(age-lead)%gap==0&&(age-lead)/gap<Count)
        {
            RangedFx1218.Sound(Fire(Route,Mode),Projectile.Center,.67f);
            if(Projectile.owner==Main.myPlayer)
            {
                int mark=(age-lead)/gap;
                if(Mode!=5 && !(Mode==1&&Route==3&&mark==0))RangedRoute1218.AwardAttackCharge(p);
                var src=Projectile.GetSource_FromThis();
                RangedFx1218.Flash(src,Projectile.owner,Projectile.Center,Route,Route==2&&Mode==2?9:0,Projectile.rotation);
                float mul=Route switch {2=>Mode==2?2.4f:Mode==1?2f:1f,3=>Mode==5?2.20f:Mode==1&&mark==0?2.30f:1f,
                    _=>Mode==5?4.5f:Mode==3?3.3f:Mode==2?2.2f:1f};
                int m=Route==3&&Mode==1&&mark>0?0:Mode;
                Projectile.NewProjectile(src,Projectile.Center,aim*(Route==2?24f:Route==4?21f:17.5f),ModContent.ProjectileType<HunterBolt1218>(),
                    RangedFx1218.Dmg(Projectile.damage,mul),Projectile.knockBack*(Route==4&&m==5?3.5f:1),Projectile.owner,Route,m);
            }
        }
        int prev=age-lead-Math.Min(Count-1,Math.Max(0,(age-lead)/gap))*gap;
        float recoil=Kick(prev,gap)*(Route==2?Mode==2?.26f:.20f:Route==3?.085f:.15f);
        RangedFx1218.Brace(p,Projectile.rotation-recoil*p.direction*p.gravDir,Kick(prev,gap)*(Route==2?7:5));
        p.SetCompositeArmBack(true,Player.CompositeArmStretchAmount.ThreeQuarters,Projectile.rotation-MathHelper.PiOver2+.16f*p.direction);
        if(++age>=lead+gap*Count+4)Projectile.Kill();
    }
    private static float Kick(int elapsed,int gap) =>
        elapsed<=0?0:MathF.Pow(Math.Clamp(1-(elapsed-1)/(float)Math.Min(12,gap),0,1),2);
    public override bool PreDraw(ref Color lc)
    {
        var p=Projectile.Center;Color c=RangedFx1218.Colors[Route];
        int lead=Route==4?Mode==5?7:8:Route==3&&Mode==1?7:3;
        int gap=Hunter1218.Gap(Route,Mode);
        int elapsed=age-1-lead;
        int phase=elapsed<0 ? gap : elapsed-Math.Min(Count-1,elapsed/gap)*gap;
        float kick=Kick(phase,gap);
        RangedFx1218.Held(Main.player[Projectile.owner],Route,Projectile.velocity.SafeNormalize(Vector2.UnitX),
            kick*(Route==2?Mode==2?.26f:.20f:Route==3?.085f:.15f),kick*(Route==2?7:5),1-kick);
        CombatLight.Spot(p,22+kick*19,10+kick*8,Projectile.rotation,c,kick*.63f);
        return false;
    }
}
public sealed class HunterBolt1218:ModProjectile
{
    private RayHunter sourceRifle;
    public override void OnSpawn(IEntitySource source)
    {
        if (Route == 4 && Projectile.owner == Main.myPlayer && !Main.dedServ)
            sourceRifle = Main.player[Projectile.owner].HeldItem.ModItem as RayHunter;
    }
    public override string Texture=>"Terraria/Images/Projectile_0";
    int Route=>(int)Projectile.ai[0];int Mode=>(int)Projectile.ai[1];int age;
    private bool extended;
    public override void SetDefaults(){Projectile.width=16;Projectile.height=11;Projectile.timeLeft=52;Projectile.friendly=true;Projectile.DamageType=DamageClass.Ranged;Projectile.penetrate=1;Projectile.usesLocalNPCImmunity=true;Projectile.localNPCHitCooldown=-1;}
    public override void AI()
    {
        Projectile.rotation=Projectile.velocity.ToRotation();age++;
        Lighting.AddLight(Projectile.Center,RangedFx1218.Colors[Route].ToVector3()*.33f);
        if(Route==4&&!extended)
        {
            // S2/S3 retain their existing unconditional distance extension.
            if(Mode is 2 or 3 && age==39){Projectile.timeLeft+=15;extended=true;}
            else if(Mode<2)
            {
                foreach(Projectile scout in Main.ActiveProjectiles)
                {
                    if(scout.owner!=Projectile.owner||scout.ModProjectile is not RaySandZone1218||
                        Vector2.DistanceSquared(scout.Center,Projectile.Center)>128f*128f)continue;
                    Projectile.timeLeft+=15;extended=true;break;
                }
            }
        }
    }
    public override void ModifyHitNPC(NPC n,ref NPC.HitModifiers h)
    {
        if(Route==3&&Mode==5&&n.velocity.LengthSquared()<.22f)h.SourceDamage*=2.6f/2.2f;
    }
    public override void OnHitNPC(NPC n,NPC.HitInfo h,int damageDone)
    {
        string clip=Route==2?(Mode==2?"p_imp_huntrgnrladh":"p_imp_huntrgnrlad"):Route==3?null:
            Mode==5?"p_imp_sndshotgun_d":Mode==3?"p_imp_sndshotgun_s":Mode==2?"p_imp_sndshotgun_h":null;
        RangedFx1218.Sound(clip,Projectile.Center,.53f);
        if(Route==2&&Mode==2)n.GetGlobalNPC<RangedToken1218>().ColdshotSlow=30;
        if(Route==4&&Mode==3)n.GetGlobalNPC<RangedToken1218>().RootTime=120;
        if(Projectile.owner!=Main.myPlayer)return;
        Player p=Main.player[Projectile.owner];
        if(Route==4&&n.life<=0)
        {
            var st=p.GetModPlayer<HunterState1218>();
            if(Mode==5 && sourceRifle != null)sourceRifle.Magazine(p).Bonus=2;
            if(Mode==3)st.RayKill=true;
        }
        if(Route==4)
        {
            foreach(var q in Main.ActiveProjectiles)if(q.owner==p.whoAmI&&q.ModProjectile is RaySandZone1218 z&&
                Vector2.DistanceSquared(q.Center,n.Center)<=128f*128f){z.Note();break;}
        }
        RangedFx1218.Flash(Projectile.GetSource_FromThis(),Projectile.owner,Projectile.Center,Route,Mode>0?3+Mode:1,Projectile.rotation);
    }
    public override bool OnTileCollide(Vector2 v)
    {
        if(Projectile.owner==Main.myPlayer)RangedFx1218.Flash(Projectile.GetSource_FromThis(),Projectile.owner,Projectile.Center,Route,1,Projectile.rotation);
        return true;
    }
    public override bool PreDraw(ref Color lc)
    {
        Vector2 axis=Projectile.velocity.SafeNormalize(Vector2.UnitX),c=Projectile.Center;
        Color tint=RangedFx1218.Colors[Route];
        if(Route==2){ ColdshotLight.Trail(c,axis,age,Mode);return false; }
        float angle=axis.ToRotation(),length=Route==3?54:82;
        Vector2 normal=new(-axis.Y,axis.X);
        CombatLight.Beam(c-axis*length,c,Mode>0?10:6,tint,.48f);
        CombatLight.Beam(c-axis*length*.64f,c,2.4f,Color.White,.85f);
        if(Route==3)
        {
            for(int i=-1;i<=1;i+=2)
            {
                CombatLight.Beam(c,c-axis*26+normal*i*6,2.5f,tint,.78f);
                if(Mode!=0)
                    CombatLight.Beam(c-axis*26+normal*i*6,c-axis*58+normal*i*(Mode==5?10:4),3,tint,.72f);
            }
        }
        else
        {
            CombatLight.Spot(c-axis*25,64,12,angle,new Color(255,147,54),.52f);
            if(Mode==5 || Mode==3)
                for(int i=-1;i<=1;i+=2)
                    CombatLight.Arc(c-axis*37,angle,35,8+MathF.Sin(age*.75f)*3,i*.12f,i*2.7f,4,tint,.81f,10);
        }
        RangedFx1218.Draw(Route,0,c,new Vector2(25,11),angle,RangedFx1218.Glow(tint,.57f));
        return false;
    }
}
public sealed class RaySandZone1218:ModProjectile
{
    private RayHunter sourceRifle;
    // 60 fixed-pivot cells baked from the default token_10034_ray_sndbst Spine 3.8.99 rig.
    // Original animations: Start (1 s), Idle (1 s loop), Default; there is no walk or exit track.
    // The burrow emergence and breathing are original keyed bones, not motion imposed on the projectile.
    private const int Lifetime=420, FrameWidth=144, FrameHeight=126, Columns=8, ClipLength=30;
    private static readonly Texture2D[] SandLayers=new Texture2D[5];
    private static readonly string[] SandNames=["SandBirthDust","SandBirthMote","SandAuraBase","SandAuraFlow","SandAuraSpark"];
    private int caught,age;
    private float groundY;
    public override string Texture=>RangedFx1218.Art+"RaySandbeastOriginal";
    internal void Note()=>caught++;
    public override void SetDefaults(){Projectile.width=Projectile.height=2;Projectile.timeLeft=Lifetime;Projectile.tileCollide=false;}
    public override bool? CanDamage()=>false;
    public override bool ShouldUpdatePosition()=>false;
    public override void OnSpawn(IEntitySource source)
    {
        if (Projectile.owner == Main.myPlayer && !Main.dedServ)
            sourceRifle = Main.player[Projectile.owner].HeldItem.ModItem as RayHunter;
        // This is a visual foot anchor only; existing scouting/return radius remains at Projectile.Center.
        groundY=Projectile.Center.Y+14f;
        int x=(int)(Projectile.Center.X/16f),y=(int)(Projectile.Center.Y/16f);
        float best=56f;
        for(int j=-2;j<=4;j++)
        {
            int ty=y+j;if(!WorldGen.InWorld(x,ty,3))continue;
            Tile t=Main.tile[x,ty];
            if(!t.HasUnactuatedTile||!Main.tileSolid[t.TileType]||WorldGen.SolidTile(x,ty-1)||WorldGen.SolidTile(x,ty-2))continue;
            float dist=MathF.Abs(ty*16f-Projectile.Center.Y-11f);
            if(dist<best){best=dist;groundY=ty*16f-1;}
        }
    }
    public override void AI()
    {
        if(++age==1)RangedFx1218.Sound("p_atk_sndbstset",Projectile.Center,.64f);
        // The original Spine Start OnStart edge is rendered at four ticks in PreDraw.
    }
    public override void OnKill(int time)
    {
        if(Projectile.ai[0]>0f)RangedFx1218.Sound("p_atk_sndbstunset",Projectile.Center,.60f);
        if(Projectile.owner!=Main.myPlayer||Projectile.ai[0]==0||caught==0)return;
        if(sourceRifle==null)return;
        var mag=sourceRifle.Magazine(Main.player[Projectile.owner]);
        if(mag.Filling)return;
        int before=mag.Loaded;
        mag.Loaded=Math.Min(mag.Loaded+caught,sourceRifle.Capacity+mag.Extra);
        if(mag.Loaded>before)RangedFx1218.Sound("p_atk_sndbsttakebullet",Projectile.Center,.56f);
    }
    private static void Sand(int layer,Vector2 at,Vector2 dimensions,float angle,Color tint,int frame=-1)
    {
        Texture2D tx=SandLayers[layer]??=ModContent.Request<Texture2D>(RangedFx1218.Art+SandNames[layer],ReLogic.Content.AssetRequestMode.ImmediateLoad).Value;
        Rectangle? crop=null;
        if(frame>=0)
        {
            int side=layer==0?8:2;
            int w=tx.Width/side,h=tx.Height/side;
            frame%=side*side;
            crop=new Rectangle((frame%side)*w,(frame/side)*h,w,h);
        }
        Vector2 size=crop.HasValue?crop.Value.Size():tx.Size();
        Main.EntitySpriteDraw(tx,at-Main.screenPosition,crop,tint,angle,size*.5f,dimensions/size,SpriteEffects.None);
    }
    public override bool PreDraw(ref Color lc)
    {
        float fade=Math.Clamp(Projectile.timeLeft/20f,0f,1f);
        Vector2 feet=new(Projectile.Center.X,groundY);
        float phase=Math.Clamp((age-4)/15f,0f,1f);
        float area=fade*phase;
        // Default-token birth and aura come from btl_pfb_fx_token_2, not the hunter's generic shot sprites.
        Sand(2,feet-new Vector2(0,1),new Vector2(30,5),0,new Color(126,82,45)*(.16f*area));
        // The source flow is a Unity shader input, not a translucent rectangle. Break it into local swept sand traces.
        for(int j=0;j<4;j++)
        {
            float g=(age+j*31)%117/117f;
            Vector2 curl=feet+new Vector2((j-1.5f)*33f+12f*g,-3f-MathF.Sin(g*MathHelper.Pi)*(3+j%2*2));
            Sand(3,curl,new Vector2(19f+8f*g,3f),-.05f+j*.025f,
                 RangedFx1218.Glow(new Color(201,151,86),.15f*area*MathF.Sin(g*MathHelper.Pi)));
        }
        for(int i=0;i<6;i++)
        {
            float loop=(age+i*19)%106/106f;
            Vector2 point=feet+new Vector2((i-2.5f)*23f+MathF.Sin(age*.07f+i)*9f,-3f-loop*(11f+i%3*5f));
            Sand(4,point,new Vector2(6+3*i%2,4+i%2),i*.48f,
                RangedFx1218.Glow(new Color(247,200,126),area*MathF.Sin(loop*MathHelper.Pi)*.49f),i%4);
        }
        if(age>=4&&age<=40)
        {
            float t=(age-4)/36f;
            float puff=MathF.Sin(t*MathHelper.Pi)*fade;
            Sand(0,feet+new Vector2(-18-26*t,-5-t*11),new Vector2(39+31*t,23+12*t),.15f-t*.18f,new Color(193,156,100)*(.53f*puff),Math.Clamp((int)(t*63),0,63));
            Sand(0,feet+new Vector2(19+25*t,-4-t*8),new Vector2(43+40*t,24+8*t),-.14f+t*.18f,new Color(194,155,98)*(.45f*puff),Math.Clamp((int)(t*63)+6,0,63));
            for(int i=0;i<5;i++)
            {
                float x=(i-2f)*(9f+t*20f);
                float y=-5f-MathF.Sin(t*MathHelper.Pi)*(17f+(i%3)*5f);
                Color speck=i%4==0?new Color(110,126,176):new Color(253,210,150);
                Sand(1,feet+new Vector2(x,y),new Vector2(8f,5f)*(1f+.4f*(1f-t)),i*.31f,RangedFx1218.Glow(speck,puff*.73f));
            }
        }
        int n=age<60?Math.Clamp(age/2,0,ClipLength-1):ClipLength+((age-60)/2)%ClipLength;
        Rectangle source=new((n%Columns)*FrameWidth,(n/Columns)*FrameHeight,FrameWidth,FrameHeight);
        bool left=Projectile.ai[1]<0;
        Vector2 origin=new(left?FrameWidth-66.46f:66.46f,121f);
        Color lit=Color.Lerp(lc,Color.White,.24f)*fade;
        Main.EntitySpriteDraw(TextureAssets.Projectile[Type].Value,feet-Main.screenPosition,source,lit,0,origin,.43f,
            left?SpriteEffects.FlipHorizontally:SpriteEffects.None);
        return false;
    }
}
