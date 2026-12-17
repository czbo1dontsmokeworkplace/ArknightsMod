using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using static ArknightsMod.Content.Astrology.StarPath;

namespace ArknightsMod.Content.Astrology;

public sealed partial class AstesiaObserver
{
    private readonly int[] cooldown = new int[StarProgress.PathSize * StarProgress.MaxPaths];
    private readonly int[] charge = new int[StarProgress.MaxPaths];
    private readonly Vector2[] footsteps = new Vector2[5];
    private int step, guard, aim, flight, shadow, chain, lastTarget = -1;
    private Vector2 lastStrike;
    private bool canLeap, leapt, refreshed, jumpHeld;
    private bool Local => Player.whoAmI == Main.myPlayer && Main.netMode != NetmodeID.Server;

    private void ClearCombat()
    {
        Array.Clear(cooldown);
        Array.Clear(charge);
        Array.Clear(footsteps);
        guard = aim = flight = step = shadow = chain = 0;
        lastTarget = -1;
        canLeap = leapt = refreshed = jumpHeld = false;
    }

    public override void UpdateDead() => ClearCombat();

    public override void PostUpdateEquips()
    {
        if (!Active || Progress.Nodes == 0) { shadow = 0; return; }
        ApplyBase(Melee, DamageClass.Melee);
        ApplyBase(Ranged, DamageClass.Ranged);
        ApplyBase(Magic, DamageClass.Magic);
        ApplyBase(Summon, DamageClass.Summon);
        if (Rogue != null) ApplyBase(StarPath.Rogue, Rogue);

        if (Progress.Has(Melee, 1)) Player.statDefense += 2;
        if (Progress.Has(Melee, 2)) Player.GetAttackSpeed(DamageClass.Melee) += .04f;
        if (Progress.Has(Melee, 4)) Player.statLifeMax2 += 10;
        if (Progress.Has(Melee, 10)) Player.lifeRegen++;
        if (Progress.Has(Ranged, 1)) Player.moveSpeed += .04f;
        if (Progress.Has(Ranged, 2)) Player.GetCritChance(DamageClass.Ranged) += 2;
        if (Progress.Has(Ranged, 4)) Player.GetDamage(DamageClass.Ranged) += .02f;
        if (Progress.Has(Ranged, 10)) Player.jumpSpeedBoost += .25f;
        if (Progress.Has(Magic, 1)) Player.statManaMax2 += 20;
        if (Progress.Has(Magic, 2)) Player.manaCost -= .04f;
        if (Progress.Has(Magic, 4)) Player.manaRegenBonus += 5;
        if (Progress.Has(Magic, 10)) Player.statManaMax2 += 10;
        if (Progress.Has(Summon, 1)) Player.whipRangeMultiplier += .06f;
        if (Progress.Has(Summon, 2)) Player.GetDamage(DamageClass.Summon) += .02f;
        if (Progress.Has(Summon, 4)) Player.maxTurrets++;
        if (Progress.Has(Summon, 6)) Player.maxMinions++;
        if (Progress.Has(Summon, 10)) Player.statLifeMax2 += 10;
        if (Progress.Has(StarPath.Rogue, 1)) Player.moveSpeed += .04f;
        if (Rogue != null && Progress.Has(StarPath.Rogue, 2)) Player.GetDamage(Rogue) += .02f;
        if (Progress.Has(StarPath.Rogue, 4)) Player.jumpSpeedBoost += .25f;
        if (Progress.Has(StarPath.Rogue, 10)) Player.aggro -= 100;
        if (Rogue != null && Progress.Has(StarPath.Rogue, 9) && Player.HeldItem.CountsAsClass(Rogue)
            && Player.itemAnimation == 0 && !Player.hostile)
        {
            if (++shadow >= 90) { Player.invis = true; Player.aggro -= 400; }
        }
        else shadow = 0;
    }

    private void ApplyBase(StarPath path, DamageClass type)
    {
        if (Progress.Has(path, 0)) Player.GetDamage(type) += .02f;
        if (path != Summon && Progress.Has(path, 6)) Player.GetCritChance(type) += 2;
        if (Progress.Has(path, 8)) Player.GetArmorPenetration(type) += 3;
    }

