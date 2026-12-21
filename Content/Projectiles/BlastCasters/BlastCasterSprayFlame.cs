using System;
using ArknightsMod.Content.Items.Weapons.BlastCasters;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.BlastCasters;

public sealed class BlastCasterSprayFlame : ModProjectile
{
    private bool exploded;
    private Vector2 axis, previous;
    private BlastCasterKind Kind => (BlastCasterKind)(int)Projectile.ai[0];
    private int Mode => (int)Projectile.ai[1];
    private float Age => Projectile.localAI[0];
    private float Size => BlastCasterRules.ShotSize(Kind, Mode) / BlastCasterRules.SizeMultiplier(Kind);
    private float Radius => (13.5f + 1.35f * Age) * Size;
    public override string Texture => "Terraria/Images/Projectile_0";

    public override void Load()
    {
        if (!Main.dedServ) Main.QueueMainThreadAction(JetFire.Build);
    }
    public override void Unload() => JetFire.Unload();

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 24;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Ranged;
        Projectile.penetrate = -1;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.timeLeft = BlastCasterRules.FlameLife;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
    }

    public override void OnSpawn(IEntitySource source)
    {
        Projectile.GetGlobalProjectile<global::ArknightsMod.Systems.Gameplay.Damage.ArtsProjectileMarker>().IsArtsDamage = true;
        axis = Projectile.velocity.SafeNormalize(Vector2.UnitX);
    }

    public override bool ShouldUpdatePosition() => false;
    public override void AI()
    {
        Projectile.localAI[0]++;
        previous = Projectile.Center;
        float step = BlastCasterRules.FlameSpeed(Kind) - BlastCasterRules.FlameDrag * Age;
        Projectile.velocity = axis * step;
        Vector2 normal = Vector2.Zero;
        float wall = step;
        bool blocked = !BlastCasterRules.FlamePassesWalls(Kind, Mode)
            && AphrissaTerrainRay.Hit(previous, axis, step, out wall, out normal);
        // Sample along the swept segment so fast shots cannot skip a one-tile pool.
        int samples = (int)MathF.Ceiling(wall / 4f);
        for (int i = 0; i <= samples; i++)
        {
            Vector2 point = previous + axis * Math.Min(wall, 4f * i);
            if (!InLiquid(point)) continue;
            Projectile.Center = point;
            Splash();
            Projectile.Kill();
            return;
        }
        Projectile.Center = previous + axis * wall;
        if (blocked)
        {
            if (Kind == BlastCasterKind.Ifrit && Mode == 3)
                IfritSurfaceFlame.Attach(Projectile, Projectile.Center - axis * 2f, normal);
            Projectile.Kill();
            return;
        }
        if (Main.dedServ) return;
        Lighting.AddLight(Projectile.Center, BlastCasterRules.Tint(Kind).ToVector3() * (.52f * Math.Min(1f, Projectile.timeLeft / 6f)));
        if (Kind == BlastCasterKind.Ifrit && Age > 5 && Age % 9 == 0 && !Main.dedServ)
        {
            var smoke = Dust.NewDustPerfect(Projectile.Center + Main.rand.NextVector2Circular(8f, 8f),
                DustID.Smoke, Projectile.velocity * .075f - Vector2.UnitY * 1.45f, 70, new Color(24, 20, 26), 1.6f);
            smoke.noGravity = true;
        }
        if (BlastCasterVisuals.Visible(Projectile.Center) && Main.rand.NextBool(5))
        {
            bool ash = Age > 26;
            var dust = Dust.NewDustPerfect(Projectile.Center + Main.rand.NextVector2Circular(Radius, Radius),
                ash ? DustID.Smoke : DustID.TintableDustLighted,
                Projectile.velocity * .34f + Main.rand.NextVector2Circular(1.3f, 1.3f) - Vector2.UnitY,
                ash ? 160 : 60, ash ? Color.Gray : BlastCasterRules.Tint(Kind), ash ? 1.4f : .95f);
            dust.noGravity = true;
        }
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        float along = 0f;
        if (!Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(),
            previous, Projectile.Center, Radius * 2f, ref along)) return false;
        return BlastCasterRules.FlamePassesWalls(Kind, Mode)
            || Collision.CanHitLine(Projectile.Center, 1, 1, targetHitbox.TopLeft(), targetHitbox.Width, targetHitbox.Height);
    }

    private static bool InLiquid(Vector2 point)
    {
        Point t = point.ToTileCoordinates();
        if (!WorldGen.InWorld(t.X, t.Y, 1)) return false;
        Tile tile = Main.tile[t.X, t.Y];
        if (tile.LiquidAmount < 64) return false;
        float surface = (t.Y + 1) * 16f - tile.LiquidAmount / 16f;
        return point.Y >= surface;
    }

    private void Splash()
    {
        if (Main.dedServ) return;
        for (int i = 0; i < 6; i++)
        {
            Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.Smoke,
                -axis.RotatedByRandom(.8f) * Main.rand.NextFloat(1f, 3f) + new Vector2(0, -1f), 120, default, 1.3f);
            d.noGravity = true;
        }
    }

    public override void OnHitNPC(NPC npc, NPC.HitInfo hit, int damageDone)
    {
        BlastCasterKind kind = Kind;
        int mode = Mode;
        npc.AddBuff(BuffID.OnFire3, kind == BlastCasterKind.Aphrissa ? 300 : 1200);
        if (kind == BlastCasterKind.Corroserum) npc.AddBuff(BuffID.CursedInferno, 1200);
        if (kind == BlastCasterKind.Corroserum && mode == 2 || kind == BlastCasterKind.Aphrissa && mode == 3) npc.AddBuff(BuffID.Ichor, 180);
        if (kind == BlastCasterKind.Ifrit && mode == 3) npc.AddBuff(BuffID.Oiled, 180);
        Vector2 point = Vector2.Clamp(Projectile.Center, npc.position, npc.position + npc.Size);
        if (kind == BlastCasterKind.Corroserum) BlastCasterVisuals.Hit(Projectile, npc, point, kind);
        if (Projectile.owner == Main.myPlayer && kind == BlastCasterKind.Ifrit && mode == 2 && !exploded)
        {
            exploded = true;
            Projectile heat = Projectile.NewProjectileDirect(Projectile.GetSource_FromThis(), point, Vector2.Zero,
                ModContent.ProjectileType<BlastCasterHeat>(), Math.Max(1, Projectile.damage / 2), 0, Projectile.owner, 0);
            heat.CritChance = Projectile.CritChance;
        }
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (Age <= 0 || !BlastCasterVisuals.Visible(Projectile.Center)) return false;
        float spacing = Math.Clamp(Projectile.ai[2], 1f, 6f);
        float energy = Math.Min(1f, spacing * BlastCasterRules.FlameSpeed(Kind) / 55f);
        float age = Age / BlastCasterRules.FlameLife;
        float fade = Math.Min(1f, (1f - age) * 6f);
        int seed = Projectile.identity & 15;
        float angle = axis.ToRotation();
        float diameter = Radius * 3.25f;
        // Bridge only the early, narrow section. The head and the hitbox share a center.
        float back = spacing * .5f;
        if (Age > back && age < .6f)
            JetFire.Draw(Kind, Projectile.Center - Projectile.velocity * back, angle, age,
                diameter * .85f, energy * (.6f - age), seed + 5);
        JetFire.Draw(Kind, Projectile.Center, angle, age, diameter, energy * fade, seed);
        return false;
    }

    internal static void DrawNozzleJet(Vector2 muzzle, Vector2 aim, BlastCasterKind kind, int tick)
        => JetFire.Draw(kind, muzzle + aim * 19f, aim.ToRotation(), .05f, 43f, .82f, tick / 3);
}

