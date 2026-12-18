# 钓鱼项目 3D 模型与全套特效资源库 (`E:\diaoyu\res`)

本目录已按**资产用途**统一解包、去重、分类归档，并将全部 **Godot 4 程序化特效（`.gdshader` / `VisualShader .tres` / `.tscn`）** 既无损保留了原始跨引擎配方，又完整转译为 **Unity Built-in（内置渲染管线）着色器与对象池运行时特效**，已直接接入 `E:\diaoyu\gpt钓鱼`（青岚湖工程）。

---

## 一、11 大分类目录总览

### A. 3D 模型与场景资产（`01` ~ `07`、`11`）
| 目录 | 用途说明 | 资产统计 |
| :--- | :--- | :--- |
| `01_鱼类与海洋生物/` | 淡水鱼、海鱼、深海鱼、鲨鱼、鲸豚、虾蟹乌贼及带 12 段钓鱼骨骼动画的虹鳟鱼 (`rainbow-trout.fbx`) | `61` FBX + `8` Blend + `4` JSON + `23` 贴图 |
| `02_船只/` | 木划艇、翻转检修木船、渔船、帆船、船桨及 `LowPolyFishingDock/` 4 款船只 | `13` FBX + `4` GLB + `1` Blend + `6` 贴图 |
| `03_渔具/` | 7 款鱼竿（含 6 档稀有度鱼竿 `FB_Common` ~ `FB_Mythic`）、浮漂、假饵、抄网、钓箱、鱼桶、虾笼、竿架及 `LowPolyFishingDock/` 渔具 | `35` FBX + `5` GLB + `5` 贴图 |
| `04_码头建筑/` | 栈桥/码头模块、石堤、船屋、灯塔、渔夫小屋、鱼市摊位、渔网棚及 `LowPolyFishingDock/` 栈桥建筑 | `48` FBX + `14` GLB + `5` 贴图 |
| `05_自然道具/` | 睡莲、浮冰、松桦植被、礁石岛屿、船锚、浮标、救生圈、提灯、木桶货箱及 `LowPolyFishingDock/` 海岸道具 | `48` FBX + `5` GLB + `1` Blend + `7` 贴图 |
| `06_宠物与动物/` | `EverythingLibrary_Animals_001.fbx`（含癞蛤蟆、树蛙、青蛙、鳄鱼、海象、海豹、水獭、河马、鸭鹅海鸥等 200+ 顶点色动物）、`Rat_Pack/` 4 色老鼠、企鹅、海狮、海鸥、PBR 蜥蜴及 `GLB_Pets/` 低模宠物 | `11` FBX + `62` GLB + `1` Blend + 贴图 |
| `07_Unity专用包与合集工程/` | `SaltwindHarbor`、`DevilsWorkshop_LowPolyRPG`、`Smokeys_Camping_Essentials` `.unitypackage` 包，合集 `.blend` 源文件与授权文档 | `3` UnityPackage + `1` UnityBundle + `5` Blend |
| `11_整蛊武器工具与杂物道具/` | `KayKit_FantasyWeapons`（魔杖、盾牌、大锤、刀剑）、`KayKit_RPGTools`（铁砧、铁桶、木槌、提灯、铁锹）、`PS1_SodaCans`（33 款易拉罐与踩扁空罐）、`PS1_GlassBottles`（11 款酒瓶玻璃瓶）、`Survival_Props`、`DevilsWorkshop_RPG_3D`（皇冠、宝箱、磁铁、药水瓶等 100 款 FBX） | `234` FBX + 配套贴图（已剔除冗余 UE5 `.uasset` 缓存） |

### B. 视觉特效（VFX）与音效资源（`08` ~ `10`）
| 目录 | 用途说明 | 资产统计 |
| :--- | :--- | :--- |
| `08_特效贴图与音效库/` | 跨引擎通用序列帧（Flipbooks）、粒子贴图、3D 特效网格（`.obj`）、噪波图与 30 条特效音效（`.wav`） | 共 `604` 个文件（分 8 个用途子目录） |
| `09_Unity特效包与Godot转译成品/` | **Godot 4 转译 Unity Built-in HLSL 着色器与运行时代码** + 6 个原生 `.unitypackage` 特效整包 + PC 演示预览包 | `01_Godot转译` + `02_Unity原生特效整包` + `03_PC特效预览演示程序` |
| `10_Godot与跨引擎特效源码保留/` | **零丢失源码归档**：7 套 Godot 4 `.gdshader`/`.tscn`/`.tres`（含去重后的 `Binbun_ExplosionFX`）、17 套 `recipe.json` 分层配方与 GIF 预览、GameMaker `.gml` 发射器及 UE5.4 原包 | 共 `563` 个文件 |

---

## 二、`08_特效贴图与音效库` 子目录速查