    private bool Ready(StarPath path, int slot) => Progress.Has(path, slot) && cooldown[StarProgress.At(path, slot)] <= 0;
    private void Rest(StarPath path, int slot, int ticks) => cooldown[StarProgress.At(path, slot)] = ticks;

    // Count only natural hits. Beams, multi-shot volleys and piercing attacks cannot
    // charge a whole crown on a single frame or cause a recursive star proc.
    private bool Charged(StarPath path, int hits, int rest)
    {
        if (!Ready(path, StarProgress.Capstone)) return false;
        if (++charge[(int)path] < hits) { Rest(path, StarProgress.Capstone, 6); return false; }
        charge[(int)path] = 0;
        Rest(path, StarProgress.Capstone, rest);
        return true;
    }

    private void UpdateCombat()
    {
        if (!Local) return;
        for (int i = 0; i < cooldown.Length; i++) if (cooldown[i] > 0) cooldown[i]--;
        for (int i = 0; i < charge.Length; i++)
            if (!Progress.Has((StarPath)i, StarProgress.Capstone)) charge[i] = 0;

        if (Player.velocity.Y == 0 && Collision.SolidCollision(Player.position + Vector2.UnitY * Player.gravDir, Player.width, Player.height, true))
            canLeap = leapt = refreshed = false;
        if (!Progress.Has(Melee, 9)) canLeap = false;
        if (guard > 0 && Progress.Has(Melee, 5))
        {
            guard--;
            Spark(Player.Center + (Main.GameUpdateCount * .12f).ToRotationVector2() * 32f, Melee);
        }
        else guard = 0;
        if (canLeap && Progress.Has(Melee, 9) && Main.GameUpdateCount % 4 == 0) Spark(Player.Bottom, Melee);
        if (Progress.Has(Ranged, 11) && Player.HeldItem.CountsAsClass(DamageClass.Ranged)
            && Player.itemAnimation == 0 && Player.velocity.LengthSquared() < .04f)
        {
            if (aim < 60) aim++;
            if (aim == 60 && Main.GameUpdateCount % 4 == 0) Spark(Player.Center + new Vector2(20 * Player.direction, -6), Ranged);
        }
        else if (Player.itemAnimation == 0 || !Progress.Has(Ranged, 11)) aim = 0;
        if (flight > 0 && Progress.Has(Ranged, StarProgress.Capstone))
        {
            flight--;
            Vector2 at = Satellite();
            Spark(at, Ranged);
            if (flight % 24 == 0 && Player.HeldItem.CountsAsClass(DamageClass.Ranged))
            {
                NPC enemy = Closest(at, 720);
                if (enemy != null)
                    Spawn(StarEffect.Satellite, at, (enemy.Center - at).SafeNormalize(Vector2.UnitY) * 13, satellitePower, enemy.whoAmI);
            }
        }
        else flight = 0;

        if (Progress.Has(StarPath.Rogue, StarProgress.Capstone))
        {
            if (Main.GameUpdateCount % 12 == 0)
            {
                footsteps[step] = Player.Center;
                step = (step + 1) % footsteps.Length;
            }
        }
        if (chain > 0 && --chain == 0) lastTarget = -1;
    }

    private int satellitePower;
    private Vector2 Satellite() => Player.Center + new Vector2(MathF.Sin(flight * .053f) * 73, -52 + 9 * MathF.Cos(flight * .079f));

    public override void PreUpdateMovement()
    {
        bool pressed = Player.controlJump && !jumpHeld;
        jumpHeld = Player.controlJump;
        if (!Local || !canLeap || !Knows(Melee, 9) || Player.velocity.Y == 0 || Player.mount.Active
            || Player.grappling[0] >= 0 || Player.frozen || Player.stoned || Player.webbed || Player.noItems) return;
        if (pressed)
        {
            Player.velocity.Y = -7.8f * Player.gravDir;
            canLeap = false;
            leapt = true;
            Flash(Player.Bottom, Melee);
        }
    }

