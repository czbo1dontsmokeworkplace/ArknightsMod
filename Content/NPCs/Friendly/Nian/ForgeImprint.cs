using System;
using System.Collections.Generic;
using System.IO;
using ArknightsMod.Content.Items.Weapons.Sniper.Exusiai;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArknightsMod.Content.NPCs.Friendly;

public sealed class ForgeImprint : GlobalItem
{
    public override bool InstancePerEntity => true;
    internal ForgeKind Mode { get; set; }
    private int contactFurnacePhase;
    internal bool RedForge => Mode == ForgeKind.RedFurnace;
    public override bool AppliesToEntity(Item entity, bool lateInstantiation) =>
        lateInstantiation && NianForge.Eligible(entity);

    public override void SaveData(Item item, TagCompound tag)
    {
        if (Mode != ForgeKind.None) tag["ForgeKind"] = (int)Mode;
    }
    public override void LoadData(Item item, TagCompound tag)
    {
        int kind = tag.ContainsKey("ForgeKind") ? tag.GetInt("ForgeKind") : (tag.GetBool("RedForge") ? 1 : 0);
        Mode = kind >= 0 && kind <= (int)ForgeKind.SmallWonders ? (ForgeKind)kind : ForgeKind.None;
    }
    public override void NetSend(Item item, BinaryWriter writer) => writer.Write((byte)Mode);
    public override void NetReceive(Item item, BinaryReader reader)
    {
        byte kind = reader.ReadByte();
        Mode = kind <= (byte)ForgeKind.SmallWonders ? (ForgeKind)kind : ForgeKind.None;
    }
    public override void ModifyTooltips(Item item, List<TooltipLine> lines)
    {
        if (Mode == ForgeKind.None) return;
        lines.Add(new TooltipLine(Mod, "ForgeImprint", NianForge.Say("Tooltip",
            NianForge.Say(Mode + "Name"), NianForge.Say(Mode + "Short")))
        {
            OverrideColor = Color.Lerp(NianKiln.Tint(Mode), Color.Wheat, .23f)
        });
    }

    public override bool PreDrawInInventory(Item item, SpriteBatch batch, Vector2 position, Rectangle frame,
        Color drawColor, Color itemColor, Vector2 origin, float scale)
    {
        if (Mode == ForgeKind.None) return true;
        Vector2 center = position + (frame.Size() * .5f - origin) * scale;
        float width = MathHelper.Clamp(Math.Max(frame.Width, frame.Height) * scale + 9f, 24f, 45f);
        float strength = drawColor.A / 255f * .69f;
        NianKiln.Hearth(batch, center, Mode, width, strength, item.type % 23 * .13f);
        NianKiln.Outline(batch, TextureAssets.Item[item.type].Value, frame, position, origin, scale, Mode, strength * .65f);
        return true;
    }

    public override bool PreDrawInWorld(Item item, SpriteBatch batch, Color lightColor, Color alphaColor,
        ref float rotation, ref float scale, int whoAmI)
    {
        if (Mode != ForgeKind.None)
            NianKiln.Hearth(batch, item.Center - Main.screenPosition, Mode,
                MathHelper.Clamp(Math.Max(item.width, item.height) * scale + 14f, 32f, 64f), .52f, whoAmI * .14f);
        return true;
    }

    public override bool CanConsumeAmmo(Item weapon, Item ammo, Player player) =>
        Mode != ForgeKind.AmmoSeal || !NianForge.Supports(weapon, Mode);

    public override void ModifyWeaponDamage(Item item, Player player, ref StatModifier damage)
    {
        // Apply the cost once at the weapon, before shots can split into homing children.
        if (Mode == ForgeKind.SoftHoming && NianForge.Supports(item, Mode)) damage *= .8f;
    }

    // Stop the weapon's Shoot chain. The contact swing and UseAnimation burst are independent.
    public override bool CanShoot(Item item, Player player) =>
        Mode != ForgeKind.FlameBurst || !NianForge.Supports(item, Mode);

