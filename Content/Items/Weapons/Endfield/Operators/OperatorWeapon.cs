using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using ArknightsMod.Content.Items.Weapons.Endfield.Perlica;

namespace ArknightsMod.Content.Items.Weapons.Endfield.Operators;

internal enum Kit { Chen, Gilberta, Kay, Endmin, Typhoeus }
internal enum Move { Normal, Skill, Chain, Ultimate, Tool, Snack, Air, Echo, Rain }

public sealed class RapidAscent : OperatorWeapon
{
    internal override Kit Kind => Kit.Chen;
    internal override Color Accent => new(94, 237, 225);
    public override void SetDefaults() => Configure(21, 16, 2, ItemRarityID.Blue);
}

public sealed class DeliveryGuaranteed : OperatorWeapon
{
    internal override Kit Kind => Kit.Gilberta;
    internal override Color Accent => new(255, 123, 173);
    public override void SetDefaults()
    {
        Configure(22, 23, 1, ItemRarityID.Orange);
        Item.mana = 5;
    }
}

public sealed class SweetDeal : OperatorWeapon
{
    internal override Kit Kind => Kit.Kay;
    internal override Color Accent => new(255, 178, 48);
    public override void SetDefaults() => Configure(73, 25, 5, ItemRarityID.Pink);
}

public sealed class GrandVision : OperatorWeapon
{
    internal override Kit Kind => Kit.Endmin;
    internal override Color Accent => new(255, 215, 81);
    public override void SetDefaults() => Configure(191, 21, 4, ItemRarityID.Yellow);
}

public sealed class SufferingsEnd : OperatorWeapon
{
    internal override Kit Kind => Kit.Typhoeus;
    internal override Color Accent => new(203, 149, 255);
    public override void SetDefaults()
    {
        Configure(232, 17, 2, ItemRarityID.Red);
        Item.useAmmo = AmmoID.Arrow;
        Item.shoot = ProjectileID.WoodenArrowFriendly;
        Item.shootSpeed = 16;
    }
    // Lift-off and the ultimate draw on SP and charge alone.
    public override bool NeedsAmmo(Player player) => player.altFunctionUse != 2;
    public override bool CanConsumeAmmo(Item ammo, Player player) => player.altFunctionUse != 2;
}

public abstract class OperatorWeapon : ModItem
{
    internal abstract Kit Kind { get; }
    internal abstract Color Accent { get; }
    public override string LocalizationCategory => "Items.Operators";
    public override void SetStaticDefaults() => ItemID.Sets.ItemsThatAllowRepeatedRightClick[Type] = true;
    protected void Configure(int damage, int tempo, float push, int rarity)
    {
        Item.width = Item.height = 46;
        Item.DamageType = OperatorAttack.Class(Kind);
        Item.damage = damage;
        Item.useTime = Item.useAnimation = tempo;
        Item.knockBack = push;
        Item.useStyle = ItemUseStyleID.Shoot;
        Item.shoot = OperatorAttack.TypeFor(Kind);
        Item.shootSpeed = 1;
        Item.noMelee = Item.noUseGraphic = Item.autoReuse = true;
        Item.rare = rarity;
        Item.value = Item.sellPrice(silver: 40 + rarity * 55);
    }

    public override void AddRecipes() => EndfieldRecipes.Register(this);
    public override bool AltFunctionUse(Player player) => true;
    public override void ModifyManaCost(Player player, ref float reduce, ref float mult)
    {
        if (player.altFunctionUse == 2) mult = 0;
    }

    public override bool PreDrawInWorld(SpriteBatch batch, Color lightColor, Color alphaColor,
        ref float rotation, ref float scale, int whoAmI)
    {
        var tex = TextureAssets.Item[Type].Value;
        batch.Draw(tex, Item.Center - Main.screenPosition, null, lightColor, rotation, tex.Size() * .5f,
            scale * 48f / tex.Width, SpriteEffects.None, 0);
        return false;
    }

