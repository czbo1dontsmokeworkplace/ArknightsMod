using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.NPCs.Enemy.VectorTraining;

internal enum ShardMotion { Arc, Skip, Lift, Roll }

public sealed class VectorFragment : ModProjectile
{
    private const int Rise = 18, Release = 42;
    internal const float FlightScale = .8f;
    private int tileBounces;
    internal int Serial { get; private set; }
    private int Age;
    private Vector2 origin, offset, aim;
    private int Slot => (int)Projectile.ai[0];
    private ShardMotion Motion => (ShardMotion)(int)Projectile.ai[1];
    private bool Suspended => Motion == ShardMotion.Lift && Age < Release;
    private bool Armed => Projectile.timeLeft > 6 && (Motion == ShardMotion.Lift ? Age >= Release + 2 : Age >= 8);
    private RosmontisTrial Owner => Main.npc.IndexInRange(Slot) &&
        Main.npc[Slot].ModNPC is RosmontisTrial b && b.Active && b.Serial == Serial ? b : null;

    public override string Texture => "ArknightsMod/Content/Projectiles/Sniper/Rosmontis/RosmontisStoneFragments";
    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 8;
        ProjectileID.Sets.TrailingMode[Type] = 0;
    }
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 14;
        Projectile.hostile = true;
        Projectile.penetrate = 1;
        Projectile.ignoreWater = true;
        Projectile.tileCollide = false;
        Projectile.timeLeft = 135;
        CooldownSlot = ImmunityCooldownID.Bosses;
    }
    internal void Init(int serial, Vector2 start, Vector2 vector)
    {
        Serial = serial;
        origin = start;
        offset = vector;
        Projectile.netUpdate = true;
    }
    public override void SendExtraAI(BinaryWriter w)
    {
        w.Write(Serial);
        w.Write(Age);
        w.Write(tileBounces);
        w.WriteVector2(origin);
        w.WriteVector2(offset);
        w.WriteVector2(aim);
    }
    public override void ReceiveExtraAI(BinaryReader r)
    {
        Serial = r.ReadInt32();
        Age = r.ReadInt32();
        tileBounces = r.ReadInt32();
        origin = r.ReadVector2();
        offset = r.ReadVector2();
        aim = r.ReadVector2();
    }
    public override bool? CanDamage() => Armed && Owner != null ? null : false;
    public override bool? CanCutTiles() => false;
    public override bool TileCollideStyle(ref int width, ref int height, ref bool fallThrough, ref Vector2 hitboxCenterFrac)
    {
        // All released fragments can land on arena platforms, including rolling ones.
        fallThrough = false;
        return true;
    }

    public override bool OnTileCollide(Vector2 oldVelocity)
    {
        bool hitX = Math.Abs(Projectile.velocity.X - oldVelocity.X) > .01f;
        bool hitY = Math.Abs(Projectile.velocity.Y - oldVelocity.Y) > .01f;
        if (!hitX && !hitY) return false;
        if (Motion == ShardMotion.Roll)
        {
            if (hitX) Projectile.velocity.X = -oldVelocity.X * .45f;
            if (hitY) Projectile.velocity.Y = 0f;
            if (hitX && Math.Abs(Projectile.velocity.X) < .8f) return true;
        }
        else if (hitY && oldVelocity.Y > 0f)
        {
            // Explicit skip stones always bounce. The other styles choose a stable
            // outcome, so the client never invents its own random collision path.
            bool canBounce = Motion == ShardMotion.Skip || (Projectile.identity & 1) == 0;
            if (canBounce && tileBounces < 2)
            {
                tileBounces++;
                Projectile.ai[1] = (int)ShardMotion.Skip;
                Projectile.velocity = new Vector2(hitX ? -oldVelocity.X * .58f : oldVelocity.X * .83f,
                    -Math.Clamp(oldVelocity.Y * .56f, 3.2f, 8.8f) * FlightScale);
            }
            else
            {
                Projectile.ai[1] = (int)ShardMotion.Roll;
                float vx = hitX ? -oldVelocity.X * .55f : oldVelocity.X * .84f;
                if (Math.Abs(vx) < 1.6f)
                    vx = (oldVelocity.X < 0f ? -1f : oldVelocity.X > 0f ? 1f : (Projectile.identity & 2) == 0 ? 1f : -1f) * 1.6f;
                Projectile.velocity = new Vector2(vx, 0f);
                // Bound the linger window; do not make old fragments accumulate.
                Projectile.timeLeft = Math.Min(Projectile.timeLeft, 34);
            }
        }
        else
        {
            // A wall/ceiling collision can rebound, but only a finite number of times.
            if (tileBounces >= 2) return true;
            tileBounces++;
            Projectile.ai[1] = (int)ShardMotion.Skip;
            Projectile.velocity = new Vector2(hitX ? -oldVelocity.X * .64f : oldVelocity.X,
                hitY ? -oldVelocity.Y * .42f : oldVelocity.Y);
        }
        Projectile.netUpdate = true;
        return false;
    }

    public override void OnKill(int timeLeft)
    {
        if (Main.dedServ) return;
        for (int i = 0; i < 8; i++)
        {
            Vector2 v = Main.rand.NextVector2Circular(2.2f, 2.0f) - Vector2.UnitY * .65f;
            Dust.NewDustPerfect(Projectile.Center, DustID.Stone, v, 60,
                default, Main.rand.NextFloat(.65f, 1.05f));
        }
        for (int i = 0; i < 3; i++)
            Dust.NewDustPerfect(Projectile.Center, DustID.Smoke, Main.rand.NextVector2Circular(1.1f, 1.1f),
                130, new Color(116, 105, 95), .65f);
    }

    public override void AI()
    {
        var boss = Owner;
        if (boss == null)
        {
            if (Main.netMode != NetmodeID.MultiplayerClient) Projectile.Kill();
            return;
        }
        Age++;
        if (Motion != ShardMotion.Lift)
        {
            Projectile.tileCollide = Age >= 3;
            Projectile.velocity.Y = Math.Min(Projectile.velocity.Y + .46f * FlightScale, 20f * FlightScale);
            if (Motion == ShardMotion.Roll)
            {
                Projectile.velocity.X *= .955f;
                if (Math.Abs(Projectile.velocity.X) < .3f) Projectile.timeLeft = Math.Min(Projectile.timeLeft, 6);
            }
        }
        else if (Suspended)
        {
            float t = Math.Min(1f, Age / (float)Rise);
            Vector2 perch = origin + offset;
            Projectile.velocity = origin + offset * (t * (2 - t)) - Projectile.Center;
            if (Age == Rise && Main.netMode != NetmodeID.MultiplayerClient)
            {
                if (!boss.NPC.HasValidTarget || Collision.SolidCollision(perch - Projectile.Size * .5f, 14, 14))
                {
                    Projectile.Kill();
                    return;
                }
                Player p = Main.player[boss.NPC.target];
                // Snapshot once. No homing after the tell, even if the boss changes targets.
                aim = (p.Center + p.velocity * 9 - perch).SafeNormalize(Vector2.UnitY).RotatedBy(Projectile.ai[2]);
                Projectile.netUpdate = true;
            }
        }
        else
        {
            if (aim == Vector2.Zero)
            {
                // A late aim packet should never create an invisible hit or erase the shot locally.
                if (Main.netMode != NetmodeID.MultiplayerClient) Projectile.Kill();
                else { Age = Release - 1; Projectile.velocity = Vector2.Zero; }
                return;
            }
            Projectile.tileCollide = true;
            Projectile.velocity = aim * (Math.Min(20f, 5f + (Age - Release) * .65f) * FlightScale);
            if (Age == Release && !Main.dedServ)
                SoundEngine.PlaySound(SoundID.Item7 with { Pitch = -.24f, Volume = .38f, MaxInstances = 2 }, Projectile.Center);
        }
        Projectile.rotation += Motion == ShardMotion.Roll ? Projectile.velocity.X / 7f : .12f + Projectile.velocity.X * .019f;
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (Owner == null || Age <= 0) return false;
        SpriteBatch sb = Main.spriteBatch;
        Vector2 at = Projectile.Center - Main.screenPosition;
        float fade = Math.Min(1, Projectile.timeLeft / 8f);
        Color dark = new Color(39, 27, 32) * fade;
        Color ember = new Color(255, 142, 49) * fade;
        Color hot = new Color(255, 242, 185) * fade;
        Texture2D mote = VectorOrdnance.Mote;
        Vector2 last = at;
        for (int i = 0; i < Projectile.oldPos.Length && i < Age; i++)
        {
            if (Projectile.oldPos[i] == Vector2.Zero) break;
            Vector2 prev = Projectile.oldPos[i] + Projectile.Size * .5f - Main.screenPosition;
            if (Vector2.DistanceSquared(last, prev) > 32 * 32) break;
            float k = 1 - i / (float)Projectile.oldPos.Length;
            Vector2 step = last - prev;
            float drift = MathF.Sin((Age - i) * 2.37f + Projectile.identity) * (1 - k);
            Vector2 dust = prev + new Vector2(-step.Y, step.X) * drift;
            sb.Draw(mote, dust, null, new Color(247, 122, 39, 0) * (fade * k * k),
                step.ToRotation(), mote.Size() * .5f, new Vector2(32, 20) * k / mote.Size(), SpriteEffects.None, 0);
            sb.Draw(mote, dust, null, new Color(255, 229, 151, 0) * (fade * k),
                0, mote.Size() * .5f, (5 + 6 * k) / mote.Width, SpriteEffects.None, 0);
            last = prev;
        }
        if (Suspended && aim != Vector2.Zero)
        {
            float t = (Age - Rise) / (float)(Release - Rise);
            Vector2 wing = new(-aim.Y, aim.X);
            Vector2 head = at + aim * (28 + 32 * t);
            VectorOrdnance.Line(sb, at, at + aim * 210, 3, dark * .55f);
            VectorOrdnance.Line(sb, at, at + aim * 210, 1.5f, hot * (.48f + .5f * t));
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 end = head - aim * 11 + wing * (side * 6);
                VectorOrdnance.Line(sb, head, end, 5, dark);
                VectorOrdnance.Line(sb, head, end, 2.5f, ember);
            }
        }
        var tex = Terraria.GameContent.TextureAssets.Projectile[Type].Value;
        var frame = new Rectangle(0, (Projectile.identity & 1) * 14, 14, 14);
        float size = Motion == ShardMotion.Lift ? 1.65f : 1.48f;
        void Stone(float scale, Color c) => sb.Draw(tex, at, frame, c, Projectile.rotation,
            new Vector2(7), size * scale, SpriteEffects.None, 0);
        Stone(1.32f, dark);
        Stone(1.16f, Armed ? hot : ember);
        // The rock texture has a dark border. Light the rim independently of trail length
        // so the stone remains distinct from decorative debris at the top of its arc.
        if (Armed)
        {
            Stone(1.19f, new Color(254, 151, 46, 0) * fade);
            Stone(1.12f, new Color(255, 213, 100, 0) * fade);
        }
        Stone(.93f, Color.White * fade);
        Vector2 axis = Projectile.rotation.ToRotationVector2();
        VectorOrdnance.Line(sb, at - axis * 7, at + axis * 6, 4, ember);
        VectorOrdnance.Line(sb, at - axis * 5, at + axis * 5, 2, hot);
        return false;
    }
}
