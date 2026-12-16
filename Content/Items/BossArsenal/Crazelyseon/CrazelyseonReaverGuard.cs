using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using ArknightsMod.Content.Items.Weapons.Charged;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;

namespace ArknightsMod.Content.Items.BossArsenal.Crazelyseon;

public sealed class CrazelyseonReaverPlayer : ModPlayer
{
    internal const int BladeCount = 7;
    internal const int ShatterTicks = 120;
    internal const float ShieldReach = 49f;
    internal const float ShieldStep = 12f;
    private const int Heartbeat = 13;
    private const int InputLease = 31;

    private int aimSendAge;
    private float lastSentAngle;
    private bool lastSentGuard;
    private int inputLease;
    private bool wants;
    private int requestedSlot = -1;
    private int remaining;
    private ulong shatteredOn;

    internal float Angle { get; private set; }
    internal int BoundSlot { get; private set; } = -1;
    internal int Remaining => remaining;
    internal bool Locked => remaining > 0 && Player.active && !Player.dead;
    internal bool Guarding => !Locked && wants && ValidSlot(requestedSlot) && Player.selectedItem == requestedSlot;

    internal static bool WantsRight(Player p) => p.whoAmI == Main.myPlayer && !Main.dedServ &&
        ChargedOperatorWeapon.WorldInputAllowed(p) && ChargedOperatorWeapon.SecondaryHeld(p);

    internal readonly record struct Pose(Vector2 Offset, float Angle, float Size);
    private readonly Pose[] poses = new Pose[BladeCount];
    private readonly Pose[] start = new Pose[BladeCount];
    private readonly Vector2[] sweep = new Vector2[BladeCount];
    private bool formed, wasGuarding;
    private int lastDir, motion;
    private float lastAim;
    internal Pose At(int index) => formed ? poses[index] : Rest(index);

    private Pose Rest(int i)
    {
        float z = i - 3;
        float bob = MathF.Sin((float)(Main.GameUpdateCount % 36000) * .0525f + i * .75f) * 1.6f;
        Vector2 pos = new((-25f - 5f * Math.Abs(z)) * Player.direction, (-7f + z * 11.7f + bob) * Player.gravDir);
        float tilt = -.68f + z * .175f + Player.bodyRotation;
        return new(pos, Player.direction > 0 ? tilt : MathHelper.Pi * 1.5f - tilt, .54f);
    }

    // Store poses in mounted coordinates. A reversal starts from the exact visible
    // pose, even halfway through the previous sweep or while the blades are out.
    private void UpdateFormation()
    {
        if (Locked || Player.HeldItem.ModItem is not CrazelyseonReaver)
        {
            formed = false;
            return;
        }
        bool guard = Guarding;
        if (!formed)
        {
            for (int i = 0; i < BladeCount; i++) poses[i] = Rest(i);
            formed = true;
            wasGuarding = false;
            lastDir = Player.direction;
            motion = 20;
        }
        bool turn = guard ? Math.Abs(MathHelper.WrapAngle(Angle - lastAim)) > 1.35f : lastDir != Player.direction;
        if (guard != wasGuarding || turn)
        {
            motion = 0;
            Array.Copy(poses, start, BladeCount);
            if (guard && !wasGuarding)
                foreach (Projectile p in Main.ActiveProjectiles)
                {
                    if (p.owner != Player.whoAmI || p.ModProjectile is not CrazelyseonReturningBlade blade) continue;
                    if (blade.Launched) start[blade.Blade] = new(p.Center - Player.MountedCenter, p.rotation, .8f);
                    p.Kill();
                }
        }
        wasGuarding = guard;
        lastDir = Player.direction;
        lastAim = Angle;
        motion = Math.Min(20, motion + 1);
        for (int i = 0; i < BladeCount; i++)
        {
            int lane = i - 3;
            Pose goal = guard ? new(ShieldOffset(Angle, i), Angle + MathHelper.PiOver2 + lane * .16f - .72f, .72f) : Rest(i);
            if (motion == 1)
            {
                Vector2 path = goal.Offset - start[i].Offset;
                sweep[i] = path.SafeNormalize(Vector2.UnitX).RotatedBy(MathHelper.PiOver2)
                    * ((lane < 0 ? -1 : 1) * Math.Min(26f + Math.Abs(lane) * 5f, path.Length() * .42f));
            }
            Pose current = poses[i];
            if (motion <= 12)
            {
                float t = MathHelper.SmoothStep(0f, 1f, Math.Clamp((motion - Math.Abs(lane)) / 9f, 0f, 1f));
                Pose a = start[i];
                poses[i] = new(Vector2.Lerp(a.Offset, goal.Offset, t) + sweep[i] * (4f * t * (1f - t)),
                    a.Angle.AngleLerp(goal.Angle, t), MathHelper.Lerp(a.Size, goal.Size, t));
            }
            else
                poses[i] = new(Vector2.Lerp(current.Offset, goal.Offset, .45f), current.Angle.AngleLerp(goal.Angle, .45f), goal.Size);
            if (!Main.dedServ && Vector2.DistanceSquared(current.Offset, poses[i].Offset) > 12f && ((motion + i) & 1) == 0)
                CrazelyseonGnawingRRVisualSystem.Shadow(Player.MountedCenter + current.Offset, (current.Offset - poses[i].Offset) * .07f);
        }
    }

