using System;
using ArknightsMod.Content.Items.Weapons.Endfield.Perlica;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Endfield.AzureThunder;

public sealed class AzureThunder : ModItem
{
    public override void SetStaticDefaults() => ItemID.Sets.ItemsThatAllowRepeatedRightClick[Type] = true;

    public override void SetDefaults()
    {
        Item.width = Item.height = 54;
        Item.DamageType = DamageClass.Magic;
        Item.damage = 243;
        Item.mana = 6;
        Item.useTime = Item.useAnimation = 19;
        Item.useStyle = ItemUseStyleID.Shoot;
        Item.noMelee = Item.noUseGraphic = Item.autoReuse = true;
        Item.knockBack = 2.4f;
        Item.shoot = ModContent.ProjectileType<ThunderStroke>();
        Item.shootSpeed = 1;
        Item.rare = ItemRarityID.Yellow;
        Item.value = Item.sellPrice(gold: 9);
    }

    public override void AddRecipes() => EndfieldRecipes.Register(this);
    public override bool AltFunctionUse(Player player) => true;
    public override void ModifyManaCost(Player player, ref float reduce, ref float mult)
    {
        if (player.altFunctionUse == 2) mult = 0;
    }

    public override bool CanUseItem(Player player)
    {
        var state = player.GetModPlayer<ThunderPlayer>();
        bool skill = player.altFunctionUse == 2;
        if (player.whoAmI == Main.myPlayer && (state.Pending || EndfieldCombat.UltimateClick(player) ||
            (skill && !state.CanCast))) return false;
        Item.useTime = Item.useAnimation = skill ? 28 : state.Tempo;
        return true;
    }

    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position,
        Vector2 velocity, int type, int damage, float knockback)
    {
        if (player.whoAmI != Main.myPlayer || EndfieldCombat.UltimateClick(player)) return false;
        var state = player.GetModPlayer<ThunderPlayer>();
        var point = WandererTargeting.Aim(player, 900, 155, out NPC target);
        if (player.altFunctionUse == 2)
        {
            state.Command(source, point, target, damage, knockback);
            return false;
        }
        NPC victim = EndfieldCombat.ExecutionTarget(player);
        int beat = state.Beat;
        Stroke move = victim != null ? Stroke.Execute : state.Ascended ? Stroke.LightOne + beat : Stroke.One + beat;
        float factor = move switch
        {
            Stroke.One => .86f, Stroke.Two => .95f, Stroke.Three => 1.08f, Stroke.Four => 1.26f,
            Stroke.Heavy => 1.94f, Stroke.LightHeavy => 2.65f, Stroke.Execute => 3.4f, _ => 1.6f
        };
        if (ThunderStroke.Cast(source, player, move, victim?.Center ?? point, victim ?? target, damage, factor, knockback))
        {
            state.Combo.Attack(player);
            state.Advance(victim != null);
        }
        return false;
    }
}

public sealed class ThunderPlayer : ModPlayer
{
    internal readonly EndfieldComboWindow Combo = new();
    internal const int Duration = 900;
    private const int MaxCharge = 180;
    private int charge, active, recast, queue, idle;
    private bool freeSkill;
    internal int Beat, Cooldown;
    internal bool Pending => queue > 0;
    internal bool Ascended => active > 0;
    internal bool CanCast => Cooldown == 0 && (freeSkill || EndfieldCombat.SP(Player) >= 100) &&
        !global::ArknightsMod.Players.NecrosisPlayer.BlocksSkill(Player);
    internal EndfieldGauge.Ultimate Meter => new(charge, MaxCharge, recast, active, Duration);
    internal int Tempo => Ascended ? Beat == 3 ? 20 : 13 :
        Beat switch { 0 => 15, 1 => 16, 2 => 18, 3 => 20, _ => 26 };

    internal void Advance(bool execution)
    {
        Beat = execution ? 0 : (Beat + 1) % (Ascended ? 4 : 5);
        idle = 85;
    }

    internal void Gain(int amount)
    {
        if (!Ascended) charge = Math.Min(MaxCharge, charge + amount);
    }

    public override void UpdateDead()
    {
        Combo.Reset();
        charge = active = recast = queue = idle = Beat = Cooldown = 0;
        freeSkill = false;
    }

