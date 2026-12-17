using ArknightsMod.Assets.Effects;
using ArknightsMod.Content.Items;
using ArknightsMod.Content.Items.Weapons;
using ArknightsMod.Content.NPCs.Friendly;
using ArknightsMod.Content.Players;
using ArknightsMod.Content.Tiles.Infrastructure.ReceptionRoom;
using ArknightsMod.Systems;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using System.IO;
using Terraria;
using Terraria.GameContent.UI;
using Terraria.Graphics.Effects;
using Terraria.Graphics.Shaders;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArknightsMod
{
	public class ArknightsMod : Mod
	{
		public static int OrundumCurrencyId;
		public static int OriginiumIngotCurrencyId;
		internal Closure.AOSystem CurrentAO;
		/// <summary>
		/// 空材质
		/// </summary>
		/// 
		public const string noTexture = "ArknightsMod/Assets/null";

		/// <summary>
		/// 音效目录
		/// </summary>
		public const string PathSoundCommon = "ArknightsMod/Assets/Sound/";
		public const string PathProjectileExclusives = "ArknightsMod/Content/Projectiles/";
		public static Asset<Effect> IACTSW;//冲击波涟漪效果shader（如IACT）
		public static Asset<Effect> AACTTP;//缩小效果shader（AACT传送）
		public static Asset<Effect> AACTOC;//变色效果shader（AACT）
		public static Asset<Effect> AACTOC2;//反色效果shader（AACT转阶段）
		public static Asset<Effect> LightRing;//光环shader（AACT二阶段）
		public static Asset<Effect> CollapsedExplosionPart1;//坍缩爆炸效果（内核）（AACT二阶段）
		public static Asset<Effect> CollapsedExplosionPart2;//坍缩爆炸效果（描边）（AACT二阶段）
		public static Asset<Effect> AACTSTG3RBFence;//红蓝光栅效果（AACT三阶段）
		public static Asset<Effect> AACTSTG3RBNoise;//红蓝噪声效果（AACT三阶段）
		public static Asset<Effect> FNTwistedRing;//霜星限制阈（扭曲环效果）
		public static Asset<Effect> LavaExplosionShaderEffect;//炎熔的爆炸效果
		public static Asset<Effect> LupineKnifeLight;//狼之绯刀光（顶点 trail 着色器，非屏幕滤镜）
		public static Asset<Effect> ReedFlameTrail;//焰影苇草火焰拖尾（顶点 trail 着色器，非屏幕滤镜）
		public static Asset<Effect> WShockwaveEffect;//W 爆炸冲击波
		public static Asset<Effect> WBattleSkyEffect;//W 战天空（Far/Near 两个 technique，WBattleSky.Draw 使用）
		public static Asset<Effect> PramanixPixelTrail;
		public const string AssetPath = "ArknightsMod/Sound/";

		public override void Load() {
			// 热键必须在这里注册：KeybindLoader 只认 Mod.Load() 期间的注册，
			// 放在 ModSystem.Load() 里不会生效（详见 ArknightsKeybinds 的注释）。
			Content.ArknightsKeybinds.Register(this);
			UpgradeItemBase.LoadLevelData(this);
			UpgradeWeaponBase.LoadSkillData(this);
			// Registers a new custom currency
			OrundumCurrencyId = CustomCurrencyManager.RegisterCurrency(new Content.Currencies.OrundumCurrency(ModContent.ItemType<Orundum>(), 9999L, "Mods.ArknightsMod.Currencies.OrundumCurrency"));
			OriginiumIngotCurrencyId = CustomCurrencyManager.RegisterCurrency(new Content.Currencies.OriginiumIngotCurrency(ModContent.ItemType<OriginiumIngot>(), 9999L));
			//shader
			if (!Main.dedServ) {
				IACTSW = ModContent.Request<Effect>("ArknightsMod/Assets/Effects/IACTSW", ReLogic.Content.AssetRequestMode.ImmediateLoad);
				Filters.Scene["IACTSW"] = new Filter(new ScreenShaderData(IACTSW, "IACTSW"), EffectPriority.VeryHigh);
				Filters.Scene["IACTSW"].Load();

				AACTTP = ModContent.Request<Effect>("ArknightsMod/Assets/Effects/AACTTP", ReLogic.Content.AssetRequestMode.ImmediateLoad);
				Filters.Scene["AACTTP"] = new Filter(new ScreenShaderData(AACTTP, "AACTTP"), EffectPriority.VeryHigh);
				Filters.Scene["AACTTP"].Load();

				AACTOC = ModContent.Request<Effect>("ArknightsMod/Assets/Effects/AACTOC", ReLogic.Content.AssetRequestMode.ImmediateLoad);
				Filters.Scene["AACTOC"] = new Filter(new ScreenShaderData(AACTOC, "AACTOC"), EffectPriority.VeryHigh);
				Filters.Scene["AACTOC"].Load();

				AACTOC2 = ModContent.Request<Effect>("ArknightsMod/Assets/Effects/AACTOC2", ReLogic.Content.AssetRequestMode.ImmediateLoad);
				Filters.Scene["AACTOC2"] = new Filter(new ScreenShaderData(AACTOC2, "AACTOC2"), EffectPriority.VeryHigh);
				Filters.Scene["AACTOC2"].Load();

				LightRing = ModContent.Request<Effect>("ArknightsMod/Assets/Effects/LightRing", ReLogic.Content.AssetRequestMode.ImmediateLoad);
				Filters.Scene["LightRing"] = new Filter(new ScreenShaderData(LightRing, "LightRing"), EffectPriority.VeryHigh);
				Filters.Scene["LightRing"].Load();

				CollapsedExplosionPart1 = ModContent.Request<Effect>("ArknightsMod/Assets/Effects/CollapsedExplosionPart1", ReLogic.Content.AssetRequestMode.ImmediateLoad);
				Filters.Scene["CollapsedExplosionPart1"] = new Filter(new ScreenShaderData(CollapsedExplosionPart1, "CollapsedExplosionPart1"), EffectPriority.VeryHigh);
				Filters.Scene["CollapsedExplosionPart1"].Load();

				CollapsedExplosionPart2 = ModContent.Request<Effect>("ArknightsMod/Assets/Effects/CollapsedExplosionPart2", ReLogic.Content.AssetRequestMode.ImmediateLoad);
				Filters.Scene["CollapsedExplosionPart2"] = new Filter(new ScreenShaderData(CollapsedExplosionPart2, "CollapsedExplosionPart2"), EffectPriority.VeryHigh);
				Filters.Scene["CollapsedExplosionPart2"].Load();

				AACTSTG3RBFence = ModContent.Request<Effect>("ArknightsMod/Assets/Effects/AACTSTG3RBFence", ReLogic.Content.AssetRequestMode.ImmediateLoad);
				Filters.Scene["AACTSTG3RBFence"] = new Filter(new ScreenShaderData(AACTSTG3RBFence, "AACTSTG3RBFence"), EffectPriority.VeryHigh);
				Filters.Scene["AACTSTG3RBFence"].Load();

				AACTSTG3RBNoise = ModContent.Request<Effect>("ArknightsMod/Assets/Effects/AACTSTG3RBNoise", ReLogic.Content.AssetRequestMode.ImmediateLoad);
				Filters.Scene["AACTSTG3RBNoise"] = new Filter(new ScreenShaderData(AACTSTG3RBNoise, "AACTSTG3RBNoise"), EffectPriority.VeryHigh);
				Filters.Scene["AACTSTG3RBNoise"].Load();

				FNTwistedRing = ModContent.Request<Effect>("ArknightsMod/Assets/Effects/FNTwistedRing", ReLogic.Content.AssetRequestMode.ImmediateLoad);
				Filters.Scene["FNTwistedRing"] = new Filter(new ScreenShaderData(FNTwistedRing, "FNTwistedRing"), EffectPriority.VeryHigh);
				Filters.Scene["FNTwistedRing"].Load();

				LavaExplosionShaderEffect = ModContent.Request<Effect>("ArknightsMod/Assets/Effects/LavaExplosionShaderEffect", ReLogic.Content.AssetRequestMode.ImmediateLoad);
				Filters.Scene["LavaExplosionShaderEffect"] = new Filter(new ScreenShaderData(LavaExplosionShaderEffect, "LavaExplosionShaderEffect"), EffectPriority.VeryHigh);
				Filters.Scene["LavaExplosionShaderEffect"].Load();

				// 狼之绯刀光：直接作用于顶点图元，不注册为屏幕滤镜
				LupineKnifeLight = ModContent.Request<Effect>("ArknightsMod/Assets/Effects/LupineKnifeLight", ReLogic.Content.AssetRequestMode.ImmediateLoad);

				// 焰影苇草火焰拖尾：同样直接作用于顶点图元
				ReedFlameTrail = ModContent.Request<Effect>("ArknightsMod/Assets/Effects/ReedFlameTrail", ReLogic.Content.AssetRequestMode.ImmediateLoad);

				// W 爆炸冲击波（实体着色器，WExplosion.PreDraw 使用）；加载失败时退化为纯粒子爆炸
				if (!ModContent.RequestIfExists<Effect>("ArknightsMod/Assets/Effects/WShockwave", out WShockwaveEffect, ReLogic.Content.AssetRequestMode.ImmediateLoad)) {
					WShockwaveEffect = null;
					Logger.Warn("未找到着色器资源 WShockwave，W 爆炸退化为纯粒子表现。");
				}

				// W 战天空（程序化硝烟天穹）；加载失败时退化为旧的像素绘制
				if (!ModContent.RequestIfExists<Effect>("ArknightsMod/Assets/Effects/WBattleSky", out WBattleSkyEffect, ReLogic.Content.AssetRequestMode.ImmediateLoad)) {
					WBattleSkyEffect = null;
					Logger.Warn("未找到着色器资源 WBattleSky，W 战天空退化为像素绘制。");
				}

				const string pixelTrailPath = "ArknightsMod/Assets/Effects/PixelTrail";
				try {
					if (!ModContent.HasAsset(pixelTrailPath)) {
						Logger.Warn($"未找到着色器资源 {pixelTrailPath}（请确认 Assets/Effects/PixelTrail.fx 已参与构建）。初雪雪花拖尾已禁用。");
						PramanixPixelTrail = null;
					}
					else if (!ModContent.RequestIfExists<Effect>(pixelTrailPath, out Asset<Effect> pixelTrailFx, AssetRequestMode.ImmediateLoad)) {
						PramanixPixelTrail = null;
					}
					else {
						PramanixPixelTrail = pixelTrailFx;
					}
				}
				catch (Exception ex) {
					Logger.Error($"加载 PixelTrail 失败。初雪雪花拖尾将不可用。{ex.Message}");
					PramanixPixelTrail = null;
				}
			}
			// W 战场景：天空与滤镜必须注册在同一个键上——Player.ManageSpecialBiomeVisuals 里
			// 只有 SkyManager/Overlays 那两行做了 null 检查，Filters.Scene[key].IsActive() 没有，
			// 少注册滤镜就会在进入场景时 NullReferenceException（参照 CWR MachineSky 的成对注册）。
			if (!Main.dedServ) {
				Filters.Scene["AshStorm"] = new Filter(new ScreenShaderData("FilterAsh").UseColor(1f, 0.8f, 0.5f), EffectPriority.High);
				LoadClient();
				SkyManager.Instance["ArknightsMod:UnionInvadeSky"] = new UnionInvadeSky();
				SkyManager.Instance[Content.NPCs.Enemy.W.WBattleVisuals.SkyKey] = new Content.NPCs.Enemy.W.WBattleSky();
				Filters.Scene[Content.NPCs.Enemy.W.WBattleVisuals.SkyKey] = new Filter(
					new ScreenShaderData("FilterMiniTower")
						.UseColor(Content.NPCs.Enemy.W.WBattleVisuals.FilterBaseColor)
						.UseOpacity(0f), // 每帧由 WBattleVisuals 按硝烟浓度改写
					EffectPriority.High);
			}

			MusicLoader.AddMusic(this, "Assets/OriginalMusic/AACTintro");
			MusicLoader.AddMusic(this, "Assets/OriginalMusic/AACTloop");
		}

		public override void Unload() {
			// 静态字段在模组卸载/重载时不会自动清空，留着会指向上一次加载的实例
			Content.ArknightsKeybinds.Unregister();
		}

		public static Texture2D UnionInvadeSkyTexture { get; private set; }

		private void LoadClient() {
			// 强制立即加载天空纹理（仿照灾厄）
			UnionInvadeSkyTexture = ModContent.Request<Texture2D>(
				"ArknightsMod/Content/Events/UnionInvadeSky",
				AssetRequestMode.ImmediateLoad
			).Value;

			// 调试验证
			if (UnionInvadeSkyTexture == null || UnionInvadeSkyTexture.IsDisposed)
				Logger.Error("天空纹理加载失败！");
		}

		// Optional direct-healing integration. The caller supplies the actual source,
		// recipient and restored life, rather than a generic Heal() notification.
		public override object Call(params object[] args) {
			if (args.Length == 2 && args[0] is string artsStat && artsStat == "GetArtsPenetration"
				&& args[1] is Terraria.Player artsPlayer)
				return artsPlayer.GetModPlayer<Players.MujicaPlayer>().ArtsPenetration;
			if (args.Length == 2 && args[0] is string incomingStat && incomingStat == "GetIncomingHealingBonus"
				&& args[1] is Terraria.Player statPlayer)
				return statPlayer.GetModPlayer<Players.IncomingHealingPlayer>().Multiplier - 1f;
			if (args.Length == 3 && args[0] is string incomingCommand && args[1] is Terraria.Player recipient && args[2] is int incomingAmount) {
				if (incomingCommand == "ModifyIncomingHeal") return recipient.GetModPlayer<global::ArknightsMod.Players.IncomingHealingPlayer>().Modify(incomingAmount);
				if (incomingCommand == "HealFinal") { recipient.GetModPlayer<global::ArknightsMod.Players.IncomingHealingPlayer>().HealFinal(incomingAmount); return true; }
			}
			if (args.Length == 2 && args[0] is string dodgeCommand && dodgeCommand == "GetDodgeStats"
				&& args[1] is Terraria.Player dodgePlayer)
				return dodgePlayer.GetModPlayer<Players.DodgePlayer>().Snapshot();
			if (args.Length == 3 && args[0] is string healCommand && healCommand == "ModifyOutgoingHeal"
				&& args[1] is Terraria.Player sourcePlayer && args[2] is int baseHeal)
				return Content.Items.Armor.Defender.Spot.SpotHealingHelper.ModifyOutgoingHeal(sourcePlayer, baseHeal);
			if (args.Length == 5 && args[0] is string command && command == "NotifyDirectHeal"
				&& args[1] is Terraria.Player healer && args[2] is Terraria.Player patient
				&& args[3] is int actualAmount && args[4] is string source)
				return Content.Items.Armor.DirectHealingEffects.NotifyExternalHeal(healer, patient, actualAmount, source);
			return base.Call(args);
		}

		public override void HandlePacket(BinaryReader reader, int whoAmI) {
			short id = reader.ReadInt16();
			switch ((ArkMessageID)id) {
                case ArkMessageID.NianForge:
                    NianForge.Receive(reader, whoAmI);
                    break;
                case ArkMessageID.BossProgress:
                    Content.Items.Developer.BossProgress.BossProgressLockSystem.HandleRequest(reader, whoAmI);
                    break;
                case ArkMessageID.AstesiaChart:
                    global::ArknightsMod.Content.Astrology.AstesiaRecords.Receive(reader, whoAmI);
                    break;
                case ArkMessageID.CrazelyseonReaver:
                    global::ArknightsMod.Content.Items.BossArsenal.Crazelyseon.CrazelyseonReaverNet.Receive(reader, whoAmI);
                    break;
                case ArkMessageID.ManticoreStealth:
                    Content.Items.Armor.Specialist.Manticore.ManticoreSetPlayer.Receive(reader, whoAmI);
                    break;
                case ArkMessageID.OperatorAmmoConsumed:
                    Content.Items.Armor.OperatorAmmoConsumeHelper.Receive(reader, whoAmI);
                    break;
                case ArkMessageID.IsharmlaDrifterImpact:
                    Content.NPCs.Enemy.Isharmla.IsharmlaDrifter.ReceiveImpact(reader, whoAmI);
                    break;
                case ArkMessageID.UlpianusKillStacks:
                    Content.Items.Armor.Guard.Ulpianus.UlpianusSetPlayer.ReceiveStacks(reader);
                    break;
                case ArkMessageID.MujicaFever:
                    Systems.Gameplay.MujicaFeverSystem.Receive(reader, whoAmI);
                    break;
                case ArkMessageID.LapplandSilenceRequest:
                    Content.Items.Armor.Guard.Lappland.LapplandSetPlayer.ReceiveSilenceRequest(reader, whoAmI);
                    break;
                case ArkMessageID.CrusherHit:
                    global::ArknightsMod.Content.Projectiles.Guard.Crusher.CrusherCombatNet.Receive(reader, whoAmI);
                    break;
                case ArkMessageID.DefenderRouteHit:
                    global::ArknightsMod.Content.Projectiles.Defender.DefenderRouteCombatNet.Receive(reader, whoAmI);
                    break;
                case ArkMessageID.TalulahHit:
                    global::ArknightsMod.Content.Projectiles.Guard.Talulah.TalulahHitNet.Receive(reader, whoAmI);
                    break;
                case ArkMessageID.EvolutionCrashCapture:
                    global::ArknightsMod.Content.NPCs.Enemy.Evolution.EvolutionCrashPlayer.ReceiveCapture(reader, whoAmI);
                    break;
                case ArkMessageID.MedicalTreatmentState:
                    global::ArknightsMod.Content.Items.Weapons.Medic.MedicalTreatmentPlayer.Receive(reader);
                    break;
                case ArkMessageID.KaltsitRecoveryGrant:
                    KaltsitRecovery.Receive(reader);
                    break;
                case ArkMessageID.MedicHealingGrant:
                    global::ArknightsMod.Content.Items.Weapons.Medic.MedicHealingNet.Receive(reader);
                    break;
                case ArkMessageID.SpotHealDodgeGrant:
                    global::ArknightsMod.Content.Items.Armor.Defender.Spot.SpotHealingHelper.ReceiveGrant(reader);
                    break;
                case ArkMessageID.AnselChainHealingGrant:
                    global::ArknightsMod.Content.Items.Armor.Medic.Ansel.AnselHealingHelper.ReceiveGrant(reader);
                    break;
                case ArkMessageID.OperatorSkillHealingGrant:
                    global::ArknightsMod.Content.Items.Armor.OperatorSkillHealHelper.ReceiveGrant(reader);
                    break;
                case ArkMessageID.RaidianMarkRequest:
                    global::ArknightsMod.Content.Items.Armor.Supporter.Radian.RaidianSetPlayer.ReceiveMarkRequest(reader, whoAmI);
                    break;
                case ArkMessageID.ReedHelmetScarHit:
                    global::ArknightsMod.Content.Items.Armor.Medic.ReedFlameShadow.ReedFlameShadowSetPlayer.ReceiveScarHit(reader, whoAmI);
                    break;
                case ArkMessageID.ReedSelfHealingGrant:
                    global::ArknightsMod.Content.Items.Armor.Medic.ReedFlameShadow.ReedFlameShadowSetPlayer.ReceiveSelfHealing(reader);
                    break;
                case ArkMessageID.ChenSkillPointGrant:
                    global::ArknightsMod.Content.Items.Armor.Guard.Chen.ChenSetPlayer.ReceiveGrant(reader);
                    break;
                case ArkMessageID.FangSkillPointGrant:
                    global::ArknightsMod.Content.Items.Armor.Vanguard.Fang.FangSetPlayer.ReceiveGrant(reader, whoAmI);
                    break;
                case ArkMessageID.SariaHealingSPGrant:
                    global::ArknightsMod.Content.Items.Armor.Defender.Saria.SariaHealingHelper.ReceiveGrant();
                    break;
                case ArkMessageID.SariaExternalHealRequest:
                    // Legacy client-reported healing is no longer accepted.
                    // ASTES1A now reports confirmed recipient receipts on the server.
                case ArkMessageID.DroneCoreHealingGrant:
                    global::ArknightsMod.Content.NPCs.Enemy.MaterialistAntagonizer.DroneCoreMedicPlayer.ReceiveHealing(reader);
                    break;
				case ArkMessageID.RoundStoneAltarState:
					global::ArknightsMod.Content.Items.Accessories.Rogue.Rarity_l4.RoundStoneAltarPlayer.ReceiveState(reader, whoAmI);
					break;
				case ArkMessageID.FaustAndMephisto:
					if (global::ArknightsMod.Content.NPCs.Enemy.FaustAndMephisto.DuoEncounter.Enabled)
						global::ArknightsMod.Content.NPCs.Enemy.FaustAndMephisto.DuoNet.Receive(reader);
					break;
				case ArkMessageID.EvolutionAccessory:
					global::ArknightsMod.Content.Items.Evolution.EvolutionAccessoryPlayer.Receive(reader, whoAmI);
					break;
				case ArkMessageID.UpdateClosureShopWhenStartDay:
					NPCShopSystem.ReadUpdateClosureShop(reader);
					break;
				case ArkMessageID.EndfieldGatheringRequest:
					if (IsValidClientRequest(whoAmI))
						global::ArknightsMod.Players.EndfieldGatheringPlayer.ReceiveRequest(reader, whoAmI);
					break;
				case ArkMessageID.EndfieldGatheringReply:
					if (Main.netMode == NetmodeID.MultiplayerClient)
						global::ArknightsMod.Players.EndfieldGatheringPlayer.ReceiveReply(reader);
					break;
				case ArkMessageID.UpdateCannotShop:
					NPCShopSystem.ReadUpdateCannotShop(reader);
					break;
				case ArkMessageID.RequestUpdateClosureShopWhenStartDay:
					NPCShopSystem.UpdateClosureShop(this);
					break;
				case ArkMessageID.RequestUpdateCannotShop:
					bool forcedUpdate = reader.ReadBoolean();
					NPCShopSystem.TryUpdateCannotShop(this, forcedUpdate);
					break;
				case ArkMessageID.CannotInteract:
					if (IsValidClientRequest(whoAmI))
						Cannot.ReadInteract(reader, whoAmI);
					break;
				case ArkMessageID.CannotAggroAck:
					if (IsValidClientRequest(whoAmI))
						CannotAggroPlayer.ServerApplyAck(whoAmI);
					break;
				case ArkMessageID.CannotLifeTokenSync:
					if (Main.netMode == NetmodeID.MultiplayerClient) {
						int token = reader.ReadInt32();
						ModContent.GetInstance<CannotLifeGateSystem>().ApplyNetworkLifeToken(token);
					}
					break;
				case ArkMessageID.CoffeeMachineRequest:
					if (IsValidClientRequest(whoAmI))
						WaterDispenserTile.TryGiveCoffee(Main.player[whoAmI]);
					break;
				case ArkMessageID.ElevatorRequestFloor:
					if (IsValidClientRequest(whoAmI)) {
						int teId = reader.ReadInt32();
						int floorBottomY = reader.ReadInt32();
						global::ArknightsMod.Content.Tiles.TEElevator.ApplyMoveRequest(teId, floorBottomY, whoAmI);
					}
					break;
				case ArkMessageID.AkStructureRequestDeploy:
					if (IsValidClientRequest(whoAmI))
						global::ArknightsMod.Systems.Structures.AkStructureDeploySystem.ReceiveDeployRequest(reader, whoAmI);
					break;
				case ArkMessageID.AkStructurePlacedEffect:
					// 放置特效是服务器广播结果，专服绝不能执行客户端绘制路径。
					if (Main.netMode == NetmodeID.MultiplayerClient)
						global::ArknightsMod.Systems.Structures.AkStructureDeploySystem.ReceivePlacedEffect(reader);
					break;
				case ArkMessageID.DeploymentCostAbsorbRequest:
					if (IsValidClientRequest(whoAmI))
						DeploymentCost.ReceiveAbsorbRequest(reader, whoAmI);
					break;
				case ArkMessageID.DeploymentCostAbsorbGrant:
					if (Main.netMode == NetmodeID.MultiplayerClient)
						DeploymentCost.ReceiveAbsorbGrant(reader);
					break;
				case ArkMessageID.DeploymentCostAbsorbResult:
					if (IsValidClientRequest(whoAmI))
						DeploymentCost.ReceiveAbsorbResult(reader, whoAmI);
					break;
				case ArkMessageID.SaintBellFrostSource:
					if (Main.netMode == NetmodeID.MultiplayerClient)
						global::ArknightsMod.Content.Items.Weapons.Supporter.Pramanix.SaintBellTileFrost.ReceiveSource(reader);
					break;
				case ArkMessageID.WD12Detach:
					// 客户端 → 服务端：请求甩脱黏附在自己身上的 D12（15 连点达成）
					if (Main.netMode == NetmodeID.Server) {
						int projIndex = reader.ReadInt32();
						global::ArknightsMod.Content.Projectiles.Bosses.W.WD12.TryDetachFromPacket(projIndex, whoAmI);
					}
					break;
				case ArkMessageID.SeabornContact:
					global::ArknightsMod.Common.Networking.SeabornContactSync.Receive(reader, whoAmI);
					break;
				case ArkMessageID.SR25TargetState:
					global::ArknightsMod.Content.Projectiles.Developer.SR25Player.Receive(reader);
					break;
			}
		}

		private static bool IsValidClientRequest(int whoAmI) {
			return Main.netMode == NetmodeID.Server &&
				(uint)whoAmI < Main.maxPlayers &&
				Main.player[whoAmI].active;
		}

		public enum ArkMessageID : short {
			UpdateClosureShopWhenStartDay,
			RequestUpdateClosureShopWhenStartDay,
			UpdateCannotShop,
			RequestUpdateCannotShop,
			CannotInteract, // 坎诺特对话框里的三个操作（触碰/听坎诺特的/请坎诺特降价），曾经是 SpawnReinforcements
			CannotAggroAck,
			CannotLifeTokenSync,
			CoffeeMachineRequest,
			ElevatorRequestFloor,
			// 曾经的 PortableSafehouseRequestDeploy 在这个位置，随"便携自建安全屋"一起移除。
			// 枚举值是按顺序自动分配的，删掉它会让后面两项的数值整体前移一位——这不影响联机，
			// 因为 tModLoader 本来就要求服务器和客户端的模组版本完全一致才能进服，
			// 不存在新旧版本互相收发包的情况。
			AkStructureRequestDeploy,
			AkStructurePlacedEffect,
			DeploymentCostAbsorbRequest,
			DeploymentCostAbsorbGrant,
			DeploymentCostAbsorbResult,
			WD12Detach,
			EvolutionAccessory,
			FaustAndMephisto,
			EndfieldGatheringRequest,
			EndfieldGatheringReply,
			RoundStoneAltarState,
            MedicHealingGrant,
            MedicalTreatmentState,
            EvolutionCrashCapture,
            CrusherHit,
            SariaHealingSPGrant,
            SariaExternalHealRequest,
            SpotHealDodgeGrant,
            ChenSkillPointGrant,
            DroneCoreHealingGrant,
            LapplandSilenceRequest,
            DefenderRouteHit,
            MujicaFever,
            UlpianusKillStacks,
            AnselChainHealingGrant,
            ReedHelmetScarHit,
            ReedSelfHealingGrant,
            IsharmlaDrifterImpact,
            OperatorAmmoConsumed,
            ManticoreStealth,
            OperatorSkillHealingGrant,
            RaidianMarkRequest,
            FangSkillPointGrant,
            SeabornContact,
            SR25TargetState,
            SaintBellFrostSource,
            TalulahHit,
            KaltsitRecoveryGrant,
            CrazelyseonReaver,
            AstesiaChart,
            BossProgress,
            NianForge,
		}
	}
	//public class Ex : GlobalNPC
	//{
	//public override void SetDefaults(NPC entity) {
	//if (entity.ModNPC is not null && entity.ModNPC.Mod == Mod) {
	//entity.lifeMax = (int)(entity.lifeMax * 1.2f);
	//entity.life = entity.lifeMax;
	//entity.damage = (int)(entity.damage * 1.2f);
	//}
	//}
	//}
	
	
	


}
