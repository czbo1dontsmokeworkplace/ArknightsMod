using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Items.Weapons.Endfield.Yvonne;

internal enum ArtsShot : byte { None, First, Second, Third, Fourth, Heavy, Ice, Rapid, Finish, Execute = 10 }

public sealed class ArtsTyrantPlayer : ModPlayer
{
    internal const int ChargeLimit = 220;
    internal const int RapidDuration = 420;
    internal const int FrozenPause = 32;
    internal const int FreezeLockout = 180;
    // M3 coefficients. The factor converts a five-stage Endfield attack cycle into ranged DPS.
    private static readonly int[] Power = [53, 56, 71, 92, 126];
    private static readonly int[] Recovery = [12, 14, 10, 22, 14];
    private int beat, idle, recovery, windup, ultimate, rapid, critStacks, charge, empowered;
    private int comboSerial, lastComboHit;
    private bool previousAlt, previousLeft;
    private Item lastItem;
    private readonly Dictionary<int, ColdTarget> targets = new();
    private sealed class ColdTarget
    {
        public int Identity, LastIndex, Layers;
        public uint ColdUntil, SealUntil, PauseAfter, PoisonUntil, VenomUntil;
    }
    private static uint Tick => Main.GameUpdateCount;
    internal int Charge => charge;
    internal int Beat => beat;
    internal int CritStacks => critStacks;
    private readonly EndfieldComboWindow combo = new();
    internal int UltimateRemaining => ultimate;
    internal int Rapid => rapid;
    internal bool Primed => empowered > 0;
    private bool Lowered => rapid is > 24 and <= 348;
    internal int HoldoutFrame => beat | (windup > 0 ? 8 : 0) | (rapid > 0 ? 16 : 0)
        | (Primed ? 32 : 0) | (beat == 4 && recovery <= 14 && previousLeft ? 128 : 0)
        | (rapid is > 0 and <= 24 ? 256 : 0) | (Lowered ? 512 : 0);

    public override void OnEnterWorld()
    {
        Stop();
        targets.Clear();
        charge = ultimate = empowered = comboSerial = lastComboHit = 0;
        combo.Reset();
    }

    public override void PostUpdate()
    {
        if (Player.whoAmI != Main.myPlayer) return;
        if (ultimate > 0) ultimate--;
        if (empowered > 0) empowered--;
        if (recovery > 0) recovery--;
        if (Player.HeldItem.ModItem is not ArtsTyrant || Player.dead)
        {
            if (lastItem != null) Stop();
            if (Player.dead) charge = empowered = 0;
        }
    }

    public override void UpdateDead()
    {
        Stop();
        charge = empowered = 0;
        combo.Reset();
        targets.Clear();
    }

    private void Stop()
    {
        beat = idle = windup = rapid = critStacks = 0;
        lastItem = null;
        combo.InterruptBuild();
        previousAlt = Main.mouseRight || Player.controlUseTile;
        previousLeft = Main.mouseLeft || Player.controlUseItem;
    }

    private static int Scale(int baseline, float ratio) => Math.Max(1, (int)MathF.Round(baseline * ratio));

