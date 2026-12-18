# 钓鱼项目 3D 美术资源库 (`E:\diaoyu\res`)

本目录已按**资产用途**统一拆分合并，仅保留 Unity 与三维建模常用格式（`FBX`、`Blend`、贴图、Unity 预制体/着色器/资源包），并已为每个分类目录自动配齐所需的共用调色盘与 PBR 贴图（位于各目录 `textures/` 下，拖入 Unity 或在 Blender 中打开即可自动关联贴图）。

---

## 一、目录总览

| 目录 | 用途说明 | 模型数量 | 贴图 (`textures/`) |
| :--- | :--- | :--- | :--- |
| `01_鱼类与海洋生物/` | 淡水鱼、海鱼、深海鱼、鲨鱼、鲸豚、虾蟹乌贼及鱼类标本挂件 | `61` FBX + `8` Blend + `4` JSON | `23` 张贴图 |
| `02_船只/` | 木划艇、翻转检修木船、渔船、帆船、船桨 | `9` FBX + `1` Blend | `6` 张贴图 |
| `03_渔具/` | 7 款鱼竿（含 6 档稀有度鱼竿）、浮漂、假饵、抄网、钓箱、鱼桶、虾笼、晾网架、鱼竿架 | `30` FBX | `5` 张贴图 |
| `04_码头建筑/` | 栈桥/码头模块、石质堤岸、船屋、灯塔、渔夫小屋、鱼市摊位、渔网棚及模块化墙顶 | `34` FBX | `5` 张贴图 |
| `05_自然道具/` | 睡莲、浮冰、树木植被、礁石岛屿、海岸地形块、船锚、浮标、救生圈、提灯、木桶货箱等 | `43` FBX + `1` Blend | `7` 张贴图 |
| `06_宠物与动物/` | 企鹅、海狮、站立/飞行海鸥（`FBX`），以及 55 款低多边形宠物与孵蛋台（`GLB_Pets/`） | `4` FBX + `55` GLB | `3` 张贴图 |
| `07_Unity专用包与合集工程/` | 一键导入 `.unitypackage`、含动画控制器与水体 ShaderGraph 的 Unity 预制体包、合集 `.blend` 与授权文档 | `1` UnityPackage + `1` UnityBundle + `2` Blend | 随包内置 |

> **关于 `06_宠物与动物/GLB_Pets/` 的格式说明**：原 `pets` 资源包仅提供 `GLB` 格式（无对应的 `FBX` 或 `Blend` 文件），不属于重复格式，因此完整保留了全部 55 个 `.glb` 模型。在 Unity 中若不使用 glTF 插件，可通过 Blender 导入 `GLB` 后导出为 `FBX`。

---

## 二、重点骨骼动画与特殊资产速查

### 1. 带骨骼与钓鱼专属动画的鱼类（`01_鱼类与海洋生物/`）
- **`rainbow-trout.fbx`（虹鳟鱼，Game Fish 系列）**
  - **规格**：真实比例（40 cm），内置 `LOD0 / LOD1 / LOD2` 三级蒙皮网格、11 骨骼（含可张合下颌骨 `Jaw`）。
  - **12 段钓鱼游戏动画（30 fps）**：
    - 循环：`Swim`、`FastSwim`、`TurnLeft`、`TurnRight`、`Idle`、`Flop`（出水扑腾）、`Hooked`（中钩挣扎甩头）、`Dead`（翻肚）。
    - 单次：`Strike`（蓄力咬钩）、`Eat`（吸饵咀嚼）、`Startle`（受惊窜逃）、`Die`（力竭翻肚）。
  - **配套文件**：`rainbow-trout_Mount.fbx`（墙面战利品挂件）、`rainbow-trout.species.json`（体长体重公式、栖息水深、拟饵偏好等数值配置）及 `textures/rainbow-trout_*.png`（Body / Fins 透明鱼鳍 / Normal / MetallicSmoothness）。
- **Quaternius 海洋生物动画组（7 款）**
  - 文件：`Dolphin`、`Fish1`、`Fish2`、`Fish3`、`Manta ray`、`Quaternius_Shark`（原名 `Shark`，为避免与静态 `shark.fbx` 冲突已加前缀）、`Whale`（均含 `.fbx` 与 `.blend`）。
