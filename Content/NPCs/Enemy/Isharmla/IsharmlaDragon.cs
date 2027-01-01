using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

[AutoloadBossHead]
public sealed partial class IsharmlaDragon : ModNPC
{
    // Body and head share the same low, damped impact.
    internal static readonly Terraria.Audio.SoundStyle ScaleHit = SoundID.NPCHit13 with
        { Volume = .67f, Pitch = -.31f, PitchVariance = .1f, MaxInstances = 3 };
    public int OwnerIndex = -1, Encounter, Pattern, LocalTimer, Dying, Serial;
    public Vector2 Aim, Direction = Vector2.UnitX, Start;
    public readonly IsharmlaSpine Spine = new();
    public Vector2 PortalEntrance, PortalExit, PortalIncoming, PortalOutgoing;
    public bool PortalOpen, PortalCrossed;
    public int PortalExitTimer, AttackSide = 1;
    public float PortalCrossTravel;
    public float Visibility => Spine.Initialized ? Spine.Visibility(0) : 1f;
    private int waterCooldown, previousPattern = -1;
    private bool wasAbove;
    private TideStage previousStage;
    public float Jaw, Charge;
    internal float HeadJawPose { get; private set; } = -.035f;
    internal float HeadBreathPose { get; private set; }
    public Vector2 SweepDirection;
    public bool ContactActive;
    private int motionSequence;
    private readonly int[] patternBag = new int[(int)TideMotion.Crown + 1];
    private readonly IsharmlaSegment[] drawSegments = new IsharmlaSegment[IsharmlaRules.DragonSegments];
    private readonly int[] activeSections = new int[IsharmlaRules.DragonSegments];
    private readonly bool[] visualMirrors = new bool[IsharmlaRules.DragonSegments];
    private readonly IsharmlaSegment.ScalePose[] visualSections = new IsharmlaSegment.ScalePose[IsharmlaRules.DragonSegments];
    private int sectionCheck;
    private int bagPosition = 14, bagSize;
    public float FacingAngle => Direction.ToRotation();
    internal bool MirrorHead { get; private set; }
    internal Vector2 HeadSocket(Vector2 unmirrored) =>
        IsharmlaRules.DragonReflection(unmirrored, MirrorHead).RotatedBy(FacingAngle);
    public Vector2 Muzzle => NPC.Center + HeadSocket(IsharmlaRules.DragonMuzzleOffset);
    public Isharmla Boss => OwnerIndex >= 0 && OwnerIndex < Main.maxNPCs && Main.npc[OwnerIndex].active &&
        Main.npc[OwnerIndex].ModNPC is Isharmla b && b.Encounter == Encounter ? b : null;
    internal bool Authority => Main.netMode != NetmodeID.MultiplayerClient;
    public override string Texture => Isharmla.Root + "Head";
    public override string BossHeadTexture => Isharmla.Root + "IsharmlaDragonPortrait";
    public override void SetStaticDefaults()
    {
        NPCID.Sets.MPAllowedEnemies[Type] = true; NPCID.Sets.MustAlwaysDraw[Type] = true;
    }
    public override void SetDefaults()
    {
        NPC.width = IsharmlaRules.DragonHitbox(180); NPC.height = IsharmlaRules.DragonHitbox(160); NPC.lifeMax = IsharmlaDurability.DragonBaseLife; NPC.defense = 32; NPC.damage = 150;
        NPC.boss = NPC.noGravity = NPC.noTileCollide = NPC.netAlways = true;
        NPC.aiStyle = -1; NPC.knockBackResist = 0; NPC.npcSlots = 10; NPC.value = 0;
        NPC.HitSound = IsharmlaDragon.ScaleHit; NPC.DeathSound = SoundID.NPCDeath14;
        NPC.BossBar = ModContent.GetInstance<IsharmlaBossBar>();
    }
    public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment) =>
        NPC.lifeMax = IsharmlaDurability.ScaleLife(NPC.lifeMax, balance, bossAdjustment);
    internal void Bind(Isharmla boss)
    {
        OwnerIndex = boss.NPC.whoAmI; Encounter = boss.Encounter; Start = NPC.Center;
        Direction = -Vector2.UnitY; MirrorHead = false;
        NPC.rotation = IsharmlaRules.DragonArtTurn(FacingAngle, IsharmlaRules.HeadArtAngle, MirrorHead);
        Spine.Reset(NPC.Center, Direction);
        RepairSections();
        wasAbove = NPC.Center.Y < boss.Anchor.Y;
    }
    internal void RepairSections()
    {
        if (!Authority || Dying != 0 || Boss is not { Stage: not TideStage.Finale }) return;
        Array.Fill(activeSections, -1);
        foreach (NPC npc in Main.ActiveNPCs)
            if (npc.ModNPC is IsharmlaSegment part && part.HeadIndex == NPC.whoAmI && part.Encounter == Encounter &&
                (uint)part.Order < activeSections.Length)
                activeSections[part.Order] = npc.whoAmI;
        int previous = NPC.whoAmI;
        for (int order = 0; order < activeSections.Length; order++)
        {
            int id = activeSections[order];
            if (id < 0)
            {
                // Start from the complete NPC pool, not from the head's slot.
                // A crowded arena may deny a slot this tick; retry without deleting any followers.
                id = Terraria.NPC.NewNPC(NPC.GetSource_FromAI(), (int)NPC.Center.X, (int)NPC.Center.Y,
                    ModContent.NPCType<IsharmlaSegment>());
                if (id >= Main.maxNPCs || Main.npc[id].ModNPC is not IsharmlaSegment part) break;
                part.HeadIndex = NPC.whoAmI; part.OwnerIndex = OwnerIndex; part.Encounter = Encounter;
                part.PreviousIndex = previous; part.Order = order;
                Main.npc[id].realLife = NPC.whoAmI;
                Main.npc[id].lifeMax = NPC.lifeMax;
                Main.npc[id].life = Math.Max(1, NPC.life);
                Main.npc[id].dontTakeDamage = NPC.dontTakeDamage;
                part.Follow(this);
                Main.npc[id].netUpdate = true;
            }
            previous = id;
        }
    }

    public override bool CheckActive() => false;
    public override bool CanHitNPC(NPC target) => false;
    internal bool Contact => Boss is { Transition: 0, CovenantNetActive: false } && Dying == 0 &&
        solidity == ArmTicks && Visibility >= .7f && ContactActive;
    public override bool CanHitPlayer(Player target, ref int cooldownSlot)
    { cooldownSlot = ImmunityCooldownID.Bosses; return Contact; }
    // All scales share a life pool. A swing or a brief volley can cross
    // several of them. Keep full damage on its first scale and give extra
    // credit for piercing. A new player or a different attack starts fresh.
    private readonly Dictionary<(int Owner, int Source), (ulong Start, int First)> passes = new();

    public override void ModifyHitByProjectile(Projectile projectile, ref NPC.HitModifiers modifiers)
        => ModifySpineHit(projectile, NPC.whoAmI, ref modifiers);

    public override void ModifyHitByItem(Player player, Item item, ref NPC.HitModifiers modifiers)
        => ModifyPass(player.whoAmI, -item.type, NPC.whoAmI, player.itemAnimationMax, ref modifiers);

    internal void ModifySpineHit(Projectile projectile, int part, ref NPC.HitModifiers modifiers)
    {
        // Zenith already pays its own resistance on every scale.
        if (projectile.type == ProjectileID.FinalFractal)
        {
            modifiers.FinalDamage *= .24f;
            return;
        }
        if (projectile.maxPenetrate == 1 && projectile.penetrate == 1) return;

        // All parts of one Stardust Dragon move and attack as one minion.
        int source = projectile.type is >= ProjectileID.StardustDragon1 and <= ProjectileID.StardustDragon4
            ? ProjectileID.StardustDragon1 : projectile.type;
        int duration = projectile.CountsAsClass(DamageClass.Summon) ? 16 :
            projectile.CountsAsClass(DamageClass.Melee) ? 16 : 12;
        // A sword and the wave from that same swing share a pass.
        if ((uint)projectile.owner < Main.maxPlayers && projectile.CountsAsClass(DamageClass.Melee))
        {
            Player player = Main.player[projectile.owner];
            Item item = player.HeldItem;
            if (!item.noMelee && item.shoot == source && player.itemAnimation > 0)
            {
                source = -item.type;
                duration = player.itemAnimationMax;
            }
        }
        ModifyPass(projectile.owner, source, part, duration, ref modifiers);
    }

    internal void ModifyPass(int owner, int source, int part, int duration, ref NPC.HitModifiers modifiers)
    {
        ulong now = Main.GameUpdateCount;
        var key = (owner, source);
        if (!passes.TryGetValue(key, out var pass) || now - pass.Start >= (ulong)duration)
            passes[key] = (now, part);
        else if (pass.First != part)
            modifiers.FinalDamage *= .065f;
    }

    public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
    {
        if (Boss is { } boss)
        {
            modifiers.FinalDamage *= IsharmlaDurability.DamageTaken(NPC.velocity.Length(), -1);
            modifiers.SetMaxDamage(IsharmlaRules.HitLimit(NPC.life, IsharmlaRules.DragonFloor(NPC.lifeMax, boss.Stage)));
        }
    }
    public override bool CheckDead()
    {
        if (Boss is not { } boss) return true;
        if (boss.Stage == TideStage.Finale && NPC.life <= 0 &&
            (boss.Transition > 0 || boss.Timer < IsharmlaFinale.DragonExitAt))
        {
            if (Authority) IsharmlaWorld.Deactivate(NPC);
            return false;
        }
        int floor = IsharmlaRules.DragonFloor(NPC.lifeMax, boss.Stage);
        if (floor > 0) { NPC.life = floor; NPC.netUpdate = true; return false; }
        if (Dying >= 810) return true;
        NPC.life = 1;
        if (Authority && Dying == 0 && boss.Stage == TideStage.LastTide)
        {
            NPC.dontTakeDamage = true;
            NPC.netUpdate = true;
            boss.BeginLastNet();
        }
        return false;
    }

    public override void SendExtraAI(BinaryWriter w)
    {
        w.Write(OwnerIndex); w.Write(Encounter); w.Write(Pattern); w.Write(LocalTimer); w.Write(Dying); w.Write(Serial);
        w.WriteVector2(Aim); w.WriteVector2(Direction); w.WriteVector2(Start);
        w.Write(AttackSide); w.Write(PortalOpen); w.Write(PortalCrossed); w.Write(PortalExitTimer); w.Write(PortalCrossTravel);
        w.WriteVector2(PortalEntrance); w.WriteVector2(PortalExit); w.WriteVector2(PortalIncoming); w.WriteVector2(PortalOutgoing);
        w.WriteVector2(SweepDirection); w.Write(motionSequence); w.Write(ContactActive);
        w.Write((byte)previousStage); w.Write((byte)solidity); w.Write((byte)fadeTicks);
        w.Write((short)finaleCueStart);
        w.Write(fanAnchorAngle); w.Write(fanAngularVelocity); w.Write(fanBankVelocity); w.Write(fanRearTurnSign); w.Write(MirrorHead); w.Write(breathBodyAngle); w.Write(breathMirror);
        Spine.Write(w);
    }
    public override void ReceiveExtraAI(BinaryReader r)
    {
        OwnerIndex = r.ReadInt32(); Encounter = r.ReadInt32(); Pattern = r.ReadInt32(); LocalTimer = r.ReadInt32(); Dying = r.ReadInt32(); Serial = r.ReadInt32();
        Aim = r.ReadVector2(); Direction = r.ReadVector2(); Start = r.ReadVector2();
        AttackSide = r.ReadInt32(); PortalOpen = r.ReadBoolean(); PortalCrossed = r.ReadBoolean(); PortalExitTimer = r.ReadInt32(); PortalCrossTravel = r.ReadSingle();
        PortalEntrance = r.ReadVector2(); PortalExit = r.ReadVector2(); PortalIncoming = r.ReadVector2(); PortalOutgoing = r.ReadVector2();
        SweepDirection = r.ReadVector2(); motionSequence = r.ReadInt32(); ContactActive = r.ReadBoolean();
        previousStage = (TideStage)r.ReadByte(); solidity = r.ReadByte(); fadeTicks = r.ReadByte();
        finaleCueStart = r.ReadInt16();
        fanAnchorAngle = r.ReadSingle(); fanAngularVelocity = r.ReadSingle(); fanBankVelocity = r.ReadSingle(); fanRearTurnSign = r.ReadInt32(); MirrorHead = r.ReadBoolean(); breathBodyAngle = r.ReadSingle(); breathMirror = r.ReadBoolean();
        Spine.Read(r);
    }
    public void UpdateSpine() => Spine.Record(NPC.Center, NPC.velocity.SafeNormalize(Direction));
    private IsharmlaNativeWake nativeWake;
    public override void AI()
    {
        fadeTicks = 0;
        barrage = false;
        preparingPass = ContactActive = false;
        EncounterAI();
        if (NPC.active) UpdateContact();
        if (!Main.dedServ && NPC.active) UpdateHeadPose();
        if (NPC.active && Authority && Dying == 0 && ++sectionCheck >= 24)
        {
            sectionCheck = 0;
            RepairSections();
        }
        if (!Main.dedServ && NPC.active && Boss is { CovenantNetActive: false } && Dying == 0)
            nativeWake.Follow(NPC.Center, NPC.velocity, NPC.whoAmI, 78, true, Visibility);
    }
    public override bool PreDraw(SpriteBatch batch, Vector2 screenPos, Color drawColor)
    {
        if (Boss is not { CovenantNetActive: false } boss) return false;
        if (PortalOpen)
        {
            IsharmlaVisuals.PortalField(PortalEntrance, PortalIncoming, 250, Math.Min(1, LocalTimer / 45f), PortalCrossed);
            IsharmlaVisuals.PortalField(PortalExit, PortalOutgoing, 250, Math.Min(1, LocalTimer / 60f), PortalCrossed);
        }
        IsharmlaVisuals.SetDragonSampling(batch, SamplerState.PointClamp);
        if (!IsharmlaDragonLayer.Draw(batch, this, screenPos))
            DrawBody(batch, screenPos);
        IsharmlaVisuals.SetDragonSampling(batch, SamplerState.LinearClamp);
        if (PassPattern) DrawPassGuide();
        else DrawSpecialChargeGuide();
        return false;
    }

    // One ordered draw pass: rear scales under front scales, head over the neck.
    internal void DrawBody(SpriteBatch batch, Vector2 screenPos)
    {
        Array.Clear(drawSegments);
        foreach (NPC n in Main.ActiveNPCs)
            if (n.ModNPC is IsharmlaSegment part && part.HeadIndex == NPC.whoAmI && part.Encounter == Encounter && part.Order is >= 0 and < IsharmlaRules.DragonSegments)
                drawSegments[part.Order] = part;
        UpdateSpine();
        // Re-pose from one current trail snapshot; individual NPC position packets must not split the visible chain.
        for (int i = 0; i < drawSegments.Length; i++)
        {
            if (drawSegments[i] is { } part) part.Follow(this);
            else visualSections[i] = IsharmlaSegment.PoseAt(this, i, ref visualMirrors[i]);
        }
        // Complete silhouette first; body art then covers the internal joins.
        // A missing gameplay slot still shows its spline-attached scale, but has no
        // invisible contact hit. The actual NPC respawns when a slot is free.
        for (int i = drawSegments.Length - 1; i >= 0; i--)
        {
            if (drawSegments[i] is { } part) part.DrawRim(batch, screenPos, this);
            else IsharmlaSegment.DrawMissing(batch, screenPos, this, i, visualSections[i], rim: true);
        }
        IsharmlaPresentation.DrawDragonHeadRim(batch, this, screenPos);
        for (int i = drawSegments.Length - 1; i >= 0; i--)
        {
            if (drawSegments[i] is { } part) part.DrawPart(batch, screenPos);
            else IsharmlaSegment.DrawMissing(batch, screenPos, this, i, visualSections[i], rim: false);
        }
        IsharmlaPresentation.DrawDragonHead(batch, this, screenPos);
    }
}

