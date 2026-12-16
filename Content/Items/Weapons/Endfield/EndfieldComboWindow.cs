using Terraria;
using Terraria.Localization;

namespace ArknightsMod.Content.Items.Weapons.Endfield;

// Count time between actual attack actions, not projectiles or NPC hits.
internal sealed class EndfieldComboWindow
{
    internal const int BuildTicks = 480, ActiveTicks = 360, MaxAttackGap = 120;
    private ulong lastAttack, activeUntil, nextPulse;
    private int build;
    private bool attacking;

    private static ulong Now => Main.GameUpdateCount;

    internal void Attack(Player player)
    {
        ulong now = Now;
        if (now < activeUntil) return;
        if (!attacking || now - lastAttack > MaxAttackGap) build = 0;
        else build += (int)(now - lastAttack);
        attacking = true;
        lastAttack = now;
        if (build < BuildTicks) return;
        activeUntil = now + ActiveTicks;
        nextPulse = now;
        build = 0;
        attacking = false;
        CombatText.NewText(player.Hitbox, Microsoft.Xna.Framework.Color.Gold,
            Language.GetTextValue("Mods.ArknightsMod.EndfieldUI.ComboActive"));
    }

    internal bool CanPulse => Now < activeUntil && Now >= nextPulse;
    internal void Pulse(int interval) => nextPulse = Now + (ulong)interval;

    internal void Reset()
    {
        lastAttack = activeUntil = nextPulse = 0;
        attacking = false;
        build = 0;
    }

    internal void InterruptBuild()
    {
        build = 0;
        attacking = false;
    }
}
