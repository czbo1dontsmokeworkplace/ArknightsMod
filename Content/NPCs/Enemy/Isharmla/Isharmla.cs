using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent.Bestiary;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

[AutoloadBossHead]
public sealed partial class Isharmla : ModNPC
{
    public const string Root = "ArknightsMod/Content/NPCs/Enemy/Isharmla/Assets/";
    private static int nextEncounter;
    private int stage1Music, stage2Music, stage3Music;
    private bool heardAscension;
    public int Encounter, DragonIndex = -1;
    public Vector2 Anchor, Portal, Aim;
    public int Transition, Cast, Serial, MissingPlayers;
    public bool Initialized, DragonSummoned, Victorious;
    public Vector2 PhraseAnchor, DashDirection;
    public int PhraseSide = 1, PhraseSerial = -1;
    public float Gesture, Lean;
    public bool Cleaning { get; private set; }
    public bool Mounted => Stage is TideStage.Covenant or TideStage.LastTide;
    internal float RiderOpacity
    {
        get
        {
            if (Mounted) return Dragon?.Visibility ?? 1f;
            if (Stage != TideStage.Finale || Dragon is not { } mount) return 1f;
            float departure = IsharmlaRules.Smooth((Timer - IsharmlaFinale.Dismount) / 24f);
            return MathHelper.Lerp(mount.Visibility, 1f, departure);
        }
    }
    // All peers derive the interlude from synced NPC.ai[0] and ExtraAI Transition.
    internal bool CovenantNetActive => Stage is (TideStage.Covenant or TideStage.LastNet) && Transition == 0;
    public int SpawnedShots { get; private set; }
    public int SpawnedLines { get; private set; }
    public TideStage Stage => (TideStage)Math.Max(1, (int)NPC.ai[0]);
    public int Timer => (int)NPC.ai[1];
    public int Attack => (int)NPC.ai[2];
    public int StepBeat => Cast % (Stage == TideStage.LastSong ? 144 : 180);
    public bool Dashing => Transition == 0 && Attack == 2 && Stage is TideStage.Cantor or TideStage.LastSong
        && StepBeat >= SoloDashStart && StepBeat < SoloDashStart + SoloDashDuration && DashDirection.LengthSquared() > 1;
    internal bool Authority => Main.netMode != NetmodeID.MultiplayerClient;
    public IsharmlaDragon Dragon => DragonIndex >= 0 && DragonIndex < Main.maxNPCs && Main.npc[DragonIndex].active &&
        Main.npc[DragonIndex].ModNPC is IsharmlaDragon d && d.Encounter == Encounter ? d : null;
    public override string Texture => Root + "IsharmlaHumanPortrait";
    public override string BossHeadTexture => Root + "IsharmlaHumanPortrait";
    public override void SetStaticDefaults()
    {
        Main.npcFrameCount[Type] = 1;
        NPCID.Sets.MPAllowedEnemies[Type] = true;
        NPCID.Sets.MustAlwaysDraw[Type] = true;
    }
    public override void SetDefaults()
    {
        NPC.width = IsharmlaHumanShield.HurtWidth; NPC.height = IsharmlaHumanShield.HurtHeight; NPC.lifeMax = IsharmlaDurability.HumanBaseLife; NPC.defense = 26; NPC.damage = 120;
        NPC.boss = NPC.noGravity = NPC.noTileCollide = NPC.netAlways = true;
        NPC.aiStyle = -1; NPC.knockBackResist = 0; NPC.npcSlots = 12; NPC.value = Item.buyPrice(gold: 45);
        NPC.HitSound = SoundID.NPCHit5; NPC.DeathSound = SoundID.NPCDeath7;
        NPC.BossBar = ModContent.GetInstance<IsharmlaBossBar>();
        if (!Main.dedServ)
        {
            stage1Music = MusicLoader.GetMusicSlot(Mod, "Sounds/Music/IsharmlaStage1");
            stage2Music = MusicLoader.GetMusicSlot(Mod, "Sounds/Music/IsharmlaStage2");
            stage3Music = MusicLoader.GetMusicSlot(Mod, "Sounds/Music/IsharmlaStage3");
            // The music system can sample a checkpoint spawn before its first AI tick.
            Music = IsharmlaWorld.RetryFinale ? stage2Music : stage1Music;
        }
    }
    public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment) =>
        NPC.lifeMax = IsharmlaDurability.ScaleLife(NPC.lifeMax, balance, bossAdjustment);
    public override void SetBestiary(BestiaryDatabase database, BestiaryEntry entry)
    {
        entry.Info.Add(BestiaryDatabaseNPCsPopulator.CommonTags.SpawnConditions.Biomes.Ocean);
        entry.Info.Add(new FlavorTextBestiaryInfoElement("Mods.ArknightsMod.IsharmlaText.Bestiary"));
    }
    public override void OnSpawn(IEntitySource source)
    {
        if (!Authority) return;
        if (NPC.AnyNPCs(NPCID.MoonLordCore))
        {
            IsharmlaWorld.Deactivate(NPC);
            return;
        }
        Encounter = ++nextEncounter; NPC.TargetClosest();
        Player p = Main.player[NPC.target];
        Anchor = new Vector2(MathHelper.Clamp(p.Center.X, 380, Main.maxTilesX * 16 - 380), FindSeaLevel(p));
        NPC.Center = Anchor - new Vector2(0, 82); Aim = p.Center;
        NPC.ai[0] = 1; NPC.ai[1] = -120; Initialized = true; NPC.netUpdate = true;
        if (IsharmlaWorld.RetryFinale)
        {
            // Bind while the dragon can still create its sections. Both paths
            // then start the same prelude with the rider and dragon at 1 HP.
            float side = p.Center.X < Main.maxTilesX * 8f ? 1f : -1f;
            Vector2 arrival = IsharmlaRules.BoundedAim(p.Center + new Vector2(side * 530f, 115f));
            if (!TrySummonDragon(arrival, forFinale: true))
            {
                IsharmlaWorld.Deactivate(NPC);
                return;
            }
            Ride(Dragon);
            ChangeStage(TideStage.Finale, FinaleTransitionTicks, p);
        }
    }
    private bool TrySummonDragon(Vector2 arrival, bool forFinale = false)
    {
        int index = NPC.NewNPC(NPC.GetSource_FromAI(), (int)arrival.X, (int)arrival.Y, ModContent.NPCType<IsharmlaDragon>());
        if ((uint)index >= Main.maxNPCs || Main.npc[index] is not { active: true, ModNPC: IsharmlaDragon dragon }) return false;
        DragonIndex = index;
        if (forFinale)
        {
            dragon.NPC.life = 1;
            dragon.NPC.damage = 0;
            dragon.NPC.dontTakeDamage = true;
        }
        dragon.Bind(this);
        DragonSummoned = true;
        dragon.NPC.netUpdate = NPC.netUpdate = true;
        return true;
    }
    private static float FindSeaLevel(Player player)
    {
        int x = Math.Clamp((int)player.Center.X / 16, 10, Main.maxTilesX - 11);
        for (int y = Math.Max(15, (int)Main.worldSurface - 130); y < Math.Min(Main.maxTilesY - 20, Main.worldSurface + 100); y++)
            if (Main.tile[x, y].LiquidAmount > 150 && Main.tile[x, y + 1].LiquidAmount > 150) return y * 16;
        return player.Bottom.Y + 32;
    }
    public override bool CheckActive() => false;
    public override bool CanHitPlayer(Player target, ref int cooldownSlot)
    {
        cooldownSlot = ImmunityCooldownID.Bosses;
        return !CovenantNetActive && Dashing;
    }
    public override bool CanHitNPC(NPC target) => false;
    public override void ModifyHitByProjectile(Projectile projectile, ref NPC.HitModifiers modifiers)
    {
        if (projectile.type == ProjectileID.FinalFractal) modifiers.FinalDamage *= .5f;
    }
    public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
    {
        int floor = IsharmlaRules.HumanFloor(NPC.lifeMax, Stage);
        modifiers.SetMaxDamage(IsharmlaRules.HitLimit(NPC.life, floor));
    }
    public override bool CheckDead()
    {
        if (CompletedFinale) return true;
        if (Stage == TideStage.Finale)
        {
            if (Authority && NPC.life <= 0) AbortFinale();
            return false;
        }
        NPC.life = Math.Max(1, IsharmlaRules.HumanFloor(NPC.lifeMax, Stage)); NPC.netUpdate = true; return false;
    }
    public override void SendExtraAI(BinaryWriter w)
    {
        w.Write(Encounter); w.Write(DragonIndex); w.WriteVector2(Anchor); w.WriteVector2(Portal); w.WriteVector2(Aim);
        w.Write(Transition); w.Write(Cast); w.Write(Serial); w.Write(Initialized); w.Write(DragonSummoned); w.Write(Victorious);
        w.WriteVector2(tearCenter); w.Write(tearAt);
        w.WriteVector2(PhraseAnchor); w.WriteVector2(DashDirection); w.Write(PhraseSide); w.Write(PhraseSerial);
    }
    public override void ReceiveExtraAI(BinaryReader r)
    {
        Encounter = r.ReadInt32(); DragonIndex = r.ReadInt32(); Anchor = r.ReadVector2(); Portal = r.ReadVector2(); Aim = r.ReadVector2();
        Transition = r.ReadInt32(); Cast = r.ReadInt32(); Serial = r.ReadInt32(); Initialized = r.ReadBoolean();
        DragonSummoned = r.ReadBoolean(); Victorious = r.ReadBoolean();
        tearCenter = r.ReadVector2(); tearAt = r.ReadInt32();
        PhraseAnchor = r.ReadVector2(); DashDirection = r.ReadVector2(); PhraseSide = r.ReadInt32(); PhraseSerial = r.ReadInt32();
    }
    private IsharmlaNativeWake nativeWake;
    public override void AI()
    {
        RunEncounterAI();
        if (!Main.dedServ && NPC.active)
        {
            Music = Stage switch
            {
                TideStage.Cantor => stage1Music,
                TideStage.Finale when Transition == 0 && Timer >= FinaleMusicStart => stage3Music,
                // Keep the same track through mounting, the final net and the opening breath.
                _ => stage2Music
            };
            if (Dragon is { } dragon) dragon.Music = Music;
        }
        if (!Main.dedServ && Initialized && NPC.active && !CovenantNetActive && Stage != TideStage.Finale && MissingPlayers == 0)
            nativeWake.Follow(NPC.Center, NPC.velocity, NPC.whoAmI, 32, false);
    }
    internal const int WipeGraceTicks = 180;
    internal static bool IsCombatTarget(Player player) => player is { active: true, dead: false, ghost: false };

    internal static int FindCombatTarget(Vector2 from)
    {
        int nearest = -1;
        float best = float.PositiveInfinity;
        for (int i = 0; i < Main.maxPlayers; i++)
        {
            Player candidate = Main.player[i];
            if (!IsCombatTarget(candidate)) continue;
            float distance = Vector2.DistanceSquared(from, candidate.Center);
            if (distance >= best) continue;
            best = distance;
            nearest = i;
        }
        return nearest;
    }

    internal const int FinaleTransitionTicks = 90;
    internal const int HumanBurstAt = IsharmlaRules.FinaleTime - 10;
    // Stage3's last accent is at 92.26s, followed by ambience. Allow for the measured
    // five-tick playback latency so the accent lands on the singer's burst.
    private const int FinaleAccentTicks = 92 * 60 + 16;
    private const int FinaleMusicStart = HumanBurstAt - FinaleAccentTicks - 5;
    private bool deathBurstPlayed;
    internal bool FinaleActorsPresent => NPC.life > 0 && (Transition == 0 && Timer >= IsharmlaFinale.DragonExitAt ||
        Dragon is { NPC.life: > 0 });
    private bool CompletedFinale => Victorious && Stage == TideStage.Finale && Transition == 0 &&
        Timer >= IsharmlaRules.FinaleTime;

    private void AbortFinale()
    {
        if (!Authority || NPC.ModNPC != this) return;
        NPC.active = false;
        Cleanup(true);
        IsharmlaWorld.Deactivate(NPC);
    }

    private void RunEncounterAI()
    {
        if (ShoreFrenzy.Source == this) ShoreFrenzy.Source = null;
        if (!Initialized) return;
        // A forced removal must not get healed by the stage HP floor or
        // silently skip the dragon's remaining attacks.
        int target = FindCombatTarget(NPC.Center);
        if (Authority && Stage == TideStage.Finale && (!FinaleActorsPresent || target < 0 ||
            IsharmlaFinale.For(Main.player[target]) != this))
        {
            AbortFinale();
            return;
        }
        NPC.timeLeft = 1800;
        if (target < 0)
        {
            // Only a genuine wipe / empty world can abandon the encounter.
            NPC.velocity = new Vector2(0, -8);
            if (Authority && ++MissingPlayers > WipeGraceTicks) { Cleanup(true); IsharmlaWorld.Deactivate(NPC); }
            return;
        }
        NPC.target = target;
        Player p = Main.player[target];
        MissingPlayers = 0; NPC.ai[1]++;
        if (Authority && Timer % 90 == 0) NPC.netUpdate = true;
        int floor = IsharmlaRules.HumanFloor(NPC.lifeMax, Stage);
        NPC.life = Math.Max(floor, NPC.life);
        NPC.dontTakeDamage = Transition > 0 || !IsharmlaRules.HumanVulnerable(Stage) || NPC.life <= floor;
        NPC.damage = Stage == TideStage.LastSong ? NPC.defDamage * 5 / 4 : NPC.defDamage;
        NPC.rotation = 0; NPC.spriteDirection = p.Center.X >= NPC.Center.X ? 1 : -1;
        if (Transition > 0) { RunTransition(p); return; }
        if (Authority && Stage is TideStage.Leviathan or TideStage.LastTide)
            TrySpawnSchool(p);
        switch (Stage)
        {
            case TideStage.Cantor:
                ShoreSong(p);
                if (Authority && NPC.life <= floor && Timer >= 120) ChangeStage(TideStage.Leviathan, IsharmlaRules.ArrivalWarning, p);
                break;
            case TideStage.Leviathan:
                if (Dragon is { Pattern: (int)TideMotion.Breach } surfacing)
                    FlyingSong(p, surfacing);
                else Hover(LeviathanPerch(p), .06f, 20);
                if (Authority && Timer >= 320 && Dragon is { } first && first.NPC.life <= IsharmlaRules.DragonFloor(first.NPC.lifeMax, Stage))
                    ChangeStage(TideStage.Covenant, 150, p);
                break;
            case TideStage.Covenant:
            case TideStage.LastNet:
                RunCovenantNet(p);
                return; // No regular attack selection or body presentation during this one-shot act.
            case TideStage.LastSong:
                CastSpells(p, true);
                if (Authority && Timer >= 180 && NPC.life <= 1) ChangeStage(TideStage.LastTide, 150, p);
                break;
            case TideStage.LastTide:
                if (Dragon is { } finalMount)
                {
                    // The first net now skips LastSong. The shielded rider shares the
                    // dragon's remaining fraction and must survive until the finale.
                    NPC mount = finalMount.NPC;
                    int shared = (int)Math.Round((double)NPC.lifeMax * mount.life / Math.Max(1, mount.lifeMax));
                    NPC.life = Math.Min(NPC.life, Math.Max(1, shared));
                    Ride(finalMount);
                    if (finalMount.Dying == 0) CastTogether(p, finalMount);
                }
                break;
            case TideStage.Finale:
                RunFinale(p);
                if (!Main.dedServ && !deathBurstPlayed && Timer >= HumanBurstAt)
                {
                    deathBurstPlayed = true;
                    IsharmlaPresentation.Impact(NPC.Center, 1.1f);
                }
                if (Authority && Timer >= IsharmlaRules.FinaleTime)
                {
                    Victorious = true; Cleanup(true); NPC.dontTakeDamage = false; NPC.life = 0; NPC.checkDead(); NPC.netUpdate = true;
                }
                break;
        }
        if (!Main.dedServ && Stage != TideStage.Finale) IsharmlaVisuals.Ambient(NPC.Center, Stage, Timer);
    }
    internal int Side(Player p) => p.Center.X < Anchor.X ? -1 : 1;
    private Vector2 LeviathanPerch(Player p) => p.Center + new Vector2(430 * Side(p), -500);
    private void Ride(IsharmlaDragon dragon)
    {
        // Keep the rider anchored through portals, but give her a visible weight shift at the downbeat.
        float drive = dragon.Pattern == 1
            ? IsharmlaRules.Envelope(dragon.PassBeat, IsharmlaDragon.PassLaunch, IsharmlaDragon.PassRelease + 14, 16)
            : MathHelper.Clamp((dragon.NPC.velocity.Length() - 24) / 28, 0, 1);
        float brace = dragon.Pattern == 1 && dragon.PassTelegraph ? dragon.Charge : 0;
        Vector2 seat = new(-35 + 17 * drive - 12 * brace, -125 + 16 * drive);
        NPC.Center = dragon.NPC.Center + dragon.HeadSocket(seat * IsharmlaRules.DragonSizeFactor);
        NPC.velocity = Vector2.Zero;
        if (Math.Abs(dragon.Direction.X) > .25f) NPC.spriteDirection = Math.Sign(dragon.Direction.X);
        Lean = MathHelper.Lerp(Lean, NPC.spriteDirection * (.28f * drive - .17f * brace), .18f);
    }
    private void Hover(Vector2 destination, float steering, float speed)
    {
        destination.X = MathHelper.Clamp(destination.X, 120, Main.maxTilesX * 16 - 120);
        destination.Y = MathHelper.Clamp(destination.Y, 250, Main.maxTilesY * 16 - 350);
        NPC.velocity = IsharmlaMotion.Hover(NPC.velocity, destination - NPC.Center, steering, speed);
    }
    private void ChangeStage(TideStage stage, int duration, Player p)
    {
        if (!Authority) return;
        Cleanup(false); NPC.ai[0] = (int)stage; NPC.ai[1] = 0; NPC.ai[2] = 0; Cast = 0;
        tearAt = -1;
        Transition = duration; Serial++; Aim = IsharmlaRules.BoundedAim(p.Center); PhraseSerial = -1;
        // During the arrival this synced point is the actual shore perch, not the player's position.
        PhraseAnchor = stage == TideStage.Leviathan ? NPC.Center : Aim;
        Gesture = 0;
        SpawnedShots = SpawnedLines = 0;
        if (stage == TideStage.Leviathan) Portal = IsharmlaRules.BoundedAim(p.Center + new Vector2(0, 500));
        // The killing hit can change stages before the rider's next AI tick.
        if (stage is TideStage.LastNet or TideStage.Finale) NPC.life = 1;
        if (stage == TideStage.Finale)
        {
            NPC.dontTakeDamage = true;
            NPC.damage = 0;
            NPC.velocity = Vector2.Zero;
            IsharmlaWorld.WatchFinale(this);
        }
        NPC.netUpdate = true;
    }
    private void RunTransition(Player p)
    {
        NPC.dontTakeDamage = true;
        if (Stage == TideStage.Leviathan)
        {
            int elapsed = IsharmlaRules.ArrivalWarning - Transition + 1;
            // Let the authored spin finish without flipping halfway as the target crosses us.
            if (elapsed < IsharmlaRules.TakeoffTicks || Math.Abs(p.Center.X - NPC.Center.X) < 16f)
                NPC.spriteDirection = Aim.X >= PhraseAnchor.X ? 1 : -1;
            if (Vector2.DistanceSquared(p.Center, Anchor) < 1200f * 1200f)
            {
                // The sea-level fallback can be exactly as low as the shore perch.
                // Keep the summoning axis, but stay airborne until the duet begins.
                float lift = IsharmlaRules.Smooth((elapsed - 8) / (IsharmlaRules.TakeoffTicks - 8f));
                float glide = IsharmlaRules.Smooth((elapsed - 22) / 94f);
                float altitude = Math.Min(Anchor.Y - 82f, PhraseAnchor.Y - 104f);
                Vector2 perch = new(MathHelper.Lerp(PhraseAnchor.X, Anchor.X, glide),
                    MathHelper.Lerp(PhraseAnchor.Y, altitude, lift) - 12f * IsharmlaRules.Envelope(elapsed, 8, 115, 50));
                Hover(perch, .15f, 24);
            }
            else Hover(LeviathanPerch(p), .08f, 24);
            // One cue at the very beginning of the authored take-off.
            // A late join or an NPC resync must not restart the five-second vocal.
            if (!Main.dedServ && !heardAscension && elapsed <= 30)
            {
                heardAscension = true;
                SoundEngine.PlaySound(new SoundStyle("ArknightsMod/Sounds/Isharmla/Ascend")
                    { Volume = .8f, MaxInstances = 1 }, NPC.Center);
            }
            if (!Main.dedServ) IsharmlaVisuals.Transition(NPC.Center, Transition);
            if (Authority && !DragonSummoned && Transition <= 45 && (Transition == 1 || Transition % 5 == 0))
            {
                Portal = IsharmlaRules.BoundedAim(p.Center + new Vector2(0, 500));
                Vector2 arrival = IsharmlaRules.BoundedAim(Portal + new Vector2(0, 680));
                TrySummonDragon(arrival);
            }
            // A temporarily full NPC pool can reject the spawn. Don't leave
            // the intro for an invulnerable stage with no dragon to fight.
            if (Transition == 1 && !DragonSummoned)
                return;
        }
        else
        {
            NPC.velocity *= .92f;
            if (Mounted && Dragon is { } mount)
            {
                Vector2 seat = mount.NPC.Center + mount.HeadSocket(new Vector2(-35, -125) * IsharmlaRules.DragonSizeFactor);
                NPC.Center = Vector2.Lerp(NPC.Center, seat, MathHelper.Lerp(.055f, .48f, IsharmlaRules.Smooth((48 - Transition) / 48f)));
            }
            if (Stage == TideStage.Finale) NPC.velocity = Vector2.Zero;
            else if (!Main.dedServ) IsharmlaVisuals.Transition(NPC.Center, Transition);
        }
        Transition--;
        if (Transition == 0) { NPC.ai[1] = 0; if (Authority) NPC.netUpdate = true; }
    }
    internal void BeginLastNet()
    {
        if (Authority && Stage == TideStage.LastTide) ChangeStage(TideStage.LastNet, 0, Main.player[NPC.target]);
    }
    internal void Cleanup(bool removeNpcs)
    {
        if (!Authority) return;
        Cleaning = true;
        foreach (Projectile shot in Main.ActiveProjectiles)
            if ((shot.ModProjectile is IsharmlaHazard h && h.OwnerIndex == NPC.whoAmI && h.Encounter == Encounter) ||
                OwnsBorrowedAttack(shot) || OwnsDragonPresentationShot(shot)) shot.Kill();
        foreach (NPC n in Main.ActiveNPCs)
        {
            bool bound = n.ModNPC is IsharmlaSeaborn s && s.OwnerIndex == NPC.whoAmI && s.Encounter == Encounter;
            bound |= n.ModNPC is IsharmlaDrifter drifter && drifter.OwnerIndex == NPC.whoAmI && drifter.Encounter == Encounter;
            if (removeNpcs) bound |= n.ModNPC is IsharmlaDragon d && d.OwnerIndex == NPC.whoAmI && d.Encounter == Encounter ||
                n.ModNPC is IsharmlaSegment part && part.OwnerIndex == NPC.whoAmI && part.Encounter == Encounter;
            if (bound) IsharmlaWorld.Deactivate(n);
        }
        Cleaning = false;
    }
    public override void ModifyNPCLoot(NPCLoot loot)
    {
        loot.Add(ItemDropRule.BossBag(ModContent.ItemType<IsharmlaTreasureBag>()));
        var normal = new LeadingConditionRule(new Conditions.NotExpert());
        foreach (IItemDropRule weapon in IsharmlaRewards.GuaranteedWeapons())
            normal.OnSuccess(weapon);
        foreach (IItemDropRule accessory in IsharmlaRewards.GuaranteedAccessories())
            normal.OnSuccess(accessory);
        loot.Add(normal);
    }
    public override void OnKill()
    {
        if (CompletedFinale) IsharmlaWorld.MarkDowned();
        else if (Stage == TideStage.Finale) AbortFinale();
    }
    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        if (!CovenantNetActive && (Stage != TideStage.Finale || Timer < HumanBurstAt))
        {
            if (Stage == TideStage.Cantor) DrawShoreCast();
            IsharmlaVisuals.DrawHuman(spriteBatch, this, screenPos);
            IsharmlaHumanShield.Draw(spriteBatch, this, screenPos);
        }
        return false;
    }
}