    internal ArtsShot Control(ArtsTyrant gun, Item item, ArtsTyrantHoldout holdout, bool input)
    {
        if (lastItem != null && !ReferenceEquals(lastItem, item)) Stop();
        lastItem = item;
        if (idle > 0 && --idle == 0) beat = 0;
        bool altDown = Main.mouseRight || Player.controlUseTile;
        bool alt = input && altDown && !previousAlt && !(Main.mouseLeft && charge == ChargeLimit && ultimate == 0);
        bool left = input && (Main.mouseLeft || (!altDown && Player.controlUseItem));
        previousAlt = altDown;
        previousLeft = left;

        if (input && rapid == 0 && windup == 0 && ultimate == 0 && charge == ChargeLimit &&
            !global::ArknightsMod.Players.NecrosisPlayer.BlocksSkill(Player) &&
            (EndfieldCombat.UltimateClick(Player) ||
                (ArknightsKeybinds.SkillActivatePressed(Player) && ArknightsKeybinds.SkillActivateJustPressed(Player))) &&
            Player.HasAmmo(item))
        {
            alt = false;
            charge = beat = critStacks = 0;
            ultimate = 600;
            rapid = RapidDuration;
            recovery = 5;
            SoundEngine.PlaySound(EndfieldSound.PistolIce with { Volume = .59f, Pitch = -.37f }, Player.Center);
        }

        if (rapid > 0 && --rapid == 0)
        {
            recovery = 21;
            int stacks = critStacks;
            critStacks = 0;
            if (!input || stacks == 0) return ArtsShot.None;
            // The final round is paid for by the ultimate and can fire with an empty magazine.
            int finalDamage = Scale(Player.GetWeaponDamage(item), 3f);
            Launch(Player.GetSource_ItemUse(item), holdout, 16, ArtsShot.Finish, finalDamage, 5, stacks);
            return ArtsShot.Finish;
        }
        if (alt && windup == 0 && !global::ArknightsMod.Players.NecrosisPlayer.BlocksSkill(Player) &&
            (rapid == 0 || rapid > 40) && EndfieldCombat.SP(Player) >= 100 &&
            !global::ArknightsMod.Players.NecrosisPlayer.BlocksSkill(Player) && Player.HasAmmo(item))
        {
            windup = 23;
            beat = 0;
        }
        if (windup > 0)
        {
            if (!input) windup = 0;
            else if (--windup == 0 && EndfieldCombat.SP(Player) >= 100 &&
                gun.PickRound(Player, out _, out float speed, out int damage, out float push, out int ammo) &&
                EndfieldCombat.Spend(Player))
            {
                Launch(Player.GetSource_ItemUse_WithPotentialAmmo(item, ammo), holdout,
                    Math.Clamp(speed, 9f, 15f), ArtsShot.Ice, damage, push, 0);
                recovery = 10;
                return ArtsShot.Ice;
            }
            return ArtsShot.None;
        }

        if (!left || recovery > 0 || (rapid > 0 && (rapid <= 25 || rapid is > 348 and < 360)))
            return ArtsShot.None;

        if (!gun.PickRound(Player, out _, out float velocity, out int baseline, out float knockback, out int ammoId))
            return ArtsShot.None;
        var source = Player.GetSource_ItemUse_WithPotentialAmmo(item, ammoId);
        float shotSpeed = Math.Clamp(velocity, 9f, 19f);
        if (rapid > 0)
        {
            combo.Attack(Player);
            critStacks = Math.Min(10, critStacks + 1);
            recovery = rapid >= 360 ? 6 : 5;
            Launch(source, holdout, shotSpeed * 1.14f, ArtsShot.Rapid, Scale(baseline, .4f), knockback * .4f, critStacks);
            return ArtsShot.Rapid;
        }
        if (!Primed && EndfieldCombat.ExecutionTarget(Player) is NPC staggered && ArtsAreaHit.Clear(Player.Center, staggered))
        {
            ArtsBlast.Spawn(source, staggered.Center, Player.whoAmI, baseline, 6,
                Player.GetWeaponCrit(item), Player.GetWeaponArmorPenetration(item), ArtsBlastKind.Execute, staggered.whoAmI + 1);
            EndfieldCombat.Execute(staggered);
            EndfieldCombat.Recover(Player, 30);
            recovery = 32;
            beat = 0;
            return ArtsShot.Execute;
        }

        int step = Primed ? 4 : beat;
        var shot = (ArtsShot)(step + 1);
        int power = Scale(baseline, Power[step] * .025f * (Primed ? 1.5f : 1f));
        Launch(source, holdout, shotSpeed, shot, power, knockback * (step == 4 ? 2.2f : 1f), 0, baseline);
        combo.Attack(Player);
        empowered = 0;
        recovery = Recovery[step];
        idle = recovery + 37;
        beat = (step + 1) % 5;
        return shot;
    }

