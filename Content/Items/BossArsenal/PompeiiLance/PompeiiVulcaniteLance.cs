using System;
using System.Collections.Generic;
using ArknightsMod.Common.VisualEffects;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.BossArsenal.PompeiiLance;

// Based on Kevin's RR VulcaniteLanceJav, VulcaniteLanceJavPROJ and VulcaniteLanceJavSuperFlame.
// A hit or landing now anchors one sustained eruption, using the original dust families.
public sealed class PompeiiVulcaniteLance : ModItem
{
    internal const int BaseDamage = 64, SourceInterval = 25, ThrowInterval = SourceInterval * 2, DropDenominator = 4;
    internal const string AssetRoot = "ArknightsMod/Content/Items/BossArsenal/PompeiiLance/";

    public override void SetDefaults()
    {
        Item.width = 44;
        Item.height = 50;
        Item.damage = BaseDamage;
        Item.DamageType = DamageClass.Melee;
        Item.noMelee = Item.noUseGraphic = Item.useTurn = Item.autoReuse = true;
        Item.useStyle = ItemUseStyleID.Swing;
        Item.useTime = Item.useAnimation = ThrowInterval;
        Item.knockBack = 8.5f;
        Item.UseSound = SoundID.Item1;
        Item.value = Item.sellPrice(gold: 2);
        Item.rare = ItemRarityID.Orange;
        Item.shoot = ModContent.ProjectileType<PompeiiVulcaniteFlight>();
        Item.shootSpeed = 10f;
        Item.crit = 4;
    }

    public override void ModifyTooltips(List<TooltipLine> tooltips) =>
        tooltips.Add(new TooltipLine(Mod, "BossWeaponOrigin", Language.GetTextValue("Mods.ArknightsMod.BossWeaponOrigin",
            Mod.Find<ModNPC>("Pompeii").DisplayName.Value)));
}

public sealed class PompeiiVulcaniteFlight : ModProjectile
{
    public override string Texture => PompeiiVulcaniteLance.AssetRoot + "PompeiiVulcaniteLance";
    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 8;
        ProjectileID.Sets.TrailingMode[Type] = 2;
    }
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 32;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Melee;
        Projectile.penetrate = 1;
        Projectile.timeLeft = 600;
        Projectile.light = .5f;
        Projectile.ignoreWater = Projectile.tileCollide = true;
        Projectile.extraUpdates = 1;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = 14;
        Projectile.aiStyle = ProjAIStyleID.Arrow;
    }

    public override void AI()
    {
        Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver4;
        Projectile.velocity *= 1.005f;
        if (Main.dedServ) return;
        Lighting.AddLight(Projectile.Center, Color.Orange.ToVector3() * .55f);
        if (Main.rand.NextFloat() < .20f * PompeiiLanceEffects.VisualRatio)
        {
            int gore = Gore.NewGore(Projectile.GetSource_FromThis(), Projectile.position, Vector2.Zero, Main.rand.Next(375, 378), .75f);
            if (Main.gore.IndexInRange(gore))
            {
                Main.gore[gore].velocity = Projectile.velocity * (.1f * PompeiiLanceEffects.VisualRatio);
                Main.gore[gore].behindTiles = true;
            }
        }
        // RR's rotating impact uses vanilla lava (35), pixie (55), and Inferno Fork (174).
        // Carry a few of those lava flecks into flight independent of the original smoke/spark layers.
        if (Projectile.numUpdates == 0 && Projectile.timeLeft % 3 == 0
            && Main.rand.NextFloat() < PompeiiLanceEffects.VisualRatio)
            PompeiiLanceEffects.FlightLava(Projectile.Center, Projectile.velocity);
        if (Projectile.numUpdates % 3 == 0 && Main.rand.NextFloat() < PompeiiLanceEffects.VisualRatio)
            PompeiiLanceEffects.Spark(Projectile.Center, Projectile.velocity * PompeiiLanceEffects.VisualRatio,
                1.2f + MathHelper.Clamp(Projectile.ai[0] * .005f, 0f, 2f));
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Texture2D image = TextureAssets.Projectile[Type].Value;
        for (int i = Projectile.oldPos.Length - 1; i >= 1; i--)
        {
            if (Projectile.oldPos[i] == Vector2.Zero) continue;
            float opacity = (Projectile.oldPos.Length - i) / (float)Projectile.oldPos.Length;
            Vector2 position = Projectile.oldPos[i] + Projectile.Size / 2f - Main.screenPosition + new Vector2(0f, Projectile.gfxOffY);
            SpriteEffects flip = Projectile.oldSpriteDirection[i] == -1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            Main.EntitySpriteDraw(image, position, null, Projectile.GetAlpha(lightColor) * opacity, Projectile.oldRot[i], image.Size() * .5f,
                Projectile.scale, flip, 0f);
        }
        Vector2 at = Projectile.Center - Main.screenPosition + new Vector2(0f, Projectile.gfxOffY);
        Main.EntitySpriteDraw(image, at, null, Projectile.GetAlpha(lightColor), Projectile.rotation, image.Size() * .5f, Projectile.scale,
            Projectile.spriteDirection == -1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0f);
        return false;
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        target.AddBuff(BuffID.OnFire3, 300);
    }

    public override void OnKill(int timeLeft)
    {
        if (Projectile.owner != Main.myPlayer) return;
        int index = Projectile.NewProjectile(Projectile.GetSource_Death(), Projectile.Center, Vector2.Zero,
            ModContent.ProjectileType<PompeiiVulcaniteImpact>(), Math.Max(1, Projectile.damage / 3),
            Projectile.knockBack * .25f, Projectile.owner);
        if (!Main.projectile.IndexInRange(index)) return;
        Main.projectile[index].CritChance = Projectile.CritChance;
        Main.projectile[index].ArmorPenetration = Projectile.ArmorPenetration;
    }
}