public sealed class IsharmlaSegment : ModNPC
{
    public int HeadIndex = -1, OwnerIndex = -1, Encounter, PreviousIndex = -1, Order;
    private bool waterKnown, aboveWater;
    private int splashCooldown;
    public float Visibility = 1;
    public override string Texture => Isharmla.Root + "Body";
    public IsharmlaDragon Head => HeadIndex >= 0 && HeadIndex < Main.maxNPCs && Main.npc[HeadIndex].active &&
        Main.npc[HeadIndex].ModNPC is IsharmlaDragon d && d.Encounter == Encounter ? d : null;
    public string Art => ArtAt(Order);
    public Vector2 Origin => OriginAt(Order);
    internal static string ArtAt(int index) => index >= IsharmlaRules.TailTipIndex ? "TailTip" :
        index == IsharmlaRules.TailMidIndex ? "TailMid" : index == IsharmlaRules.TailBaseIndex ? "TailBase" :
        index % 2 == 1 ? "BodyFin" : "Body";
    internal static Vector2 OriginAt(int index) => index >= IsharmlaRules.TailTipIndex ? new(190, 120) :
        index == IsharmlaRules.TailMidIndex ? new(125, 65) : index == IsharmlaRules.TailBaseIndex ? new(135, 90) : new(154, 155);
    public Vector2 Front => Order >= IsharmlaRules.TailTipIndex ? new Vector2(330, 125) : Order == IsharmlaRules.TailMidIndex ? new Vector2(212, 66) : Order == IsharmlaRules.TailBaseIndex ? new Vector2(238, 96) : new Vector2(267, 187);
    public Vector2 Back => Order >= IsharmlaRules.TailTipIndex ? new Vector2(100, 100) : Order == IsharmlaRules.TailMidIndex ? new Vector2(28, 67) : Order == IsharmlaRules.TailBaseIndex ? new Vector2(32, 79) : new Vector2(43, 125);
    private IsharmlaNativeWake nativeWake;
    private bool mirrored;
    public Vector2 RearJoint => NPC.Center + IsharmlaRules.DragonReflection(Back - Origin, mirrored)
        .RotatedBy(NPC.rotation) * IsharmlaRules.SegmentScale(Order);
    public override void SetStaticDefaults() => NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, new NPCID.Sets.NPCBestiaryDrawModifiers { Hide = true });
    public override void SetDefaults()
    {
        NPC.width = IsharmlaRules.DragonHitbox(120); NPC.height = IsharmlaRules.DragonHitbox(106); NPC.lifeMax = IsharmlaDurability.DragonBaseLife; NPC.defense = 32; NPC.damage = 120;
        NPC.noGravity = NPC.noTileCollide = NPC.netAlways = true; NPC.aiStyle = -1; NPC.knockBackResist = 0;
        NPC.npcSlots = 0; NPC.dontCountMe = true; NPC.HitSound = IsharmlaDragon.ScaleHit;
    }
    internal readonly record struct ScalePose(Vector2 Center, float Angle, float Visibility, bool Mirrored);
    internal static ScalePose PoseAt(IsharmlaDragon head, int order, ref bool flip)
    {
        float behind = IsharmlaRules.SegmentDistance(order);
        IsharmlaSpine.Pose pose = head.Spine.Sample(behind);
        var front = head.Spine.Sample(behind - IsharmlaRules.TangentRadius);
        var rear = head.Spine.Sample(behind + IsharmlaRules.TangentRadius);
        Vector2 tangent = front.Leg == pose.Leg && rear.Leg == pose.Leg ?
            (front.Position - rear.Position).SafeNormalize(pose.Forward) : pose.Forward;
        flip = IsharmlaRules.MirrorDragon(tangent, flip);
        float native = order >= IsharmlaRules.TailBaseIndex ? .08f : IsharmlaRules.BodyArtAngle;
        return new(pose.Position, IsharmlaRules.DragonArtTurn(tangent.ToRotation(), native, flip),
            head.Spine.Visibility(behind), flip);
    }
    public void Follow(IsharmlaDragon head)
    {
        head.UpdateSpine();
        ScalePose pose = PoseAt(head, Order, ref mirrored);
        NPC.rotation = pose.Angle;
        NPC.Center = pose.Center;
        Visibility = pose.Visibility;
        NPC.velocity = Vector2.Zero;
    }

    internal static int BurstAt(int order) =>
        550 + (IsharmlaRules.TailTipIndex - order) * 216 / IsharmlaRules.TailTipIndex;

    internal static void DrawMissing(SpriteBatch batch, Vector2 screen, IsharmlaDragon head, int order, ScalePose pose, bool rim)
    {
        if (pose.Visibility <= .001f || head.Dying >= BurstAt(order) || head.Boss is not { } boss) return;
        string art = ArtAt(order);
        Vector2 origin = OriginAt(order);
        if (!rim)
        {
            IsharmlaVisuals.DrawDragonPart(batch, art, pose.Center, origin, pose.Angle,
                IsharmlaRules.SegmentScale(order), boss.Stage, pose.Visibility, screen, pose.Mirrored);
            return;
        }
        Texture2D contour = IsharmlaDragonRim.Mask(IsharmlaVisuals.Art(art));
        Color color = IsharmlaDragonRim.Tint(head, order, pose.Visibility);
        batch.Draw(contour, pose.Center - screen, null, color, pose.Angle,
            IsharmlaRules.SpriteOrigin(origin + new Vector2(IsharmlaDragonRim.Pad), contour.Height, pose.Mirrored),
            IsharmlaRules.SegmentScale(order), pose.Mirrored ? SpriteEffects.FlipVertically : SpriteEffects.None, 0f);
    }
    public override bool? DrawHealthBar(byte hbPosition, ref float scale, ref Vector2 position) => false;
    public override bool CheckActive() => false;
    public override bool CheckDead()
    {
        if (Head is not { } head) return true;
        head.NPC.checkDead(); NPC.life = Math.Max(1, head.NPC.life); return false;
    }
    public override void ModifyHitByProjectile(Projectile projectile, ref NPC.HitModifiers modifiers)
        => Head?.ModifySpineHit(projectile, NPC.whoAmI, ref modifiers);

    public override void ModifyHitByItem(Player player, Item item, ref NPC.HitModifiers modifiers)
        => Head?.ModifyPass(player.whoAmI, -item.type, NPC.whoAmI, player.itemAnimationMax, ref modifiers);

    public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
    {
        if (Head is { } head && head.Boss is { } boss)
        {
            modifiers.FinalDamage *= IsharmlaDurability.DamageTaken(head.NPC.velocity.Length(), Order);
            modifiers.SetMaxDamage(IsharmlaRules.HitLimit(head.NPC.life, IsharmlaRules.DragonFloor(head.NPC.lifeMax, boss.Stage)));
        }
    }
    public override bool CanHitNPC(NPC target) => false;
    public override bool CanHitPlayer(Player target, ref int cooldownSlot)
    { cooldownSlot = ImmunityCooldownID.Bosses; return Visibility >= .7f && Head is { } head && head.Contact && head.NPC.damage > 0
        && head.SegmentCanJoinPass(NPC.Center, Order); }
    public override void AI()
    {
        var head = Head;
        // A scale is tied to a head and encounter, not to the survival of one NPC immediately ahead.
        if (head == null || head.Dying >= BurstAt(Order))
        {
            NPC.damage = 0;
            NPC.dontTakeDamage = true;
            if (Main.netMode != NetmodeID.MultiplayerClient) IsharmlaWorld.Deactivate(NPC);
            return;
        }
        NPC.realLife = HeadIndex; NPC.timeLeft = 1800; NPC.dontTakeDamage = head.NPC.dontTakeDamage;
        NPC.damage = head.NPC.damage * 4 / 5;
        NPC.life = Math.Max(1, head.NPC.life); NPC.lifeMax = head.NPC.lifeMax;
        Follow(head);
        if (head.Boss is { CovenantNetActive: true })
        {
            NPC.damage = 0;
            NPC.dontTakeDamage = true;
            return;
        }
        if (!Main.dedServ && head.Dying == 0 && (Order % 3 == 0 || Order == IsharmlaRules.TailTipIndex))
            nativeWake.Follow(NPC.Center, Vector2.Zero, Order + 11, Order == IsharmlaRules.TailTipIndex ? 33 : 61, true, Visibility);
        if (head.Dying == 0) SegmentWater(head);
        NPC.dontTakeDamage |= Visibility < .65f;
        if (Visibility < .7f) NPC.damage = 0;
        if (!Main.dedServ && head.Boss is { Transition: > 0 } && Order % 3 == 0)
            IsharmlaVisuals.Mote(NPC.Center + Main.rand.NextVector2Circular(90, 65), new Vector2(0, -1), 1.1f);
        if (head.Dying > 0)
        {
            NPC.damage = 0; NPC.dontTakeDamage = true;
        }
    }
    public override void SendExtraAI(BinaryWriter w)
    { w.Write(HeadIndex); w.Write(OwnerIndex); w.Write(Encounter); w.Write(PreviousIndex); w.Write(Order); }
    public override void ReceiveExtraAI(BinaryReader r)
    { HeadIndex = r.ReadInt32(); OwnerIndex = r.ReadInt32(); Encounter = r.ReadInt32(); PreviousIndex = r.ReadInt32(); Order = r.ReadInt32(); }
    private void SegmentWater(IsharmlaDragon head)
    {
        if (head.Boss is not { } boss) return;
        bool above = NPC.Center.Y < boss.Anchor.Y;
        if (splashCooldown > 0) splashCooldown--;
        if (waterKnown && above != aboveWater && splashCooldown == 0 && Order % 8 == 0 && Visibility > .7f)
        {
            splashCooldown = 90;
            Vector2 at = new(NPC.Center.X, boss.Anchor.Y);
            if (!Main.dedServ) TidalParticles.Splash(at, !above, Order == IsharmlaRules.TailTipIndex ? .85f : .55f);
            if (head.Authority && above && head.Dying == 0 && boss.Stage == TideStage.LastTide && head.Pattern == (int)TideMotion.Breach && head.LocalTimer is >= 90 and < 380 && boss.Transition == 0)
                for (int i = -3; i <= 3; i++)
                    if (i != 0) boss.SpawnShot(TideShot.FoamArc, at, new Vector2(i * 2, -6 - Math.Abs(i)),
                        TideDamage.Spray, 48, duration: 145, style: 2);
        }
        aboveWater = above; waterKnown = true;
    }
    public override bool PreDraw(SpriteBatch batch, Vector2 screenPos, Color drawColor)
        => false; // The head draws the complete worm in a stable overlap order.
    internal void DrawRim(SpriteBatch batch, Vector2 screenPos, IsharmlaDragon head)
    {
        if (head.Dying >= BurstAt(Order) || Visibility <= .001f) return;
        Color tint = IsharmlaDragonRim.Tint(head, Order, Visibility);
        if (tint.A == 0) return;
        Texture2D rim = IsharmlaDragonRim.Mask(IsharmlaVisuals.Art(Art));
        batch.Draw(rim, NPC.Center - screenPos, null, tint, NPC.rotation,
            IsharmlaRules.SpriteOrigin(Origin + new Vector2(IsharmlaDragonRim.Pad), rim.Height, mirrored),
            IsharmlaRules.SegmentScale(Order), mirrored ? SpriteEffects.FlipVertically : SpriteEffects.None, 0f);
    }

    internal void DrawPart(SpriteBatch batch, Vector2 screenPos)
    {
        if (Head is not { } head || head.Boss is not { } boss || head.Dying >= BurstAt(Order) || Visibility <= .001f) return;
        IsharmlaVisuals.DrawDragonPart(batch, Art, NPC.Center, Origin, NPC.rotation, IsharmlaRules.SegmentScale(Order), boss.Stage, Visibility, screenPos, mirrored);
        float pulse = head.SegmentCharge(Order);
        if (pulse > 0) IsharmlaVisuals.Orb(batch, NPC.Center - screenPos, new Vector2(22 + pulse * 18, 15 + pulse * 10), IsharmlaVisuals.Crest * (pulse * .65f));
    }
}