    private bool ValidSlot(int slot) => (uint)slot < 59 && Player.active && !Player.dead
        && Player.inventory[slot].ModItem is CrazelyseonReaver;

    public override void SetControls()
    {
        if (Player.whoAmI != Main.myPlayer || Main.dedServ) return;
        if (Locked)
        {
            Enforce();
            return;
        }

        bool guard = Player.HeldItem.ModItem is CrazelyseonReaver && WantsRight(Player);
        float angle = guard ? (Main.MouseWorld - Player.MountedCenter).SafeNormalize(new Vector2(Player.direction, 0)).ToRotation() : Angle;
        SetAim(guard, Player.selectedItem, angle);
        if (guard) Player.controlUseItem = false;

        aimSendAge++;
        if (Main.netMode == NetmodeID.MultiplayerClient &&
            (guard != lastSentGuard || (guard && aimSendAge >= 4 && (Math.Abs(MathHelper.WrapAngle(angle - lastSentAngle)) >= .055f || aimSendAge >= Heartbeat))))
        {
            CrazelyseonReaverNet.SendAim(guard, Player.selectedItem, angle);
            lastSentGuard = guard;
            lastSentAngle = angle;
            aimSendAge = 0;
        }
    }

    internal void SetAim(bool guard, int slot, float angle)
    {
        if (guard && (!ValidSlot(slot) || !float.IsFinite(angle) || Locked)) guard = false;
        wants = guard;
        if (guard)
        {
            Angle = MathHelper.WrapAngle(angle);
            requestedSlot = slot;
            inputLease = InputLease;
        }
        else { requestedSlot = -1; inputLease = 0; }
    }

    internal void Enforce()
    {
        if (!Locked) return;
        if ((uint)BoundSlot < 59) Player.selectedItem = BoundSlot;
        Player.controlUseItem = false;
        Player.controlUseTile = false;
        Player.controlThrow = false;
    }

    public override bool PreItemCheck()
    {
        if (Locked)
        {
            Enforce();
            return false;
        }
        if (Guarding || (Player.HeldItem.ModItem is CrazelyseonReaver && WantsRight(Player)))
            Player.controlUseItem = false;
        return true;
    }

    public override void PostUpdate()
    {
        if (Main.netMode == NetmodeID.Server && inputLease > 0 && --inputLease == 0)
        {
            SetAim(false, -1, Angle);
            CrazelyseonReaverNet.BroadcastAim(this);
        }
        UpdateFormation();
        if (!Locked) return;
        Enforce();
        if (Main.GameUpdateCount == shatteredOn || --remaining != 0) return;
        BoundSlot = -1;
        if (!Main.dedServ)
        {
            SoundEngine.PlaySound(SoundID.Item4 with { Pitch = -.14f, Volume = .69f }, Player.Center);
            for (int j = 0; j < 12; j++)
            {
                Dust d = Dust.NewDustPerfect(Player.Center + Main.rand.NextVector2Circular(15, 20),
                    DustID.Shadowflame, Main.rand.NextVector2Circular(2f, 2f), 90, default, .8f);
                d.noGravity = true;
            }
        }
    }

    public override void UpdateDead()
    {
        formed = false;
        remaining = 0;
        BoundSlot = -1;
        lastSentGuard = false;
        SetAim(false, -1, Angle);
    }

