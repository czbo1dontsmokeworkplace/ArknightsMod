using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Endfield.Ardelia;

public sealed class StarryBeach : ModItem
{
    internal const string TextKey = "Mods.ArknightsMod.StarryBeach.";
    internal const int BaseDamage = 12;
    internal static int ProgressDamage => (NPC.downedPlantBoss ? 33 : 0) + (NPC.downedMoonlord ? 57 : 0);

    public override void Unload() => StarryBeachVisuals.Unload();

    public override void SetDefaults()
    {
        Item.width = Item.height = 42;
        Item.damage = BaseDamage;
        Item.DamageType = DamageClass.Magic;
        Item.mana = 4;
        Item.useStyle = ItemUseStyleID.Shoot;
        Item.useTime = Item.useAnimation = 16;
        Item.autoReuse = true;
        Item.noUseGraphic = Item.noMelee = true;
        Item.knockBack = 2.5f;
        Item.rare = ItemRarityID.Green;
        Item.value = Item.sellPrice(silver: 60);
        Item.shoot = ModContent.ProjectileType<StarryBeachShot>();
        Item.shootSpeed = 15f;
    }

    public override bool AltFunctionUse(Player player) => true;

    public override bool CanUseItem(Player player)
    {
        if (player.whoAmI != Main.myPlayer) return true;
        var state = player.GetModPlayer<StarryBeachPlayer>();
        if (state.Busy || state.Queued || EndfieldCombat.UltimateClick(player)) return false;
        return player.altFunctionUse != 2 || (state.RushCooldown == 0 && EndfieldCombat.SP(player) >= 100
            && !player.mount.Active && player.grappling[0] < 0 && !global::ArknightsMod.Players.NecrosisPlayer.BlocksSkill(player));
    }

    public override void ModifyManaCost(Player player, ref float reduce, ref float mult)
    {
        if (player.altFunctionUse == 2) mult = 0;
    }

    public override void ModifyWeaponDamage(Player player, ref StatModifier damage) => damage.Base += ProgressDamage;

    internal static Vector2 AimAtCursor(Player player, out NPC target)
    {
        const float radius = 30 * 16;
        Vector2 cursor = Main.MouseWorld;
        float best = radius * radius;
        target = null;
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (!npc.CanBeChasedBy()) continue;
            float distance = Vector2.DistanceSquared(cursor, npc.Center);
            if (distance > best || (distance == best && target != null)) continue;
            if (!Collision.CanHitLine(player.MountedCenter, 1, 1, npc.Center, 1, 1)) continue;
            best = distance;
            target = npc;
        }
        return target?.Center ?? Perlica.WandererTargeting.ClampPoint(player.MountedCenter, cursor, 960);
    }

    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position,
        Vector2 velocity, int type, int damage, float knockback)
    {
        if (player.whoAmI != Main.myPlayer) return false;
        var state = player.GetModPlayer<StarryBeachPlayer>();
        if (state.Busy || state.Queued) return false;
        Vector2 center = player.MountedCenter;
        if (player.altFunctionUse == 2)
        {
            if (state.RushCooldown > 0 || !EndfieldCombat.Spend(player)) return false;
            Vector2 direction = (Main.MouseWorld - center).SafeNormalize(Vector2.UnitX * player.direction);
            int id = Projectile.NewProjectile(source, center, direction,
                ModContent.ProjectileType<StarryBeachRush>(), StarryBeachAttack.Power(damage, 142), knockback * 1.5f,
                player.whoAmI);
            if (!Main.projectile.IndexInRange(id)) EndfieldCombat.Recover(player, 100);
            else
            {
                state.Motion = Main.projectile[id].ModProjectile as StarryBeachRush;
                state.Interrupt(42);
                state.RushCooldown = 60;
            }
        }
        else if (EndfieldCombat.ExecutionTarget(player) is NPC victim)
        {
            int id = Projectile.NewProjectile(source, victim.Center, Vector2.Zero, ModContent.ProjectileType<StarryBeachBurst>(),
                StarryBeachAttack.Power(damage, 400), knockback * 2, player.whoAmI, (int)StarryBeachBurstKind.Execute, victim.whoAmI + 1);
            if (Main.projectile.IndexInRange(id)) state.Interrupt(60);
        }
        else
        {
            int beat = state.NextBeatIndex;
            Vector2 aim = AimAtCursor(player, out NPC target);
            int power = beat switch { 0 => 30, 1 => 40, 2 => 53, _ => 55 };
            int total = StarryBeachAttack.Power(damage, power);
            int lanes = beat == 2 ? 3 : 1;
            for (int i = 0; i < lanes; i++)
            {
                // Each casting unit gets a full volley with the original split and timings.
                int share = total / lanes + (i < total % lanes ? 1 : 0);
                if (share <= 0) continue;
                for (int unit = 0; unit < 2; unit++)
                    Projectile.NewProjectile(source, center, (aim - center) / StarryBeachShot.Travel(beat),
                        ModContent.ProjectileType<StarryBeachShot>(), share, knockback / lanes,
                        player.whoAmI, beat, i | (unit * StarryBeachShot.SecondUnit), target == null ? 0 : target.whoAmI + 1);
            }
            state.Combo.Attack(player);
            state.Advance();
        }
        return false;
    }

    public override void ModifyTooltips(List<TooltipLine> tooltips)
    {
        if (Main.dedServ) return;
        string key = ArknightsKeybinds.SkillActivateKeyDisplay;
        if (string.IsNullOrWhiteSpace(key)) key = Language.GetTextValue(TextKey + "Unbound");
        tooltips.Add(new TooltipLine(Mod, "PartyKey", Language.GetTextValue(TextKey + "PartyKey", key))
            { OverrideColor = StarryBeachVisuals.Pearl });
        tooltips.Add(new TooltipLine(Mod, "Progress", Language.GetTextValue(TextKey + "Progress",
            NPC.downedPlantBoss ? "✓" : "○", NPC.downedMoonlord ? "✓" : "○")));
    }

    public override void AddRecipes() => CreateRecipe()
        .AddIngredient(ItemID.Amethyst, 5)
        .AddIngredient(ItemID.Seashell, 3)
        .AddRecipeGroup(RecipeGroupID.IronBar, 4)
        .AddTile(TileID.Anvils)
        .Register();
}