public sealed class PompeiiVulcaniteImpact : ModProjectile
{
    internal const int Radius = 100, Lifetime = 43, PulseTicks = 10;
    public override string Texture => "ArknightsMod/Assets/null";
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = Radius * 2;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Melee;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = Projectile.hide = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = Lifetime;
        Projectile.usesIDStaticNPCImmunity = true;
        Projectile.idStaticNPCHitCooldown = PulseTicks;
    }
    public override bool ShouldUpdatePosition() => false;
    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        Vector2 closest = Vector2.Clamp(Projectile.Center, targetHitbox.TopLeft(), targetHitbox.BottomRight());
        return Vector2.DistanceSquared(Projectile.Center, closest) <= Radius * Radius;
    }
    public override void OnSpawn(IEntitySource source)
    {
        if (Main.dedServ) return;
        SoundEngine.PlaySound(SoundID.Item73, Projectile.Center);
        PompeiiLanceEffects.StampDeath(Projectile.Center);
        SoundEngine.PlaySound(SoundID.Item14 with { Volume = .55f, Pitch = .15f }, Projectile.Center);
        for (int i = 0; i < PompeiiLanceEffects.ReducedCount(18); i++)
        {
            Vector2 velocity = Main.rand.NextVector2Unit() * (Radius * Main.rand.NextFloat(.022f, .046f));
            Dust dust = Dust.NewDustPerfect(Projectile.Center, DustID.Torch, velocity, 100, new Color(255, 145, 92), Main.rand.NextFloat(1f, 1.45f));
            dust.noGravity = true;
        }
    }

    public override void AI()
    {
        if (Main.dedServ) return;
        int age = Lifetime - Projectile.timeLeft;
        int phase = age % PulseTicks;
        Lighting.AddLight(Projectile.Center, new Vector3(.9f, .31f, .06f) * (1f - .07f * phase));
        if (age > 0 && phase == 0)
            SoundEngine.PlaySound(SoundID.Item14 with { Volume = .28f, Pitch = .15f }, Projectile.Center);
        // Spread the same fourteen plume emissions across the entire damage window.
        if (age > 0 && age % 3 == 0)
            PompeiiLanceEffects.EmitTerminalPlume(Projectile.Center, age / 3);
    }
}

public sealed class PompeiiLanceEffects : ModSystem
{
    internal const float VisualRatio = .70f;
    private static readonly SoundStyle EruptionSound = new(PompeiiVulcaniteLance.AssetRoot + "VulcaniteBurst") { Volume = 2f };
    internal static int ReducedCount(int sourceCount) => (int)MathF.Round(sourceCount * VisualRatio);
    private static readonly int[] Types = [DustID.Pixie, DustID.Lava, DustID.InfernoFork];
    private static readonly Vector2[] Stroke =
    [
        new(-10, -20), new(-15, -10), new(-20, 0),
        new(10, -20), new(15, -10), new(20, 0),
        new(-5, 10), new(5, 10)
    ];
    private sealed class Glint
    {
        internal Vector2 Center, Velocity;
        internal float Scale;
        internal int Age, Life;
        internal bool Pulse;
    }
    private static readonly List<Glint> Glints = new(180);

    internal static void FlightLava(Vector2 center, Vector2 velocity)
    {
        Vector2 at = center - velocity.SafeNormalize(Vector2.UnitX) * 11f
            + Main.rand.NextVector2Circular(5f, 5f) * VisualRatio;
        Vector2 drift = (-velocity * .16f + Main.rand.NextVector2Circular(1.4f, 1.4f)) * VisualRatio;
        Dust lava = Dust.NewDustPerfect(at, DustID.Lava, drift, 130, default, Main.rand.NextFloat(1.1f, 1.55f));
        lava.noGravity = true;
    }

    internal static void Ember(Vector2 center, Vector2 speed, float maxScale)
    {
        Dust dust = Dust.NewDustPerfect(center, Types[Main.rand.Next(Types.Length)], speed, 217, default, Main.rand.NextFloat(1.85f, maxScale));
        dust.noGravity = true;
    }

