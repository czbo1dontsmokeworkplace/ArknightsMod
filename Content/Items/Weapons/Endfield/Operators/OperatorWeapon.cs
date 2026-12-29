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

internal enum Kit { Chen, Gilberta, Endmin }
internal enum Move { Normal, Skill, Chain, Ultimate, Echo = 7 }

public sealed class RapidAscent : OperatorWeapon
{
    internal override Kit Kind => Kit.Chen;
    internal override Color Accent => new(94, 237, 225);
    public override void SetDefaults()
    {
        Item.damage = 35;
        Configure(16, 2, ItemRarityID.Blue);
    }
}

public sealed class DeliveryGuaranteed : OperatorWeapon
{
    internal override Kit Kind => Kit.Gilberta;
    internal override Color Accent => new(255, 123, 173);
    public override void SetDefaults()
    {
        Item.damage = 75;
        Configure(23, 1, ItemRarityID.Orange);
        Item.mana = 5;
    }
}

public sealed class GrandVision : OperatorWeapon
{
    internal override Kit Kind => Kit.Endmin;
    internal override Color Accent => new(255, 215, 81);
    public override void SetDefaults()
    {
        Item.damage = 408;
        Configure(21, 4, ItemRarityID.Yellow);
    }
}

public abstract class OperatorWeapon : ModItem
{
    internal abstract Kit Kind { get; }
    internal abstract Color Accent { get; }
    public override string LocalizationCategory => "Items.Operators";
    public override void SetStaticDefaults() => ItemID.Sets.ItemsThatAllowRepeatedRightClick[Type] = true;
    protected void Configure(int tempo, float push, int rarity)
    {
        Item.width = Item.height = 46;
        Item.DamageType = OperatorAttack.Class(Kind);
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
}

internal sealed class OperatorState(Kit kind)
{
    internal readonly Kit Kind = kind;
    internal readonly EndfieldComboWindow Combo = new();
    internal int Cooldown, Stacks;
    private int charge, recast, duration, active, queue, idle, beat, locked, decay;
    internal bool Locked => queue > 0 || locked > 0;
    internal EndfieldGauge.Ultimate Meter => new(charge, 180, recast, active, duration);
    internal void Gain(int amount)
    {
        if (active <= 0) charge = Math.Min(180, charge + amount);
    }
    internal void Stack()
    {
        Stacks = Math.Min(5, Stacks + 1);
        decay = 600;
    }

    internal void Reset()
    {
        charge = recast = duration = active = queue = idle = beat = locked = decay = 0;
        Cooldown = Stacks = 0;
        Combo.Reset();
    }

    internal bool CanCast(Player p) => !Locked && Cooldown == 0 && EndfieldCombat.SP(p) >= 100 &&
        !global::ArknightsMod.Players.NecrosisPlayer.BlocksSkill(p);

    internal int Tempo(bool alt)
    {
        if (alt) return Kind switch { Kit.Chen => 21, Kit.Gilberta => 28, _ => 29 };
        return Kind switch
        {
            Kit.Chen => beat switch { 1 => 13, 2 => 14, 3 => 15, 4 => 22, _ => 16 },
            Kit.Gilberta => beat switch { 1 => 20, 2 => 22, 3 => 31, _ => 23 },
            _ => beat switch { 1 => 19, 2 => 24, 3 => 17, 4 => 32, _ => 21 }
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
        if (!held)
        {
            queue = beat = locked = 0;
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
        int frames = Kind switch { Kit.Chen => 61, Kit.Gilberta => 300, _ => 64 };
        if (!Cast(p, p.GetSource_ItemUse(item), Move.Ultimate, frames, p.GetWeaponDamage(item), item.knockBack)) return;
        duration = active = frames;
        locked = Kind == Kit.Gilberta ? 16 : frames;
        recast = frames + 240;
        queue = charge = beat = 0;
    }

    internal bool Cast(Player p, IEntitySource source, Move move, int frames, int damage, float kb)
    {
        bool skill = move == Move.Skill, ult = move == Move.Ultimate;
        int step = skill || ult ? 0 : beat;
        float reach = Kind switch
        {
            Kit.Gilberta => 830,
            Kit.Chen => ult ? 440 : 150, _ => ult ? 320 : 184
        };
        Vector2 point = WandererTargeting.Aim(p, reach, Kind == Kit.Gilberta ? 230 : 135, out NPC target);
        if (!OperatorAttack.Spawn(source, p, Kind, move, step, frames, point, target, damage, kb)) return false;
        if (skill) Cooldown = Kind == Kit.Gilberta ? 120 : 64;
        if (skill || ult) return true;
        Combo.Attack(p);
        beat = (beat + 1) % (Kind == Kit.Gilberta ? 4 : 5);
        idle = frames + 75;
        return true;
    }
}
