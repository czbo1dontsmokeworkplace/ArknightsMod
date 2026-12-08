
using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

// Twisting Nether's piercing, layered blade re-scored as a fixed Empress-style bank.
public sealed class IsharmlaNetherBlade : ModProjectile
{
    internal const int ChargeTicks = 46, ActiveTicks = 96;
    internal const float LaneSpacing = 138f, CutWidth = 34f, TravelSpeed = 23f;
    private const float TrailReach = 21f, TipReach = 32f;
    private int ownerIndex = -1, encounter, age;
    private TideStage stage;
    private Vector2 origin;
    public override string Texture => "ArknightsMod/Assets/null";
    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 2300;
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 34;
        Projectile.hostile = true;
        Projectile.ignoreWater = true;
        Projectile.tileCollide = false;
        Projectile.penetrate = -1;
        Projectile.timeLeft = ChargeTicks + ActiveTicks + 14;
        CooldownSlot = ImmunityCooldownID.Bosses;
    }

    internal static void SpawnBank(Isharmla boss, Vector2 center, Vector2 heading, int damage, bool final)
    {
        if (!boss.Authority || boss.Cleaning) return;
        Vector2 axis = heading.SafeNormalize(Vector2.UnitX), across = new(-axis.Y, axis.X);
        int half = final ? 7 : 6;
        for (int lane = -half; lane <= half; lane++)
        {
            Vector2 offset = center + across * (lane * LaneSpacing);
            float clearance = axis.X > .5f ? offset.X - 80f : axis.X < -.5f ?
                Main.maxTilesX * 16f - 80f - offset.X : axis.Y > 0 ? offset.Y - 90f : Main.maxTilesY * 16f - 120f - offset.Y;
            Vector2 at = offset - axis * Math.Clamp(clearance, 100f, 950f);
            if (!IsharmlaAbyss.OnStage(at) && (at.X < 40f || at.X > Main.maxTilesX * 16f - 40f ||
                at.Y < 40f || at.Y > Main.maxTilesY * 16f - 40f)) continue;
            int id = Projectile.NewProjectile(boss.NPC.GetSource_FromAI(), at, axis,
                ModContent.ProjectileType<IsharmlaNetherBlade>(), damage, 0f, Main.myPlayer);
            if (id >= Main.maxProjectiles || Main.projectile[id].ModProjectile is not IsharmlaNetherBlade blade) continue;
            blade.ownerIndex = boss.NPC.whoAmI;
            blade.encounter = boss.Encounter;
            blade.stage = boss.Stage;
            blade.origin = at;
            blade.Projectile.netUpdate = true;
        }
    }
    internal bool OwnedBy(Isharmla boss) => ownerIndex == boss.NPC.whoAmI && encounter == boss.Encounter;
    private bool Bound => (uint)ownerIndex < Main.maxNPCs &&
        Main.npc[ownerIndex] is { active: true, ModNPC: Isharmla boss } && boss.Encounter == encounter &&
        !boss.Cleaning && boss.Transition == 0 && boss.Stage == stage;
    internal static bool IsCutting(int clock) => clock > ChargeTicks && clock < ChargeTicks + ActiveTicks;
    internal static bool Hits(Vector2 center, Vector2 axis, Rectangle target)
    {
        float distance = 0f;
        return Collision.CheckAABBvLineCollision(target.TopLeft(), target.Size(),
            center - axis * (TravelSpeed + TrailReach), center + axis * TipReach, CutWidth, ref distance);
    }

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write((short)ownerIndex); writer.Write(encounter); writer.Write((byte)stage);
        writer.Write((short)age); writer.WriteVector2(origin);
    }
    public override void ReceiveExtraAI(BinaryReader reader)
    {
        ownerIndex = reader.ReadInt16(); encounter = reader.ReadInt32(); stage = (TideStage)reader.ReadByte();
        age = Math.Clamp((int)reader.ReadInt16(), 0, ChargeTicks + ActiveTicks); origin = reader.ReadVector2();
    }

    public override bool ShouldUpdatePosition() => false;
    public override bool? CanCutTiles() => false;
    public override bool? CanDamage() => Bound && IsCutting(age) ? null : false;
    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) =>
        Bound && IsCutting(age) && Hits(Projectile.Center, Projectile.velocity.SafeNormalize(Vector2.UnitX), targetHitbox);

    public override void AI()
    {
        if (!Bound || ++age >= ChargeTicks + ActiveTicks)
        {
            if (Main.netMode != NetmodeID.MultiplayerClient) Projectile.Kill();
            return;
        }
        if (!IsCutting(age)) return;
        Vector2 axis = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        Projectile.Center = origin + axis * (TravelSpeed * (age - ChargeTicks));
        if (Main.dedServ || (age + Projectile.identity) % 3 != 0) return;
        // Two short-lived strands and a cold-green glint echo the RR blade without
        // filling the actual gaps between lanes with broad smoke or solid plates.
        Vector2 normal = new(-axis.Y, axis.X);
        for (int strand = 0; strand < 2; strand++)
        {
            float phase = age * .28f + Projectile.identity * .37f + strand * MathHelper.Pi;
            Vector2 offset = axis * (9f * MathF.Cos(phase) - 21f) + normal * (14f * MathF.Sin(phase));
            TidalParticles.Emit(TideParticle.Prism, Projectile.Center + offset, -axis * 2.1f,
                new Vector2(7f, 4f), strand == 0 ? new Color(103, 212, 255) : new Color(159, 255, 229), 13, axis.ToRotation());
        }
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (!Bound) return false;
        Vector2 axis = Projectile.velocity.SafeNormalize(Vector2.UnitX), normal = new(-axis.Y, axis.X);
        if (!IsCutting(age))
        {
            float warning = IsharmlaRules.Smooth(age / (float)ChargeTicks);
            Color tint = new(144, 222, 253);
            Vector2 end = origin + axis * (TravelSpeed * (ActiveTicks - 1) + TipReach);
            IsharmlaPresentation.DrawChargeLane(origin, end, tint, warning, CutWidth * .48f, visibility: .32f + warning * .52f);
            Flare(origin, axis, new Vector2(105, 36) * (.62f + warning * .38f), tint, warning * .78f);
            return false;
        }
        float energy = 1f - .55f * IsharmlaRules.Smooth((age - ChargeTicks - (ActiveTicks - 14)) / 14f);
        Vector2 center = Projectile.Center;
        Flare(center - axis * 62f, axis, new Vector2(167, 21), new Color(78, 169, 255), energy * .39f);
        Flare(center, axis, new Vector2(101, 48), new Color(86, 179, 255), energy * .60f);
        for (int strand = 0; strand < 2; strand++)
        {
            float phase = age * .24f + strand * MathHelper.Pi + Projectile.identity * .31f;
            Flare(center + normal * (10f * MathF.Sin(phase)), axis.RotatedBy(MathF.Cos(phase) * .22f),
                new Vector2(102, 13), strand == 0 ? new Color(174, 238, 255) : new Color(127, 173, 255), energy * .70f);
        }
        Flare(center + axis * 6f, axis, new Vector2(83, 15), new Color(226, 252, 255), energy);
        return false;
    }

    private static void Flare(Vector2 center, Vector2 axis, Vector2 size, Color tint, float opacity)
    {
        Texture2D glint = IsharmlaVisuals.Glow;
        Main.spriteBatch.Draw(glint, center - Main.screenPosition, null,
            new Color(tint.R, tint.G, tint.B, 0) * opacity, axis.ToRotation(), glint.Size() * .5f,
            size / glint.Size(), SpriteEffects.None, 0);
    }
}

