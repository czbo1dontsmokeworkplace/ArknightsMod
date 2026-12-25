using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public class IsharmlaSeaborn : ModNPC
{
    public int OwnerIndex = -1, Encounter, Kind, Age;
    public Vector2 Origin, Launch;
    // Keep the registered NPC texture and its frame identical to the visible creature.
    public override string Texture => Isharmla.Root + "ReefShoal";
    protected virtual int FrameCount => 16;
    internal const int FlightTicks = 164, DelugeFish = 4; // 3 is the stationary reef brood.
    internal static Vector2 FlightOffset(Vector2 quadrant, int age)
    {
        // The school follows a snapshot, never the player's live position. Mirror the
        // whole path, including the ripple, so neither half crosses the centre lanes.
        float u = Math.Clamp(age / (float)FlightTicks, 0, 1);
        float turn = u * MathHelper.PiOver2;
        float ripple = 31f * MathF.Sin(u * 5.5f * MathHelper.Pi) * MathF.Sin(u * MathHelper.Pi);
        return quadrant * new Vector2(638 - 550 * MathF.Sin(turn) + ripple * MathF.Sin(turn),
            90 + 318 * (1f - MathF.Cos(turn)) + ripple * MathF.Cos(turn));
    }

    private Vector2 FlightPosition(int age) => Origin + FlightOffset(Launch, age) - FlightOffset(Launch, 0);

    internal Isharmla Boss => OwnerIndex >= 0 && OwnerIndex < Main.maxNPCs && Main.npc[OwnerIndex].active &&
        Main.npc[OwnerIndex].ModNPC is Isharmla b && b.Encounter == Encounter ? b : null;
    internal void Bind(Isharmla b, int kind, Vector2 origin, Vector2 velocity)
    { OwnerIndex = b.NPC.whoAmI; Encounter = b.Encounter; Kind = kind; Origin = origin; Launch = velocity; NPC.Center = origin; }
    public override void SetStaticDefaults()
    {
        Main.npcFrameCount[Type] = FrameCount;
        NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, new NPCID.Sets.NPCBestiaryDrawModifiers { Hide = true });
    }

    public override void FindFrame(int frameHeight)
    {
        NPC.frame = new Rectangle(0, Age / 6 % FrameCount * frameHeight, FrameWidth, frameHeight);
    }

    protected virtual int FrameWidth => 84;
    public override void SetDefaults()
    {
        NPC.width = 42; NPC.height = 54; NPC.lifeMax = 760; NPC.defense = 14; NPC.damage = 72;
        NPC.aiStyle = -1; NPC.noGravity = true; NPC.noTileCollide = true; NPC.knockBackResist = .2f; NPC.npcSlots = 0;
        NPC.HitSound = SoundID.NPCHit13; NPC.DeathSound = SoundID.NPCDeath19; NPC.netAlways = true;
    }
    public override bool CheckActive() => false;
    public override bool CanHitPlayer(Player target, ref int cooldownSlot)
    {
        cooldownSlot = ImmunityCooldownID.Bosses;
        return Boss != null && (Kind switch {
            0 => Age > 120,
            2 => Age is > 38 and < FlightTicks - 14,
            DelugeFish => Age is > 22 and < 134,
            _ => Age > 65
        });
    }
    public override void AI()
    {
        var boss = Boss;
        if (boss == null || Age > (Kind == 2 ? FlightTicks : Kind == DelugeFish ? 146 : 480))
        { if (Main.netMode != NetmodeID.MultiplayerClient) IsharmlaWorld.Deactivate(NPC); return; }
        NPC.timeLeft = 1800;
        if (!Main.player.IndexInRange(boss.NPC.target) || !Isharmla.IsCombatTarget(Main.player[boss.NPC.target])) return;
        int rate = boss.InTear(NPC.Center) ? 2 : 1;
        if (!Main.dedServ && Age == 0 && Kind == 0) TidalParticles.Splash(Origin, false, .42f);
        // Advance authored paths twice as quickly, without multiplying
        // accumulated velocity or accelerating lifetime/DoT on ground units.
        Age += Kind == 2 || (this is IsharmlaReefDiver && Age < IsharmlaReefDiver.Emerge) ? rate : 1;
        Player p = Main.player[boss.NPC.target];
        if (Kind == DelugeFish)
        {
            // A brief, arcing school released from a deluge impact. Use
            // closed-form motion to keep late joiners on the original path.
            Vector2 tangent = Launch + new Vector2(0, .208f * Age);
            NPC.Center = Origin + Launch * Age + Vector2.UnitY * (.104f * Age * Age);
            NPC.velocity = Vector2.Zero;
            NPC.spriteDirection = Launch.X < 0 ? -1 : 1;
            NPC.rotation = (tangent * NPC.spriteDirection).ToRotation();
            NPC.Opacity = IsharmlaRules.Envelope(Age, 0, 146, 12);
        }
        else if (Kind == 2)
        {
            NPC.Center = FlightPosition(Age);
            Vector2 tangent = FlightPosition(Age + 1) - FlightPosition(Age - 1);
            NPC.velocity = Vector2.Zero;
            // Keep the same handedness while the tangent passes through vertical.
            NPC.spriteDirection = Launch.X > 0 ? -1 : 1;
            NPC.rotation = (tangent * NPC.spriteDirection).ToRotation();
            NPC.Opacity = IsharmlaRules.Envelope(Age, 0, FlightTicks, 14);
        }
        else if (this is IsharmlaReefDiver diver)
            diver.Skim(boss, p, rate);
        else if (Kind == 1)
        {
            int before = (int)NPC.ai[0];
            NPC.ai[0] = (before + rate) % 132;
            if (Age < 24) { NPC.velocity = new Vector2(Launch.X * .9f, Launch.Y + Age * .35f) * rate; }
            else
            {
                NPC.noTileCollide = false; NPC.noGravity = false;
                NPC.spriteDirection = p.Center.X < NPC.Center.X ? -1 : 1;
                float walk = Math.Abs(p.Center.X - NPC.Center.X) > 265 ? NPC.spriteDirection * 3 * rate : 0;
                NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, walk, .07f);
                if (before < 102 && before + rate >= 102)
                    boss.SpawnShot(TideShot.ReefSpine, NPC.Center, (p.Center - NPC.Center)
                        .SafeNormalize(-Vector2.UnitY) * 8.3f, TideDamage.Spray, 20, duration: 162);
                if (NPC.collideY && Age % 65 == 0) NPC.velocity.Y = -9;
            }
        }
        if (!Main.dedServ && rate == 2 && Age % 4 < rate)
            TidalParticles.Emit(TideParticle.Foam, NPC.Center, -Vector2.UnitY * 2,
                new Vector2(7, 11), new Color(220, 102, 255), 18);
        if (Kind == 1) NPC.rotation = NPC.velocity.X * .015f;
        if (!Main.dedServ && Age % 6 == 0)
            TidalParticles.Emit(TideParticle.Bubble, NPC.Center, -NPC.velocity * .1f, new Vector2(4), IsharmlaVisuals.Cyan, 45);
    }
    public override void SendExtraAI(BinaryWriter w)
    { w.Write(OwnerIndex); w.Write(Encounter); w.Write(Kind); w.Write(Age); w.WriteVector2(Origin); w.WriteVector2(Launch); }
    public override void ReceiveExtraAI(BinaryReader r)
    { OwnerIndex = r.ReadInt32(); Encounter = r.ReadInt32(); Kind = r.ReadInt32(); Age = r.ReadInt32(); Origin = r.ReadVector2(); Launch = r.ReadVector2(); }
    public override bool PreDraw(SpriteBatch batch, Vector2 screenPos, Color drawColor)
    {
        bool turret = Kind == 1;
        Texture2D texture = Terraria.GameContent.TextureAssets.Npc[Type].Value;
        Vector2 pos = turret ? NPC.Bottom - Vector2.UnitY * 20 : NPC.Center;
        batch.Draw(texture, pos - screenPos, NPC.frame, Color.White * NPC.Opacity,
            NPC.rotation, NPC.frame.Size() * .5f, turret ? 1.2f : .88f,
            NPC.spriteDirection < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
        return false;
    }
}

