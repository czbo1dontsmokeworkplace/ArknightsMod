using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using static ArknightsMod.Content.Astrology.StarPath;

namespace ArknightsMod.Content.Astrology;

public sealed partial class AstesiaObserver
{
    public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone) =>
        Strike(item.DamageType, null, target, hit, damageDone);

    public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (proj.ModProjectile is AstesiaEcho || proj.owner != Player.whoAmI || proj.hostile) return;
        Strike(proj.DamageType, proj, target, hit, damageDone);
    }

    private void Strike(DamageClass type, Projectile shot, NPC target, NPC.HitInfo hit, int damage)
    {
        if (!Local || !Active || damage <= 0 || target.friendly || target.type == NPCID.TargetDummy || target.lifeMax < 5) return;
        if (type.CountsAsClass(DamageClass.Melee)) BladeHit(target, damage);
        else if (type.CountsAsClass(DamageClass.Ranged)) RangedHit(target, damage);
        else if (type.CountsAsClass(DamageClass.Magic)) MagicHit(target, hit.Crit, damage);
        else if (type.CountsAsClass(DamageClass.Summon) || (shot != null && (shot.minion || shot.sentry || ProjectileID.Sets.IsAWhip[shot.type])))
            SummonHit(target, shot, damage);
        else if (Rogue != null && type.CountsAsClass(Rogue)) RogueHit(target, damage);
    }

    private void BladeHit(NPC target, int damage)
    {
        bool close = Player.DistanceSQ(target.Center) < 160 * 160;
        if (close && Ready(Melee, 5)) guard = 90;
        if (close && Progress.Has(Melee, 9) && !leapt && Player.velocity.Y != 0) canLeap = true;
        if (close && Ready(Melee, 7))
        {
            Rest(Melee, 7, 60);
            Vector2 axis = (target.Center - Player.Center).SafeNormalize(Vector2.UnitX * Player.direction);
            Spawn(StarEffect.Wave, target.Center, axis * 11f, Power(damage, .36f));
        }
        if (!Charged(Melee, 5, 150)) return;
        for (int i = 0; i < 4; i++)
        {
            Vector2 spoke = (MathHelper.PiOver4 + i * MathHelper.PiOver2).ToRotationVector2();
            Spawn(StarEffect.Crosscut, target.Center + spoke * 128f, -spoke * 16f, Power(damage, .42f));
        }
    }

    private void RangedHit(NPC target, int damage)
    {
        if (Ready(Ranged, 5) && Closest(target.Center, 345, target.whoAmI) is NPC next)
        {
            Rest(Ranged, 5, 36);
            Vector2 axis = (next.Center - target.Center).SafeNormalize(Vector2.UnitY);
            Spawn(StarEffect.Ricochet, target.Center + axis * 14, axis * 13, Power(damage, .50f), next.whoAmI);
        }
        if (Ready(Ranged, 7))
        {
            Rest(Ranged, 7, 150);
            Spawn(StarEffect.FlareMine, target.Center, Vector2.Zero, Power(damage, .55f));
        }
        if (!refreshed && Player.velocity.Y != 0 && Progress.Has(Ranged, 9) && Player.DistanceSQ(target.Center) > 400 * 400
            && Player.wingTimeMax > 0)
        {
            refreshed = true;
            Player.wingTime = Player.wingTimeMax;
            Flash(Player.Center, Ranged);
        }
        if (!Charged(Ranged, 5, 300)) return;
        flight = 241;
        satellitePower = Power(damage, .35f);
        Flash(Satellite(), Ranged);
    }

    private void MagicHit(NPC target, bool crit, int damage)
    {
        if (crit && Ready(Magic, 7))
        {
            Rest(Magic, 7, 90);
            for (int i = 0; i < 3; i++)
                Spawn(StarEffect.Prism, target.Center, (i * MathHelper.TwoPi / 3f).ToRotationVector2() * 8f, Power(damage, .25f), target.whoAmI);
        }
        if (Ready(Magic, 9))
        {
            Rest(Magic, 9, 90);
            Spawn(StarEffect.ManaDrop, target.Center, -Vector2.UnitY * 2f, 0);
        }
        if (charge[(int)Magic] < 80 || !Ready(Magic, StarProgress.Capstone)) return;
        charge[(int)Magic] = 0;
        Rest(Magic, StarProgress.Capstone, 180);
        Spawn(StarEffect.GravityWell, target.Center, Vector2.Zero, Power(damage, .5f));
    }

    private void SummonHit(NPC target, Projectile shot, int damage)
    {
        if (target.life <= 0 && Ready(Summon, 7) && Player.statLife < Player.statLifeMax2 && !Player.moonLeech)
        {
            Rest(Summon, 7, 240);
            Spawn(StarEffect.Medic, target.Center, -Vector2.UnitY * 4f, 0);
        }
        if (shot != null && ProjectileID.Sets.IsAWhip[shot.type] && Ready(Summon, 9))
        {
            Rest(Summon, 9, 120);
            Spawn(StarEffect.WhipSeal, target.Center, Vector2.Zero, Power(damage, .32f));
        }
        if (target.life <= 0 && Progress.Has(Summon, 11) && (Player.MinionAttackTargetNPC < 0 || Player.MinionAttackTargetNPC == target.whoAmI)
            && Closest(target.Center, 540, target.whoAmI) is NPC next)
        {
            Player.MinionAttackTargetNPC = next.whoAmI;
            if (Main.netMode == NetmodeID.MultiplayerClient)
                NetMessage.SendData(MessageID.MinionAttackTargetUpdate, number: Player.whoAmI);
        }
        if (!Charged(Summon, 7, 180)) return;
        NPC goal = target.life > 0 ? target : Closest(target.Center, 540, target.whoAmI);
        if (goal == null) return;
        int fired = 0;
        foreach (Projectile ally in Main.ActiveProjectiles)
            if (ally.owner == Player.whoAmI && (ally.minion || ally.sentry) && ally.ModProjectile is not AstesiaEcho)
            {
                Vector2 axis = (goal.Center - ally.Center).SafeNormalize(Vector2.UnitY);
                Spawn(StarEffect.Chorus, ally.Center, axis * 11f, Power(damage, .54f), goal.whoAmI);
                if (++fired == 6) break;
            }
    }

    private void RogueHit(NPC target, int damage)
    {
        const StarPath path = StarPath.Rogue;
        if (Ready(path, 5))
        {
            Rest(path, 5, 48);
            Spawn(StarEffect.Return, target.Center, (Player.Center - target.Center).SafeNormalize(Vector2.UnitY) * 14, Power(damage, .40f));
        }
        if (Ready(path, 7) && (target.Center.X - Player.Center.X) * target.direction > 0)
        {
            Rest(path, 7, 90);
            for (int k = -1; k <= 1; k += 2)
                Spawn(StarEffect.Ambush, target.Center + new Vector2(-target.direction * 92, k * 69),
                    new Vector2(target.direction * 12, -k * 9), Power(damage, .33f));
        }
        if (Progress.Has(path, 11))
        {
            float dist = Vector2.DistanceSquared(lastStrike, target.Center);
            if (chain > 0 && lastTarget != target.whoAmI && dist is > 0 and < 518400 && Ready(path, 11))
            {
                Rest(path, 11, 45);
                Spawn(StarEffect.Thread, lastStrike, target.Center - lastStrike, Power(damage, .42f));
            }
            chain = 180;
            lastStrike = target.Center;
            lastTarget = target.whoAmI;
        }
        if (!Charged(path, 4, 165)) return;
        for (int i = 0; i < footsteps.Length; i++)
        {
            Vector2 pos = footsteps[i];
            if (pos == Vector2.Zero || Player.DistanceSQ(pos) > 900 * 900) pos = Player.Center;
            pos += (i * MathHelper.TwoPi / 5).ToRotationVector2() * 42;
            Spawn(StarEffect.Afterimage, pos, (target.Center - pos).SafeNormalize(Vector2.UnitY) * 14, Power(damage, .36f), target.whoAmI);
        }
    }
}