    public override void OnMissingMana(Item item, int neededMana)
    {
        if (!Local || !Active || !Ready(Magic, 5) || !item.CountsAsClass(DamageClass.Magic)
            || neededMana > Math.Min(Player.statManaMax2, Player.statMana + 40)) return;
        Rest(Magic, 5, 900);
        RestoreMana(40);
    }

    public override void OnConsumeMana(Item item, int manaConsumed)
    {
        if (Local && Knows(Magic, StarProgress.Capstone) && item.CountsAsClass(DamageClass.Magic))
            charge[(int)Magic] = Math.Min(80, charge[(int)Magic] + manaConsumed);
    }

    internal void RestoreMana(int amount)
    {
        int gain = Math.Min(Player.statManaMax2 - Player.statMana, amount);
        if (gain <= 0) return;
        Player.statMana += gain;
        if (!Main.dedServ) Player.ManaEffect(gain);
        Flash(Player.Center, Magic);
    }

    public override bool Shoot(Item item, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
    {
        if (Local && aim == 60 && Knows(Ranged, 11) && item.CountsAsClass(DamageClass.Ranged) && damage > 0)
        {
            aim = 0;
            Spawn(StarEffect.Lance, Player.Center, velocity.SafeNormalize(Vector2.UnitX * Player.direction) * 18f, Power(damage, .60f));
        }
        return true;
    }

    public override bool ConsumableDodge(Player.HurtInfo info)
    {
        if (!Local || !Active || info.PvP) return false;
        if (guard > 0 && info.DamageSource.SourceNPCIndex >= 0 && Ready(Melee, 5))
        {
            Rest(Melee, 5, 720);
            guard = 0;
            Flash(Player.Center, Melee);
        }
        else if (info.DamageSource.SourceProjectileLocalIndex >= 0 && Ready(Magic, 11) &&
            Player.HeldItem.CountsAsClass(DamageClass.Magic) && Player.statMana >= 40)
        {
            Rest(Magic, 11, 960);
            Player.statMana -= 40;
            Flash(Player.Center, Magic);
        }
        else return false;
        Player.SetImmuneTimeForAllTypes(30);
        return true;
    }

    public override void OnHurt(Player.HurtInfo info)
    {
        if (!Local || !Active || info.PvP || !Ready(Melee, 11) || !Player.HeldItem.CountsAsClass(DamageClass.Melee)
            || (info.DamageSource.SourceNPCIndex < 0 && info.DamageSource.SourceProjectileLocalIndex < 0)) return;
        Rest(Melee, 11, 300);
        for (int i = 0; i < 8; i++)
            Spawn(StarEffect.Reprisal, Player.Center, (i * MathHelper.PiOver4).ToRotationVector2() * 10,
                Power(Player.GetWeaponDamage(Player.HeldItem), .4f));
    }

    private static int Power(int damage, float fraction) => Math.Max(1, (int)(Math.Min(10000, damage) * fraction));
    private void Spawn(StarEffect effect, Vector2 from, Vector2 velocity, int damage, int target = -1)
    {
        Projectile.NewProjectile(Player.GetSource_Misc("Astesia"), from, velocity,
            ModContent.ProjectileType<AstesiaEcho>(), damage, 0f, Player.whoAmI, (int)effect, target);
    }

    internal static NPC Closest(Vector2 center, float range, int skip = -1)
    {
        float best = range * range;
        NPC result = null;
        foreach (NPC enemy in Main.ActiveNPCs)
        {
            float d = enemy.DistanceSQ(center);
            if (enemy.whoAmI == skip || d >= best || !enemy.CanBeChasedBy() ||
                !Collision.CanHitLine(center, 1, 1, enemy.position, enemy.width, enemy.height)) continue;
            result = enemy;
            best = d;
        }
        return result;
    }

    private static void Spark(Vector2 position, StarPath path)
    {
        if (Main.dedServ) return;
        Dust d = Dust.NewDustPerfect(position, DustID.TintableDustLighted, Vector2.Zero, 55, AstesiaChart.Hue(path), .92f);
        d.noGravity = true;
    }

    private static void Flash(Vector2 center, StarPath path)
    {
        for (int i = 0; i < 12; i++) Spark(center + (i * MathHelper.TwoPi / 12f).ToRotationVector2() * 23f, path);
    }
}
