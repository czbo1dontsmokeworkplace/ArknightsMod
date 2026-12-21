using ArknightsMod.Content.Items.Weapons.Sniper.Rosmontis;
using ArknightsMod.Players;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.IO;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod.Content.Projectiles.Sniper.Rosmontis;

internal enum RosmontisAttack
{
	Basic,
	ExpandingMind,
	TerminalBlockade,
	MarkedVolley,
	MarkSword
}

public class RosmontisProjectileBase : ModProjectile
{
	private enum State : byte { Ready, Attack, Embedded, Return, Marked }

	internal const string Art = "ArknightsMod/Content/Projectiles/Sniper/Rosmontis/";
	private const float SwordArtTilt = .22f;
	private const int EmbeddedTime = 44;
	private const int ReturnTime = 32;
	private const int TrailLength = 7;
	private readonly Vector2[] trail = new Vector2[TrailLength];
	private int trailCount;
	private State state;
	private int timer;
	private int platformCooldown;
	private ulong nextBurstTick;
	private bool initialized;
	private Vector2 launchVelocity;
	private Vector2 anchor;
	private Vector2 previousCenter;

	internal RosmontisAttack Attack => (RosmontisAttack)(int)Projectile.ai[0];
	internal int MarkSlot => (int)Projectile.ai[1] - 1;
	private int TargetIndex => (int)Projectile.ai[2] - 1;
	private int ReadyTime => Attack switch {
		RosmontisAttack.TerminalBlockade => 38,
		RosmontisAttack.ExpandingMind or RosmontisAttack.MarkSword => 24,
		_ => 32
	};
	internal int ReadyTicks => ReadyTime;
	private bool IsHeavy => Attack == RosmontisAttack.TerminalBlockade;
	private bool IsOwner => Main.myPlayer == Projectile.owner;
	internal bool Marks(NPC npc) => state == State.Marked && TargetIndex == npc.whoAmI;
	public override string Texture => Art + "WeaponInPlayer/Rosmontis Sword1";

	public override void SetDefaults() {
		Projectile.width = 38;
		Projectile.height = 78;
		Projectile.DamageType = DamageClass.Ranged;
		Projectile.friendly = true;
		Projectile.ignoreWater = true;
		Projectile.timeLeft = 360;
		Projectile.extraUpdates = 1;
		Projectile.tileCollide = false;
		Projectile.penetrate = -1;
		Projectile.usesLocalNPCImmunity = true;
		Projectile.localNPCHitCooldown = -1;
		Projectile.netImportant = true;
	}

	public override bool ShouldUpdatePosition() => state == State.Attack;
	public override bool? CanDamage() => state == State.Attack ? null : false;

	public override void AI() {
		if (!initialized) {
			initialized = true;
			launchVelocity = Projectile.velocity;
			previousCenter = Projectile.Center;
			if (Main.netMode == NetmodeID.MultiplayerClient && !IsOwner) {
				var swords = Main.player[Projectile.owner].GetModPlayer<RosmontisModPlayer>();
				swords.AnimateShot(Attack, MarkSlot);
			}
		}

		++timer;
		if (IsOwner && Attack == RosmontisAttack.MarkSword && state != State.Return) {
			Player owner = Main.player[Projectile.owner];
			var skills = owner.GetModPlayer<WeaponPlayer>();
			if (!owner.active || owner.dead || owner.HeldItem.ModItem is not RosmontisSwordShield
				|| !skills.SkillActive || skills.Skill != 2) {
				StartReturn();
				return;
			}
		}

		switch (state) {
			case State.Ready:
				Projectile.rotation = launchVelocity.ToRotation() - MathHelper.PiOver2;
				if (timer >= ReadyTime) {
					releasedWave = false;
					state = State.Attack;
					timer = 0;
					Projectile.velocity = launchVelocity;
					Fly();
				}
				break;
			case State.Attack:
				Fly();
				break;
			case State.Embedded:
				if (timer >= EmbeddedTime)
					StartReturn();
				break;
			case State.Return:
				Projectile.Center = anchor - Direction * (94f * (1f - MathF.Pow(1f - MathHelper.Clamp(timer / (float)ReturnTime, 0, 1), 3)));
				if (timer >= ReturnTime)
					Projectile.Kill();
				break;
			case State.Marked:
				if (TargetIndex >= 0 && TargetIndex < Main.maxNPCs && Main.npc[TargetIndex] is { active: true, life: > 0 } npc) {
					Projectile.Center = npc.Center + anchor;
					Projectile.timeLeft = ReturnTime + 8;
				}
				else
					StartReturn();
				break;
		}
	}