1. **`01_水花涟漪与水体/`**：`fb_07_rain_puddle_ripple.png` (4x4)、`fb_34_teapot_pour_splash.png` (4x4)、`wavy_blue_6x5.png` (6x5)、水下焦散噪波 `ns_02_voronoi_water_caustics.png`、3D 水滴网格 `pm_07_water_droplet.obj`。
2. **`02_闪电雷击/`**：`electric_ring_6x5.png` (6x5)、蓄力电球 `charge_7x6.png` (7x6)、裂纹与电脊噪波 `emberset_noise_crack/ridge.png`、`VL_DetailNoise/Jitter.png`。
3. **`03_爆炸烟花与受击/`**：`Stylized17` 12 套高清透明通道序列帧与分层原图（火球、地面喷发、火箭齐射、紫火雨、剑气受击等）、Brackeys `explosion_6x5.png`、`star_explosion_6x5.png`、`big_hit_6x5.png`、GameMaker 烟花与浓烟粒子帧。
4. **`04_旋风气流与拖尾/`**：3D 龙卷风网格 `tornado.obj` / `tornado2.obj` 及湍流噪波（`Turbulence_08`、`Vein_08`、`FireNoise1`）、`Stylized17` 4 套旋风爆发（2D/3D 粉紫与原色）、`Vefects_Trail_Textures/` 全元素拖尾贴图、Brackeys `vortex_6x5.png`。
5. **`05_法阵光柱与开箱掉落/`**：金币闪光 `fb_26_coin_clink_flash.png` (4x4)、丰收金芒 `fb_43_crop_ready_gleam.png`、神光射线 `ns_05_sunbeam_shaft_rays.png`、符文法阵 `ns_10_botanical_rune_circle.png`、3D 光锥与光环柱网格 `sm_16_sunbeam_cone.obj` / `sm_21_aura_cylinder_open.obj`、环绕火球 `Stylized17_orbiting-fire-orbs-2d`。
6. **`06_爱心星光与环境氛围/`**：爱心爆开 `fb_13_heart_pop_burst.png` (4x4) 与 `sp_06_plump_heart.png` / `pm_03_plump_heart.obj`、萤火虫脉冲 `fb_21_firefly_glow_pulse.png` (4x4)、流星划过 `fb_53_shooting_star_streak.png` (4x4)、樱花飘落与蒸汽卷曲。
7. **`07_通用粒子贴图与噪波/`**：完整清洗后的 `Brackeys_VFX_Bundle`（398 张 Alpha/Opaque 粒子与 8x8 TGA 序列帧）、`REEBOO_Noise`（`noise_soft`、`noise_cells`）、`Emberset_Noise`、柏林云噪波。
8. **`08_特效音效_SFX/`**：30 条高清 `.wav` 音效（`water_impact_01~05`、`tidal_nova_01~05`、`tornado_01~05`、`wind_aura_*`、`boulder_*`、`stone_spikes_*`）。

---

## 三、Godot -> Unity 转译与《青岚湖》接入说明

- 转译技术细节、GLSL 至 HLSL 易错点（`gd_mod`、UV 翻转、Shuriken 自定义顶点流 `AgePercent` + `StableRandomX`、轴向闪电广告牌矩阵）详见：
  `09_Unity特效包与Godot转译成品/01_Godot转译Unity内置管线特效/Godot转Unity特效转译手册与参数对照.md`
- **《青岚湖》（`E:\diaoyu\gpt钓鱼`）已落地的特效与优化**：
  1. **多点并发水面涟漪 + 7 气泡破裂水沫 + 3D 飞溅水冠**：替换原本全局单点覆盖的 `_QLWave`，8 个钓位同时抛竿、咬钩、起鱼互不吞波纹。
  2. **8 件直播礼物全特效升级**：点赞爱心爆开序列帧、仙女棒流星火星+整蛊紫烟团、能力药丸金色旋转符文法阵+增益光柱、甜甜圈 3D 粉色糖霜龙卷风+眩晕星芒、能量电池 5 阶 FBM 分叉高频雷电链+全场电击环、爱的爆炸高空心形礼花+炸桶火球浓烟冲击波、神秘空投开箱冲天金光柱+金币喷发、苍龙出水 3D 巨浪水冠+盘龙水雾+主播脚下高压旋流水柱。
  3. **月夜环境萤火虫 + 全面对象池化 + 实时点光源减负**：所有礼物模型（预缓存 53 节苍龙骨骼）、渔获、3D 水冠与粒子发射器均采用对象池与零 GC `EmitParams` 合批；细微环境粒子置于 Layer 2 自动跳过水面镜面相机二次渲染；钓友冗余实时 `Point Light` 自动替换为轻量暖光晕贴片，显著降低 Built-in Forward 多光源额外 Pass。
