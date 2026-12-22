using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Endfield;

// Endfield weapons share the player's battle skill pool. Ultimate charge
// remains with each operator. Only the attacking client makes combo decisions.
public sealed class EndfieldCombat : ModPlayer
{
    internal const int MaxSP = 300;
    private int points = 200, recovery;
    private bool rightWasDown, ultimateClick;

    public override void PreUpdate()
    {
        if (Player.whoAmI != Main.myPlayer) return;
        ultimateClick = Main.mouseLeft && Main.mouseRight && !rightWasDown &&
            !Player.mouseInterface && !Main.playerInventory && Player.talkNPC < 0 &&
            EndfieldGauge.HeldUltimate(Player).Ready;
        rightWasDown = Main.mouseRight;
    }

    internal static bool UltimateClick(Player player) =>
        player.whoAmI == Main.myPlayer && player.GetModPlayer<EndfieldCombat>().ultimateClick;

    public override void OnEnterWorld() { points = 200; recovery = 0; }
    public override void UpdateDead() { points = 200; recovery = 0; }
    public override void PostUpdate()
    {
        if (Player.whoAmI != Main.myPlayer || Player.dead || points >= MaxSP) return;
        if (++recovery >= 6) { points++; recovery = 0; }
    }

    internal static int SP(Player player) => player.GetModPlayer<EndfieldCombat>().points;
    internal static bool Spend(Player player)
    {
        var state = player.GetModPlayer<EndfieldCombat>();
        if (state.points < 100) return false;
        state.points -= 100;
        return true;
    }
    internal static void Recover(Player player, int amount)
    {
        var state = player.GetModPlayer<EndfieldCombat>();
        state.points = Math.Clamp(state.points + amount, 0, MaxSP);
    }

    internal static bool Equipped(Player p) => p.HeldItem.ModItem is Yvonne.ArtsTyrant or Perlica.WildWanderer
        or Ardelia.StarryBeach or Arsenal.FieldBlade or Tangtang.BrigandsCalling or AzureThunder.AzureThunder
        or Operators.OperatorWeapon;
    internal static bool DefenseBroken(NPC npc) => npc.ichor || npc.HasBuff(BuffID.Ichor) ||
        npc.HasBuff(BuffID.BrokenArmor) || npc.HasBuff(BuffID.BetsysCurse) || npc.HasBuff(BuffID.WitheredArmor);

    private static NPC Root(NPC n) => (uint)n.realLife < Main.maxNPCs && Main.npc[n.realLife].active ? Main.npc[n.realLife] : n;
    private static EndfieldStagger Meter(NPC n) => Root(n).GetGlobalNPC<EndfieldStagger>();

    internal static void AddStagger(NPC target, int amount)
    {
        if (Main.dedServ || target == null || amount <= 0) return;
        NPC root = Root(target);
        if (!root.active || root.friendly || root.life <= 0 || root.immortal || root.SpawnedFromStatue ||
            root.type == NPCID.TargetDummy || root.dontTakeDamage) return;
        Meter(root).Add(root, amount);
    }

    internal static bool Staggered(NPC target) => target is {active:true} && Meter(target).Open;
    internal static void Execute(NPC target)
    {
        if (target != null) Meter(target).Finish();
    }

    internal static NPC ExecutionTarget(Player player)
    {
        NPC victim = null;
        float best = 135f * 135f;
        foreach (NPC n in Main.ActiveNPCs)
        {
            if (!n.CanBeChasedBy() || !Staggered(n)) continue;
            Vector2 point = Vector2.Clamp(player.Center, n.position, n.position + n.Size);
            float distance = Vector2.DistanceSquared(player.Center, point);
            if (distance > best || !Collision.CanHitLine(player.Center,1,1,point,1,1)) continue;
            victim = n;
            best = distance;
        }
        return victim;
    }
}

// A short opportunity for an empowered attack. Never interrupts a Terraria boss's AI.
public sealed class EndfieldStagger : GlobalNPC
{
    public override bool InstancePerEntity => true;
    private int value;
    private uint last, opened;
    private bool exposed;
    internal bool Open => exposed && Main.GameUpdateCount - opened < 240;
    private static int Limit(NPC n) => n.boss ? 100 : 45;
    public override void OnSpawn(NPC npc, IEntitySource source) => Finish();
    internal void Finish() { value = 0; exposed = false; }

    internal void Add(NPC target, int amount)
    {
        if (Open) return;
        if (exposed || Main.GameUpdateCount - last > 600) Finish();
        last = Main.GameUpdateCount;
        value += amount;
        if (value < Limit(target)) return;
        exposed = true;
        opened = last;
        CombatText.NewText(target.Hitbox, new Color(255,218,121),
            Terraria.Localization.Language.GetTextValue("Mods.ArknightsMod.EndfieldUI.Stagger"));
    }

    public override void PostDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        if (value == 0 || !EndfieldCombat.Equipped(Main.LocalPlayer) ||
            (exposed ? !Open : Main.GameUpdateCount - last > 600)) return;
        float percent = Open ? 1 - (Main.GameUpdateCount - opened) / 240f : value / (float)Limit(npc);
        Vector2 at = npc.Bottom - screenPos + new Vector2(-16, 4);
        var tex = TextureAssets.MagicPixel.Value;
        spriteBatch.Draw(tex, new Rectangle((int)at.X-1,(int)at.Y-1,34,4), new Color(19,22,31,205));
        spriteBatch.Draw(tex, new Rectangle((int)at.X,(int)at.Y,Math.Max(1,(int)(32*percent)),2),
            Open ? new Color(255,212,87) : new Color(202,207,216));
    }
}
