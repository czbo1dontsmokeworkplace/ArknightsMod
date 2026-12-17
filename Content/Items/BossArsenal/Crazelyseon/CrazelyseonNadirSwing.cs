using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArknightsMod.Content.Items.BossArsenal.Crazelyseon;

public sealed class CrazelyseonNadirCombo : ModPlayer
{
    private int phase, idle;
    internal int Consume()
    {
        int s = phase;
        phase = CrazelyseonNadirRules.Next(phase);
        idle = 0;
        return s;
    }
    internal void Keep() => idle = 0;
    public override void PostUpdate()
    {
        if (Player.dead || Player.HeldItem.type != ModContent.ItemType<CrazelyseonCeaselessGnawing>())
        {
            phase = idle = 0;
            return;
        }
        if (CrazelyseonNadirRules.ComboExpires(++idle)) phase = 0;
    }
}

public sealed class CrazelyseonNadirErosion : GlobalNPC
{
    public override bool InstancePerEntity => true;
    private int marks, delay, decay, chill;
    internal static int Read(NPC n) => n.GetGlobalNPC<CrazelyseonNadirErosion>().marks;
    internal static void Apply(NPC npc, int added, int duration)
    {
        if (!npc.active || npc.friendly) return;
        var state = npc.GetGlobalNPC<CrazelyseonNadirErosion>();
        state.marks = CrazelyseonNadirRules.AddMarks(state.marks, added);
        state.delay = CrazelyseonNadirRules.MarkDelay;
        state.decay = 0;
        state.chill = Math.Max(state.chill, duration);
        if (ModContent.TryFind<ModBuff>("CalamityMod/Voidfrost", out var buff)) npc.AddBuff(buff.Type, duration);
        if (Main.netMode == NetmodeID.Server) npc.netUpdate = true;
    }
    public override void PostAI(NPC npc)
    {
        if (chill > 0) chill--;
        if (marks == 0) return;
        if (delay > 0) delay--;
        else if (++decay >= CrazelyseonNadirRules.MarkDecay)
        {
            decay = 0;
            marks--;
        }
        if (Main.dedServ) return;
        float t = marks / 10f;
        Lighting.AddLight(npc.Center, .1f * t, .55f * t, .22f * t);
        if (Main.rand.NextFloat() < .25f + .45f * t)
            CrazelyseonNadirEffects.DustGreen(npc.Center + Main.rand.NextVector2Circular(npc.width * .5f, npc.height * .5f),
                Main.rand.NextVector2Circular(1f, 1f) - Vector2.UnitY * .5f, .7f + .8f * t);
    }
    public override void DrawEffects(NPC npc, ref Color drawColor)
        => drawColor = Color.Lerp(drawColor, new Color(70, 150, 90), .028f * marks);
    public override void UpdateLifeRegen(NPC npc, ref int damage)
    {
        if (chill <= 0 || ModLoader.HasMod("CalamityMod")) return;
        if (npc.lifeRegen > 0) npc.lifeRegen = 0;
        npc.lifeRegen -= 22;
        damage = Math.Max(damage, 4);
    }
    public override void SendExtraAI(NPC npc, BitWriter bitWriter, BinaryWriter binaryWriter)
    {
        bool state = marks > 0 || chill > 0;
        bitWriter.WriteBit(state);
        if (!state) return;
        binaryWriter.Write((byte)marks);
        binaryWriter.Write((byte)delay);
        binaryWriter.Write((byte)decay);
        binaryWriter.Write((byte)chill);
    }
    public override void ReceiveExtraAI(NPC npc, BitReader bitReader, BinaryReader binaryReader)
    {
        if (!bitReader.ReadBit()) { marks = delay = decay = chill = 0; return; }
        marks = binaryReader.ReadByte();
        delay = binaryReader.ReadByte();
        decay = binaryReader.ReadByte();
        chill = binaryReader.ReadByte();
    }
}

