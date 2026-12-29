using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Crazelyseon;

public sealed partial class Crazelyseon
{
    internal const int AutoBreak = 5 * 60, Window = 12 * 60, Recharge = 42 * 60, Attune = 14, BloomDelay = 72;
    internal const float UseRadius = 82f, SoilRadius = 88f;
    internal struct Device
    {
        internal Vector2 Center;
        internal int Cooldown, Charge;
    }
    internal struct Nursery
    {
        internal Vector2 Center;
        internal int Delay;
    }

    // These are encounter landmarks, never tiles or town NPCs. Bound the cost
    // even in a long fight and let a new bloom displace the oldest one.
    internal readonly Device[] Devices = new Device[4];
    internal readonly Nursery[] Soil = new Nursery[12];
    internal int Stable { get; private set; }
    internal int ShieldTicks { get; private set; }
    internal bool Shielded => CanStabilize && Stable == 0;
    internal bool CanStabilize => PermitsHazards && Attack is not (Move.Arrival or Move.Rebirth or Move.Death);
    internal int LastDevice { get; private set; } = -1;
    private Vector2 fieldCenter;
    private int nextSoil, blinkClock, foldCount;

    private void WriteField(BinaryWriter w)
    {
        w.WriteVector2(fieldCenter);
        w.Write((short)Stable);
        w.Write((short)ShieldTicks);
        w.Write((sbyte)LastDevice);
        w.Write((short)blinkClock);
        w.Write(foldCount);
        foreach (var d in Devices)
        {
            w.WriteVector2(d.Center);
            w.Write((short)d.Cooldown);
            w.Write((byte)d.Charge);
        }
        foreach (var s in Soil)
        {
            w.Write(s.Center != Vector2.Zero);
            if (s.Center == Vector2.Zero) continue;
            w.WriteVector2(s.Center);
            w.Write((byte)s.Delay);
        }
    }

    private void ReadField(BinaryReader r)
    {
        fieldCenter = r.ReadVector2();
        Stable = r.ReadInt16();
        ShieldTicks = r.ReadInt16();
        LastDevice = r.ReadSByte();
        blinkClock = r.ReadInt16();
        foldCount = r.ReadInt32();
        foreach (ref Device d in Devices.AsSpan())
        {
            d.Center = r.ReadVector2();
            d.Cooldown = r.ReadInt16();
            d.Charge = r.ReadByte();
        }
        foreach (ref Nursery s in Soil.AsSpan())
            s = r.ReadBoolean() ? new Nursery { Center = r.ReadVector2(), Delay = r.ReadByte() } : default;
        NPC.dontTakeDamage = !CanStabilize;
    }

    private void ResetField(bool keepSoil)
    {
        Stable = ShieldTicks = 0;
        LastDevice = -1;
        if (!keepSoil)
        {
            nextSoil = 0;
            Array.Clear(Soil);
        }
        foreach (ref Device d in Devices.AsSpan()) d.Charge = 0;
        NPC.dontTakeDamage = true;
    }

    private void PlaceDevices(Vector2 center)
    {
        fieldCenter = ArenaPoint(center);
        for (int i = 0; i < Devices.Length; i++)
        {
            ref Device d = ref Devices[i];
            d.Charge = 0;
            d.Center = fieldCenter + new Vector2((i % 2 == 0 ? -1 : 1) * (i < 2 ? 555 : 295), i < 2 ? -20 : -380);
            for (int j = 0; j < 14 && Collision.SolidCollision(d.Center - new Vector2(18, 28), 36, 56); j++)
                d.Center.Y -= 16;
            if (Collision.SolidCollision(d.Center - new Vector2(18, 28), 36, 56))
                d.Center = center + new Vector2((i % 2 == 0 ? -1 : 1) * 36, i < 2 ? 0 : -48);
        }
        NPC.netUpdate = true;
    }

