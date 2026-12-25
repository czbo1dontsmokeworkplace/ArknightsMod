using System;
using ArknightsMod.Content.Buffs;
using ArknightsMod.Content.Buffs.Supporter.Pramanix;
using ArknightsMod.Content.NPCs.Enemy.VectorTraining;
using ArknightsMod.Systems.Gameplay.Elemental;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.Isharmla;

public sealed partial class IsharmlaReefDiver
{
    internal const int Emerge = 96;
    private const int Windup = 38;
    internal bool Grounded => NPC.ai[0] != 0;
    private bool Disabled => OperatorStunNPC.HasStun(NPC) || NPC.HasBuff<PramanixFreezeDebuff>() ||
        NPC.HasBuff<PhantomBind>() || NPC.HasBuff<FrostleafBindDebuff>() ||
        NPC.HasBuff(BuffID.Frozen) || NPC.HasBuff(BuffID.Stoned);

    public override void SetDefaults()
    {
        base.SetDefaults();
        NPC.width = 54;
        NPC.height = 32;
    }

    // Some hard controls cancel PreAI. PostAI still has to latch the permanent
    // change of mode, including for a stun that expires before the next AI tick.
    public override void PostAI()
    {
        if (Grounded)
        {
            if (NPC.ai[2] > 0) NPC.ai[2]--;
            return;
        }
        if (Main.netMode == NetmodeID.MultiplayerClient || !Disabled) return;
        NPC.ai[0] = 1;
        NPC.ai[1] = 0;
        NPC.ai[2] = 30;
        NPC.velocity = Vector2.Zero;
        NPC.netUpdate = true;
    }

    public override bool? CanFallThroughPlatforms() => false;
    public override bool CanHitPlayer(Player target, ref int cooldownSlot)
    {
        cooldownSlot = ImmunityCooldownID.Bosses;
        return Grounded && Age > Emerge && NPC.ai[2] <= 0 && !Disabled && Boss != null;
    }

    public override void OnHitPlayer(Player target, Player.HurtInfo hurtInfo) =>
        IsharmlaReefBrood.Corrode(target, NPC.damage, .5f);

    private static bool OnFoot(Player p) => Math.Abs(p.velocity.Y) < .12f &&
        TrialGround.Find(p.Center.X, p.Bottom.Y - 4, p.Bottom.Y + 5, out _);

    internal void Skim(Isharmla boss, Player player, int rate)
    {
        int sign = NPC.spriteDirection = player.Center.X < NPC.Center.X ? -1 : 1;
        if (Age <= Emerge)
        {
            // Keep the rising spiral from the original tide wave.
            float u = Age / (float)Emerge;
            float angle = u * 13 * (Launch.X < 0 ? -1 : 1);
            NPC.Center = Origin + new Vector2(66 * MathF.Sin(angle), -380 * u + 23 * MathF.Sin(angle * 1.4f));
            NPC.velocity = Vector2.Zero;
            return;
        }

        NPC.noGravity = NPC.noTileCollide = !Grounded;
        if (Grounded)
        {
            float walk = NPC.ai[2] > 0 || Disabled ? 0 : sign * 2.35f * rate;
            NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, walk, .15f);
            if (walk != 0 && NPC.collideX && NPC.collideY) NPC.velocity.Y = -4.6f;
            NPC.rotation = -.18f * sign;
            return;
        }

