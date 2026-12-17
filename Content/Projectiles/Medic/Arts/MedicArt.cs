using System;
using System.IO;
using ArknightsMod.Content.Items.Weapons.Medic;
using ArknightsMod.Content.OperatorSupport;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Medic.Arts;

public sealed class MedicArt : ModProjectile
{
    public override string Texture => "Terraria/Images/Projectile_0";
    internal int ProfileId => Math.Clamp((int)Projectile.ai[0], 0, MedicCatalog.Profiles.Length - 1);
    internal MedicProfile Profile => MedicCatalog.Get(ProfileId);
    internal float Age;
    private bool deployed;
    private bool grounded;
    private Vector2 previous;
    private bool initialized;
    internal float HomingStartAge = -1;
    internal int PatientTarget = -1;
    internal Entity OperatorPatient; // Native follower casts exist only in single player.
    internal bool ValidOperatorPatient(Player healer) => OperatorPatient switch
    {
        Player p => OperatorMedicalSupport.CanRecover(p) && MedicHealingNet.Allied(healer, p),
        NPC npc => OperatorMedicalSupport.IsTownPatient(npc)
            && OperatorMedicalSupport.TryGetFieldOwner(healer, out Player owner)
            && OperatorMedicSettings.Get(owner, OperatorWeaponRuntime.ProfileIdFor(healer)).HealTown,
        _ => false
    };
    internal Rectangle PatientHitbox => Utils.CenteredRectangle(Projectile.Center, new Vector2(Profile.PatientContactSize));
    internal bool CanTreatPlayers => Age > Profile.ArmingDelay;
    internal float Armed => MathHelper.Clamp((Age - Profile.ArmingDelay + 8) / 8f, 0, 1);
    internal float HomingStrength => Profile.Branch == MedicBranch.Therapist && HomingStartAge >= 0
        ? .35f + .65f * Utils.GetLerpValue(HomingStartAge, HomingStartAge + 24f, Age, true) : 0f;
    public override void SendExtraAI(BinaryWriter writer) { writer.Write(Age); writer.Write(HomingStartAge); writer.Write(PatientTarget); writer.Write(Projectile.localAI[0]); }
    public override void ReceiveExtraAI(BinaryReader reader)
    {
        float age = reader.ReadSingle(), start = reader.ReadSingle();
        Age = float.IsFinite(age) ? Math.Clamp(age, 0, 3600) : 0;
        HomingStartAge = float.IsFinite(start) && start >= 0 ? Math.Min(start, Age) : -1;
        int target=reader.ReadInt32(); PatientTarget=Main.player.IndexInRange(target)?target:-1;
        Projectile.localAI[0]=reader.ReadSingle()>0?1:0;
    }
    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 24;
        ProjectileID.Sets.TrailingMode[Type] = 2;
        ProjectileID.Sets.DrawScreenCheckFluff[Type] = 192;
    }
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 24;
        Projectile.friendly = Projectile.hostile = false;
        Projectile.damage = 0;
        Projectile.DamageType = DamageClass.Magic;
        Projectile.penetrate = -1;
        Projectile.extraUpdates = 1;
        Projectile.timeLeft = 720;
        Projectile.ignoreWater = true;
        Projectile.tileCollide = true;
    }
    public override void OnSpawn(Terraria.DataStructures.IEntitySource source)
    {
        if (Profile.Branch == MedicBranch.Chain) Projectile.tileCollide = false;
    }
    public override bool? CanDamage() => false;
    public override bool? CanHitNPC(NPC target) => false;
    public override bool CanHitPvp(Player target) => false;
    public override void AI()
    {
        float step = 1f / Projectile.MaxUpdates;
        if (!initialized)
        {
            initialized = true;
            // First AI runs on every observing client; Shoot only runs for the owner.
            MedicArtsAudio.Play(Projectile.Center, ProfileId, MedicSoundCue.Cast);
            previous = Projectile.Center;
            Projectile.ai[1] = Math.Clamp(Projectile.ai[1], 1f, 3f);
            Projectile.ai[2] = Math.Clamp(Projectile.ai[2], 20, 1800);
        }
        Age += step;
        if (grounded)
        {
            Projectile.velocity = Vector2.Zero;
            if (CanTreatPlayers) DeployField();
            return;
        }
        MedicIdentity.Move(this, step);
        if (OperatorPatient is { } patient && Profile.Branch is MedicBranch.Physician or MedicBranch.Wandering &&
            ValidOperatorPatient(Main.player[Projectile.owner]))
        {
            // Retain the weapon's flight and arming delay, then ease the toss onto the intended
            // moving patient. Never phase through a wall or jump directly to contact.
            Vector2 delta = patient.Center - Projectile.Center;
            if (delta.LengthSquared() <= 200f * 200f &&
                Collision.CanHitLine(Projectile.Center, 1, 1, patient.Center, 1, 1))
            {
                float speed = Math.Clamp(delta.Length() * .07f, .8f, MedicIdentity.Get(ProfileId).Speed);
                Projectile.velocity = Vector2.Lerp(Projectile.velocity,
                    delta.SafeNormalize(Vector2.Zero) * speed, .18f * step);
            }
        }
        Projectile.rotation = Projectile.velocity.ToRotation();
        if (Projectile.numUpdates == 0)
        {
            MedicArtsVfx.Flight(this, previous);
            previous = Projectile.Center;
        }
        if (!CanTreatPlayers || Main.netMode == NetmodeID.MultiplayerClient) return;
        if (!Main.player.IndexInRange(Projectile.owner)) { Projectile.Kill(); return; }
        Player owner = Main.player[Projectile.owner];
        if (!owner.active || owner.dead) { Projectile.Kill(); return; }
        if (Profile.Branch == MedicBranch.MultiTarget)
        {
            foreach (NPC npc in Main.ActiveNPCs)
                if (npc.CanBeChasedBy() && Projectile.Hitbox.Intersects(npc.Hitbox)) { DeployField(); return; }
        }
        if (OperatorPatient != null)
        {
            // A deliberate follower cast cannot be stolen by players standing along its path.
            if (!ValidOperatorPatient(owner)) { Projectile.Kill(); return; }
            if (PatientHitbox.Intersects(OperatorPatient.Hitbox))
            {
                bool treated = OperatorPatient is Player selected
                    ? MedicTreatment.TryTreat(owner, selected, ProfileId, Projectile.ai[1], (int)Projectile.ai[2])
                    : MedicTreatment.TryTreatTown(owner, (NPC)OperatorPatient, ProfileId, Projectile.ai[1]);
                if (treated) Projectile.Kill();
            }
            return;
        }
        foreach (Player target in Main.ActivePlayers)
        {
            if (!MedicHealingNet.Allied(owner, target) || !PatientHitbox.Intersects(target.Hitbox)) continue;
            if (Profile.Branch == MedicBranch.MultiTarget) { DeployField(); return; }
            if (MedicTreatment.TryTreat(owner, target, ProfileId, Projectile.ai[1], (int)Projectile.ai[2]))
            {
                Projectile.Kill(); return;
            }
        }
    }
    private void DeployField()
    {
        if (deployed || Main.netMode == NetmodeID.MultiplayerClient) return;
        deployed = true;
        // A world-space landing effect inherits the original shot's arming delay.
        int fieldIndex = Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, Vector2.Zero,
            ModContent.ProjectileType<MedicHealingField>(), 0, 0, Projectile.owner,
            ProfileId, Projectile.ai[1], Projectile.ai[2]);
        if (Main.projectile.IndexInRange(fieldIndex))
        {
            // NewProjectile only initializes ai for the local owner in this tML environment.
            // Fields originate on the authority, so explicitly install and publish the snapshot.
            Projectile field = Main.projectile[fieldIndex];
            field.ai[0] = ProfileId;
            field.ai[1] = Projectile.ai[1];
            field.ai[2] = Projectile.ai[2];
            field.netUpdate = true;
            if (Main.netMode == NetmodeID.Server)
                NetMessage.SendData(MessageID.SyncProjectile, -1, -1, null, fieldIndex);
        }
        Projectile.Kill();
    }
    public override bool OnTileCollide(Vector2 oldVelocity)
    {
        // Every thrown healing art shares Myrrh's single ricochet.
        if (Profile.Branch != MedicBranch.MultiTarget && Projectile.localAI[0] == 0)
        {
            Projectile.localAI[0]=1;
            if(Projectile.velocity.X!=oldVelocity.X)Projectile.velocity.X=-oldVelocity.X*.7f;
            if(Projectile.velocity.Y!=oldVelocity.Y)Projectile.velocity.Y=-oldVelocity.Y*.6f;
            Projectile.netUpdate=true;return false;
        }
        if (Profile.Branch == MedicBranch.MultiTarget)
        {
            if (!CanTreatPlayers)
            {
                Projectile.velocity = Vector2.Zero;
                Projectile.tileCollide = false;
                grounded = true;
                return false;
            }
            DeployField();
            return false;
        }
        return true;
    }
    public override void OnKill(int timeLeft)
    {
        MedicArtsAudio.Play(Projectile.Center, ProfileId, MedicSoundCue.Release);
        MedicArtsVfx.Dissolve(Projectile.Center, Projectile.velocity, ProfileId, deployed);
    }
    public override bool PreDraw(ref Color lightColor)
    {
        if (ProfileId==20) {
            var axis=Projectile.velocity.SafeNormalize(Vector2.UnitY);
            Vector2 a=Projectile.Center;
            float length=Math.Min(144,Age*Projectile.velocity.Length());
            for(int i=0;i<18;i++){
                float t=i/18f;
                Color c=Color.Lerp(new Color(82,201,255),new Color(244,127,251),t);
                Vector2 b=a-axis*length/18;
                OperatorStroke.Line(a,b,c,14*(1-t),.72f);
                OperatorStroke.Line(a,b,Color.White,5*(1-t),.77f);
                a=b;
            }
            for(int i=0;i<7;i++)OperatorStroke.Ring(Projectile.Center,i+1,new Color(101,213,255),.82f);
        } else MedicArtsVfx.DrawArt(this);
        return false;
    }
}