    internal static void StampDeath(Vector2 center)
    {
        SoundEngine.PlaySound(EruptionSound, center);
        int pulses = ReducedCount(8);
        for (int i = 0; i < pulses; i++)
            if (Glints.Count < 360)
                Glints.Add(new Glint { Center = center, Velocity = (MathHelper.TwoPi * i / pulses).ToRotationVector2() * (2f * VisualRatio),
                    Pulse = true, Life = 20, Scale = .2f * VisualRatio });
        int budget = ReducedCount(Stroke.Length * 8);
        for (int i = 0; i < Stroke.Length; i++)
            for (int j = 0; j < budget / Stroke.Length + (i < budget % Stroke.Length ? 1 : 0); j++)
            {
                Vector2 where = center + (Stroke[i] + Main.rand.NextVector2Circular(2f, 2f)) * VisualRatio;
                Vector2 speed = (where - center).SafeNormalize(Vector2.Zero) * (2f * VisualRatio) * Main.rand.NextFloat(1.1f, 1.3f);
                Ember(where, speed, 2.35f);
            }
    }
    internal static void Spark(Vector2 center, Vector2 speed, float scale)
    {
        if (Glints.Count < 360)
            Glints.Add(new Glint { Center = center, Velocity = speed, Life = 7, Scale = scale });
    }
    internal static void EmitTerminalPlume(Vector2 center, int step)
    {
        const float radius = PompeiiVulcaniteImpact.Radius;
        float rotation = MathHelper.ToRadians(step * 7f);
        for (int i = 0; i < 3; i++)
        {
            float axis = rotation + i * (MathHelper.TwoPi / 3f);
            int count = ReducedCount(Main.rand.Next(7, 16));
            for (int j = 0; j < count; j++)
            {
                float angle = axis + Main.rand.NextFloat(-MathHelper.Pi / 6, MathHelper.Pi / 6);
                Ember(center, angle.ToRotationVector2() * (radius * Main.rand.NextFloat(.022f, .046f)), 2.05f);
            }
        }
        for (int i = 0; i < ReducedCount(8); i++)
        {
            Vector2 edge = Main.rand.NextVector2Unit();
            Ember(center + edge * (radius * .74f), edge * (radius * Main.rand.NextFloat(.006f, .013f)), 2.05f);
        }
    }
    public override void PostUpdateEverything()
    {
        for (int i = Glints.Count - 1; i >= 0; i--)
        {
            Glint g = Glints[i];
            if (++g.Age >= g.Life) { Glints.RemoveAt(i); continue; }
            g.Center += g.Velocity;
            g.Velocity *= .95f;
            if (!g.Pulse) g.Scale *= .95f;
        }
    }
    public override void PostDrawTiles()
    {
        if (Main.dedServ || Glints.Count == 0)
            return;

        // PostDrawTiles is outside Terraria's sprite batch. Keep this overlay's batch local.
        Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState,
            DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
        try
        {
            foreach (Glint g in Glints)
            {
                float u = g.Age / (float)g.Life;
                string optional = g.Pulse ? "CalamityMod/Particles/HollowCircleHardEdge" : "CalamityMod/Projectiles/StarProj";
                string fallback = PompeiiVulcaniteLance.AssetRoot + (g.Pulse ? "PulseMask" : "SparkMask");
                var art = EffectAlphaMasks.ForAlphaBlend(ModContent.Request<Texture2D>(
                    ModLoader.HasMod("CalamityMod") && ModContent.HasAsset(optional) ? optional : fallback,
                    ReLogic.Content.AssetRequestMode.ImmediateLoad).Value);
                if (g.Pulse)
                {
                    float k = MathHelper.Lerp(g.Scale, .03f * VisualRatio, 1 - MathF.Pow(1 - u, 4));
                    float opacity = MathF.Cos(MathHelper.PiOver2 * u);
                    Draw(art, g.Center, (Color.OrangeRed with { A = 0 }) * (opacity * opacity), new Vector2(156f, 390f) / art.Size() * k, 0f);
                }
                else
                {
                    float rotation = g.Velocity.ToRotation() + MathHelper.PiOver2;
                    Color glow = (Color.OrangeRed with { A = 0 }) * (1 - u * u * u);
                    Vector2 size = new Vector2(36f, 115.2f) / art.Size() * g.Scale;
                    Draw(art, g.Center, glow, size, rotation);
                    Draw(art, g.Center, glow, size * new Vector2(.45f, 1f), rotation);
                }
            }
        }
        finally
        {
            Main.spriteBatch.End();
        }
    }
    private static void Draw(Texture2D texture, Vector2 at, Color color, Vector2 scale, float rotation) =>
        Main.EntitySpriteDraw(texture, at - Main.screenPosition, null, color, rotation, texture.Size() * .5f, scale, SpriteEffects.None, 0f);
    public override void OnWorldUnload() => Glints.Clear();
    public override void Unload() => Glints.Clear();
}