public sealed class StarryBeachPlayer : ModPlayer
{
    internal const int MaxCharge = 90;
    private const int PartyInterval = 900;
    internal int PartyTicks => PartyActive ? Math.Max(0, PartyCooldown - (PartyInterval - StarryBeachParty.Duration)) : 0;
    internal int RushCooldown, PartyCooldown;
    internal readonly EndfieldComboWindow Combo = new();
    internal int Charge { get; private set; }
    internal int NextBeatIndex { get; private set; }
    internal bool PartyActive => Player.ownedProjectileCounts[ModContent.ProjectileType<StarryBeachParty>()] > 0;
    internal bool Busy => castLock > 0 || PartyActive || Moving;
    internal StarryBeachRush Motion;
    private int beatTimer, castLock, queue;
    internal bool Queued => queue > 0;
    private bool Moving => Motion != null && Motion.Projectile.active && Motion.Projectile.ModProjectile == Motion
        && Motion.Projectile.owner == Player.whoAmI && Player.HeldItem.ModItem is StarryBeach
        && !Player.mount.Active && Player.grappling[0] < 0 && !Player.CCed && !Player.noItems;

    internal void Advance()
    {
        // Impacts at 22, 60, 107/120/133 and 210 ticks, including the final upward toss.
        castLock = NextBeatIndex switch { 0 => 36, 1 => 42, 2 => 82, _ => 74 };
        NextBeatIndex = (NextBeatIndex + 1) % 4;
        beatTimer = castLock + 60;
    }

    internal void Interrupt(int ticks)
    {
        castLock = ticks;
        NextBeatIndex = beatTimer = 0;
    }

    internal void GainCharge(int amount)
    {
        if (PartyActive || Player.dead || Charge == MaxCharge) return;
        Charge = Math.Min(MaxCharge, Charge + amount);
        if (Charge == MaxCharge && Player.HeldItem.ModItem is StarryBeach)
            CombatText.NewText(Player.Hitbox, StarryBeachVisuals.Pearl, Language.GetTextValue(StarryBeach.TextKey + "Ready"));
    }

    public override void PreUpdateMovement()
    {
        if (Player.whoAmI != Main.myPlayer) return;
        if (!Moving) Motion = null;
        else Motion.Move(Player);
    }

    public override bool CanBeHitByNPC(NPC npc, ref int cooldownSlot) =>
        !Moving || Player.velocity.LengthSquared() < 4;

    public override void PostUpdate()
    {
        if (RushCooldown > 0) RushCooldown--;
        if (PartyCooldown > 0) PartyCooldown--;
        if (castLock > 0) castLock--;
        if (beatTimer > 0 && --beatTimer == 0) NextBeatIndex = 0;

        if (Player.whoAmI != Main.myPlayer || Player.dead) return;
        if (Player.HeldItem.ModItem is not StarryBeach) Combo.InterruptBuild();
        if (Player.HeldItem.ModItem is not StarryBeach || Player.mouseInterface || Main.playerInventory
            || Player.talkNPC >= 0 || Player.noItems || Player.CCed || global::ArknightsMod.Players.NecrosisPlayer.BlocksSkill(Player))
        {
            queue = 0;
            return;
        }
        if (Charge == MaxCharge && PartyCooldown == 0 &&
            (EndfieldCombat.UltimateClick(Player) || ArknightsKeybinds.SkillActivateJustPressed(Player))) queue = 90;
        if (queue == 0) return;
        queue--;
        if (Busy) return;
        Item item = Player.HeldItem;
        int id = Projectile.NewProjectile(Player.GetSource_ItemUse(item), Player.MountedCenter, Vector2.Zero,
            ModContent.ProjectileType<StarryBeachParty>(), StarryBeachAttack.Power(Player.GetWeaponDamage(item), 73),
            Player.GetWeaponKnockback(item), Player.whoAmI);
        if (!Main.projectile.IndexInRange(id)) return;
        Charge = queue = 0;
        PartyCooldown = PartyInterval;
        Interrupt(12);
    }

