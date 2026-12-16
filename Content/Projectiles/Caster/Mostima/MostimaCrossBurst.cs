using System.IO;
using ArknightsMod.Content.Buffs;
using ArknightsMod.Content.Items.Weapons.Caster.Mostima;
using ArknightsMod.Common.VisualEffects;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using ArknightsMod.Players;

namespace ArknightsMod.Content.Projectiles.Caster.Mostima;

public sealed class MostimaCrossBurst : ModProjectile
{
    private Vector2 followTarget;
    private bool beatThisTick;
    private const int BlastTicks = 24;
    private float BlastAge => MostimaClockwork.BeatAge(Projectile.ai[0]);
    private bool ShowingBlast => BlastAge is >= 0 and < BlastTicks;
    private const float EffectRadius = 200f;
    internal int Mode => (int)Projectile.ai[2];
    internal static bool CrossesBeat(float previous, float next)
        => next >= MostimaClockwork.MoveTicks
           && System.MathF.Floor((next - MostimaClockwork.MoveTicks) / MostimaClockwork.BeatTicks)
                > System.MathF.Floor((previous - MostimaClockwork.MoveTicks) / MostimaClockwork.BeatTicks);
    // Previous fully charged tracking was Lerp(..., .025f): exactly 1.2 times that response.
    internal static Vector2 Follow(Vector2 center, Vector2 target) => Vector2.Lerp(center, target, .03f);
    public override bool ShouldUpdatePosition() => false;
    public override void OnSpawn(Terraria.DataStructures.IEntitySource source) => followTarget = Projectile.Center;
    public override void SendExtraAI(BinaryWriter writer) { writer.Write(followTarget.X); writer.Write(followTarget.Y); }
    public override void ReceiveExtraAI(BinaryReader reader)
    {
        Vector2 point = new(reader.ReadSingle(), reader.ReadSingle());
        if (float.IsFinite(point.X) && float.IsFinite(point.Y)) followTarget = point;
    }
    internal int Age => (int)Projectile.ai[0];
    internal float Visibility => MathHelper.Clamp(Age / 12f, 0f, 1f) * (1f - Projectile.ai[1] / MostimaClockwork.FadeTicks);
    private static readonly SoundStyle AppearSound = new("ArknightsMod/Sounds/MostimaClockAppear") { Volume = .7f, MaxInstances = 2 };
    private static readonly SoundStyle StrikeSound = new("ArknightsMod/Sounds/MostimaClockStrike") { Volume = .6f, MaxInstances = 2, SoundLimitBehavior = SoundLimitBehavior.ReplaceOldest };
    public override string Texture => MostimaVisuals.Assets + "ChronoCore";
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 400;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Magic;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 2;
        Projectile.netImportant = true;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = 9;
    }
    // Damage is enabled for ONE frame per explosion, never throughout the afterglow.
    public override bool? CanDamage() => Mode != 3 && Projectile.ai[1] == 0 && beatThisTick ? null : false;
    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        => Mode == 1 ? projHitbox.Intersects(targetHitbox)
            : Vector2.DistanceSquared(targetHitbox.ClosestPointInRect(Projectile.Center), Projectile.Center)
            <= EffectRadius * EffectRadius;
    public override void AI()
    {
        Player owner = Main.player[Projectile.owner];
        if (!owner.active || owner.dead) { Projectile.Kill(); return; }
        Projectile.timeLeft = 2;
        // Per-player uniqueness also protects against duplicated spawn requests.
        foreach (Projectile clock in Main.ActiveProjectiles)
            if (clock.type == Type && clock.owner == Projectile.owner && clock.identity < Projectile.identity)
            { Projectile.Kill(); return; }
        if (Projectile.owner == Main.myPlayer)
        {
            WeaponPlayer skills = owner.GetModPlayer<WeaponPlayer>();
            int mode = skills.SkillActive && skills.CurrentSkill?.Key.Item == nameof(MostimaStaff)
                ? skills.Skill + 1 : 0;
            if (mode == 2) { Projectile.Kill(); return; }
            if (Mode != mode) { Projectile.ai[2] = mode; Projectile.netUpdate = true; }
        }
        if (Projectile.owner == Main.myPlayer && Projectile.ai[1] == 0f
            && (!owner.channel || owner.noItems || owner.CCed || owner.HeldItem.ModItem is not MostimaStaff))
        { Projectile.ai[1] = 1f; Projectile.netUpdate = true; }
        else if (Projectile.ai[1] > 0f)
        {
            Projectile.ai[1]++;
            if (Projectile.ai[1] > MostimaClockwork.FadeTicks) { Projectile.Kill(); return; }
        }
        if (Projectile.owner == Main.myPlayer && Projectile.ai[1] == 0f)
            owner.manaRegenDelay = owner.maxRegenDelay;
        float previousTime = Projectile.ai[0];
        Projectile.ai[0]++;
        beatThisTick = Projectile.ai[1] == 0f && CrossesBeat(previousTime, Projectile.ai[0]);
        if (beatThisTick && Projectile.owner == Main.myPlayer
            && !MostimaStaff.PayCastMana(owner))
        {
            owner.channel = false;
            Projectile.ai[1] = 1f;
            Projectile.netUpdate = true;
            beatThisTick = false;
        }
        if (beatThisTick && Projectile.owner == Main.myPlayer)
            owner.GetModPlayer<MostimaStaffPlayer>().RecordPulse();
        int diameter = Mode == 1 ? MostimaLockArt.Side : (int)System.MathF.Round(EffectRadius * 2f);
        if (Projectile.width != diameter || Projectile.height != diameter)
        {
            Vector2 center = Projectile.Center;
            Projectile.width = Projectile.height = diameter;
            Projectile.Center = center;
        }
        if (Projectile.ai[1] == 0f)
        {
            if (Projectile.owner == Main.myPlayer)
            {
                followTarget = MostimaStaff.Target(owner);
                if (Age % 5 == 0) Projectile.netUpdate = true;
            }
            Projectile.Center = Mode == 3 ? followTarget : Follow(Projectile.Center, followTarget);
        }
        if (beatThisTick
            && owner.HeldItem.ModItem is MostimaStaff)
            Projectile.damage = System.Math.Max(1, owner.GetWeaponDamage(owner.HeldItem));
        if (Mode == 3)
        {
            if (beatThisTick && Projectile.owner == Main.myPlayer)
            {
                int wave = Projectile.NewProjectile(Projectile.GetSource_FromThis(), owner.MountedCenter,
                    MostimaStaff.Aim(owner), ModContent.ProjectileType<MostimaChronoWave>(),
                    Projectile.damage, 1.5f, owner.whoAmI);
                if (Main.projectile.IndexInRange(wave)) Main.projectile[wave].CritChance = Projectile.CritChance;
            }
            if (beatThisTick && !Main.dedServ) SoundEngine.PlaySound(StrikeSound, owner.MountedCenter);
            return;
        }
        if (Main.dedServ) return;
        if (Projectile.localAI[0] == 0f)
        { Projectile.localAI[0] = 1f; SoundEngine.PlaySound(AppearSound, Projectile.Center); }
        if (!SpreadVfxBudget.Visible(Projectile.Center, EffectRadius + 40f)) return;
        if (beatThisTick)
        {
            SoundEngine.PlaySound(StrikeSound, Projectile.Center);
            // Damage/sound mark the hand arrival; the visual stream never restarts here.
        }
        if (Mode == 1 || ShowingBlast)
            Lighting.AddLight(Projectile.Center, .1f, .3f, .5f);
    }
    public override bool PreDraw(ref Color lightColor)
    {
        if (Mode == 1)
        {
            MostimaLockArt.Draw(Projectile.Center, Age, Visibility);
            return false;
        }
        if (Mode == 3 || !ShowingBlast) return false;
        float t = BlastAge / BlastTicks;
        float radius = EffectRadius;
        {
            float fade = Visibility * (1 - t);
            float ring = radius * (1 - .92f * System.MathF.Pow(1 - t, 4));
            StrikeLight.Lens(Projectile.Center, ring, new Color(8,75,206), fade * .78f, t * .5f);
            StrikeLight.Ring(Projectile.Center, ring, 0, 1, ArtsPulse.Ice, fade);
            StrikeLight.Star(Projectile.Center, 125, -.16f, ArtsPulse.Azure, fade);
        }
        return false;
    }
}