        float y = player.Bottom.Y;
        if (TrialGround.Find(NPC.Center.X, NPC.Center.Y - 54, NPC.Center.Y + 360, out Vector2 floor))
            y = floor.Y;
        else if (TrialGround.Find(player.Center.X, player.Bottom.Y - 3, player.Bottom.Y + 640, out floor))
            y = floor.Y;
        Vector2 destination = new(player.Center.X - sign * 278, y - 69 + 12 * MathF.Sin(Age * .046f));
        Vector2 wish = Vector2.Clamp((destination - NPC.Center) * .044f, new(-5.3f,-4), new(5.3f,4));
        NPC.velocity = Vector2.Lerp(NPC.velocity, wish * (NPC.ai[1] > 0 ? .3f : 1) * rate, .085f);
        NPC.rotation = NPC.velocity.X * .022f;
        if (NPC.ai[3] > 0) { NPC.ai[3] = Math.Max(0, NPC.ai[3] - rate); return; }
        if (!OnFoot(player) || Disabled || NPC.DistanceSQ(player.Center) > 760 * 760)
        {
            if (NPC.ai[1] != 0) { NPC.ai[1] = 0; NPC.netUpdate = boss.Authority; }
            return;
        }
        if (NPC.ai[1] == 0) NPC.netUpdate = boss.Authority;
        NPC.ai[1] += rate;
        if (NPC.ai[1] < Windup) return;
        Vector2 mouth = NPC.Center + new Vector2(11 * sign, 11).RotatedBy(NPC.rotation);
        Vector2 delta = player.Center + player.velocity * 7 - mouth;
        float ticks = Math.Clamp(delta.Length() / 9.6f, 20, 68);
        Vector2 velocity = delta / ticks - Vector2.UnitY * (.047f * (ticks + 1));
        boss.SpawnShot(TideShot.ReefSpine, mouth, velocity, TideDamage.Spray, 0, duration: 161);
        NPC.ai[1] = 0;
        NPC.ai[3] = 240 - Windup;
        NPC.netUpdate = boss.Authority;
    }
}

public sealed class IsharmlaReefBrood : IsharmlaSeaborn
{
    public override string Texture => Isharmla.Root + "ReefSpine";
    protected override int FrameCount => 1;
    protected override int FrameWidth => 38;
    public override void SetDefaults()
    {
        base.SetDefaults();
        NPC.width = NPC.height = 30;
        NPC.lifeMax = 600;
        NPC.defense = 8;
        NPC.damage = 62;
        NPC.knockBackResist = 0;
        NPC.dontCountMe = true;
        NPC.value = 0;
    }

    public override void AI()
    {
        if (Boss == null)
        {
            if (Main.netMode != NetmodeID.MultiplayerClient) IsharmlaWorld.Deactivate(NPC);
            return;
        }
        NPC.Center = Origin;
        NPC.velocity = Vector2.Zero;
        NPC.timeLeft = 180;
        Age++;
        if (Age == 1 && !Main.dedServ) TidalParticles.Splash(Origin, false, .28f);
        if (Age % 60 == 0 && Main.netMode != NetmodeID.MultiplayerClient)
        {
            NPC.life -= 100;
            NPC.netUpdate = true;
            if (NPC.life <= 0) IsharmlaWorld.Deactivate(NPC);
        }
    }

    public override bool CanHitPlayer(Player target, ref int cooldownSlot)
    {
        cooldownSlot = ImmunityCooldownID.Bosses;
        return Age > 32 && Boss != null;
    }
    internal static void Corrode(Player target, int attack, float factor)
    {
        if (target.whoAmI == Main.myPlayer && !Main.dedServ)
            ElementalSystem.ApplyDamage(ElementalType.Corrosion, Math.Max(1, (int)(attack * factor)), target.whoAmI);
    }
    public override void OnHitPlayer(Player target, Player.HurtInfo hurtInfo) => Corrode(target, NPC.damage, .60f);

    public override bool PreDraw(SpriteBatch batch, Vector2 screenPos, Color drawColor)
    {
        var tex = TextureAssets.Npc[Type].Value;
        float opening = MathHelper.SmoothStep(.74f, 1f, Age / 30f);
        float pulse = 1 + MathF.Sin(Age * .101f) * .043f;
        IsharmlaVisuals.Orb(NPC.Center, new Vector2(27 * pulse), IsharmlaVisuals.Gold * (Age < 32 ? .2f : .54f));
        batch.Draw(tex, NPC.Center - screenPos, null, Color.White, MathF.Sin(Age * .04f) * .075f,
            tex.Size() * .5f, opening * pulse, SpriteEffects.None, 0);
        return false;
    }
}
