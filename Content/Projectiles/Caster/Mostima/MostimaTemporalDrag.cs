using ArknightsMod.Content.Items.Weapons.Caster.Mostima;
using ArknightsMod.Content.Buffs;
using ArknightsMod.Content.Buffs.ArmorSets;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Caster.Mostima;

public sealed class MostimaTemporalDrag : ModBuff
{
    public override string Texture => "Terraria/Images/Buff_" + BuffID.Slow;
    public override void SetStaticDefaults()
    {
        Main.debuff[Type] = true;
        Main.buffNoSave[Type] = true;
    }
}
// Keep the aim synchronized even between attacks, including when the mouse button is up.
public sealed class MostimaField : ModProjectile
{
    public override string Texture => "Terraria/Images/Projectile_0";
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 2;
        Projectile.tileCollide = false;
        Projectile.hide = true;
        Projectile.netImportant = true;
        Projectile.timeLeft = 120;
    }
    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => false;
    public override void AI()
    {
        Player player = Main.player[Projectile.owner];
        if (!player.active || player.dead || player.HeldItem.ModItem is not MostimaStaff ||
            (player.whoAmI == Main.myPlayer && !MostimaStaff.SkillActive(player, 2)))
        { Projectile.Kill(); return; }
        player.GetModPlayer<MostimaStaffPlayer>().Field = Projectile.whoAmI;
        Projectile.Center = player.MountedCenter;
        if (player.whoAmI != Main.myPlayer) return;
        Vector2 aim = MostimaStaff.Aim(player);
        if (Projectile.timeLeft <= 60 || (Main.GameUpdateCount % 3 == 0 &&
            Vector2.DistanceSquared(Projectile.velocity, aim) > .0004f))
        {
            Projectile.velocity = aim;
            Projectile.netUpdate = true;
            Projectile.timeLeft = 120;
        }
    }
}

public sealed class MostimaTemporalDragNPC : GlobalNPC
{
    internal const float Range = 660f;
    public override void PostAI(NPC npc)
    {
        if (npc.friendly || npc.townNPC || npc.velocity == Vector2.Zero) return;
        // Apply only the strongest movement reduction once; never decay the AI's stored velocity.
        float slow = npc.HasBuff<MostimaSlowDebuff>() ? MostimaSlowDebuff.SlowRatio : 0f;
        if ((!GoldenglowSlowNPC.IsBoss(npc) && npc.HasBuff<GoldenglowSlow>()) ||
            (!npc.boss && npc.realLife < 0 && npc.HasBuff<PassengerCurrentSlow>()))
            slow = .8f;
        if (slow < .25f && !npc.boss && npc.realLife < 0 && npc.knockBackResist > 0 &&
            npc.HasBuff<global::ArknightsMod.Content.Projectiles.Guard.Earthshaker.EarthshakerStagger>()) slow = .25f;
        if (slow < .6f && !npc.boss && npc.realLife < 0 && npc.HasBuff<CoreCasters.NightmareFetter>()) slow = .6f;
        if (slow < .45f && npc.realLife < 0 && npc.CanBeChasedBy())
        {
            foreach (Player player in Main.ActivePlayers)
            {
                if (player.dead || player.HeldItem.ModItem is not MostimaStaff) continue;
                Vector2 offset = npc.Center - player.MountedCenter;
                int index = player.GetModPlayer<MostimaStaffPlayer>().Field;
                if (Main.projectile.IndexInRange(index) && Main.projectile[index] is
                    { active: true, ModProjectile: MostimaField } field && field.owner == player.whoAmI)
                {
                    Vector2 axis = player.whoAmI == Main.myPlayer ? MostimaStaff.Aim(player) : field.velocity;
                    if (offset.LengthSquared() <= Range * Range && Vector2.Dot(offset, axis) >= 0)
                    { slow = .45f; break; }
                }
                else if (slow < .15f && offset.LengthSquared() <= 300f * 300f) slow = .15f;
            }
        }
        npc.position -= npc.velocity * slow;
    }
}