    public override void UseAnimation(Item item, Player player)
    {
        if (player.whoAmI != Main.myPlayer || Mode != ForgeKind.FlameBurst
            || !NianForge.Supports(item, Mode)) return;

        Vector2 facing = new(player.direction == 0 ? 1 : player.direction, 0f);
        Vector2 direction = (Main.MouseWorld - player.MountedCenter).SafeNormalize(facing);
        // Keep the burst at the swing, not at the cursor or at every projectile hit.
        if (Vector2.Dot(direction, facing) < 0f) direction = facing;
        float reach = MathHelper.Clamp(Math.Max(item.width, item.height) * item.scale * .73f, 27f, 72f);
        Vector2 position = player.MountedCenter + direction * reach;
        if (!Collision.CanHitLine(player.MountedCenter, 1, 1, position, 1, 1))
            position = player.MountedCenter;
        int damage = (int)Math.Clamp((long)player.GetWeaponDamage(item) * 3L / 2L, 1L, int.MaxValue);
        Projectile.NewProjectile(player.GetSource_ItemUse(item), position, Vector2.Zero,
            ModContent.ProjectileType<NianFlameBurst>(), damage, item.knockBack * .6f, player.whoAmI);
    }

    public override bool? UseItem(Item item, Player player)
    {
        if (player.whoAmI == Main.myPlayer && RedForge && NianForge.Supports(item, Mode) && !item.noMelee
            && item.shoot == ProjectileID.None)
        {
            contactFurnacePhase = player.GetModPlayer<ForgeRhythm>().RegisterRound(Main.GameUpdateCount, true);
            if (contactFurnacePhase is 2 or -2)
                RedForgeFlare.Spawn(player.GetSource_ItemUse(item), player.Center, new Vector2(player.direction, 0),
                    player.whoAmI, contactFurnacePhase > 0 ? 1 : -1);
        }
        return null;
    }

    public override void ModifyShootStats(Item item, Player player, ref Vector2 position, ref Vector2 velocity,
        ref int type, ref int damage, ref float knockback)
    {
        if (player.whoAmI != Main.myPlayer || item.ModItem is ExusiaiVector) return;
        if ((RedForge && NianForge.Supports(item, Mode))
            || (item.useAmmo > 0 && item.CountsAsClass(DamageClass.Ranged)))
        {
            int phase = player.GetModPlayer<ForgeRhythm>().RegisterRound(Main.GameUpdateCount, RedForge);
            contactFurnacePhase = phase;
            damage = ForgeRhythm.Apply(damage, phase);
            if (phase is 2 or -2)
                RedForgeFlare.Spawn(player.GetSource_ItemUse(item), position, velocity.SafeNormalize(Vector2.UnitX),
                    player.whoAmI, phase > 0 ? 1 : -1);
        }
        if (Mode == ForgeKind.BloodPact && NianForge.Supports(item, Mode))
        {
            bool high = player.statManaMax2 > 0 && player.statMana * 2 >= player.statManaMax2;
            damage = Math.Max(1, (int)MathF.Round(damage * (high ? 1.45f : .70f)));
            player.GetModPlayer<ForgeRhythm>().TryFlare(position, velocity, ForgeKind.BloodPact, high);
        }
    }

    public override void ModifyHitNPC(Item item, Player player, NPC target, ref NPC.HitModifiers modifiers)
    {
        if (player.whoAmI != Main.myPlayer || !NianForge.Supports(item, Mode)) return;

        if (Mode is ForgeKind.Sundering or ForgeKind.Reversal)
            ApplyHitRule(Mode, player, target, ref modifiers);
        else if (Mode == ForgeKind.RedFurnace && contactFurnacePhase != 0)
            modifiers.SourceDamage *= contactFurnacePhase > 0 ? 1.65f : .65f;
        else if (Mode == ForgeKind.BloodPact)
        {
            bool high = player.statManaMax2 > 0 && player.statMana * 2 >= player.statManaMax2;
            modifiers.SourceDamage *= high ? 1.45f : .70f;
            player.GetModPlayer<ForgeRhythm>().TryFlare(target.Center, target.Center - player.Center, Mode, high);
        }
    }

    internal static void ApplyHitRule(ForgeKind kind, Player player, NPC target, ref NPC.HitModifiers modifiers)
    {
        // One adjustment per hit. Damage and combat rules always use the target being hit, not a global scan.
        bool boosted = kind == ForgeKind.Sundering ? target.defense >= 25 : target.life * 2L <= target.lifeMax;
        modifiers.SourceDamage *= (kind, boosted) switch
        {
            (ForgeKind.Sundering, true) => 1.40f,
            (ForgeKind.Sundering, false) => .78f,
            (ForgeKind.Reversal, true) => 1.35f,
            _ => .78f
        };
        if (boosted && kind == ForgeKind.Sundering) modifiers.ArmorPenetration += 8;
        player.GetModPlayer<ForgeRhythm>().TryFlare(target.Center, target.Center - player.Center, kind, boosted);
    }
}
