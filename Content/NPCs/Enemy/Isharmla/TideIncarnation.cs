using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed class TideIncarnation : TideItem
{
    protected override string IconArt => nameof(TideIncarnation);
    public override void SetDefaults()
    {
        Item.damage = 435;
        Weapon(DamageClass.Generic, 15);
        Item.noUseGraphic = true;
        Item.shoot = ModContent.ProjectileType<LeviathanForm>();
        Item.shootSpeed = 1f;
    }

    public override bool AltFunctionUse(Player player) => true;
    public override bool CanUseItem(Player player)
    {
        var form = player.GetModPlayer<LeviathanPlayer>().Form;
        if (form?.Opening == true) return false;
        return player.altFunctionUse == 2 ? form != null && form.Ready : form == null || !form.Casting;
    }

    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position,
        Vector2 velocity, int type, int damage, float knockback)
    {
        if (player.whoAmI != Main.myPlayer) return false;
        var state = player.GetModPlayer<LeviathanPlayer>();
        if (state.Form == null)
        {
            if (player.altFunctionUse == 2 || player.ownedProjectileCounts[type] > 0) return false;
            player.mount.Dismount(player);
            player.RemoveAllGrapplingHooks();
            Projectile.NewProjectile(source, player.Center, Vector2.Zero, type, damage, knockback,
                player.whoAmI, (Main.MouseWorld - player.Center).ToRotation());
        }
        else if (player.altFunctionUse == 2) state.Form.Charge();
        else if (!state.Form.Ramming) state.Form.Volley(damage, knockback);
        return false;
    }
}

public sealed class LeviathanPlayer : ModPlayer
{
    private LeviathanForm current;
    internal LeviathanForm Form => current != null && current.Projectile.active &&
        current.Projectile.ModProjectile == current && Player.active && !Player.dead &&
        Player.HeldItem.ModItem is TideIncarnation ? current : null;
    internal const float SwimSpeed = 11.8f;
    private Vector2 motion, dash, dashStart, lastClear;
    private int cooldown, previousKeys;
    private readonly int[] taps = new int[4];

    internal void Enter(LeviathanForm form)
    {
        current = form;
        motion = Player.velocity;
        lastClear = Player.position;
        cooldown = previousKeys = 0;
        System.Array.Clear(taps);
    }

    private bool Clear(Vector2 pos) => !Collision.SolidCollision(pos, Player.width, Player.height);

    private void Leave()
    {
        current = null;
        if (Player.dead || !Player.active || Player.whoAmI != Main.myPlayer) return;
        Player.fallStart = (int)(Player.position.Y / 16f);
        Player.velocity *= .35f;
        if (Clear(Player.position)) return;
        // Prefer a nearby opening. Long tunnels can be much deeper than the search radius.
        Vector2 exit = lastClear;
        for (int radius = 1; radius <= 16; radius++)
        {
            for (int i = 0; i < radius * 8; i++)
            {
                Vector2 pos = Player.position + (i * MathHelper.PiOver4 / radius - MathHelper.PiOver2).ToRotationVector2() * (radius * 16);
                if (WorldGen.InWorld((int)pos.X / 16, (int)pos.Y / 16, 12) && Clear(pos))
                {
                    exit = pos;
                    break;
                }
            }
            if (exit != lastClear) break;
        }
        Player.velocity = Vector2.Zero;
        if (Clear(exit))
        {
            Player.Teleport(exit, TeleportationStyleID.RodOfDiscord);
            if (Main.netMode == NetmodeID.MultiplayerClient)
                NetMessage.SendData(MessageID.TeleportEntity, -1, -1, null, 0, Player.whoAmI, exit.X, exit.Y, TeleportationStyleID.RodOfDiscord);
        }
        else Player.Spawn(PlayerSpawnContext.RecallFromItem);
        Player.fallStart = (int)(Player.position.Y / 16);
    }

    public override void UpdateDead() => current = null;
    public override bool CanBeHitByNPC(NPC npc, ref int cooldownSlot) => Form?.Ramming != true;
    public override void PreUpdate()
    {
        if (current != null && Form == null) Leave();
    }
    public override void PostUpdateEquips()
    {
        if (Form == null) return;
        Player.statDefense += 36;
        Player.endurance += (1f - Player.endurance) * .28f;
        Player.noKnockback = Player.noFallDmg = Player.gills = true;
        Player.buffImmune[BuffID.Suffocation] = true;
    }
    public override void HideDrawLayers(PlayerDrawSet drawInfo)
    {
        if (Form == null) return;
        foreach (PlayerDrawLayer layer in PlayerDrawLayerLoader.Layers) layer.Hide();
    }

