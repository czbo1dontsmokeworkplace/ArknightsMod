using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed class IsharmlaRiptideBottle : ModProjectile
{
    public const int RiseTicks = 32, FuseTicks = 27, StaggerTicks = 5;
    private const int BurstTicks = 37, BurstHitTicks = 7;
    private const int MaxBottles = 6;
    private const float BlastRadius = 79f;
    private static readonly Color PaleWater = new(156, 220, 255);
    private static readonly Color Foam = new(226, 247, 255);

    public override string Texture => "Terraria/Images/Item_" + ItemID.Bottle;

    private Vector2 origin, apex;
    private bool configured;
    private int volleySlot;
    private int Age => (int)Projectile.ai[2];
    private int BurstAge => Age - RiseTicks - FuseTicks;
    private Isharmla Boss
    {
        get
        {
            int index = (int)Projectile.ai[0];
            return (uint)index < Main.maxNPCs && Main.npc[index] is { active: true, ModNPC: Isharmla boss }
                && boss.Encounter == (int)Projectile.ai[1] && boss.Transition == 0
                && boss.Stage != TideStage.Finale && boss.MissingPlayers == 0 ? boss : null;
        }
    }

    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 1080;

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 180;
        Projectile.hostile = true;
        Projectile.ignoreWater = true;
        Projectile.tileCollide = false;
        Projectile.penetrate = -1;
        Projectile.timeLeft = RiseTicks + FuseTicks + BurstTicks + StaggerTicks * MaxBottles;
        CooldownSlot = ImmunityCooldownID.Bosses;
    }

    internal static void SpawnVolley(Isharmla boss, Vector2 origin, Vector2 aim, int damage, int count = 5)
    {
        if (!boss.Authority) return;
        count = Math.Clamp(count, 2, MaxBottles);
        float steering = MathHelper.Clamp(aim.X - origin.X, -275f, 275f);
        float altitude = MathHelper.Clamp(origin.Y - aim.Y + 88f, 115f, 290f);
        float spreadLimit = (count - 1) * 95f;
        float centerX = MathHelper.Clamp(origin.X + steering, 112f + spreadLimit, Main.maxTilesX * 16f - 112f - spreadLimit);
        for (int slot = 0; slot < count; slot++)
        {
            // Lightly interleave the heights so the salvo hangs in a fan instead of a solid wall.
            float spread = (slot - (count - 1) * .5f) * 190f;
            Vector2 detonation = new(centerX + spread, origin.Y - altitude - (slot % 2 == 0 ? 30f : 0f));
            detonation.Y = MathHelper.Clamp(detonation.Y, 112f, Main.maxTilesY * 16f - 112f);
            int index = Projectile.NewProjectile(boss.NPC.GetSource_FromAI(), origin, Vector2.Zero,
                ModContent.ProjectileType<IsharmlaRiptideBottle>(), damage, 0f, Main.myPlayer,
                boss.NPC.whoAmI, boss.Encounter, -slot * StaggerTicks);
            if (index < Main.maxProjectiles && Main.projectile[index].ModProjectile is IsharmlaRiptideBottle shot)
            {
                shot.origin = origin;
                shot.apex = detonation;
                shot.volleySlot = slot;
                shot.configured = true;
                shot.Projectile.netUpdate = true;
            }
        }
    }

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write(configured);
        writer.WriteVector2(origin);
        writer.WriteVector2(apex);
        writer.Write((byte)volleySlot);
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        configured = reader.ReadBoolean();
        origin = reader.ReadVector2();
        apex = reader.ReadVector2();
        volleySlot = reader.ReadByte();
    }

    public override bool ShouldUpdatePosition() => false;

    public override void AI()
    {
        if (!configured || Boss == null)
        {
            if (Main.netMode != NetmodeID.MultiplayerClient) Projectile.Kill();
            return;
        }

        Projectile.ai[2]++;
        if (Age < 0) return;
        if (BurstAge >= BurstTicks)
        {
            if (Main.netMode != NetmodeID.MultiplayerClient) Projectile.Kill();
            return;
        }

        Vector2 previous = Projectile.Center;
        float t = MathHelper.Clamp(Age / (float)RiseTicks, 0f, 1f);
        float altitude = 1f - (1f - t) * (1f - t);
        Projectile.Center = new Vector2(MathHelper.Lerp(origin.X, apex.X, t), MathHelper.Lerp(origin.Y, apex.Y, altitude));
        Projectile.rotation = MathHelper.Clamp((apex.X - origin.X) / 480f, -1f, 1f) * MathHelper.TwoPi * t * (1.6f - .6f * t);
        if (Main.dedServ) return;

        if (Age % 3 == 0 && BurstAge < 0)
            IsharmlaWaterDebris.NativeTrail(Projectile.Center, Projectile.Center - previous, Age % 6 == 0, false, .86f, .87f);
        if (BurstAge == 0)
        {
            SoundEngine.PlaySound(SoundID.Shatter with { Volume = .53f, Pitch = .23f, MaxInstances = 6 }, apex);
            IsharmlaWaterDebris.Burst(apex, 31);
            for (int i = 0; i < 16; i++)
            {
                Vector2 v = (i * MathHelper.TwoPi / 16f).ToRotationVector2() * Main.rand.NextFloat(2.8f, 7f);
                Dust dust = Dust.NewDustPerfect(apex, DustID.RainbowTorch, v, 0, PaleWater, Main.rand.NextFloat(.48f, .81f));
                dust.noGravity = true;
            }
        }
        if (BurstAge >= 0 && BurstAge < BurstTicks - 3 && BurstAge % 3 == 0)
        {
            int spokes = volleySlot % 2 == 0 ? 4 : 6;
            float distance = SpokeDistance();
            for (int i = 0; i < spokes; i++)
            {
                Vector2 dir = SpokeAxis(i, spokes);
                IsharmlaWaterDebris.NativeTrail(apex + dir * distance, dir * (BurstAge < 15 ? 5f : -3f),
                    BurstAge % 6 == 0, false, .82f, .92f);
            }
        }
        Lighting.AddLight(Projectile.Center, new Vector3(.17f, .43f, .65f) * (BurstAge < 0 ? .42f : .75f));
    }

    public override bool? CanDamage() => configured && Boss != null && BurstAge >= 0 && BurstAge < BurstHitTicks ? null : false;

    private float ContactRadius => MathHelper.Lerp(BlastRadius * .52f, BlastRadius, IsharmlaRules.Smooth((BurstAge + 1) / 4f));

    public override bool? Colliding(Rectangle projectileHitbox, Rectangle targetHitbox)
    {
        if (CanDamage() == false) return false;
        Vector2 nearest = new(MathHelper.Clamp(apex.X, targetHitbox.Left, targetHitbox.Right),
            MathHelper.Clamp(apex.Y, targetHitbox.Top, targetHitbox.Bottom));
        float radius = ContactRadius;
        return Vector2.DistanceSquared(apex, nearest) <= radius * radius;
    }

    private Vector2 SpokeAxis(int spoke, int spokes) => (spoke * MathHelper.TwoPi / spokes + .78f + volleySlot * .32f).ToRotationVector2();

    private float SpokeDistance()
    {
        if (BurstAge < 15) return MathHelper.Lerp(6f, BlastRadius, IsharmlaRules.Smooth(BurstAge / 15f));
        return MathHelper.Lerp(BlastRadius, BlastRadius * .28f, IsharmlaRules.Smooth((BurstAge - 15) / (float)(BurstTicks - 15)));
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (!configured || Boss == null || Age < 0 || BurstAge >= BurstTicks) return false;
        Texture2D ring = IsharmlaVisuals.Art("RiptideBottleWake");
        if (BurstAge < 0)
        {
            float power = IsharmlaRules.Smooth((Age - 6) / (float)(RiseTicks + FuseTicks - 6));
            if (power > .003f)
            {
                float opacity = (.37f + .42f * power) * MathHelper.Clamp((Age - 6) / 12f, 0f, 1f);
                DrawRing(ring, apex, BlastRadius, PaleWater * opacity, volleySlot * .17f);
                IsharmlaVisuals.Orb(apex, new Vector2(14 + 14 * power), Foam * (power * .40f));
            }

            Vector2 center = Projectile.Center;
            IsharmlaVisuals.Orb(center, new Vector2(16 + 19 * power), PaleWater * (.47f + .22f * power));
            Main.instance.LoadItem(ItemID.Bottle);
            Texture2D item = TextureAssets.Item[ItemID.Bottle].Value;
            Main.spriteBatch.Draw(item, center - Main.screenPosition, null, Color.Lerp(lightColor, Foam, .65f),
                Projectile.rotation, item.Size() * .5f, 1.22f, SpriteEffects.None, 0f);
            return false;
        }

        float fade = 1f - IsharmlaRules.Smooth((BurstAge - 6) / (float)(BurstTicks - 6));
        float pressure = 1f - IsharmlaRules.Smooth(BurstAge / 15f);
        float rimRadius = BurstAge < BurstHitTicks ? ContactRadius
            : MathHelper.Lerp(BlastRadius, BlastRadius * 1.12f, IsharmlaRules.Smooth((BurstAge - BurstHitTicks) / 21f));
        if (pressure > .008f)
            IsharmlaVisuals.DrawField(apex, new Vector2(rimRadius * 2.1f), BurstAge * .025f, PaleWater * (.55f * pressure),
                "PressureMuzzle", 1f, lightOnly: true);
        DrawRing(ring, apex, rimRadius, Foam * (.78f * fade), -BurstAge * .028f);
        DrawRing(ring, apex, rimRadius * .81f, PaleWater * (.35f * fade), BurstAge * .041f);
        IsharmlaVisuals.Orb(apex, new Vector2(38 + 18 * pressure), Foam * (.58f * pressure));
        int numSpokes = volleySlot % 2 == 0 ? 4 : 6;
        float spokesReach = SpokeDistance();
        for (int i = 0; i < numSpokes; i++)
        {
            Vector2 axis = SpokeAxis(i, numSpokes);
            Vector2 at = apex + axis * spokesReach;
            float intensity = fade * (.64f + .25f * MathF.Sin(i * 4.4f + BurstAge * .21f));
            DrawGlint(at - axis * 9f, axis, new Vector2(23f, 2.7f), PaleWater * intensity);
            DrawGlint(at, axis, new Vector2(11f, 1.06f), Foam * intensity);
        }
        return false;
    }

    private static void DrawRing(Texture2D texture, Vector2 center, float radius, Color tint, float angle)
      => Main.spriteBatch.Draw(texture, center - Main.screenPosition, null, tint, angle, texture.Size() * .5f,
          radius / (texture.Width * .46f), SpriteEffects.None, 0f);

    private static void DrawGlint(Vector2 center, Vector2 axis, Vector2 scale, Color color)
    {
        Texture2D glow = IsharmlaVisuals.Glow;
        Main.spriteBatch.Draw(glow, center - Main.screenPosition, null, color, axis.ToRotation(), glow.Size() * .5f,
            scale * 2f / glow.Size(), SpriteEffects.None, 0f);
    }
}