    internal void Shatter(int slot, float angle, Vector2 at)
    {
        if (Locked) return;
        Angle = angle;
        BoundSlot = slot;
        remaining = ShatterTicks;
        shatteredOn = Main.GameUpdateCount;
        SetAim(false, -1, angle);
        lastSentGuard = false;
        aimSendAge = Heartbeat;
        Enforce();
        if (Main.dedServ) return;

        SoundEngine.PlaySound(SoundID.Shatter with { Volume = .91f, Pitch = -.16f }, at);
        if (!Main.gameMenu)
            SoundEngine.PlaySound(SoundID.Item14 with { Volume = .36f, Pitch = .46f }, at);
        CrazelyseonReaverAsh.Emit(Player.MountedCenter, angle);
    }

    internal int GuardSlot => Guarding ? requestedSlot : -1;
    internal static Vector2 ShieldOffset(float angle, int index)
    {
        float z = index - 3;
        Vector2 fwd = angle.ToRotationVector2();
        return fwd * (ShieldReach + 11f - z * z * 1.3f) + fwd.RotatedBy(MathHelper.PiOver2) * (z * ShieldStep);
    }

    internal static bool IsDisposable(Projectile shot)
    {
        // Live single-projectile attacks only. Omit friendly/PvP, map-wide geometry,
        // harmless trackers and stationary controllers; even a hidden moving shot
        // needs a genuine damaging hitbox to qualify.
        if (!shot.active || !shot.hostile || shot.friendly || shot.damage <= 0 || shot.trap ||
            shot.width <= 0 || shot.height <= 0 || shot.width > 108 || shot.height > 108 ||
            shot.velocity.LengthSquared() < .70f || !float.IsFinite(shot.velocity.LengthSquared()))
            return false;
        return ProjectileLoader.CanDamage(shot) != false && ProjectileLoader.ShouldUpdatePosition(shot);
    }

    internal void ScanForIntercept()
    {
        if (!Guarding || !formed || Player.noItems || Player.CCed) return;
        Vector2 origin = Player.MountedCenter;
        Vector2 axis = Angle.ToRotationVector2();
        Projectile best = null;
        Vector2 contact = origin + axis * ShieldReach;
        float score = float.MaxValue;
        foreach (Projectile shot in Main.ActiveProjectiles)
        {
            if (Vector2.DistanceSquared(shot.Center, origin) > 208f * 208f || !IsDisposable(shot)) continue;
            Vector2 predicted = shot.Center + shot.velocity.SafeNormalize(Vector2.Zero) *
                Math.Min(105f, shot.velocity.Length() * (shot.extraUpdates + 1));
            if (Vector2.Dot(shot.Center - origin, axis) <= 15f) continue;

            for (int i = 0; i < BladeCount; i++)
            {
                // A blade may block as soon as it reaches its own shield segment.
                if (Vector2.DistanceSquared(poses[i].Offset, ShieldOffset(Angle, i)) > 16f * 16f) continue;
                Vector2 point = origin + poses[i].Offset;
                Rectangle centerHitbox = Utils.CenteredRectangle(point, new Vector2(18f, 20f) + shot.Size);
                Vector2 nearest = shot.Hitbox.ClosestPointInRect(point);
                bool immediate = Vector2.DistanceSquared(nearest, point) <= 11f * 11f;
                float crossed = 0f;
                if (!immediate)
                {
                    if (Vector2.Dot(shot.velocity, point - shot.Center) <= 0) continue;
                    if (!Collision.CheckAABBvLineCollision(centerHitbox.TopLeft(), centerHitbox.Size(),
                            shot.Center, predicted, 1f, ref crossed)) continue;
                    nearest = shot.Center + (predicted - shot.Center).SafeNormalize(Vector2.Zero) * crossed;
                    if (!Collision.CanHitLine(shot.Center, 1, 1, nearest, 1, 1)) continue;
                }
                if (!Collision.CanHitLine(origin, 1, 1, point, 1, 1)) continue;
                float value = immediate ? -32f + Vector2.DistanceSquared(point, nearest) * .005f
                    : crossed / Math.Max(1f, shot.velocity.Length());
                if (value >= score) continue;
                score = value;
                best = shot;
                contact = point;
            }
        }

        if (best == null) return;
        int slot = GuardSlot;
        Shatter(slot, Angle, contact); // bind before examining or clearing anything else
        if (Main.netMode == NetmodeID.Server)
            CrazelyseonReaverNet.BroadcastShatter(this, best, contact);
        CrazelyseonReaverNet.SilentClear(best);
    }
}