	private Vector2 Direction => (Projectile.rotation + MathHelper.PiOver2).ToRotationVector2();

	private void Fly() {
		if (!Main.dedServ && timer % 2 == 0) {
			for (int i = Math.Min(trailCount, TrailLength - 1); i > 0; i--)
				trail[i] = trail[i - 1];
			trail[0] = Projectile.Center;
			trailCount = Math.Min(trailCount + 1, TrailLength);
		}

		float speed = MathF.Min(Projectile.velocity.Length() * 1.15f, launchVelocity.Length() * 1.65f);
		Projectile.velocity = launchVelocity.SafeNormalize(Vector2.UnitY) * speed;
		previousCenter = Projectile.Center;

		// Check the leading edge across this entire movement step so fast skill shots respect terrain.
		if (platformCooldown > 0)
			platformCooldown--;
		Vector2 bladeSize = new(IsHeavy ? 30 : 14, 70);
		if (!CheckRotatedTileCollision(Projectile.Center, bladeSize, Projectile.rotation, Projectile.velocity,
				out bool platform, out Vector2 contact, out Vector2 collisionCenter))
			return;

		if (platform) {
			if (platformCooldown == 0) {
				SpawnImpact(contact);
				platformCooldown = 15;
			}
			return;
		}

		Projectile.Center = collisionCenter;
		Projectile.velocity = Vector2.Zero;
		state = State.Embedded;
		timer = 0;
		if (IsOwner)
			Projectile.netUpdate = true;
		SpawnImpact(contact);
	}

	private bool releasedWave;

    private void SpawnImpact(Vector2 contact) {
        // One aftershock per sword. An enemy intercepted in flight takes priority over the ground.
        if (releasedWave) return;
        releasedWave = true;
		if (IsOwner)
			Projectile.NewProjectile(Projectile.GetSource_FromAI(), contact, Vector2.Zero,
				ModContent.ProjectileType<RosmontisProjectileExplosionInGround>(), Projectile.damage,
				Projectile.knockBack, Projectile.owner, (int)Attack, Projectile.rotation);
	}

	private void StartReturn() {
		Projectile.ai[2] = 0f;
		anchor = Projectile.Center;
		Projectile.velocity = Vector2.Zero;
		state = State.Return;
		timer = 0;
		Projectile.timeLeft = ReturnTime + 2;
		if (IsOwner)
			Projectile.netUpdate = true;
	}

	public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
		if (state != State.Attack)
			return false;