public sealed class MedicHealingField : ModProjectile
{
    internal const int ChargeTicks = 60;
    private const int FadeTicks = 24;
    public override string Texture => "Terraria/Images/Projectile_0";
    internal int ProfileId => Math.Clamp((int)Projectile.ai[0], 10, 13);
    internal MedicProfile Profile => MedicCatalog.Get(ProfileId);
    internal int Age;
    private bool completed;
    private bool finalized;
    internal bool Automatic => Projectile.ai[2] < 0;
    internal bool Activated => finalized;
    internal float Progress => Math.Clamp(Age / (float)ChargeTicks, 0, 1);
    internal float Visibility => Math.Min(MathHelper.Clamp(Age / 14f, 0, 1),
        finalized ? MathHelper.Clamp(Projectile.timeLeft / (float)FadeTicks, 0, 1) : 1);
    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 256;
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 4;
        Projectile.tileCollide = false; Projectile.ignoreWater = true;
        Projectile.friendly = Projectile.hostile = false;
        Projectile.penetrate = -1; Projectile.timeLeft = 180;
        Projectile.netImportant = true;
    }
    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => false;
    public override bool? CanHitNPC(NPC target) => false;
    public override bool CanHitPvp(Player target) => false;
    public override void SendExtraAI(BinaryWriter writer) { writer.Write(Age); writer.Write(completed); }
    public override void ReceiveExtraAI(BinaryReader reader)
    {
        int age = Math.Clamp(reader.ReadInt32(), 0, ChargeTicks + FadeTicks);
        bool request = reader.ReadBoolean();
        Age = Math.Max(Age, age);
        // Completion is an explicit owner event, not an inferred remote button state.
        // Healing itself remains exclusively on the server/single-player authority.
        completed |= request && age >= ChargeTicks;
    }
    public override void AI()
    {
        if (!Main.player.IndexInRange(Projectile.owner)) { Projectile.Kill(); return; }
        Player owner = Main.player[Projectile.owner];
        if (!owner.active || owner.dead) { Projectile.Kill(); return; }
        if (!completed && !Automatic && Projectile.owner == Main.myPlayer) {
            if (!owner.channel || owner.noItems || owner.CCed || owner.silence
                || owner.HeldItem.ModItem is not MedicWeapon weapon || weapon.ProfileId != ProfileId) {
                Projectile.Kill(); return;
            }
            Vector2 cursor = Main.MouseWorld;
            if (float.IsFinite(cursor.X) && float.IsFinite(cursor.Y)) Projectile.Center = MedicLaunch.ClampPoint(cursor);
            owner.itemTime = owner.itemAnimation = 2;
            if (Age % 6 == 0) Projectile.netUpdate = true;
        }
        if (Age++ == 0) MedicArtsAudio.Play(Projectile.Center, ProfileId, MedicSoundCue.FieldOpen);
        if (!completed && Age >= ChargeTicks && (Automatic || Projectile.owner == Main.myPlayer)) {
            completed = true; Projectile.netUpdate = true;
        }
        if (completed && Age >= ChargeTicks && !finalized) {
            finalized = true; Projectile.timeLeft = FadeTicks;
            MedicArtsAudio.Play(Projectile.Center, ProfileId, MedicSoundCue.FieldPulse);
            if (Main.netMode != NetmodeID.MultiplayerClient) {
                foreach (Player patient in Main.ActivePlayers)
                    if (patient.DistanceSQ(Projectile.Center) <= Profile.FieldRadius * Profile.FieldRadius)
                        MedicTreatment.TryTreat(owner, patient, ProfileId, Math.Clamp(Projectile.ai[1], 1, 3),
                            Math.Clamp((int)Math.Abs(Projectile.ai[2]), 20, 1800));
                if (OperatorMedicalSupport.TryGetFieldOwner(owner, out Player summoner) &&
                    OperatorMedicSettings.Get(summoner, OperatorWeaponRuntime.ProfileIdFor(owner)).HealTown)
                    foreach (NPC npc in Main.ActiveNPCs)
                        if (OperatorMedicalSupport.IsTownPatient(npc) &&
                            Vector2.DistanceSquared(npc.Center, Projectile.Center) <= Profile.FieldRadius * Profile.FieldRadius)
                            MedicTreatment.TryTreatTown(owner, npc, ProfileId, Math.Clamp(Projectile.ai[1], 1, 3));
                Projectile.netUpdate = true;
            }
        }
        MedicArtsVfx.FieldAmbient(this);
    }
    public override void OnKill(int timeLeft)
    { if (finalized) MedicArtsAudio.Play(Projectile.Center, ProfileId, MedicSoundCue.FieldClose); }
    public override bool PreDraw(ref Color lightColor)
    {
        MedicArtsVfx.DrawField(this); return false;
    }
}