    // Run in world updates, not in the slower attack clock. The server decides
    // the winning device once for all players. Clients predict its charge ring.
    private void UpdateField()
    {
        if (Stable > 0 && --Stable == 0 && Authority) NPC.netUpdate = true;
        ShieldTicks = Shielded ? Math.Min(AutoBreak, ShieldTicks + 1) : 0;
        foreach (ref Nursery s in Soil.AsSpan())
            if (s.Delay > 0) s.Delay--;
        if (Authority && NPC.HasValidTarget && NPC.target >= 0 && Stable == 0 &&
            Main.player[NPC.target].DistanceSQ(fieldCenter) > 2048 * 2048)
        {
            bool occupied = false;
            foreach (Player p in Main.ActivePlayers)
                if (!p.dead && !p.ghost && p.DistanceSQ(fieldCenter) < 1520 * 1520) { occupied = true; break; }
            if (!occupied) PlaceDevices(Main.player[NPC.target].Center);
        }
        for (int i = 0; i < Devices.Length; i++)
        {
            ref Device d = ref Devices[i];
            if (d.Cooldown > 0) d.Cooldown--;
            bool present = false;
            if (CanStabilize && Stable == 0 && d.Cooldown == 0)
                foreach (Player p in Main.ActivePlayers)
                    if (!p.dead && !p.ghost && p.DistanceSQ(d.Center) <= UseRadius * UseRadius)
                    { present = true; break; }

            d.Charge = present ? Math.Min(Attune, d.Charge + 1) : 0;
            if (Authority && d.Charge == Attune) ActivateDevice(i);
        }
        // Give contact priority on the deadline. If rapid phase changes put
        // every device on cooldown the five-second guarantee still applies.
        if (Authority && NPC.HasValidTarget && Shielded && ShieldTicks >= AutoBreak)
        {
            int best = 0;
            float nearest = float.MaxValue;
            for (int i = 0; i < Devices.Length; i++)
            {
                ref Device d = ref Devices[i];
                float distance = Main.player[NPC.target].DistanceSQ(d.Center);
                if (d.Cooldown < Devices[best].Cooldown ||
                    d.Cooldown == Devices[best].Cooldown && distance < nearest)
                {
                    best = i;
                    nearest = distance;
                }
            }
            ActivateDevice(best);
        }
        // The device removes mitigation. Only non-combat states block targeting.
        NPC.dontTakeDamage = !CanStabilize;
        if (NPC.dontTakeDamage && NPC.lifeRegen < 0) NPC.lifeRegen = 0;
    }

    private void ActivateDevice(int index)
    {
        ref Device d = ref Devices[index];
        d.Cooldown = Recharge;
        foreach (ref Device other in Devices.AsSpan()) other.Charge = 0;
        ShieldTicks = 0;
        Stable = Window;
        LastDevice = index;
        foreach (ref Nursery s in Soil.AsSpan())
            if (Vector2.DistanceSquared(s.Center, d.Center) < 420 * 420) s = default;
        foreach (Projectile p in Main.ActiveProjectiles)
            if (p.ModProjectile is CrazelyseonHazard { Kind: HazardKind.Nursery } h && h.BossSerial == serial &&
                p.DistanceSQ(d.Center) < 420 * 420) p.Kill();
        NPC.netUpdate = true;
    }

    internal bool InSoil(Rectangle hitbox)
    {
        if (!CanStabilize) return false;
        foreach (var s in Soil)
            if (s.Delay == 0 && s.Center != Vector2.Zero &&
                Vector2.DistanceSquared(s.Center, hitbox.ClosestPointInRect(s.Center)) <= SoilRadius * SoilRadius) return true;
        return false;
    }

    private void Sow(Vector2 center)
    {
        if (!Authority) return;
        float start = Main.rand.NextFloat(MathHelper.TwoPi);
        for (int i = 0, planted = 0; i < 64 && planted < 2; i++)
        {
            // Sample opposite directions first. Avoid burying the interaction
            // zones and never stack a new hazard directly on an existing one.
            Vector2 candidate = center + (start + (i % 2) * MathHelper.Pi + (i / 2) * .79f)
                .ToRotationVector2() * (237 + 112 * (i / 8));
            if (candidate.X < 128 || candidate.Y < 128 ||
                candidate.X > Main.maxTilesX * 16 - 128 || candidate.Y > Main.maxTilesY * 16 - 128) continue;
            bool blocked = false;
            foreach (var d in Devices)
                if (Vector2.DistanceSquared(candidate, d.Center) < 182 * 182) { blocked = true; break; }
            if (blocked) continue;
            foreach (var s in Soil)
                if (s.Center != Vector2.Zero && Vector2.DistanceSquared(candidate, s.Center) < 176 * 176) { blocked = true; break; }
            if (blocked) continue;
            int index = nextSoil;
            for (int j = 0; j < Soil.Length; j++)
                if (Soil[(nextSoil + j) % Soil.Length].Center == Vector2.Zero)
                { index = (nextSoil + j) % Soil.Length; break; }
            Soil[index] = new Nursery { Center = candidate, Delay = BloomDelay };
            nextSoil = (index + 1) % Soil.Length;
            planted++;
        }
        NPC.netUpdate = true;
    }

    public override void ModifyHitPlayer(Player target, ref Player.HurtModifiers modifiers)
    {
        if (Shielded) modifiers.FinalDamage *= .7f;
        if (target.GetModPlayer<NurseryExposure>().Exposed) modifiers.FinalDamage *= 2;
    }
}
