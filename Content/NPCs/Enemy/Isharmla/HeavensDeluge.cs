using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed class HeavensDeluge : IsharmlaArsenalItem
{
    protected override int Placeholder => ItemID.Megashark;
    // At range, seven main rounds and one torpedo must carry the full cycle without the short cone.
    internal const int BaseDamage = 102;
    internal const int FireInterval = 5;
    internal const int BileCadence = 3; // RR fires a short liquid cone on each third main round.
    internal const int TorpedoInterval = 35; // Independent RR fire clock.
    internal const int NukeCooldown = 600;
    internal const float ConversionSpeed = 28.8f; // RR late-game (24 + 6 × 2) × .8.
    internal const float BileDamage = .18f;
    internal const float TorpedoDamage = 1.34f;
    internal const float NukeDamage = 8.5f;
    private static readonly SoundStyle MachineGunSound = SoundID.Item11 with { Volume = .58f };

    public override void SetDefaults()
    {
        Weapon(BaseDamage, DamageClass.Ranged, FireInterval);
        Item.width = 64; Item.height = 26;
        Item.useAmmo = AmmoID.Bullet;
        Item.shoot = ProjectileID.Bullet;
        Item.shootSpeed = 18f;
        Item.knockBack = 2.5f;
        Item.UseSound = null; // The two modes each play their own sound.
    }

    public override bool AltFunctionUse(Player player) => true;
    public override bool NeedsAmmo(Player player) => player.altFunctionUse != 2;
    public override bool CanConsumeAmmo(Item ammo, Player player) => player.altFunctionUse != 2;
    public override bool? CanAutoReuseItem(Player player) => player.altFunctionUse == 2 ? true : null;
    public override bool CanUseItem(Player player) => player.altFunctionUse != 2
        || player.GetModPlayer<IsharmlaArsenalPlayer>().Cooldown == 0;

    public override Vector2? HoldoutOffset() => new Vector2(-22, -11);

    internal static bool ConvertsAmmo(int ammo) => ammo is ItemID.MusketBall or ItemID.SilverBullet or ItemID.TungstenBullet;

    public override void ModifyShootStats(Player player, ref Vector2 position, ref Vector2 velocity, ref int type,
        ref int damage, ref float knockback)
    {
        Vector2 muzzle = FirearmMount.Safe(player, position + velocity.SafeNormalize(Vector2.UnitX * player.direction) * 68f);
        if (Collision.CanHitLine(position, 1, 1, muzzle, 1, 1))
            position = muzzle;
    }

    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position,
        Vector2 velocity, int type, int damage, float knockback)
    {
        if (player.whoAmI != Main.myPlayer) return false;
        var state = player.GetModPlayer<IsharmlaArsenalPlayer>();
        if (player.altFunctionUse == 2)
        {
            if (!state.TryLaunch(Main.GameUpdateCount)) return false;
            Vector2 delta = Main.MouseWorld - player.MountedCenter;
            Vector2 target = player.MountedCenter + delta.SafeNormalize(Vector2.Zero) * Math.Min(delta.Length(), 1600f);
            target = Vector2.Clamp(target, new Vector2(48, 48), new Vector2(Main.maxTilesX * 16f - 48, Main.maxTilesY * 16f - 48));
            Spawn(target, Vector2.Zero, ModContent.ProjectileType<TideNukeWarhead>(),
                Math.Max(1, (int)(player.GetWeaponDamage(Item) * NukeDamage)), 7f);
            SoundEngine.PlaySound(SoundID.Item92 with { Volume = .66f, Pitch = -.25f }, player.Center);
            return false;
        }

        SoundEngine.PlaySound(MachineGunSound, position);
        Vector2 aim = velocity.SafeNormalize(Vector2.UnitX * player.direction);
        state.RecordBullet(Main.GameUpdateCount, out bool bile, out bool torpedo);
        if (bile)
        {
            for (int i = -1; i <= 1; i++)
            {
                float spread = MathHelper.ToRadians(i * 12 + Main.rand.NextFloat(-2, 2));
                Spawn(position, aim.RotatedBy(spread) * Main.rand.NextFloat(8f, 13f),
                    ModContent.ProjectileType<TideBileDroplet>(), Math.Max(1, (int)(damage * BileDamage)), knockback * .25f);
            }
        }
        if (torpedo)
            Spawn(position, aim * 13.5f, ModContent.ProjectileType<TideSeekingMissile>(),
                Math.Max(1, (int)(damage * TorpedoDamage)), knockback + 1f);

        if (!ConvertsAmmo(source.AmmoItemIdUsed)) return true; // Normal Terraria ammo type, velocity and traits.
        int converted = Spawn(position, aim * ConversionSpeed, ModContent.ProjectileType<TidePressureRound>(), damage, knockback);
        if (Main.projectile.IndexInRange(converted))
            Main.projectile[converted].ArmorPenetration = player.GetWeaponArmorPenetration(Item) + 8;
        return false;

        int Spawn(Vector2 at, Vector2 speed, int projectile, int power, float kb)
        {
            int index = Projectile.NewProjectile(source, at, speed, projectile, power, kb, player.whoAmI);
            if (Main.projectile.IndexInRange(index))
                Main.projectile[index].CritChance = player.GetWeaponCrit(Item);
            return index;
        }
    }

    public override void PostDrawInInventory(SpriteBatch batch, Vector2 position, Rectangle frame, Color drawColor,
        Color itemColor, Vector2 origin, float scale)
    {
        var state = Main.LocalPlayer.GetModPlayer<IsharmlaArsenalPlayer>();
        if (state.Cooldown <= 0) return;
        float ready = 1f - MathHelper.Clamp(state.Cooldown / (float)NukeCooldown, 0f, 1f);
        int x = (int)position.X - 15;
        int y = (int)(position.Y + Math.Min(16f, frame.Height * scale / 2f) + 3f);
        Texture2D pixel = TextureAssets.MagicPixel.Value;
        batch.Draw(pixel, new Rectangle(x, y, 30, 4), new Rectangle(0, 0, 1, 1), new Color(8, 23, 39, 235));
        batch.Draw(pixel, new Rectangle(x + 1, y + 1, 28, 2), new Rectangle(0, 0, 1, 1), new Color(27, 65, 83));
        int filled = (int)MathF.Round(28 * ready);
        if (filled > 0)
            batch.Draw(pixel, new Rectangle(x + 1, y + 1, filled, 2), new Rectangle(0, 0, 1, 1),
                state.Cooldown == 0 ? new Color(150, 246, 247) : new Color(58, 159, 222));
    }
}