    public override void UpdateDead()
    {
        Charge = RushCooldown = PartyCooldown = queue = 0;
        Combo.Reset();
        Motion = null;
        Interrupt(0);
    }
}

public sealed class StarryBeachExposure : ModBuff
{
    public override string Texture => "Terraria/Images/Buff_" + BuffID.Ichor;
    public override void SetStaticDefaults()
    {
        Main.debuff[Type] = true;
        Main.buffNoSave[Type] = true;
        BuffID.Sets.IsATagBuff[Type] = true;
    }
}

public sealed class StarryBeachNPC : GlobalNPC
{
    public override bool InstancePerEntity => true;
    // Corrosion belongs to the caster. Cashing it in grants a shared, synchronized debuff.
    private ulong corrosionUntil;
    internal bool Corroded => corrosionUntil > Main.GameUpdateCount;
    internal void Corrode() => corrosionUntil = Main.GameUpdateCount + 420;
    internal void Consume() => corrosionUntil = 0;
    internal static NPC Root(NPC npc) =>
        Main.npc.IndexInRange(npc.realLife) && Main.npc[npc.realLife].active ? Main.npc[npc.realLife] : npc;

    private Dictionary<int, uint> nextComet;
    internal bool CanHitComet(int caster) =>
        nextComet == null || !nextComet.TryGetValue(caster, out uint last) || Main.GameUpdateCount - last >= 18;
    internal void LockComet(int caster) => (nextComet ??= new())[caster] = Main.GameUpdateCount;
    public override void OnSpawn(NPC npc, IEntitySource source)
    {
        corrosionUntil = 0;
        nextComet = null;
    }

    public override void ModifyIncomingHit(NPC npc, ref NPC.HitModifiers modifiers)
    {
        NPC root = Root(npc);
        if (root.HasBuff(ModContent.BuffType<StarryBeachExposure>()))
            modifiers.FinalDamage *= 1.12f;
    }

    public override void PostDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        if (Root(npc) != npc) return;
        bool exposed = npc.HasBuff(ModContent.BuffType<StarryBeachExposure>());
        if (Corroded || exposed)
            StarryBeachVisuals.Mark(npc.Top - new Vector2(0, 9f) - screenPos, Corroded, exposed);
    }
}

public sealed class StarryBeachUnit : PlayerDrawLayer
{
    public override Position GetDefaultPosition() => new AfterParent(PlayerDrawLayers.HeldItem);

    protected override void Draw(ref PlayerDrawSet drawInfo)
    {
        Player p = drawInfo.drawPlayer;
        if (p.dead || p.invis || drawInfo.shadow != 0 || p.HeldItem.ModItem is not StarryBeach) return;
        Texture2D unit = TextureAssets.Item[p.HeldItem.type].Value;
        float time = Main.GlobalTimeWrappedHourly * 2.8f;
        var state = p.GetModPlayer<StarryBeachPlayer>();
        float wave = MathF.Sin(time);
        float cast = p.itemAnimationMax > 0 ? MathF.Sin(MathHelper.Pi * p.itemAnimation / p.itemAnimationMax) : 0;
        Vector2 offset = state.PartyActive
            ? new Vector2(MathF.Cos(time * 3.5f) * 25f, -40 + wave * 5)
            : new Vector2(24 + MathF.Cos(time) * 5 + cast * 9, -11 + wave * 5 - cast * 8);
        offset *= new Vector2(p.direction, p.gravDir);
        Vector2 anchor = drawInfo.Position + p.Size * .5f - Main.screenPosition + offset;
        Color tint = Color.Lerp(drawInfo.colorArmorBody, Color.White, .54f);
        var flip = p.direction < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        if (p.gravDir < 0) flip |= SpriteEffects.FlipVertically;
        if (!state.PartyActive)
        {
            Vector2 other = anchor - new Vector2(2 * offset.X, (12 + wave * 8) * p.gravDir);
            drawInfo.DrawDataCache.Add(new DrawData(unit, other, null, tint, (.19f * wave - .31f * cast) * p.direction,
                unit.Size() * .5f, .72f, flip ^ SpriteEffects.FlipHorizontally, 0));
        }
        drawInfo.DrawDataCache.Add(new DrawData(unit, anchor, null, tint, (.19f * wave + .31f * cast) * p.direction,
            unit.Size() * .5f, .72f, flip, 0));
    }
}
