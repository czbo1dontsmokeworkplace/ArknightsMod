using System;
using System.Collections.Generic;
using ArknightsMod.Content.Projectiles;
using ArknightsMod.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Sniper.Archers;

// The first impact starts each sequence. Further hits stay on that target while
// the leading arrow continues to the next one. Only the owner selects bounces.
public sealed class ArchettoSalvo : ModProjectile
{
    private static readonly float[] Hunt = [1.08f,1.10f,1.12f,1.14f,1.16f,1.18f,1.20f,1.25f,1.30f,1.40f];
    private static readonly float[] Storm = [1.05f,1.05f,1.05f,1.1f,1.1f,1.1f,1.15f,1.2f,1.25f,1.3f];
    private readonly HashSet<int> visited = new();
    private Vector2 origin;
    private int impacts;
    private int timer;
    private bool attached;

    private static int Rank(WeaponPlayer w) =>
        Math.Clamp((w.CurrentSkill?.ForceReplaceLevel ?? w.CurrentSkill?.Level ?? 1) - 1, 0, 9);
    internal static float HuntPower(WeaponPlayer w) => Hunt[Rank(w)];
    internal static float StormPower(WeaponPlayer w) => Storm[Rank(w)];

    internal static NPC Target(Vector2 from, Vector2 focus, float reach, int skip = -1, HashSet<int> struck = null)
    {
        NPC result = null;
        float best = float.MaxValue;
        foreach (NPC n in Main.ActiveNPCs)
        {
            if (n.whoAmI == skip || struck?.Contains(n.whoAmI) == true || !n.CanBeChasedBy()
                || n.DistanceSQ(from) > reach * reach || !Collision.CanHitLine(from, 1, 1, n.position, n.width, n.height)) continue;
            float d = n.DistanceSQ(focus);
            if (d < best) { best = d; result = n; }
        }
        return result;
    }

    internal static void Fire(Player owner, IEntitySource source, Vector2 at, NPC target, int count,
        int damage, float knockback, bool bounce, HashSet<int> struck = null)
    {
        Vector2 axis = (target.Center - at).SafeNormalize(Vector2.UnitX * owner.direction);
        int id = Projectile.NewProjectile(source, at, axis * 24, ModContent.ProjectileType<ArchettoSalvo>(),
            damage, knockback, owner.whoAmI, target.whoAmI, count, bounce ? 1 : 0);
        if (struck != null && Main.projectile.IndexInRange(id) && Main.projectile[id].ModProjectile is ArchettoSalvo shot)
            shot.visited.UnionWith(struck);
    }

    public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.None;
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 12;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Ranged;
        Projectile.arrow = true;
        Projectile.noDropItem = true;
        Projectile.ignoreWater = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 100;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = 4;
    }
    public override void OnSpawn(IEntitySource source) => origin = Projectile.Center;
    public override bool ShouldUpdatePosition() => false;
    public override bool? CanHitNPC(NPC target) => target.whoAmI == (int)Projectile.ai[0] && attached ? null : false;
    public override void AI()
    {
        NPC target = Main.npc[(int)Projectile.ai[0]];
        if (!target.active || target.friendly || target.dontTakeDamage) { Projectile.Kill(); return; }
        timer++;
        Vector2 delta = target.Center - Projectile.Center;
        if (!attached && delta.LengthSquared() > 24f * 24f)
        {
            Projectile.velocity = delta.SafeNormalize(Vector2.UnitX) * 24f;
            Projectile.Center += Projectile.velocity;
        }
        else
        {
            attached = true;
            Projectile.tileCollide = false;
            Projectile.Center = target.Center;
        }
    }
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        int count = (int)Projectile.ai[1];
        OperatorStroke.Flash(target.Center, Color.Gold, 19);
        if (++impacts == 1 && Projectile.ai[2] == 1 && count > 1 && Projectile.owner == Main.myPlayer)
        {
            visited.Add(target.whoAmI);
            NPC next = Target(target.Center, target.Center, 240f, target.whoAmI, visited);
            if (next != null)
                Fire(Main.player[Projectile.owner], Projectile.GetSource_FromThis(), target.Center, next, count - 1,
                    Projectile.damage, Projectile.knockBack, true, visited);
        }
        if (impacts >= count) Projectile.Kill();
    }
    public override bool PreDraw(ref Color lightColor)
    {
        if (!attached) ArcherWake.Draw(Projectile, origin, 3);
        else
        {
            Vector2 axis = Projectile.velocity.SafeNormalize(Vector2.UnitX);
            Vector2 offset = axis.RotatedBy(MathHelper.PiOver2) * (timer % 4 - 2) * 5f;
            OperatorStroke.Prism(Projectile.Center - axis * 58 + offset, Projectile.Center + axis * 12,
                Color.Orange, 5, .85f);
        }
        if (timer <= 10) OperatorStroke.Ring(origin, 5 + timer * 3, Color.Gold, 1 - timer / 11f);
        return false;
    }
}