		Vector2 direction = Direction;
		float contact = 0;
		return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(),
			previousCenter - direction * 24f, Projectile.Center + direction * 34f,
			IsHeavy ? 31f : 13f, ref contact);
	}

	public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
		if (Attack != RosmontisAttack.MarkSword) {
			SpawnImpact(target.Center);
			RosmontisModPlayer.TriggerMarkedBurst(Projectile, target, Attack);
			return;
		}
		if (state != State.Attack || target.life <= 0 || !IsOwner
			|| Main.player[Projectile.owner].GetModPlayer<RosmontisModPlayer>().HasMark(target))
			return;

		Projectile.ai[2] = target.whoAmI + 1;
		anchor = Projectile.Center - target.Center;
		Projectile.velocity = Vector2.Zero;
		state = State.Marked;
		timer = 0;
		Projectile.netUpdate = true;
	}

	internal void Burst(Projectile shot, NPC target) {
		if (Main.GameUpdateCount < nextBurstTick)
			return;

		nextBurstTick = Main.GameUpdateCount + 9;
		Projectile.NewProjectile(shot.GetSource_OnHit(target), target.Center, Vector2.Zero,
			ModContent.ProjectileType<RosmontisProjectileExplosionInAir>(), shot.damage,
			shot.knockBack, shot.owner);
	}

	public override void OnKill(int timeLeft) {
		if (MarkSlot >= 0)
			Main.player[Projectile.owner].GetModPlayer<RosmontisModPlayer>().ReleaseMark(MarkSlot);
	}

	public override void SendExtraAI(BinaryWriter writer) {
		writer.Write((byte)state);
		writer.Write(timer);
		writer.WriteVector2(launchVelocity);
		writer.WriteVector2(anchor);
		writer.Write(Projectile.rotation);
	}

	public override void ReceiveExtraAI(BinaryReader reader) {
		state = (State)reader.ReadByte();
		timer = reader.ReadInt32();
		Vector2 velocity = reader.ReadVector2();
		if (velocity.LengthSquared() > 0f)
			launchVelocity = velocity;
		anchor = reader.ReadVector2();
		Projectile.rotation = reader.ReadSingle();
		if (state != State.Ready)
			initialized = true;
	}

	public override bool PreDraw(ref Color lightColor) {
		if (global::ArknightsMod.Content.OperatorSupport.OperatorWeaponRuntime.Performance(Projectile.owner) != null) {
            float visibility = state == State.Ready ? MathHelper.SmoothStep(0f,1f,timer/(float)(ReadyTime-5))
                : state == State.Return ? 1f-timer/(float)ReturnTime : 1f;
            global::ArknightsMod.Content.OperatorSupport.AdvancedPlate.Draw(Projectile, IsHeavy, MarkSlot,
                visibility, state == State.Ready, state == State.Attack, trail, trailCount);
            if (state == State.Marked)
                RosmontisImpactVisuals.DrawMark(Projectile.Center-Main.screenPosition, RosmontisImpactVisuals.EnergyColor(Attack), timer);
            return false;
        }
        bool numberedSword = !IsHeavy;
		string art = IsHeavy ? "RosmontisProjectile_Skill2"
			: MarkSlot == 1 ? "WeaponInPlayer/Rosmontis Sword2" : "WeaponInPlayer/Rosmontis Sword1";
		Texture2D texture = ModContent.Request<Texture2D>(Art + art).Value;
		Texture2D glow = ModContent.Request<Texture2D>(Art + art + "_Glow").Value;
		float rotation = Projectile.rotation - (numberedSword ? (MarkSlot == 1 ? -SwordArtTilt : SwordArtTilt) : 0f);
		float opacity = state switch {
			State.Ready => MathHelper.SmoothStep(0f, 1f, timer / (float)(ReadyTime - 5)),
			State.Return => 1f - timer / (float)ReturnTime,
			_ => 1f
		};
		Color energy = RosmontisImpactVisuals.EnergyColor(Attack);
		Vector2 center = Projectile.Center - Main.screenPosition;

		if (state == State.Ready)
			RosmontisImpactVisuals.DrawCharge(center, Direction, energy, opacity, IsHeavy);
		if (state == State.Attack) {
			Texture2D afterimage = IsHeavy ? ModContent.Request<Texture2D>(Art + "RosmontisHeavyAfterimage").Value : texture;
			for (int i = trailCount - 1; i >= 0; i--) {
				float fade = (1f - i / (float)TrailLength) * (IsHeavy ? .28f : .16f);
				Main.EntitySpriteDraw(afterimage, trail[i] - Main.screenPosition, null, RosmontisImpactVisuals.Additive(energy, fade),
					rotation, afterimage.Size() * .5f, 1f, SpriteEffects.None);
			}
		}
		Main.EntitySpriteDraw(texture, center, null, Color.Lerp(lightColor, Color.White, .3f) * opacity,
			rotation, texture.Size() * .5f, 1f, SpriteEffects.None);
		Main.EntitySpriteDraw(glow, center, null, RosmontisImpactVisuals.Additive(energy, opacity * .8f),
			rotation, texture.Size() * .5f, 1f, SpriteEffects.None);
		if (state == State.Marked)
			RosmontisImpactVisuals.DrawMark(center, energy, timer);

		return false;
	}

	#region 碰撞检测

	private static bool CheckRotatedTileCollision(Vector2 center, Vector2 size, float rotation, Vector2 velocity, out bool isPlatform, out Vector2 collisionPoint, out Vector2 collisionCenter)
	{
		collisionCenter = center;
		isPlatform = false;
		collisionPoint = center;

		if (CheckRotatedTileCollisionAtPosition(
				center, size, rotation, velocity,
				out isPlatform, out collisionPoint))
			return true;

		if (velocity.LengthSquared() <= 0.0001f)
			return false;

		int sampleCount = Math.Clamp(
			(int)MathF.Ceiling(velocity.Length() / 2f), 4, 32);
		float previousT = 0f;
		float hitT = 1f;
		bool found = false;
		bool sampledPlatform = false;
		Vector2 sampledPoint = center;

		for (int i = 1; i <= sampleCount; i++) {
			float t = i / (float)sampleCount;
			Vector2 sampleCenter = center + velocity * t;
			if (!CheckRotatedTileCollisionAtPosition(
					sampleCenter, size, rotation, velocity,
					out sampledPlatform, out sampledPoint)) {
				previousT = t;
				continue;
			}

			hitT = t;
			found = true;
			break;
		}

		if (!found)
			return false;

		for (int i = 0; i < 10; i++) {
			float middleT = (previousT + hitT) * 0.5f;
			Vector2 middleCenter = center + velocity * middleT;
			if (CheckRotatedTileCollisionAtPosition(
					middleCenter, size, rotation, velocity,
					out sampledPlatform, out sampledPoint))
				hitT = middleT;
			else
				previousT = middleT;
		}

		collisionCenter = center + velocity * hitT;
		if (CheckRotatedTileCollisionAtPosition(
				collisionCenter, size, rotation, velocity,
				out isPlatform, out collisionPoint))
			return true;

		isPlatform = sampledPlatform;
		collisionPoint = sampledPoint;
		return true;
	}

	private static bool CheckRotatedTileCollisionAtPosition(Vector2 center, Vector2 size, float rotation, Vector2 velocity, out bool isPlatform, out Vector2 collisionPoint)
	{
		Vector2 halfSize = size * 0.5f;
		float cos = MathF.Cos(rotation);
		float sin = MathF.Sin(rotation);

		Vector2 axisX = new(cos, sin);
		Vector2 axisY = new(-sin, cos);

		float boundHalfWidth =
			MathF.Abs(axisX.X) * halfSize.X +
			MathF.Abs(axisY.X) * halfSize.Y;
		float boundHalfHeight =
			MathF.Abs(axisX.Y) * halfSize.X +
			MathF.Abs(axisY.Y) * halfSize.Y;

		int minTileX = Math.Clamp(
			(int)MathF.Floor((center.X - boundHalfWidth) / 16f),
			0,
			Main.maxTilesX - 1);
		int maxTileX = Math.Clamp(
			(int)MathF.Floor((center.X + boundHalfWidth) / 16f),
			0,
			Main.maxTilesX - 1);
		int minTileY = Math.Clamp(
			(int)MathF.Floor((center.Y - boundHalfHeight) / 16f),
			0,
			Main.maxTilesY - 1);
		int maxTileY = Math.Clamp(
			(int)MathF.Floor((center.Y + boundHalfHeight) / 16f),
			0,
			Main.maxTilesY - 1);

		isPlatform = false;
		collisionPoint = center;
		bool found = false;
		float lowestY = float.MinValue;

		for (int tileX = minTileX; tileX <= maxTileX; tileX++) {
			for (int tileY = minTileY; tileY <= maxTileY; tileY++) {
				Tile tile = Framing.GetTileSafely(tileX, tileY);
				if (!tile.HasUnactuatedTile)
					continue;

				ushort tileType = tile.TileType;
				bool tileIsPlatform =
					TileID.Sets.Platforms[tileType] ||
					Main.tileSolidTop[tileType];
				bool tileIsSolidBlock =
					Main.tileSolid[tileType] && !tileIsPlatform;

				if (!tileIsPlatform && !tileIsSolidBlock)
					continue;

				// 平台只接受从上方朝下的碰撞；完整方块支持四个方向。
				if (tileIsPlatform && velocity.Y <= 0f)
					continue;

				Rectangle tileBounds = new(
					tileX * 16,
					tileY * 16,
					16,
					tileIsPlatform ? 4 : 16);

				if (!RotatedRectangleIntersectsAabb(
						center, halfSize, axisX, axisY, tileBounds))
					continue;

				Vector2 point;
				bool hasPoint;
				if (tileIsPlatform) {
					// 平台只使用顶部碰撞平面，不把平台的侧面或底面当作碰撞。
					hasPoint = TryGetHorizontalPlaneContactPoint(
							center, halfSize, axisX, axisY,
							tileBounds.Left, tileBounds.Right,
							tileBounds.Top, out point);
				}
				else {
					// 完整方块直接求 OBB 与 16x16 AABB 的实际边界交点，
					// 不再根据速度主轴猜测碰撞面。
					hasPoint = TryGetLowestAabbContactPoint(
							center, halfSize, axisX, axisY,
							tileBounds, out point);
				}

				if (!hasPoint)
					continue;

				// Terraria 世界坐标中 Y 越大越靠下。
				if (!found || (isPlatform && !tileIsPlatform) || (isPlatform == tileIsPlatform && point.Y > lowestY)) {
					found = true;
					lowestY = point.Y;
					collisionPoint = point;
					isPlatform = tileIsPlatform;
				}
			}
		}

		return found;
	}

	private static bool TryGetLowestAabbContactPoint(Vector2 center, Vector2 halfSize, Vector2 axisX, Vector2 axisY, Rectangle aabb, out Vector2 point)
	{
		Span<Vector2> obb = stackalloc Vector2[4];
		GetRotatedRectangleCorners(center, halfSize, axisX, axisY, obb);
		Span<Vector2> box = stackalloc Vector2[] {
			new(aabb.Left, aabb.Top),
			new(aabb.Right, aabb.Top),
			new(aabb.Right, aabb.Bottom),
			new(aabb.Left, aabb.Bottom)
		};
		Span<Vector2> contacts = stackalloc Vector2[24];
		int contactCount = 0;

		// OBB 边和方块边的交点。
		for (int i = 0; i < 4; i++) {
			Vector2 a = obb[i];
			Vector2 b = obb[(i + 1) % 4];
			for (int j = 0; j < 4; j++) {
				if (TryGetSegmentIntersection(
						a, b, box[j], box[(j + 1) % 4], out Vector2 hit))
					contacts[contactCount++] = hit;
			}
		}

		// 一个图形完全包含另一个图形时没有边交点，需要补充顶点。
		for (int i = 0; i < 4; i++) {
			if (PointInAabb(obb[i], aabb))
				contacts[contactCount++] = obb[i];
			if (PointInObb(box[i], center, halfSize, axisX, axisY))
				contacts[contactCount++] = box[i];
		}

		if (contactCount == 0) {
			point = default;
			return false;
		}

		point = contacts[0];
		for (int i = 1; i < contactCount; i++) {
			if (contacts[i].Y > point.Y)
				point = contacts[i];
		}
		return true;
	}

	private static bool TryGetSegmentIntersection(Vector2 a, Vector2 b, Vector2 c, Vector2 d, out Vector2 point)
	{
		Vector2 r = b - a;
		Vector2 s = d - c;
		float denominator = Cross(r, s);
		Vector2 cMinusA = c - a;

		if (MathF.Abs(denominator) < 0.0001f) {
			if (MathF.Abs(Cross(cMinusA, r)) >= 0.0001f) {
				point = default;
				return false;
			}

			if (PointOnSegment(a, c, d)) { point = a; return true; }
			if (PointOnSegment(b, c, d)) { point = b; return true; }
			if (PointOnSegment(c, a, b)) { point = c; return true; }
			if (PointOnSegment(d, a, b)) { point = d; return true; }
			point = default;
			return false;
		}

		float t = Cross(cMinusA, s) / denominator;
		float u = Cross(cMinusA, r) / denominator;
		if (t < -0.0001f || t > 1.0001f || u < -0.0001f || u > 1.0001f) {
			point = default;
			return false;
		}

		point = a + r * MathHelper.Clamp(t, 0f, 1f);
		return true;
	}

	private static bool PointOnSegment(Vector2 point, Vector2 start, Vector2 end)
	{
		return point.X >= MathF.Min(start.X, end.X) - 0.0001f &&
			point.X <= MathF.Max(start.X, end.X) + 0.0001f &&
			point.Y >= MathF.Min(start.Y, end.Y) - 0.0001f &&
			point.Y <= MathF.Max(start.Y, end.Y) + 0.0001f;
	}

	private static bool PointInAabb(Vector2 point, Rectangle aabb)
	{
		return point.X >= aabb.Left - 0.0001f &&
			point.X <= aabb.Right + 0.0001f &&
			point.Y >= aabb.Top - 0.0001f &&
			point.Y <= aabb.Bottom + 0.0001f;
	}

	private static bool PointInObb(Vector2 point, Vector2 center, Vector2 halfSize, Vector2 axisX, Vector2 axisY)
	{
		Vector2 delta = point - center;
		return MathF.Abs(Vector2.Dot(delta, axisX)) <= halfSize.X + 0.0001f &&
			MathF.Abs(Vector2.Dot(delta, axisY)) <= halfSize.Y + 0.0001f;
	}

	private static float Cross(Vector2 a, Vector2 b)
	{
		return a.X * b.Y - a.Y * b.X;
	}

	private static bool TryGetHorizontalPlaneContactPoint(Vector2 center, Vector2 halfSize, Vector2 axisX, Vector2 axisY,
		float minX, float maxX, float planeY, out Vector2 point)
	{
		Span<Vector2> corners = stackalloc Vector2[4];
		GetRotatedRectangleCorners(center, halfSize, axisX, axisY, corners);
		float lower = float.PositiveInfinity;
		float upper = float.NegativeInfinity;
		for (int i = 0; i < corners.Length; i++) {
			Vector2 a = corners[i];
			Vector2 b = corners[(i + 1) % corners.Length];
			float dy = b.Y - a.Y;
			if (MathF.Abs(dy) < .0001f) {
				if (MathF.Abs(a.Y - planeY) <= .0001f) {
					lower = MathF.Min(lower, MathF.Min(a.X, b.X));
					upper = MathF.Max(upper, MathF.Max(a.X, b.X));
				}
				continue;
			}

			float t = (planeY - a.Y) / dy;
			if (t >= 0f && t <= 1f) {
				float x = MathHelper.Lerp(a.X, b.X, t);
				lower = MathF.Min(lower, x);
				upper = MathF.Max(upper, x);
			}
		}

		lower = MathF.Max(minX, lower);
		upper = MathF.Min(maxX, upper);
		point = lower <= upper + .0001f ? new Vector2((lower + upper) * .5f, planeY) : default;
		return lower <= upper + .0001f;
	}

	private static void GetRotatedRectangleCorners(Vector2 center, Vector2 halfSize, Vector2 axisX, Vector2 axisY,
		Span<Vector2> corners)
	{
		Vector2 x = axisX * halfSize.X;
		Vector2 y = axisY * halfSize.Y;
		corners[0] = center - x - y;
		corners[1] = center + x - y;
		corners[2] = center + x + y;
		corners[3] = center - x + y;
	}

	private static bool RotatedRectangleIntersectsAabb(Vector2 rotatedCenter, Vector2 rotatedHalfSize, Vector2 rotatedAxisX, Vector2 rotatedAxisY, Rectangle rectangle)
	{
		Vector2 rectangleCenter = rectangle.Center.ToVector2();

		Vector2 rectangleHalfSize = new(
			rectangle.Width * 0.5f,
			rectangle.Height * 0.5f
		);

		Vector2 centerDelta =
			rectangleCenter - rotatedCenter;

		float absAxisXX = MathF.Abs(rotatedAxisX.X);
		float absAxisXY = MathF.Abs(rotatedAxisX.Y);
		float absAxisYX = MathF.Abs(rotatedAxisY.X);
		float absAxisYY = MathF.Abs(rotatedAxisY.Y);

		// 检查旋转矩形局部 X 轴
		float distanceOnRotatedX =
			MathF.Abs(Vector2.Dot(centerDelta, rotatedAxisX));

		float rectangleRadiusOnRotatedX =
			rectangleHalfSize.X * absAxisXX +
			rectangleHalfSize.Y * absAxisXY;

		if (distanceOnRotatedX >
		    rotatedHalfSize.X + rectangleRadiusOnRotatedX) {
			return false;
		}

		// 检查旋转矩形局部 Y 轴
		float distanceOnRotatedY =
			MathF.Abs(Vector2.Dot(centerDelta, rotatedAxisY));

		float rectangleRadiusOnRotatedY =
			rectangleHalfSize.X * absAxisYX +
			rectangleHalfSize.Y * absAxisYY;

		if (distanceOnRotatedY >
		    rotatedHalfSize.Y + rectangleRadiusOnRotatedY) {
			return false;
		}

		// 检查世界 X 轴
		float rotatedRadiusOnWorldX =
			rotatedHalfSize.X * absAxisXX +
			rotatedHalfSize.Y * absAxisYX;

		if (MathF.Abs(centerDelta.X) >
		    rectangleHalfSize.X + rotatedRadiusOnWorldX) {
			return false;
		}

		// 检查世界 Y 轴
		float rotatedRadiusOnWorldY =
			rotatedHalfSize.X * absAxisXY +
			rotatedHalfSize.Y * absAxisYY;

		if (MathF.Abs(centerDelta.Y) >
		    rectangleHalfSize.Y + rotatedRadiusOnWorldY) {
			return false;
		}

		return true;
	}

	#endregion
	}