    public override void PreUpdateMovement()
    {
        var form = Form;
        if (form == null) return;
        Player.fallStart = (int)(Player.position.Y / 16);
        Player.pulley = false;
        if (Player.mount.Active) Player.mount.Dismount(Player);
        if (Player.grappling[0] >= 0) Player.RemoveAllGrapplingHooks();
        if (Player.whoAmI != Main.myPlayer) return;
        if (Clear(Player.position)) lastClear = Player.position;
        bool disabled = Player.CCed || Player.webbed || Player.tongued || Player.stoned;
        int keys = disabled ? 0 : (Player.controlLeft ? 1 : 0) | (Player.controlRight ? 2 : 0) |
            (Player.controlUp || Player.controlJump ? 4 : 0) | (Player.controlDown ? 8 : 0);
        Vector2 input = new((keys >> 1 & 1) - (keys & 1), (keys >> 3 & 1) - (keys >> 2 & 1));
        input = input.SafeNormalize(Vector2.Zero);
        if (cooldown > 0) cooldown--;
        for (int i = 0; i < 4; i++)
        {
            if (taps[i] > 0) taps[i]--;
            if ((keys & ~previousKeys & (1 << i)) == 0) continue;
            if (taps[i] > 0 && cooldown == 0 && input != Vector2.Zero && !form.Casting)
            {
                dashStart = motion;
                dash = input * 26f;
                form.Ram();
                cooldown = 45;
            }
            taps[i] = 15;
        }
        previousKeys = keys;
        if (disabled) motion = Vector2.Zero;
        else if (form.Ramming)
            motion = Vector2.SmoothStep(dashStart, dash, form.RamPower);
        else
        {
            // Coast on release, but shed the excess speed after a ram before drifting.
            float speed = form.Casting ? 6.2f : SwimSpeed;
            float drag = motion.LengthSquared() > SwimSpeed * SwimSpeed ? .17f :
                input == Vector2.Zero ? .105f : .076f;
            motion = Vector2.Lerp(motion, input * speed, drag);
            if (motion.LengthSquared() < .0025f) motion = Vector2.Zero;
        }
        Player.velocity = motion;
    }

    public override void PostUpdate()
    {
        if (current == null) return;
        if (Form == null) { Leave(); return; }
        Player.position = Vector2.Clamp(Player.position, new Vector2(192),
            new Vector2(Main.maxTilesX * 16 - 192 - Player.width, Main.maxTilesY * 16 - 192 - Player.height));
    }
}

// Intercept only the transformed player's movement. Never edit terrain or global tile solidity.
public sealed class LeviathanMovement : ModSystem
{
    private static bool Phased(Player p) => p.active && !p.dead && p.HeldItem.ModItem is TideIncarnation &&
        p.TryGetModPlayer<LeviathanPlayer>(out var state) && state.Form != null;
    private static bool Swim(Player p)
    {
        if (!Phased(p)) return false;
        p.position += p.velocity;
        p.sloping = false;
        Collision.up = Collision.down = false;
        return true;
    }

    public override void Load()
    {
        On_Player.DryCollision += (orig, p, a, b) => { if (!Swim(p)) orig(p, a, b); };
        On_Player.WaterCollision += (orig, p, a, b) => { if (!Swim(p)) orig(p, a, b); };
        On_Player.HoneyCollision += (orig, p, a, b) => { if (!Swim(p)) orig(p, a, b); };
        On_Player.ShimmerCollision += (orig, p, a, b, c) => { if (!Swim(p)) orig(p, a, b, c); };
        On_Player.SlopingCollision += (orig, p, a, b) => { if (!Phased(p)) orig(p, a, b); };
        On_Player.SlopeDownMovement += (orig, p) => { if (!Phased(p)) orig(p); };
        On_Player.ApplyTouchDamage += (orig, p, tile, x, y) => { if (!Phased(p)) orig(p, tile, x, y); };
    }
}
