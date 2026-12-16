using System.IO;
using Terraria.ModLoader.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Friendly;

public sealed class ForgeShotImprint : GlobalProjectile
{
    public override bool InstancePerEntity => true;
    private ForgeKind hitKind;
    private ForgeKind visualKind;
    private bool gentleHoming;
    private int homingAge;
    private int targetIndex;
    private int retargetAge;
    public override void OnSpawn(Projectile projectile, Terraria.DataStructures.IEntitySource source)
    {
        visualKind = hitKind = ForgeKind.None;
        gentleHoming = false;
        homingAge = retargetAge = 0;
        targetIndex = -1;
        if (projectile.ModProjectile is NianFlameBurst) return;

        if (source is Terraria.DataStructures.EntitySource_ItemUse use
            && use.Item.TryGetGlobalItem(out ForgeImprint imprint)
            && NianForge.Supports(use.Item, imprint.Mode))
        {
            visualKind = imprint.Mode;
            if (imprint.Mode is ForgeKind.Sundering or ForgeKind.Reversal)
                hitKind = imprint.Mode;
            gentleHoming = imprint.Mode == ForgeKind.SoftHoming;
        }
        else if (source is Terraria.DataStructures.EntitySource_Parent { Entity: Projectile parent }
            && projectile.owner == parent.owner
            && parent.TryGetGlobalProjectile(out ForgeShotImprint original))
        {
            hitKind = original.hitKind;
            gentleHoming = original.gentleHoming;
            if (source.Context == "NianTripleOrbit") visualKind = original.visualKind;
        }
        if (projectile.owner == Main.myPlayer && (visualKind != ForgeKind.None || hitKind != ForgeKind.None || gentleHoming))
            projectile.netUpdate = true;
    }

    public override void SendExtraAI(Projectile projectile, BitWriter bits, BinaryWriter writer)
    {
        bool marked = visualKind != ForgeKind.None || hitKind != ForgeKind.None || gentleHoming;
        bits.WriteBit(marked);
        if (!marked) return;
        writer.Write((byte)((int)visualKind | ((int)hitKind << 4) | (gentleHoming ? 128 : 0)));
    }

    public override void ReceiveExtraAI(Projectile projectile, BitReader bits, BinaryReader reader)
    {
        int state = bits.ReadBit() ? reader.ReadByte() : 0;
        visualKind = (ForgeKind)(state & 15);
        if (visualKind > ForgeKind.SmallWonders) visualKind = ForgeKind.None;
        hitKind = (ForgeKind)((state >> 4) & 7);
        if (hitKind is not (ForgeKind.Sundering or ForgeKind.Reversal)) hitKind = ForgeKind.None;
        gentleHoming = (state & 128) != 0;
    }

    public override void PostDraw(Projectile projectile, Color lightColor)
    {
        if (visualKind == ForgeKind.None || projectile.hostile || projectile.hide ||
            (uint)projectile.owner >= (uint)Main.maxPlayers) return;
        bool held = Main.player[projectile.owner].heldProj == projectile.whoAmI;
        bool pet = projectile.minion || projectile.sentry;
        if (!held && !pet && (!projectile.friendly || projectile.damage <= 0)) return;
        if (pet && visualKind != ForgeKind.SmallWonders) return;
        bool orbit = visualKind == ForgeKind.OrbitTrinity;
        if (!held && !pet && !orbit && projectile.velocity.LengthSquared() < 2f) return;
        if (!NianKiln.ReserveTrail()) return;
        Vector2 pos = projectile.Center - Main.screenPosition;
        if (pet || orbit)
        {
            float width = MathHelper.Clamp(projectile.width * projectile.scale + 16f, 22f, 54f);
            if (pet) pos.Y += projectile.height * .4f;
            NianKiln.Fire(pos, new Vector2(width, width * (pet ? .36f : 1f)), visualKind,
                pet ? .26f : .47f, true).Draw(Main.spriteBatch);
            return;
        }
        if (held)
        {
            NianKiln.Fire(pos - new Vector2(0, 7), new Vector2(42, 36), visualKind, .29f).Draw(Main.spriteBatch);
            return;
        }
        Vector2 forward = projectile.velocity.SafeNormalize(Vector2.UnitX);
        float length = MathHelper.Clamp(projectile.velocity.Length() * 2.3f, 13f, 32f);
        NianKiln.Fire(pos - forward * (length * .43f), new Vector2(10, length), visualKind,
            .34f, false, forward.ToRotation() - MathHelper.PiOver2).Draw(Main.spriteBatch);
    }

    public override void PostAI(Projectile projectile)
    {
        if (!gentleHoming || projectile.numUpdates != -1 || !projectile.friendly || projectile.hostile
            || projectile.damage <= 0 || projectile.minion || projectile.sentry
            || (uint)projectile.owner >= (uint)Main.maxPlayers
            || Main.player[projectile.owner].heldProj == projectile.whoAmI
            || ProjectileID.Sets.IsAWhip[projectile.type]
            || projectile.aiStyle is 3 or 7 or 19 or 99
            || projectile.ModProjectile?.ShouldUpdatePosition() == false)
            return;

        float speed = projectile.velocity.Length();
        if (!float.IsFinite(speed) || speed < 1.5f || ++homingAge < 6) return;
        Vector2 forward = projectile.velocity / speed;
        NPC target = targetIndex >= 0 ? Main.npc[targetIndex] : null;
        if (homingAge >= retargetAge)
        {
            retargetAge = homingAge + 12;
            target = FindTarget(projectile, forward);
            targetIndex = target?.whoAmI ?? -1;
            if (target != null && projectile.owner == Main.myPlayer) projectile.netUpdate = true;
        }
        if (target == null || !target.CanBeChasedBy(projectile)) return;
        Vector2 aim = (target.Center + target.velocity * 4f - projectile.Center).SafeNormalize(forward);
        if (Vector2.Dot(forward, aim) < -.10f) return;

        // Preserve native travel speed. Start gently, cap per-tick turn, and never snap or reverse.
        float blend = MathHelper.Lerp(.025f, .11f, MathHelper.Clamp((homingAge - 6f) / 24f, 0f, 1f));
        Vector2 inertial = Vector2.Lerp(forward, aim, blend);
        float angle = forward.ToRotation().AngleTowards(inertial.ToRotation(), .055f);
        projectile.velocity = angle.ToRotationVector2() * speed;
    }

    private static NPC FindTarget(Projectile projectile, Vector2 forward)
    {
        float best = 540f * 540f;
        NPC result = null;
        foreach (NPC candidate in Main.ActiveNPCs)
        {
            if (!candidate.CanBeChasedBy(projectile)) continue;
            Vector2 offset = candidate.Center - projectile.Center;
            float distance = offset.LengthSquared();
            float ahead = Vector2.Dot(forward, offset.SafeNormalize(forward));
            if (ahead < .15f || distance >= best) continue;
            float score = distance * (1.15f - .15f * ahead);
            if (score >= best || !Collision.CanHitLine(projectile.Center, 1, 1, candidate.Center, 1, 1)) continue;
            best = score;
            result = candidate;
        }
        return result;
    }

    public override void ModifyHitNPC(Projectile projectile, NPC target, ref NPC.HitModifiers modifiers)
    {
        if (!projectile.friendly || hitKind == ForgeKind.None || projectile.owner != Main.myPlayer
            || (uint)projectile.owner >= (uint)Main.maxPlayers) return;
        ForgeImprint.ApplyHitRule(hitKind, Main.player[projectile.owner], target, ref modifiers);
    }
}
