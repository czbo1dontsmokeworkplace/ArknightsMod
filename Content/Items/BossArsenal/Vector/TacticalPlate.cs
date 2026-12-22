using System;
using System.IO;
using ArknightsMod.Content.Projectiles;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using static ArknightsMod.Content.Items.BossArsenal.Vector.VectorEffects;

namespace ArknightsMod.Content.Items.BossArsenal.Vector;

public sealed class PlateFormation : ModBuff
{
    public override void SetStaticDefaults()
    {
        Main.buffNoTimeDisplay[Type] = Main.buffNoSave[Type] = true;
    }
    public override void Update(Player player, ref int buffIndex)
    {
        if (player.ownedProjectileCounts[ModContent.ProjectileType<TacticalPlate>()] > 0)
            player.buffTime[buffIndex] = 18000;
        else player.DelBuff(buffIndex--);
    }
}

public sealed class TacticalPlate : VectorAttack
{
    private const int Lock = 18, Land = 27, Recover = 36, Cycle = 56;
    private ref float Tick => ref Projectile.ai[1];
    private Vector2 contact;
    private Vector2 start;
    private Vector2 Tip => Projectile.Center + Vector2.UnitY * 32;
    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.MinionTargettingFeature[Type] = true;
        ProjectileID.Sets.MinionSacrificable[Type] = true;
    }
    public override void SetDefaults()
    {
        Prepare(DamageClass.Summon, 26, 2, 24);
        Projectile.minion = true;
        Projectile.minionSlots = 1;
        Projectile.netImportant = true;
    }

    public override bool ShouldUpdatePosition() => false;
    public override bool MinionContactDamage() => true;
    public override bool? CanDamage() => Tick >= Land && Tick <= Land + 2 ? null : false;
    public override bool? Colliding(Rectangle projHitbox, Rectangle target) => Touches(target, Tip, 84);
    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write(contact.X); writer.Write(contact.Y);
        writer.Write(start.X); writer.Write(start.Y);
    }
    public override void ReceiveExtraAI(BinaryReader reader)
    {
        contact = new(reader.ReadSingle(), reader.ReadSingle());
        start = new(reader.ReadSingle(), reader.ReadSingle());
    }

    private NPC SelectEnemy()
    {
        if (Owner.HasMinionAttackTargetNPC)
        {
            NPC marked = Main.npc[Owner.MinionAttackTargetNPC];
            if (marked.CanBeChasedBy() && Owner.DistanceSQ(marked.Center) < 1050 * 1050) return marked;
        }
        NPC nearest = null;
        float best = 820 * 820;
        foreach (NPC n in Main.ActiveNPCs)
        {
            if (!n.CanBeChasedBy()) continue;
            float d = Owner.DistanceSQ(n.Center);
            if (d >= best) continue;
            best = d;
            nearest = n;
        }
        return nearest;
    }

    public override void AI()
    {
        if (!Owner.active || Owner.dead || !Owner.HasBuff<PlateFormation>())
        {
            if (Local || !Owner.active || Owner.dead) Projectile.Kill();
            return;
        }
        Projectile.timeLeft = 2;
        int index = Projectile.minionPos;
        float drift = MathF.Sin((Main.GameUpdateCount % 3600) * .055f + index * 1.1f);
        Vector2 idle = Owner.MountedCenter - new Vector2(Owner.direction * (36 + index % 5 * 26),
            19 + index / 5 * 52 + (index % 5) * 7 + drift * 4);
        if (Projectile.DistanceSQ(Owner.Center) > 1800 * 1800)
        {
            Projectile.Center = idle;
            Tick = Projectile.ai[0] = 0;
            if (Local) Projectile.netUpdate = true;
        }

        if (Tick <= 0)
        {
            Projectile.Center = Vector2.Lerp(Projectile.Center, idle, .19f);
            Projectile.rotation = Projectile.rotation.AngleLerp(Owner.direction * (.24f + drift * .05f), .17f);
            // Stagger plates that acquire a target on the same frame.
            if (!Local || (Main.GameUpdateCount + (ulong)(index * 7)) % 19 != 0) return;
            NPC selected = SelectEnemy();
            if (selected == null) return;
            Projectile.ai[0] = selected.whoAmI + 1;
            Projectile.netUpdate = true;
        }
        Tick++;
        if (Tick <= Lock)
        {
            int id = (int)Projectile.ai[0] - 1;
            NPC n = id >= 0 && id < Main.maxNPCs ? Main.npc[id] : null;
            if (n == null || !n.CanBeChasedBy() || Owner.DistanceSQ(n.Center) > 1250 * 1250)
            {
                if (Local) { Tick = Projectile.ai[0] = 0; Projectile.netUpdate = true; }
                return;
            }
            Vector2 lead = n.velocity * (Land - Lock);
            contact = n.Center + Vector2.UnitY * Math.Min(18, n.height * .4f) +
                lead.SafeNormalize(Vector2.Zero) * Math.Min(78, lead.Length());
            Vector2 above = contact + new Vector2((index % 3 - 1) * 14, -174 - 26 * Tick / Lock);
            Projectile.Center = Vector2.Lerp(Projectile.Center, above, .27f);
            Projectile.rotation *= .77f;
            if (Tick == Lock)
            {
                start = Projectile.Center;
                if (Local) Projectile.netUpdate = true;
            }
        }
        else if (Tick <= Land)
        {
            float t = (Tick - Lock) / (Land - Lock);
            Projectile.Center = Vector2.Lerp(start, contact - Vector2.UnitY * 32, t * t * t);
            if (Tick == Land) Impact(contact, .78f);
        }
        else if (Tick > Recover)
        {
            Projectile.Center = Vector2.Lerp(Projectile.Center, idle, .14f);
            Projectile.rotation = Projectile.rotation.AngleLerp(Owner.direction * .24f, .15f);
            if (Tick >= Cycle) Tick = Projectile.ai[0] = 0;
        }
    }

    public override bool PreDraw(ref Color lightColor)
    {
        var atlas = ModContent.Request<Texture2D>("ArknightsMod/Assets/Advanced/RosmontisPlate01",
            AssetRequestMode.ImmediateLoad).Value;
        if (Tick > 0 && Tick < Land)
        {
            float k = Tick / Land;
            OperatorStroke.Ring(contact, 84 - k * 61, Ice, .45f + k * .4f, .26f);
            if (Tick > Lock)
                OperatorStroke.Prism(start, Tip, Ice, 10, .54f);
        }
        if (Tick >= Land && Tick < Recover + 5)
        {
            float t = (Tick - Land) / (Recover + 5 - Land);
            OperatorStroke.Ring(contact, 84 * MathF.Sqrt(t), Amber, 1 - t, .32f);
            OperatorStroke.Ring(contact, 102 * MathF.Sqrt(t), White, .72f * (1 - t), .23f);
        }
        Main.EntitySpriteDraw(atlas, Projectile.Center - Main.screenPosition, new Rectangle(27, 16, 72, 224),
            Color.Lerp(lightColor, Color.White, .81f), Projectile.rotation, new Vector2(36,112), .32f, SpriteEffects.None);
        return false;
    }
}