    public override bool CanUseItem(Player player)
    {
        var state = player.GetModPlayer<OperatorPlayer>().State(Kind);
        bool alt = player.altFunctionUse == 2;
        if (player.whoAmI == Main.myPlayer && (state.Locked || EndfieldCombat.UltimateClick(player) ||
            (alt && !state.CanCast(player)))) return false;
        Item.useTime = Item.useAnimation = state.Tempo(alt);
        return true;
    }

    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position,
        Vector2 velocity, int type, int damage, float knockback)
    {
        if (player.whoAmI != Main.myPlayer || EndfieldCombat.UltimateClick(player)) return false;
        var state = player.GetModPlayer<OperatorPlayer>().State(Kind);
        bool alt = player.altFunctionUse == 2;
        if (alt && (!state.CanCast(player) || !EndfieldCombat.Spend(player))) return false;
        if (!state.Cast(player, source, alt ? Move.Skill : Move.Normal, Math.Max(8, player.itemAnimationMax),
            damage, knockback) && alt) EndfieldCombat.Recover(player, 100);
        return false;
    }
}

public sealed class OperatorPlayer : ModPlayer
{
    private OperatorState[] states;
    public override void Initialize() =>
        states = Array.ConvertAll(Enum.GetValues<Kit>(), k => new OperatorState(k));
    internal OperatorState State(Kit k) => states[(int)k];

    public override void UpdateDead()
    {
        foreach (var s in states) s.Reset();
    }

    public override void PostUpdate()
    {
        if (Player.whoAmI != Main.myPlayer || Player.dead) return;
        var held = Player.HeldItem.ModItem as OperatorWeapon;
        foreach (var s in states) s.Tick(Player, held?.Kind == s.Kind);
    }

    public override void PreUpdateMovement()
    {
        if (Player.whoAmI != Main.myPlayer || Player.HeldItem.ModItem is not SufferingsEnd) return;
        var s = State(Kit.Typhoeus);
        if (!s.Airborne || Player.dead || Player.CCed || Player.mount.Active || Player.grappling[0] >= 0) return;
        // A bounded lift followed by a brief hover. Do not teleport through platforms or ceilings.
        float rise = Player.velocity.Y * Player.gravDir;
        if (s.Lift > 0) rise = -5.2f * s.Lift / 14f;
        else rise = MathHelper.Clamp(rise * .64f, -1.6f, .08f);
        Player.velocity.Y = rise * Player.gravDir;
    }
}

internal sealed class OperatorState(Kit kind)
{
    internal readonly Kit Kind = kind;
    internal readonly EndfieldComboWindow Combo = new();
    internal int Cooldown, Stacks, Insight = 1, Quiver, Lift, Flights, Rain, NextTool;
    private int charge, recast, duration, active, queue, idle, beat, locked, hover, decay;
    internal bool Airborne => Flights > 0 && hover > 0;
    internal bool Locked => queue > 0 || locked > 0;
    internal EndfieldGauge.Ultimate Meter => new(charge, 180, recast, active, duration);
    internal void Gain(int amount)
    {
        if (active <= 0) charge = Math.Min(180, charge + amount);
    }
    internal void Stack()
    {
        Stacks = Math.Min(Kind == Kit.Chen ? 5 : 3, Stacks + 1);
        decay = Kind == Kit.Chen ? 600 : 900;
    }

    internal void Reset()
    {
        charge = recast = duration = active = queue = idle = beat = locked = hover = decay = 0;
        Cooldown = Stacks = Quiver = Lift = Flights = Rain = NextTool = 0;
        Insight = 1;
        Combo.Reset();
    }

    internal bool CanCast(Player p) => !Locked && Cooldown == 0 && EndfieldCombat.SP(p) >= 100 &&
        !(Kind == Kit.Typhoeus && Airborne) && !global::ArknightsMod.Players.NecrosisPlayer.BlocksSkill(p);

    internal int Tempo(bool alt)
    {
        if (alt) return Kind switch { Kit.Chen => 21, Kit.Kay => 37, Kit.Endmin => 29, Kit.Gilberta => 28, _ => 16 };
        return Kind switch
        {
            Kit.Chen => beat switch { 1 => 13, 2 => 14, 3 => 15, 4 => 22, _ => 16 },
            Kit.Gilberta => beat switch { 1 => 20, 2 => 22, 3 => 31, _ => 23 },
            Kit.Endmin => beat switch { 1 => 19, 2 => 24, 3 => 17, 4 => 32, _ => 21 },
            Kit.Kay => beat switch { 1 => 21, 2 => 27, 3 => 20, 4 => 35, _ => 25 },
            _ => Airborne ? 12 : beat == 4 ? 23 : 17
        };
    }