public sealed class CrazelyseonNadirSwing : ModProjectile
{
    private bool hitFx;
    private int bolts, ticks;
    private Vector2 radial, initialAim;
    private bool swing;
    private float swingProgress, coil = 1f;
    public override string Texture => CrazelyseonLootWeapon.AssetRoot + nameof(CrazelyseonCeaselessGnawing);
    private int Stage => Math.Clamp((int)Projectile.ai[0], 0, 2);
    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 12;
        ProjectileID.Sets.TrailingMode[Type] = 2;
        ProjectileID.Sets.DrawScreenCheckFluff[Type] = 220;
    }
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 120;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Melee;
        Projectile.penetrate = -1;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.extraUpdates = 3;
        Projectile.timeLeft = 1200;
        Projectile.noEnchantmentVisuals = true;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
    }
    public override void OnSpawn(IEntitySource source)
    {
        initialAim = Projectile.velocity.SafeNormalize(Vector2.UnitX * Main.player[Projectile.owner].direction);
        if (Stage == 2) Projectile.CritChance = 100;
    }
    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => swing ? null : false;
    public override bool? Colliding(Rectangle hit, Rectangle target)
    {
        float c = 0f;
        return Collision.CheckAABBvLineCollision(target.TopLeft(), target.Size(), Projectile.Center,
            Projectile.Center + radial * (100f * Projectile.scale), 1f, ref c);
    }
    public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
        => modifiers.SourceDamage *= CrazelyseonNadirRules.StageScale(Stage);
    public override void AI()
    {
        Player p = Main.player[Projectile.owner];
        if (!p.active || p.dead || p.HeldItem.type != ModContent.ItemType<CrazelyseonCeaselessGnawing>()) { Projectile.Kill(); return; }
        float age = ticks++ / 4f;
        int startup = CrazelyseonNadirRules.Startup(Stage), recover = CrazelyseonNadirRules.Recovery(Stage);
        int total = Math.Max(startup + recover + 6, (int)(CrazelyseonNadirRules.AttackTime / Math.Max(.2f, Projectile.ai[1])));
        int duration = total - startup - recover;
        if (age > total) { Projectile.Kill(); return; }
        p.heldProj = Projectile.whoAmI;
        p.itemTime = p.itemAnimation = Math.Max(2, (int)MathF.Ceiling(total + 1f - age));
        p.GetModPlayer<CrazelyseonNadirCombo>().Keep();
        swing = age >= startup && age < startup + duration;
        swingProgress = MathHelper.Clamp((age - startup) / duration, 0f, 1f);
        float ease = 1f - MathF.Pow(1f - swingProgress, 2.6f);
        float wind = MathHelper.Clamp(age / startup, 0f, 1f);
        float cool = MathHelper.Clamp((age - startup - duration) / recover, 0f, 1f);
        coil = age < startup ? MathHelper.Lerp(1f, .82f, MathF.Pow(wind, 1.4f)) :
            age >= startup + duration ? MathHelper.Lerp(1f, .94f, MathF.Pow(cool, 1.6f)) :
            MathHelper.Lerp(.82f, 1f, 1f - MathF.Pow(1f - Math.Min(1f, swingProgress / .22f), 3f));
        if (!swing && Projectile.owner == Main.myPlayer && !Main.dedServ)
        {
            Vector2 newer = (Main.MouseWorld - p.MountedCenter).SafeNormalize(initialAim);
            float turn = Stage == 2 ? (age < startup ? .50f : .15f) : (age < startup ? .35f : .22f);
            initialAim = Vector2.Lerp(initialAim, newer, turn).SafeNormalize(initialAim);
            Projectile.velocity = initialAim;
            if (Projectile.numUpdates == -1 && ((int)age % 2 == 0)) Projectile.netUpdate = true;
        }
        else if (Projectile.owner != Main.myPlayer) initialAim = Projectile.velocity.SafeNormalize(initialAim);
        int direction = initialAim.X >= 0 ? 1 : -1;
        p.ChangeDir(direction);
        radial = initialAim.RotatedBy(MathHelper.ToRadians(CrazelyseonNadirRules.Angle(Stage, ease)) * direction * p.gravDir);
        float reach = Stage == 2 ? (swing ? MathHelper.Lerp(-18f, 112f, ease) : age < startup ? 30f : 112f) : 48f;
        Projectile.scale = p.GetAdjustedItemScale(p.HeldItem);
        Projectile.Center = p.MountedCenter + radial * reach * (1f + (Projectile.scale - 1f) * .75f);
        Projectile.rotation = radial.ToRotation() + MathHelper.PiOver4;
        p.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full,
            (radial * new Vector2(-1f, -p.gravDir)).ToRotation() + MathHelper.PiOver2);
        if (ticks == 1 && !Main.dedServ)
            SoundEngine.PlaySound(Stage == 2 ? SoundID.DD2_BetsysWrathImpact : SoundID.Item71, p.MountedCenter);
        if (!swing) return;
        if (!Main.dedServ) CrazelyseonNadirEffects.SwingMotes(Projectile.Center, radial, swingProgress);
        if (Projectile.owner != Main.myPlayer) return;
        float stageDamage = Projectile.damage * CrazelyseonNadirRules.StageScale(Stage);
        int number = CrazelyseonNadirRules.Bolts(Stage);
        while (bolts < number && swingProgress >= .22f + .46f * bolts / (number - 1))
        {
            Vector2 v = initialAim.RotatedByRandom(.16f) * Main.rand.NextFloat(10f, 12f);
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, v,
                ModContent.ProjectileType<CrazelyseonNadirBolt>(), Math.Max(1, (int)(stageDamage * .34f)), Projectile.knockBack * .4f, Projectile.owner);
            if (!Main.dedServ) SoundEngine.PlaySound(SoundID.Item104 with { Volume = .22f, Pitch = .4f + bolts * .05f }, Projectile.Center);
            bolts++;
        }
    }
    public override void OnKill(int timeLeft)
    {
        Player p = Main.player[Projectile.owner];
        if (p.heldProj != Projectile.whoAmI) return;
        p.heldProj = -1;
        p.itemTime = p.itemAnimation = 0;
    }
    public override void OnHitNPC(NPC npc, NPC.HitInfo hit, int damageDone)
    {
        CrazelyseonNadirErosion.Apply(npc, CrazelyseonNadirRules.Marks(Stage), 120 + Stage * 60);
        if (hitFx || Projectile.owner != Main.myPlayer) return;
        hitFx = true;
        float effective = Projectile.damage * CrazelyseonNadirRules.StageScale(Stage);
        if (CrazelyseonNadirRules.CreatesSingularity(Stage))
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), npc.Center, Vector2.Zero, ModContent.ProjectileType<CrazelyseonNadirWell>(),
                Math.Max(1, (int)(effective * .16f)), Projectile.knockBack, Projectile.owner, effective);
        else
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), npc.Center, Vector2.Zero, ModContent.ProjectileType<CrazelyseonNadirImpact>(),
                Math.Max(1, (int)(effective * CrazelyseonNadirRules.ImpactScale(Stage))), Projectile.knockBack, Projectile.owner, Stage);
    }
    public override bool PreDraw(ref Color light)
    {
        CrazelyseonNadirEffects.DrawSwing(Projectile, Main.player[Projectile.owner].MountedCenter, radial, Stage, swingProgress, swing, coil, light);
        return false;
    }
}
