using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed partial class IsharmlaPlayer
{
    internal const int MembraneDelay = 600, MembraneRefill = 300;
    private int membraneQuiet;
    private float membraneReserve;
    internal int MembraneFlash { get; private set; }
    internal float MembraneCapacity => Math.Max(5f, Player.statLifeMax2 * .25f);
    internal float MembraneFill => MathHelper.Clamp(membraneReserve / MembraneCapacity, 0, 1);
    public bool Membrane => HeartEquipped && !Player.dead && membraneReserve > .01f;

    private void ClearMembrane()
    {
        membraneQuiet = MembraneFlash = 0;
        membraneReserve = 0;
    }

    private void UpdateMembrane()
    {
        if (!HeartEquipped || Player.dead) { ClearMembrane(); return; }
        if (MembraneFlash > 0) MembraneFlash--;
        float limit = MembraneCapacity;
        if (membraneReserve >= limit)
        {
            membraneReserve = limit;
            return;
        }
        if (membraneQuiet < MembraneDelay) { membraneQuiet++; return; }
        membraneReserve = Math.Min(limit, membraneReserve + limit / MembraneRefill);
        if (limit - membraneReserve < .001f) membraneReserve = limit;
    }

    private void ApplyMembraneReduction(ref Player.HurtInfo info)
    {
        if (info.Cancelled || info.PvP || !Membrane || info.Damage <= 0) return;
        // The reference's separate 10% mitigation is the baseline, not its zero-damage absorb.
        // Reduce the current hit by 25%, with integer rounding and no projectile or i-frame changes.
        int saved = info.Damage / 4;
        if (saved == 0) return;
        info.Damage -= saved;
        membraneReserve = Math.Max(0, membraneReserve - saved);
        MembraneFlash = 16;
        if (Main.dedServ) return;
        if (Main.myPlayer == Player.whoAmI)
        {
            bool broken = membraneReserve <= .01f;
            SoundEngine.PlaySound(SoundID.Splash with
                { Volume = broken ? .63f : .43f, Pitch = broken ? -.40f : .20f, MaxInstances = 2 }, Player.Center);
            SoundEngine.PlaySound(SoundID.Item27 with
                { Volume = broken ? .25f : .32f, Pitch = broken ? -.36f : .35f, MaxInstances = 2 }, Player.Center);
        }
        if (HeartVisual) IsharmlaWaterDebris.Burst(Player.Center, membraneReserve <= .01f ? 20 : 9);
    }
}