internal static class CrazelyseonReaverNet
{
    private const byte AimInput = 0, AimState = 1, Block = 2;
    private static ModPacket Packet(byte message)
    {
        ModPacket p = ModContent.GetInstance<global::ArknightsMod.ArknightsMod>().GetPacket();
        p.Write((short)global::ArknightsMod.ArknightsMod.ArkMessageID.CrazelyseonReaver);
        p.Write(message);
        return p;
    }
    internal static void SendAim(bool guard, int slot, float angle)
    {
        ModPacket p = Packet(AimInput);
        p.Write(guard);
        p.Write((sbyte)slot);
        p.Write(angle);
        p.Send();
    }
    internal static void BroadcastAim(CrazelyseonReaverPlayer state)
    {
        ModPacket p = Packet(AimState);
        p.Write((byte)state.Player.whoAmI);
        p.Write((sbyte)state.GuardSlot);
        p.Write(state.Angle);
        p.Send(-1, state.Player.whoAmI);
    }
    internal static void BroadcastShatter(CrazelyseonReaverPlayer state, Projectile shot, Vector2 at)
    {
        ModPacket p = Packet(Block);
        p.Write((byte)state.Player.whoAmI);
        p.Write((sbyte)state.BoundSlot);
        p.Write(state.Angle);
        p.Write((byte)shot.owner);
        p.Write(shot.identity);
        p.Write(shot.type);
        p.Write(at.X);
        p.Write(at.Y);
        p.Send();
    }

    internal static void SilentClear(Projectile shot)
    {
        // Neither Projectile.Kill nor KillProjectile is used: either could trigger
        // damaging OnKill blast/children on peers. All peers clear the same identity.
        shot.damage = 0;
        shot.friendly = shot.hostile = false;
        shot.active = false;
    }

    internal static void Receive(BinaryReader r, int from)
    {
        byte message = r.ReadByte();
        if (Main.netMode == NetmodeID.Server)
        {
            if (message != AimInput || (uint)from >= Main.maxPlayers || !Main.player[from].active) return;
            var state = Main.player[from].GetModPlayer<CrazelyseonReaverPlayer>();
            bool guard = r.ReadBoolean();
            int slot = r.ReadSByte();
            float angle = r.ReadSingle();
            state.SetAim(guard, slot, angle);
            BroadcastAim(state);
            return;
        }
        if (Main.netMode != NetmodeID.MultiplayerClient || (message != AimState && message != Block)) return;
        int player = r.ReadByte();
        if ((uint)player >= Main.maxPlayers) return;
        int bound = r.ReadSByte();
        float aim = r.ReadSingle();
        var target = Main.player[player].GetModPlayer<CrazelyseonReaverPlayer>();
        if (message == AimState) { target.SetAim(bound >= 0, bound, aim); return; }
        int shotOwner = r.ReadByte(), identity = r.ReadInt32(), type = r.ReadInt32();
        Vector2 at = new(r.ReadSingle(), r.ReadSingle());
        foreach (Projectile shot in Main.ActiveProjectiles)
            if (shot.owner == shotOwner && shot.identity == identity && shot.type == type)
            {
                SilentClear(shot);
                break;
            }
        if (Main.player[player].active && !Main.player[player].dead)
            target.Shatter(bound, aim, at);
    }
}

public sealed class CrazelyseonReaverLock : ModSystem
{
    public override void Load()
    {
        On_Player.HandleHotbar += Hotbar;
        On_Player.ScrollHotbar += Scroll;
        On_Player.SmartSelect_SelectItem += Smart;
        On_Player.DropSelectedItem += Drop;
        On_ItemSlot.LeftClick_ItemArray_int_int += Left;
        On_ItemSlot.RightClick_ItemArray_int_int += Right;
    }

    public override void Unload()
    {
        On_Player.HandleHotbar -= Hotbar;
        On_Player.ScrollHotbar -= Scroll;
        On_Player.SmartSelect_SelectItem -= Smart;
        On_Player.DropSelectedItem -= Drop;
        On_ItemSlot.LeftClick_ItemArray_int_int -= Left;
        On_ItemSlot.RightClick_ItemArray_int_int -= Right;
    }