    private void Launch(IEntitySource source, ArtsTyrantHoldout holdout, float speed, ArtsShot kind, int damage,
        float push, int stacks, int baseline = 0)
    {
        int type = kind switch
        {
            ArtsShot.Ice => ModContent.ProjectileType<ArtsIceBolt>(),
            ArtsShot.Finish => ModContent.ProjectileType<ArtsFinish>(),
            _ => ModContent.ProjectileType<ArtsRound>()
        };
        // Resolve the muzzle after this tick's stance change, only when a round is fired.
        holdout.Aim(Lowered, out Vector2 origin, out Vector2 direction);
        Projectile p = Projectile.NewProjectileDirect(source, origin, direction * speed, type, damage, push, Player.whoAmI,
            (int)kind, stacks, baseline);
        p.CritChance = Player.GetWeaponCrit(Player.HeldItem) + 3 * stacks;
        p.ArmorPenetration = Player.GetWeaponArmorPenetration(Player.HeldItem);
    }

    internal static bool Eligible(NPC npc) => npc.active && Hostile(npc);
    private static bool Hostile(NPC npc) => !npc.friendly && !npc.townNPC && !npc.immortal &&
        !NPCID.Sets.ProjectileNPC[npc.type];

    internal static NPC Root(NPC npc) => (uint)npc.realLife < Main.maxNPCs && Main.npc[npc.realLife].active
        ? Main.npc[npc.realLife] : npc;

    internal static bool Rewards(NPC npc) => Root(npc) is { SpawnedFromStatue: false, lifeMax: > 5 }
        && npc.type != NPCID.TargetDummy && Hostile(npc) && (npc.active || npc.life <= 0);

    private ColdTarget Target(NPC npc)
    {
        NPC root = Root(npc);
        int stamp = root.GetGlobalNPC<ArtsTyrantFrost>().Identity;
        if (!targets.TryGetValue(root.whoAmI, out var state) || state.Identity != stamp)
            targets[root.whoAmI] = state = new ColdTarget { Identity = stamp };
        state.LastIndex = npc.whoAmI;
        return state;
    }

    internal int ColdLayers(NPC npc)
    {
        var state = Target(npc);
        return state.ColdUntil > Tick ? state.Layers : 0;
    }

    internal int ConsumeCold(NPC npc)
    {
        int count = ColdLayers(npc);
        Target(npc).ColdUntil = 0;
        return count;
    }

    // Track a per-shooter Nature primer without deleting another player's poison debuff.
    internal int NatureLayers(NPC npc, bool consume)
    {
        var state = Target(npc);
        int Dose(int type, ref uint spent)
        {
            int index = npc.FindBuffIndex(type);
            if (index < 0) return 0;
            uint end = Tick + (uint)npc.buffTime[index];
            if (end <= spent + 2) return 0;
            if (consume) spent = end;
            return 1;
        }
        return Dose(BuffID.Poisoned, ref state.PoisonUntil) + Dose(BuffID.Venom, ref state.VenomUntil);
    }

    internal void Chill(NPC npc, int amount)
    {
        var state = Target(npc);
        state.Layers = Math.Clamp(ColdLayers(npc) + amount, 0, 4);
        state.ColdUntil = Tick + 480;
    }

    internal bool IsFrozen(NPC npc) => Target(npc).SealUntil > Tick;
    internal void ClearFreeze(NPC npc) => Target(npc).SealUntil = 0;

    internal void Freeze(NPC npc)
    {
        var state = Target(npc);
        state.SealUntil = Tick + 300;
        if (!npc.boss && npc.realLife < 0 && npc.knockBackResist > 0 && Tick >= state.PauseAfter)
        {
            state.PauseAfter = Tick + FreezeLockout;
            npc.AddBuff(ModContent.BuffType<ArtsFrozenPause>(), FrozenPause);
        }
    }

    internal void Gain(int amount)
    {
        if (rapid != 0 || charge == ChargeLimit) return;
        charge = Math.Min(ChargeLimit, charge + amount);
        if (charge == ChargeLimit)
            SoundEngine.PlaySound(SoundID.Item4 with { Pitch = .5f, Volume = .6f }, Player.Center);
    }

    internal void Prime() => empowered = 300;