public sealed class IsharmlaArsenalPlayer : ModPlayer
{
    private int bulletCount;
    private ulong lastShot;
    private ulong lastTorpedo;
    private bool hasTorpedoTime;
    private ulong beganCooldown;

    public int Cooldown { get; private set; }
    public override void PostUpdate() => AdvanceCooldown(Main.GameUpdateCount);
    internal void AdvanceCooldown(ulong tick) { if (Cooldown > 0 && tick != beganCooldown) Cooldown--; }
    public override void SaveData(TagCompound tag)
    {
        if (Cooldown > 0) tag["IsharmlaNukeCooldown"] = Cooldown;
    }
    public override void LoadData(TagCompound tag) =>
        Cooldown = Math.Clamp(tag.GetInt("IsharmlaNukeCooldown"), 0, HeavensDeluge.NukeCooldown);

    internal bool TryLaunch(ulong tick)
    {
        if (Cooldown != 0) return false;
        beganCooldown = tick;
        Cooldown = HeavensDeluge.NukeCooldown;
        return true;
    }

    internal void RecordBullet(ulong tick, out bool bile, out bool torpedo)
    {
        if (tick - lastShot > 90)
            bulletCount = 0;
        lastShot = tick;
        bile = ++bulletCount >= HeavensDeluge.BileCadence;
        if (bile) bulletCount = 0;
        torpedo = !hasTorpedoTime || tick - lastTorpedo >= HeavensDeluge.TorpedoInterval;
        if (torpedo)
        {
            lastTorpedo = tick;
            hasTorpedoTime = true;
        }
    }
}