- **企鹅 / 鱼 / 水面特效 Unity 预制体包**
  - 位于 `07_Unity专用包与合集工程/Unity_Packages/Penguin_Ice_Water_Bundle/`，保留了完整的 `.meta` GUID、企鹅成体/幼体动画控制器与 C# 脚本（`PenguinAnimationController.cs`）、鱼游动 Animator 及 `Water.shadergraph` 水体着色器。

### 2. 六档稀有度鱼竿（`03_渔具/`）
来自 `Fishing-Bay` 套件的 6 款分级鱼竿（长约 2.18m ~ 2.67m）：
1. `FB_Common_Dockside.fbx`（普通 · 码头款）
2. `FB_Uncommon_Coastline.fbx`（罕见 · 海岸款）
3. `FB_Rare_MarlinRush.fbx`（稀有 · 马林鱼款）
4. `FB_Epic_Kraken.fbx`（史诗 · 克拉肯款）
5. `FB_Legendary_CaptainsFortune.fbx`（传说 · 船长宝藏款）
6. `FB_Mythic_Leviathan.fbx`（神话 · 利维坦款）

### 3. Saltwind Harbor 海港整包快捷导入（`07_Unity专用包与合集工程/`）
- 所有 `SW_*` 单体模型（共 76 件，自带 LOD0/LOD1 与 `_COL` 碰撞体网格）均已按用途拆分至 `01`~`06` 目录。
- 如需在 Unity 中一键生成海港材质（自动适配 Built-in / URP / HDRP）与完整示例海港场景，可直接将 `07_Unity专用包与合集工程/Unity_Packages/SaltwindHarbor-v1.0.unitypackage` 拖入 Unity 工程，并通过顶部菜单 `Tools > Saltwind Harbor` 构建预制体与 Demo 场景。

---

## 三、模型命名前缀与贴图对应表

将任意模型连同所在目录 `textures/` 下的对应贴图拖入 Unity，即可自动完成材质贴图绑定：

| 模型命名特征 / 前缀 | 来源套件 | 对应贴图（位于当前目录 `textures/`） |
| :--- | :--- | :--- |
| `DL3D_*` | DeepLure3D v1.0 | `DL3D_*_BaseColor.png`、`DL3D_*_ORM.png` |
| `FB_*` | Fishing Bay Assets | `Palette.png` |
| `SW_*` | Saltwind Harbor v1.0 | `Saltwind_Palette.png`、`Saltwind_Emission.png`（发光窗户/灯具） |
| `SM_OP_*` | OP Free Fishing Dock Kit | `OP_Palette.png` |
| `FishV1~V4`、`SharkV1` | PolyPackFish | `PolyPackFish.png` |
| `Fish_Clownfish / Goldfish / ReefShark` | Free Fish Sampler | `Tex_Clownfish.png`、`Tex_Goldfish.png`、`Tex_ReefShark.png` |
| `rainbow-trout*` | Game Fish 8 Rigged Sample | `rainbow-trout_Body / Fins / Normal / MetallicSmoothness.png` |
| `Barracuda / Carp / Catfish / Perch...` | Low-Poly Fish (PSX/LowPoly) | 同名贴图（如 `Carp.png`、`Salmon.png` 等共 8 张） |
| `Largemouth_Bass`、`Fishing_Rod_Wood`、`Bobber_Round`、`Fish_Bucket`、`Pier_Straight` | LowPoly Fishing Kit v1.0 | `palette_fishing.png` |
| `Fish`、`Ice`、`Penguin`、`Sea Lion` | Penguin & Ice Unity Bundle | `colors.png` |
| `Dolphin`、`Manta ray`、`Quaternius_Shark`、`Whale`、`Fish1~3` | Quaternius Animated Fish | 纯材质顶点色/内置色（无需外部贴图） |
| 小写英文海洋生物（`baracuda`、`hammerhead shark`、`lobster`、`swordfish` 等 16 款） | Ocean Animals | 纯材质内置色（无需外部贴图） |

---

## 四、授权与原始说明文档

各资源包的原始 `LICENSE.txt`、`README`、三角面数清单（`Inventory.csv`、`model_list.csv`、`PIECES.md`）及渲染预览图均归档在：
`07_Unity专用包与合集工程/Docs_And_Licenses/`