    public override void PreUpdateProjectiles()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient) return;
        foreach (Player player in Main.ActivePlayers)
            player.GetModPlayer<CrazelyseonReaverPlayer>().ScanForIntercept();
    }
    private static bool Locked(Player p)
    {
        var state = p.GetModPlayer<CrazelyseonReaverPlayer>();
        if (!state.Locked) return false;
        state.Enforce();
        return true;
    }
    private static void Hotbar(On_Player.orig_HandleHotbar orig, Player p) { if (!Locked(p)) orig(p); }
    private static void Scroll(On_Player.orig_ScrollHotbar orig, Player p, int offset) { if (!Locked(p)) orig(p, offset); }
    private static void Smart(On_Player.orig_SmartSelect_SelectItem orig, Player p, int index) { if (!Locked(p)) orig(p, index); }
    private static void Drop(On_Player.orig_DropSelectedItem orig, Player p) { if (!Locked(p)) orig(p); }
    private static bool Bound(Item[] items, int slot)
    {
        var state = Main.LocalPlayer.GetModPlayer<CrazelyseonReaverPlayer>();
        return state.Locked && ReferenceEquals(items, Main.LocalPlayer.inventory) && slot == state.BoundSlot;
    }
    private static void Left(On_ItemSlot.orig_LeftClick_ItemArray_int_int orig, Item[] items, int context, int slot)
    { if (!Bound(items, slot)) orig(items, context, slot); }
    private static void Right(On_ItemSlot.orig_RightClick_ItemArray_int_int orig, Item[] items, int context, int slot)
    { if (!Bound(items, slot)) orig(items, context, slot); }
}

public sealed class CrazelyseonReaverBladeLayer : PlayerDrawLayer
{
    public override Position GetDefaultPosition() => new BeforeParent(PlayerDrawLayers.Backpacks);

    protected override void Draw(ref PlayerDrawSet drawInfo)
    {
        Player player = drawInfo.drawPlayer;
        if (drawInfo.shadow != 0f || player.dead || player.invis || player.HeldItem.ModItem is not CrazelyseonReaver)
            return;
        var state = player.GetModPlayer<CrazelyseonReaverPlayer>();
        bool guard = state.Guarding;
        if (state.Locked) return;
        int flying = 0;
        if (!guard && player.ownedProjectileCounts[ModContent.ProjectileType<CrazelyseonReturningBlade>()] > 0)
            foreach (Projectile p in Main.ActiveProjectiles)
                if (p.owner == player.whoAmI && p.ModProjectile is CrazelyseonReturningBlade blade && blade.Launched)
                    flying |= 1 << blade.Blade;

        var texture = ModContent.Request<Texture2D>(CrazelyseonLootWeapon.AssetRoot + nameof(CrazelyseonReaver)).Value;
        Vector2 center = drawInfo.Position + player.Size * .5f + new Vector2(0f, player.gfxOffY) - Main.screenPosition;
        Vector2 shieldOrigin = center + player.MountedCenter - player.Center;
        float time = (float)Main.GlobalTimeWrappedHourly;

        for (int i = 0; i < CrazelyseonReaverPlayer.BladeCount; i++)
        {
            if ((flying & (1 << i)) != 0) continue;
            var pose = state.At(i);
            Vector2 at = shieldOrigin + pose.Offset;
            float pulse = .54f + .16f * MathF.Sin(time * 4f + i);
            Color color = Color.Lerp(drawInfo.colorArmorBody, new Color(200, 165, 249), guard ? .86f : pulse);
            Vector2 pivot = texture.Size() * .5f;
            Vector2 side = (pose.Angle + MathHelper.PiOver4).ToRotationVector2();
            drawInfo.DrawDataCache.Add(new DrawData(texture, at - side * 3f, null, new Color(14, 5, 33) * .86f,
                pose.Angle, pivot, pose.Size * 1.15f, SpriteEffects.None));
            drawInfo.DrawDataCache.Add(new DrawData(texture, at + side * 2f, null, new Color(157, 65, 253, 0) * pulse,
                pose.Angle, pivot, pose.Size * 1.08f, SpriteEffects.None));
            drawInfo.DrawDataCache.Add(new DrawData(texture, at, null, color, pose.Angle, pivot, pose.Size, SpriteEffects.None));
        }
    }
}