    internal void Tick(Player p, bool held)
    {
        if (Cooldown > 0) Cooldown--;
        if (recast > 0) recast--;
        if (active > 0) active--;
        if (locked > 0) locked--;
        if (idle > 0 && --idle == 0) beat = 0;
        if (decay > 0 && --decay == 0) Stacks = 0;
        if (Lift > 0) Lift--;
        if (hover > 0 && --hover == 0) Flights = Rain = 0;
        if (!held)
        {
            queue = beat = Flights = hover = Rain = Lift = locked = 0;
            Combo.InterruptBuild();
            return;
        }
        if (p.mouseInterface || Main.playerInventory || p.noItems || p.CCed || p.talkNPC >= 0 ||
            Main.mapFullscreen || global::ArknightsMod.Players.NecrosisPlayer.BlocksSkill(p))
        {
            queue = 0;
            return;
        }
        if (Meter.Ready && (EndfieldCombat.UltimateClick(p) || ArknightsKeybinds.SkillActivateJustPressed(p))) queue = 90;
        if (queue <= 0) return;
        queue--;
        if (p.itemAnimation > 0 || locked > 0 || !Meter.Ready) return;
        var item = p.HeldItem;
        int frames = Kind switch { Kit.Chen => 61, Kit.Gilberta => 300, Kit.Endmin => 64, Kit.Kay => 90, _ => 156 };
        if (!Cast(p, p.GetSource_ItemUse(item), Move.Ultimate, frames, p.GetWeaponDamage(item), item.knockBack)) return;
        duration = active = frames;
        locked = Kind switch { Kit.Gilberta => 16, Kit.Typhoeus => 23, _ => frames };
        recast = frames + 240;
        queue = charge = beat = 0;
    }

    internal void LiftOff(bool launch)
    {
        if (launch) Lift = 14;
        Flights = 5;
        hover = 150;
    }

    internal bool Cast(Player p, IEntitySource source, Move move, int frames, int damage, float kb)
    {
        bool skill = move == Move.Skill, ult = move == Move.Ultimate;
        bool aerial = !skill && !ult && Airborne;
        bool hunter = aerial && (Quiver > 0 || Flights == 1);
        int step = skill || ult ? 0 : beat;
        if (aerial)
        {
            move = Move.Air;
            // The chain can refresh the aerial volley mid-ultimate. Rain has its own counter.
            step = (5 - Flights) | (hunter ? 8 : 0) | (Rain > 0 ? 16 : 0) | (Rain == 1 ? 32 : 0);
        }
        if (skill && Kind == Kit.Kay)
        {
            foreach (Projectile q in Main.ActiveProjectiles)
                if (q.owner == p.whoAmI && q.ModProjectile is PicnicStrike tool) tool.Recall(this);
            step = Stacks;
        }
        float reach = Kind switch
        {
            Kit.Gilberta => 830, Kit.Typhoeus => 960,
            Kit.Chen => ult ? 440 : 150, Kit.Kay => ult ? 450 : 164, _ => ult ? 320 : 184
        };
        Vector2 point = WandererTargeting.Aim(p, reach, Kind == Kit.Gilberta ? 230 : 135, out NPC target);
        if (!OperatorAttack.Spawn(source, p, Kind, move, step, frames, point, target, damage, kb)) return false;
        if (skill)
        {
            Cooldown = Kind switch { Kit.Gilberta => 120, Kit.Kay => 85, Kit.Typhoeus => 92, _ => 64 };
            if (Kind == Kit.Kay) Stacks = decay = 0;
        }
        if (Kind == Kit.Typhoeus)
        {
            if (skill || ult) LiftOff(true);
            if (ult) { Quiver = Math.Min(4, Quiver + 2); Rain = 5; }
            if (aerial)
            {
                if (Quiver > 0 && Flights != 1) Quiver--;
                if (Rain > 0) Rain--;
                Flights--;
                NPC other = HuntArrow.Second(p, point, target);
                if (other != null)
                    OperatorAttack.Spawn(source, p, Kind, Move.Echo, step, frames, other.Center, other, damage, kb);
            }
        }
        if (skill || ult) return true;
        if (Kind != Kit.Typhoeus) Combo.Attack(p);
        if (!aerial) beat = (beat + 1) % (Kind == Kit.Gilberta ? 4 : 5);
        idle = frames + 75;
        return true;
    }
}