    public override void PostUpdate()
    {
        if (Player.whoAmI != Main.myPlayer || Player.dead) return;
        if (idle > 0 && --idle == 0) Beat = 0;
        if (Cooldown > 0) Cooldown--;
        if (recast > 0) recast--;
        if (active > 0 && --active == 0) { freeSkill = false; Beat = 0; }
        if (Player.HeldItem.ModItem is not AzureThunder)
        {
            queue = Beat = active = 0;
            freeSkill = false;
            Combo.InterruptBuild();
            return;
        }
        if (Player.mouseInterface || Main.playerInventory || Main.mapFullscreen || Player.talkNPC >= 0 ||
            Player.noItems || Player.CCed || global::ArknightsMod.Players.NecrosisPlayer.BlocksSkill(Player))
        {
            queue = 0;
            return;
        }
        if (Meter.Ready && (EndfieldCombat.UltimateClick(Player) || ArknightsKeybinds.SkillActivateJustPressed(Player))) queue = 70;
        if (queue == 0) return;
        queue--;
        if (Player.itemAnimation > 0 || !Meter.Ready) return;
        int id = Projectile.NewProjectile(Player.GetSource_ItemUse(Player.HeldItem), Player.MountedCenter, Vector2.Zero,
            ModContent.ProjectileType<ThunderAscension>(), 0, 0, Player.whoAmI);
        if (!Main.projectile.IndexInRange(id)) return;
        queue = charge = Cooldown = Beat = 0;
        active = Duration;
        recast = Duration + 240;
        freeSkill = true;
    }

    // One command sequences existing swords as well as newly planted ones. A sword expires
    // independently and only contributes while in reach of the current battle.
    internal void Command(IEntitySource source, Vector2 aim, NPC target, int damage, float push)
    {
        if (!CanCast) return;
        bool free = freeSkill;
        if (!free && !EndfieldCombat.Spend(Player)) return;
        int count = 0;
        Span<int> swords = stackalloc int[8];
        foreach (Projectile p in Main.ActiveProjectiles)
        {
            if (p.owner != Player.whoAmI || p.ModProjectile is not ThunderSeal) continue;
            if (!p.WithinRange(aim, 560) || count == swords.Length) { p.Kill(); continue; }
            // Keep the most recently planted blades when a new cast exceeds the cap.
            int j = count++;
            while (j > 0 && Main.projectile[swords[j - 1]].timeLeft < p.timeLeft)
            {
                swords[j] = swords[j - 1];
                j--;
            }
            swords[j] = p.whoAmI;
        }
        NPC root = target == null ? null : WandererTargeting.Root(target);
        bool consume = !free && root != null && WandererProtocolNPC.Conductive(root);
        int add = free ? 3 : consume ? (root.GetGlobalNPC<ThunderMark>().Double ? 3 : 2) : count < 3 ? 1 : 0;
        while (count + add > swords.Length) Main.projectile[swords[--count]].Kill();
        int mask = 0;
        for (int i = 0; i < count; i++) mask |= 1 << (int)Main.projectile[swords[i]].ai[1];
        for (int i = 0; i < add; i++)
        {
            int slot = 0;
            while ((mask & (1 << slot)) != 0) slot++;
            mask |= 1 << slot;
            int side = (slot & 1) == 0 ? 1 : -1;
            float x = side * ((slot / 2) switch { 0 => 133, 1 => 217, 2 => 68, _ => 273 });
            // Find the ground below the blade rather than raycasting diagonally into the floor.
            Vector2 over = WandererTargeting.ClampPoint(aim, aim + new Vector2(x, -18), 280);
            Vector2 at = WandererTargeting.ClampPoint(over, over + Vector2.UnitY * (55 + slot * 8), 118);
            int id = Projectile.NewProjectile(source, at, Vector2.Zero, ModContent.ProjectileType<ThunderSeal>(),
                0, 0, Player.whoAmI, -x / 1370f, slot);
            if (!Main.projectile.IndexInRange(id)) break;
            swords[count++] = id;
        }
        float power = (Ascended ? .70f : .43f) * (consume ? 1.28f : 1);
        bool fired = false;
        for (int i = count - 1; i >= 0; i--)
        {
            bool final = i == count - 1;
            Stroke move = Ascended ? (final ? Stroke.Red : Stroke.Storm) : (final ? Stroke.Final : Stroke.Bolt);
            fired |= ThunderStroke.Cast(source, Player, move, aim, target, damage, power * (final ? 6 : 1), push,
                15 + i * 6, Main.projectile[swords[i]].Center);
        }
        if (!fired) { if (!free) EndfieldCombat.Recover(Player, 100); return; }
        if (consume) root.RequestBuffRemoval(ModContent.BuffType<WandererConductivity>());
        freeSkill = false;
        Cooldown = Math.Max(65, 24 + count * 6);
    }
}

public sealed class ThunderMark : GlobalNPC
{
    public override bool InstancePerEntity => true;
    internal bool Double;
    public override void ResetEffects(NPC npc)
    {
        if (!WandererProtocolNPC.Conductive(npc)) Double = false;
    }
}