// A separate NPC type lets vanilla and automatic gore mods see the turret's own
// 56 x 36 frame instead of the aerial creature or the original 1024 x 1024 atlas.
public sealed class IsharmlaReefTurret : IsharmlaSeaborn
{
    public override string Texture => Isharmla.Root + "ReefTurret";
    protected override int FrameCount => 22;
    protected override int FrameWidth => 56;
}

// The diver replaces the former jellyfish. All three supplied layers use the
// same canvas, including the transparent margins around the luminous organ.
public sealed partial class IsharmlaReefDiver : IsharmlaSeaborn
{
    public override string Texture => Isharmla.Root + "ReefDiver";
    protected override int FrameCount => 1;
    protected override int FrameWidth => 74;

    internal float ChargeGlow => Grounded ? 0f : IsharmlaRules.Envelope((int)NPC.ai[1], 1, 42, 6);

    public override bool PreDraw(SpriteBatch batch, Vector2 screenPos, Color drawColor)
    {
        float charge = ChargeGlow;
        var body = Terraria.GameContent.TextureAssets.Npc[Type].Value;
        var flip = NPC.spriteDirection < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        Vector2 at = NPC.Center - screenPos, pivot = body.Size() * .5f;
        batch.Draw(body, at, null, Color.White * (NPC.Opacity * (1f - charge)),
            NPC.rotation, pivot, 1f, flip, 0f);
        if (charge > 0f)
        {
            batch.Draw(IsharmlaVisuals.Art("ReefDiverCharged"), at, null, Color.White * (NPC.Opacity * charge),
                NPC.rotation, pivot, 1f, flip, 0f);
            float flash = .30f + .18f * MathF.Sin(Age * .43f);
            batch.Draw(IsharmlaVisuals.Art("ReefDiverGlow"), at, null,
                new Color(255, 217, 166, 0) * (NPC.Opacity * charge * flash), NPC.rotation, pivot, 1f, flip, 0f);
        }
        return false;
    }
}