    internal void Hit(Projectile p, NPC npc, ArtsShot kind)
    {
        bool frozen = IsFrozen(npc);
        if (Eligible(npc) && npc.life > 0) TryCombo(p, npc);
        if (kind is ArtsShot.Fourth or ArtsShot.Heavy) Chill(npc, 1);
        if (kind is not (ArtsShot.Heavy or ArtsShot.Finish))
        {
            if (kind != ArtsShot.Rapid && Rewards(npc)) Gain(3);
            return;
        }
        EndfieldCombat.AddStagger(npc, kind == ArtsShot.Finish ? 20 : 17);
        if (Rewards(npc))
        {
            EndfieldCombat.Recover(Player, 18);
            if (kind == ArtsShot.Heavy) Gain(8);
        }
        if (frozen && kind == ArtsShot.Finish)
        {
            ClearFreeze(npc);
            ArtsBlast.Spawn(p.GetSource_FromThis(), Vector2.Clamp(p.Center, npc.position, npc.position + npc.Size),
                p.owner, p.damage, p.knockBack, p.CritChance, p.ArmorPenetration, ArtsBlastKind.Shatter, npc.whoAmI + 1);
        }
    }

    private void TryCombo(Projectile p, NPC npc)
    {
        if (Player.HeldItem.ModItem is not ArtsTyrant || !combo.CanPulse ||
            Player.ownedProjectileCounts[ModContent.ProjectileType<ArtsFreezer>()] > 0) return;
        Item item = Player.HeldItem;
        Vector2 contact = Vector2.Clamp(p.Center, npc.position, npc.position + npc.Size);
        int id = Projectile.NewProjectile(p.GetSource_FromThis(), contact, Vector2.Zero,
            ModContent.ProjectileType<ArtsFreezer>(), Player.GetWeaponDamage(item), 1, Player.whoAmI, comboSerial + 1);
        if ((uint)id >= (uint)Main.maxProjectiles) return;
        combo.Pulse(210);
        comboSerial++;
        if (Rewards(npc)) Gain(10);
        Main.projectile[id].CritChance = Player.GetWeaponCrit(item);
        Main.projectile[id].ArmorPenetration = Player.GetWeaponArmorPenetration(item);
    }

    internal void ComboHit(int serial)
    {
        if (serial <= lastComboHit) return;
        lastComboHit = serial;
        Gain(10);
    }

    internal void DrawStatus()
    {
        foreach (var pair in targets)
        {
            var state = pair.Value;
            bool frozen = state.SealUntil > Tick;
            if (!frozen && state.ColdUntil <= Tick) continue;
            NPC npc = Main.npc[state.LastIndex];
            if (!npc.active || Root(npc).GetGlobalNPC<ArtsTyrantFrost>().Identity != state.Identity ||
                !npc.WithinRange(Player.Center, 1550)) continue;
            ArtsTyrantVisuals.Status(npc, frozen, state.ColdUntil > Tick ? state.Layers : 0);
        }
    }
}

public sealed class ArtsFrozenPause : ModBuff
{
    public override string Texture => $"Terraria/Images/Buff_{BuffID.Frostburn}";
    public override void SetStaticDefaults() => Main.debuff[Type] = true;
}

public sealed class ArtsTyrantFrost : GlobalNPC
{
    private static int identity;
    internal int Identity { get; private set; }
    private uint pauseUntil, cooldownUntil;
    public override bool InstancePerEntity => true;

    public override void OnSpawn(NPC npc, IEntitySource source) =>
        Identity = System.Threading.Interlocked.Increment(ref identity);

    public override bool PreAI(NPC npc)
    {
        if (npc.boss || npc.realLife >= 0 || npc.knockBackResist <= 0f ||
            !npc.HasBuff(ModContent.BuffType<ArtsFrozenPause>())) return true;
        uint now = Main.GameUpdateCount;
        if (now >= pauseUntil)
        {
            if (now < cooldownUntil) return true;
            pauseUntil = now + ArtsTyrantPlayer.FrozenPause;
            cooldownUntil = now + ArtsTyrantPlayer.FreezeLockout;
        }
        npc.velocity *= .22f;
        return false;
    }
}

