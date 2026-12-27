using System;
using System.IO;
using ArknightsMod.Content.Items.Weapons;
using ArknightsMod.Content.Items.Weapons.Caster;
using ArknightsMod.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Caster.MechAccord;

// One owner-driven clock per equipped staff. Replicas animate; only the owner selects and fires.
public class MechAccordHeldStaff : ModProjectile
{
    private bool channel;
    private int manaTicks, modeAge, exitAge;
    private Item source;
    private float phase, period;
    internal UnitKind Kind => (UnitKind)(int)Projectile.ai[0];
    internal int Mode => (int)Projectile.ai[2] % 10; // normal, S1, S2, S3, S2 overdrive
    internal bool Released => Kind == UnitKind.Goldenglow ? Mode > 0 : Mode >= 2;
    internal int UnitCount => Kind == UnitKind.Goldenglow && Released ? Mode == 3 ? 3 : 2 : 1;
    internal NPC Target { get; private set; }
    internal bool Fire { get; private set; }
    internal float Period => period;
    internal float Phase => phase;
    internal int ModeAge => modeAge;
    internal int ExitAge => exitAge;
    internal bool Casting => Projectile.ai[2] >= 10;
    public override string Texture => "Terraria/Images/Projectile_0";

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 32;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = Projectile.netImportant = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 2;
    }
    public override bool? CanDamage() => false;
    public override bool ShouldUpdatePosition() => false;
    internal void BeginChannel()
    {
        if (!channel) manaTicks = 0;
        channel = true;
    }

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write(phase);
        writer.Write(period);
        writer.Write(modeAge);
    }
    public override void ReceiveExtraAI(BinaryReader reader)
    {
        phase = reader.ReadSingle();
        period = reader.ReadSingle();
        modeAge = reader.ReadInt32();
        if (!float.IsFinite(phase) || phase < 0 || phase >= 1 || !float.IsFinite(period)) phase = period = 0;
    }

    public override void AI()
    {
        Player player = Main.player[Projectile.owner];
        bool owner = player.whoAmI == Main.myPlayer;
        if (!player.active || player.dead || player.noItems || player.CCed ||
            player.HeldItem.ModItem is not MechAccordStaffBase staff || staff.Kind != Kind ||
            player.selectedItem != (int)Projectile.ai[1] || (source != null && source != player.HeldItem))
        { Projectile.Kill(); return; }
        source ??= player.HeldItem;
        Projectile.timeLeft = 2;
        Projectile.Center = player.MountedCenter;
        Fire = false;
        modeAge++;
        if (exitAge > 0) exitAge--;
        if (owner)
        {
            var skills = player.GetModPlayer<WeaponPlayer>();
            int mode = skills.SkillActive ? skills.Skill + 1 : 0;
            if (Kind == UnitKind.Rockrock && RockrockPlayer.Overloaded(skills)) mode = 4;
            if (mode != Mode)
            {
                if (Mode == 3) exitAge = 40;
                modeAge = 0;
            }
            if (!player.channel || mode == 3 ||
                Kind == UnitKind.Rockrock && player.GetModPlayer<RockrockPlayer>().Recovery > 0)
                channel = false;
            // Item use covers the first interval. Released units do not drain the caster's mana.
            if (channel && manaTicks++ == staff.ManaInterval)
            {
                manaTicks = 1;
                if (!player.CheckMana(source, -1, true)) channel = player.channel = false;
            }
            if (channel)
            {
                player.manaRegenDelay = player.maxRegenDelay;
                player.ChangeDir(Main.MouseWorld.X >= player.Center.X ? 1 : -1);
            }
            int state = mode + (channel ? 10 : 0);
            period = staff.Cycle(player, mode, MechAccordStaffBase.Rank(skills));
            if (state != Projectile.ai[2] || (channel && modeAge % 30 == 0))
            {
                Projectile.ai[2] = state;
                Projectile.netUpdate = true;
            }
            if (player.ownedProjectileCounts[staff.UnitType] < UnitCount) SupplyUnits(player, staff);
            Target = Casting ? Acquire(player, staff, false) : null;
        }
        if (!Casting)
        {
            if (phase > 0) VerticalStaffBase.ReleaseHeldPose(Projectile);
            phase = 0;
            return;
        }
        if (Kind == UnitKind.Goldenglow) player.heldProj = Projectile.whoAmI;
        player.itemTime = player.itemAnimation = 2;
        float release = Kind switch
        {
            UnitKind.Click => Mode == 2 ? 15f / 34 : 17f / 45,
            UnitKind.Rockrock => 15f / 39,
            _ => 13f / 39
        };
        float last = phase;
        phase += 1 / Math.Max(1, period);
        Fire = owner && last < release && phase >= release && Target != null;
        phase %= 1f;
        if (Fire)
        {
            var pose = AccordArt.Pose(this, player);
            MechAccordShot.Launch(player, staff, pose.Tip, Target, Mode, 1f, false);
        }
    }

    private void SupplyUnits(Player player, MechAccordStaffBase staff)
    {
        int mask = 0;
        foreach (Projectile p in Main.ActiveProjectiles)
            if (p.type == staff.UnitType && p.owner == player.whoAmI && p.ai[0] == Projectile.identity)
                mask |= 1 << (int)p.ai[2];
        for (int i = 0; i < UnitCount; i++)
            if ((mask & (1 << i)) == 0)
                Projectile.NewProjectile(player.GetSource_ItemUse(source), player.Center, Vector2.Zero,
                    staff.UnitType, 0, 0, player.whoAmI, Projectile.identity, 0, i);
    }

    internal NPC Acquire(Player player, MechAccordStaffBase staff, bool autonomous)
    {
        float reach = Mode == 3 ? float.MaxValue : staff.Reach * (Mode == 2 && Kind != UnitKind.Rockrock ? 1.3f : 1);
        Vector2 aim = Main.MouseWorld;
        NPC result = null;
        float best = float.MaxValue;
        foreach (NPC n in Main.ActiveNPCs)
        {
            if (!n.CanBeChasedBy() || n.Distance(player.Center) > reach) continue;
            float offset = n.Distance(aim);
            bool pointed = offset < (Kind == UnitKind.Goldenglow ? 225 : 337.5f);
            if (!autonomous && !pointed) continue;
            float score = autonomous && Kind == UnitKind.Goldenglow ? n.DistanceSQ(player.Center)
                : pointed ? offset : 400 + n.Distance(player.Center);
            if (score < best) { best = score; result = n; }
        }
        return result;
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (Kind == UnitKind.Goldenglow && (Casting || Mode == 3 || exitAge > 0)) AccordArt.Staff(this, Main.player[Projectile.owner]);
        return false;
    }
}
