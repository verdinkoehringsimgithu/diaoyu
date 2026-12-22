# 新鱼类美术资源对照

## 来源与整理

资源来自用户提供的微信文件夹 `Fish`。本目录保留 26 个带鱼种名称的 FBX，以及通用鱼模型 `N_Fish00001` 和与 FBX 同目录的 TGA 贴图。模型位于 `Assets/QingLan/Art/FishCollection`，不在 `Resources` 下；未被运行时预制体引用的模型不会作为游戏运行资源自动载入。

源文件中没有附带可核验的授权说明。当前仅按用户要求在项目内整理，发布或商用前请向资源提供方确认授权范围。

## 已替换到现有鱼获表

| 游戏鱼获 | 新模型 | 说明 |
| --- | --- | --- |
| Tuna | IT_F_YellowfinTuna_00001 | 黄鳍金枪鱼；鱼获显示名同步为“黄鳍金枪鱼” |
| NebulaBetta | IT_F_CrystalBetta_00001 | 斗鱼模型用于现有幻想斗鱼鱼获 |
| ReefSquid | IT_F_Squid_00001 | 乌贼/鱿鱼模型 |
| Octopus | IT_F_octopus_00001 | 章鱼模型 |
| MantaRay | IT_F_PotamotrygonMotoro_00001 | Motoro 淡水魟鱼，对应现有魔鬼鱼类鱼获 |

替换预制体保留原来的鱼获 ID 和预制体资源路径，并将新模型归一到旧模型的包围盒尺寸范围，维持现有生成、飞行和堆叠逻辑。五个替换模型均使用来源色彩贴图和法线贴图，并套用项目内的 Standard 材质。

## 其余新模型

Arowana、AurosaStarfish、Discus、FireFish、GhostBonefish、GhostCrab、IcySmelt、LaquisJack、LaquisTanche、LavaCatfish、LavaEel、LavaStarfish、LeafySeahorse、MantisShrimp、MushroomJellyfish、ObsidianStarfish、SeaChicken、Seahorse、SwampEel、SwampLoach、TesselataEel，以及通用鱼 `N_Fish00001` 已放入美术资源库，暂不绑定到现有鱼获表，避免把近似或幻想模型错误当成另一物种。

`Animation` 下的 `.psa` 动画源数据依赖 ActorX 类导入流程，目前未转成 Unity 可直接播放的 AnimationClip；模型本身已保留骨骼/网格数据（若源 FBX 提供）。

