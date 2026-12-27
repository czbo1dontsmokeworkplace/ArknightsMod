using System;
using ArknightsMod.Content.Buffs;
using ArknightsMod.Content.Items.Weapons.Caster;
using ArknightsMod.Systems.Gameplay.Damage;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Caster.Passenger;

// One projectile per link. Only a confirmed hit can select a successor. Replicas receive
// the emitter and destination of each link, never a speculative route through moving NPCs.
public sealed class PassengerChainDischarge : ModProjectile
{
    private sealed class Route
    {
        internal readonly int[] Visited = new int[5];
        internal int Limit, Power, Elite;
        internal Vector2 StormCenter;
    }

    private Route route;
    private int targetType;
    private const int Life = 28;
    private int Age => Life - Projectile.timeLeft;
    private int Flags => (int)Projectile.ai[2];
    private int Victim => Flags & 255;
    private ChainKind Kind => (ChainKind)((Flags >> 8) & 3);
    private int Mode => (Flags >> 10) & 3;
    private int Hop => (Flags >> 12) & 7;
    private int Travel => Hop == 0 ? Mode == 3 ? 2 : 6 : 4;
    private Vector2 StartPoint => new(Projectile.ai[0], Projectile.ai[1]);

    public override string Texture => "Terraria/Images/Projectile_0";
    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 1200;
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 8;
        Projectile.timeLeft = Life;
        Projectile.DamageType = DamageClass.Magic;
        Projectile.friendly = true;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.penetrate = -1;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
    }

    internal static void Start(Player player, Terraria.DataStructures.IEntitySource source, ChainCasterStaff staff, int mode,
        Vector2 origin, NPC target, int damage, float knockback)
    {
        var path = new Route { Limit = staff.Kind == ChainKind.Passenger && mode == 2 ? 5 :
            (staff.Kind == ChainKind.Pudding && mode == 2 || staff.Kind == ChainKind.Passenger && mode == 1 || staff.EliteStage >= 2 ? 4 : 3),
            Power = damage, Elite = staff.EliteStage, StormCenter = player.MountedCenter };
        Link(null, path, staff.Kind, mode, origin, target, 0, player, source, knockback);
    }

    internal static void Start(Projectile parent, ChainCasterStaff staff, int mode, Vector2 origin, NPC target, int damage)
    {
        int limit = (staff.Kind, mode) switch
        {
            (ChainKind.Pudding, 2) or (ChainKind.Passenger, 1 or 3) => 4,
            (ChainKind.Passenger, 2) => 5,
            _ => staff.EliteStage >= 2 ? 4 : 3
        };
        var path = new Route { Limit = limit, Power = damage, Elite = staff.EliteStage, StormCenter = parent.Center };
        Link(parent, path, staff.Kind, mode, origin, target, 0);
    }

    private static void Link(Projectile parent, Route path, ChainKind kind, int mode, Vector2 origin, NPC target, int hop,
        Player player = null, Terraria.DataStructures.IEntitySource source = null, float knockback = 0)
    {
        int flags = target.whoAmI | (int)kind << 8 | mode << 10 | hop << 12;
        float falloff = kind == ChainKind.Leizi && mode == 2 ? 1f : MathF.Pow(.85f, hop);
        int id = Projectile.NewProjectile(source ?? parent.GetSource_FromThis(), target.Center, Vector2.Zero,
            ModContent.ProjectileType<PassengerChainDischarge>(), Math.Max(1, (int)MathF.Round(path.Power * falloff)),
            parent?.knockBack ?? knockback, parent?.owner ?? player.whoAmI, origin.X, origin.Y, flags);
        if (!Main.projectile.IndexInRange(id)) return;
        var p = Main.projectile[id];
        p.CritChance = parent?.CritChance ?? player.GetWeaponCrit(player.HeldItem);
        p.ArmorPenetration = parent?.ArmorPenetration ?? player.GetWeaponArmorPenetration(player.HeldItem);
        p.GetGlobalProjectile<ArtsProjectileMarker>().IsArtsDamage = true;
        var link = (PassengerChainDischarge)p.ModProjectile;
        link.route = path;
        link.targetType = target.type;
        path.Visited[hop] = PassengerTargeting.EnemyIdentity(target);
    }

    public override bool ShouldUpdatePosition() => false;
    public override bool CanHitPvp(Player target) => false;
    public override bool? CanDamage() => Age == Travel && route != null ? null : false;
    public override bool? CanHitNPC(NPC target) => target.whoAmI == Victim && target.type == targetType &&
        target.CanBeChasedBy(Projectile) ? null : false;

    public override void AI()
    {
        if (Age > Travel) return;
        if (!Main.npc.IndexInRange(Victim)) { Projectile.Kill(); return; }
        NPC n = Main.npc[Victim];
        if (route != null && (!n.CanBeChasedBy(Projectile) || n.type != targetType))
        { Projectile.Kill(); return; }
        if (n.active) Projectile.Center = n.Center;
        if (Main.dedServ) return;
        if (Age == 0 && Hop == 0)
            SoundEngine.PlaySound(SoundID.Item93 with { Volume = .36f,
                Pitch = Mode == 3 ? -.46f : Kind == ChainKind.Pudding ? .4f : -.06f, MaxInstances = 4 }, Projectile.Center);
        if (!Main.dedServ && Age <= Travel)
        {
            Vector2 point = Vector2.Lerp(StartPoint, Projectile.Center, Age/(float)Math.Max(1,Travel));
            OperatorDust.Scatter(point,15,2);
        }
        if (Age == Travel) Lighting.AddLight(Projectile.Center, ChainArt.Tint(Kind, Mode).ToVector3() * .64f);
    }

    public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
    {
        if (route == null || route.Elite < 1) return;
        float talent = route.Elite >= 2 ? 1.2f : 1.1f;
        if (Kind == ChainKind.Leizi)
        {
            // Terraria has no deployment grid. Contact with a living player counts as being blocked.
            foreach (Player player in Main.ActivePlayers)
                if (!player.dead && player.Hitbox.Intersects(target.Hitbox)) return;
            modifiers.SourceDamage *= talent;
        }
        if (Kind == ChainKind.Passenger)
        {
            NPC root = Main.npc[PassengerTargeting.EnemyIdentity(target)];
            if (root.GetGlobalNPC<PassengerInduction>().Enhanced(root, Projectile.owner))
                modifiers.SourceDamage *= talent;
        }
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (Projectile.owner != Main.myPlayer || route == null) return;
        if (!target.boss && target.realLife < 0)
            target.AddBuff(ModContent.BuffType<PassengerCurrentSlow>(), Kind == ChainKind.Passenger && Mode == 1 ? 90 : 30);
        if (Hop + 1 >= route.Limit) return;
        bool repeat = Kind == ChainKind.Pudding && Mode == 2;
        NPC next = null;
        float best = 240 * 240;
        foreach (var n in Main.ActiveNPCs)
        {
            if (!n.CanBeChasedBy(Projectile)) continue;
            int root = PassengerTargeting.EnemyIdentity(n);
            if (root == route.Visited[Hop] || !repeat && Array.IndexOf(route.Visited, root, 0, Hop + 1) >= 0) continue;
            if (Mode == 3 && n.Distance(route.StormCenter) > PassengerThunderstorm.Radius) continue;
            float d = Vector2.DistanceSquared(n.Center, target.Center);
            if (d >= best || !PassengerTargeting.ClearPath(target.Center, n.Center)) continue;
            next = n;
            best = d;
        }
        if (next != null) Link(Projectile, route, Kind, Mode, Projectile.Center, next, Hop + 1);
    }

    public override bool PreDraw(ref Color lightColor)
    {

        return false;
    }
}

public sealed class PassengerInduction : GlobalNPC
{
    public override bool InstancePerEntity => true;
    private System.Collections.Generic.Dictionary<int, ulong> until;
    public override void SetDefaults(NPC entity) => until = null;
    internal bool Enhanced(NPC target, int player)
    {
        if (target.life >= target.lifeMax * .8f)
        {
            until ??= new();
            until[player] = Main.GameUpdateCount + 180;
        }
        return until != null && until.TryGetValue(player, out ulong end) && end > Main.GameUpdateCount;
    }
}
