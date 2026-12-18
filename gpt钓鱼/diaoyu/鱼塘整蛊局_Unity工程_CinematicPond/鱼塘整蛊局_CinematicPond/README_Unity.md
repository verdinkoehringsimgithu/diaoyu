# 鱼塘整蛊局 · 暮色山塘（Unity 工程包）

> **v7（2026-12-18）**：修复键盘 1–9 触发礼物无反应；主播与栈道整体后移、栈桥截短约 1.5m；新增程序化远景背板（山坡 / 三层远山 / 林带 / 村落 / 宝塔 / 渔舟 / 雾带 / 孔明灯 / 萤火虫 / 星空月色 / 远岸补光）；观众放大、换成 9 套亮色衣装 + 8 套模板、头顶名牌加切角底板并做四层高度错开。
>
> 电影级 3D 弹幕互动整蛊小游戏《鱼塘整蛊局》的 Unity 落地包：**完整可直开的 Unity 工程**（自带 `ProjectSettings/ProjectVersion.txt` 与 `Packages/manifest.json`，编辑器版本 **2022.3.62f3c1**），全部模型、PBR 贴图、着色器、C# 玩法脚本与编辑器一键搭建工具都在 `Assets/CinematicPond/` 里，**不需要手工拖场景**。

---

## 1. 包里有什么

```
鱼塘整蛊局_CinematicPond/          ← 整个文件夹就是 Unity 工程根目录，直接添加到 Unity Hub 即可打开
├─ ProjectSettings/ProjectVersion.txt   声明编辑器版本 2022.3.62f3c1（Hub 据此匹配本机编辑器）
├─ Packages/manifest.json               依赖：com.unity.cloud.gltfast 6.2.0 + ugui + 常用内置模块
├─ README_Unity.md
└─ Assets/CinematicPond/
├─ Models/                        ← 3D 模型（GLB，glTF 2.0，Y-up，单位=米）
│   ├─ World_DuskPond.glb         暮色山塘主场景 + 写实渔翁（644 网格 / 155,076 三角面，含 SM_ 命名节点与全部材质槽；含驳岸 / 压顶 / 岸地 / 池底 / 外湖 / 芦苇丛）
│   ├─ Characters_Viewers.glb     写实少年观众：4 种头饰（斗笠/发髻/金冠/荷叶帽）+ 主角「我」（各带 Skull / HairA / HairB / Hand / Head / HaloRing / WaterRing / HandLantern 节点）
│   ├─ FX_wand / pill / mirror / donut / battery / heart / mic / airdrop / jet .glb   9 款计费礼物 3D 特效
│   └─ Fish_koi / liyu / jiyu / baitiao .glb   4 种全新程序化建模鱼（红白锦鲤 / 黄金鲤鱼 / 银鲫 / 白条，各 1264 顶点 / 2174 三角面，512×256 程序化花纹内嵌；共 13 尾实例；默认潜在水底不渲染，礼物触发时鱼群上浮亮相）
├─ Textures/                      ← 27 张素材（无缝 PBR 贴图 + 皮肤 / 脸部贴图 + 主视觉 + 2:1 天空全景 + 柔光光斑 glow_soft.png）
│   ├─ wood / stone / rock / ground / straw / cloth 的 _albedo / _normal / _rough
│   ├─ skin_albedo / skin_normal / skin_rough（皮肤三件套）、face_elder.jpg / face_youth.jpg（1536×768 五官贴图）
│   ├─ water_normal_a/b.png、caustics.png、lantern_paper.jpg、glow_soft.png（128² 径向柔光，远景光晕 / 星空 / 月晕共用）
│   └─ sky_dusk.jpg（2688×1536 等距柱状暮色全景）、keyart.jpg（开屏主视觉，可做直播封面）
├─ Shaders/                       ← 10 个 Built-in RP 着色器
│   ├─ PondWater.shader           鱼塘水面（法线扰动+菲涅尔+平面反射+焦散+太阳高光+岸沿泡沫）
│   ├─ SkyDuskDome.shader         天空穹顶（等距柱状全景，显式 LOD0 采样无接缝，_VShift 抬升晚霞带）
│   ├─ CinemaGrade.shader         电影调色后期（色差/曝光/青橙分离/饱和/对比/暗角/颗粒 + ACES 色调映射）
│   ├─ AdditiveGlow.shader        叠加发光（礼物火焰、光环、闪电、光束）
│   ├─ PondRing.shader            观众脚下水面软环（水波涟漪环）
│   ├─ PondUnlit.shader           通用不受光/半透明（名牌底板、灯笼光晕）
│   ├─ PondVertexColor.shader     芦苇丛烘焙网格（顶点色+半兰伯特）
│   ├─ Backdrop.shader            远景背板（顶点色 + 按视距混入暮色雾霭的大气透视 + 雾）
│   ├─ MistBand.shader            流动雾带（4 octave 值噪声 fbm + 边缘羽化，加色混合）
│   └─ StarGlow.shader            夜空加色发光（星星 / 月盘 / 月晕，不受雾影响）
├─ Scripts/                       ← 运行时 C# 脚本（命名空间 CinematicPond）
│   ├─ PondWater.cs               平面反射相机 + 斜裁剪 + 驱动水面材质
│   ├─ PondCamera.cs              直播机位：第三人称=主播身后俯视全塘（竖屏/横屏预设）+ 第一人称（眼位 + 呼吸漂移 + 鼠标视差 + 震屏）；V 键或右上按钮切第一/第三人称，礼物触发自动切第三人称展示；驱动第一人称手/竿/鱼线（FP_Rig）显隐与鱼线端点
│   ├─ CinemaPostFX.cs            挂相机的调色后期（OnRenderImage）
│   ├─ StreamerController.cs      主播「老塘主」状态机：金冠/爆炸头/小丑鼻/套头甜甜圈/大头/触电/开唱/喷气飞行/弹跳
│   ├─ ViewerActor.cs             观众：岸上站位（面向塘心）、摇摆、触电、欢呼、金环、炸飞转圈、礼物入场
│   ├─ ViewerJoinManager.cs       ★ 弹幕「加入」管理器：Join(昵称) 让新观众落位到 53 个预扫岸上站位（满员轮换站位重落）、加入 giftDirector.viewers、头顶生成/更新 ID 名牌；J 键或 HUD 按钮模拟加入
│   ├─ NameTag.cs                 ★ 观众头顶 ID 名牌：TextMesh + 深色阴影层，LateUpdate 面向镜头（billboard）、按距离缩放、人数多时自动缩小，前后排高度错落防重叠
│   ├─ GiftDirector.cs            礼物总导演：1-9 触发 9 款礼物、计费累计、特效生命周期、震屏；J 键模拟弹幕加入；竖屏/横屏自适应 HUD（顶部标题 + 右上视角/加入按钮 + 底部 2×5 礼物按钮）
│   ├─ FishSwimmer.cs             鱼群椭圆巡游；默认隐藏（Renderer 关闭、沉在池底），FishSwimmer.Surprise(秒) 让全塘鱼上浮亮相（GiftDirector 触发礼物时自动调用）
│   ├─ PondBobber.cs              荷叶/莲花/莲花灯漂浮摆动
│   └─ AmbientFloat.cs            远景小物件动画：孔明灯升空循环 / 萤火虫明灭 / 灯体摆动（Backdrop 层级用）
├─ Editor/PondProjectBuilder.cs   ★ 编辑器一键搭建：材质库生成 + 场景生成（含 FP_Rig / NameTags / ViewerJoin / 观众模板）+ 栈桥裁剪与主播后移（AdjustDockAndStreamer）+ 观众亮色衣装（ApplyViewerLook）+ 绑定 + 保存场景（Play 模式下菜单自动置灰）
├─ Editor/BackdropBuilder.cs      ★ v7 新增：程序化远景背板 Backdrop_Dusk（自写顶点色网格构建器，不依赖外部模型）
├─ Editor/AutoOpenScene.cs        打开工程时若停在空 Untitled 场景，自动进入 Pond_Dusk.unity
├─ Data/scene_manifest.json       场景清单：材质库（381 条）、灯光/雾/天空/水面/后期参数、机位参考、初始 9 个观众站位、特效时长、统计
├─ Data/SkyReflection.cubemap     128² 环境反射立方体贴图（金属/外湖反射用）
├─ Materials/                     已预置 422 个 .mat（381 条清单材质 + Water_Pond / WaterRing / SkyDuskDome / 灯笼光晕 Glow_SM_* / FP_Line + 观众亮色衣装 VR_Robe_0..8 / VR_Shawl_0..8 / VR_Face_0..7 + 远景背板 BG_Backdrop / BG_Additive / BG_Mist(_0..4) / BG_NightSky）
└─ Scenes/Pond_Dusk.unity         已预置的完整场景（1468 个 GameObject / 15 个 glTF 预制体实例，6.5 MB），双击即可打开
```

**体量统计（导出自 `scene_manifest.json`）**：1,183 网格、329,880 三角面 + 13 尾新鱼 28,262 面（4 个鱼模型各 1264 顶点 / 2174 面，由 `tools/gen_fish.py` 纯程序化生成）合计 **358,142 面**、381 条材质记录、11 个导出 GLB + 4 个鱼模型、27 张贴图、10 个着色器、11 个运行时脚本 + 3 个编辑器脚本；场景 1468 个 GameObject、422 个 .mat。**Linear 色彩空间下所有自定义/Standard 材质颜色均做了 sRGB→线性 转换**（`col.linear` / `ParseHex(...).linear`），避免偏亮偏青。渲染管线为 Built-in RP + **Linear 色彩空间 + ACES Filmic 色调映射**（`CinemaGrade` 内置），构建时另生成 128² 环境反射立方体贴图 `Data/SkyReflection.cubemap`。角色为 UE 电影级写实方向（皮肤/脸部 PBR 贴图 + 解剖头骨 + 写实手掌 + 布褶 + 细束毛发/胡须），场景 + 角色 + 特效 + 鱼群合计约 35.8 万面。

---

## 2. 环境要求

| 项目 | 版本 |
| --- | --- |
| Unity | **2022.3.62f3c1**（工程内已声明，匹配 Hub 里 2022.3 LTS 中文版；同 LTS 其他补丁版如 2022.3.20f1c1 可在 Hub 里「选择其他编辑器版本」打开，Unity 6 亦可） |
| 渲染管线 | **Built-in Render Pipeline**（工程默认即 Built-in，无需额外设置） |
| glTF 导入 | `Packages/manifest.json` 已声明 `com.unity.cloud.gltfast` **6.2.0**，首次打开工程联网自动解析；离线时可在 Package Manager 里手动装 ≥ 5.0 |
| 平台 | Windows / macOS 编辑器，PC 独立包或 WebGL 均可 |

> 若 glTFast 未解析成功（断网 / 包缓存缺失）：编辑器脚本会报「glTFast 解析失败」，在 Package Manager 装好 `com.unity.cloud.gltfast` 后再执行菜单即可。

---

## 3. 三步跑起来（打开工程即进场景，直接点 Play）

> **本包已预置搭好的场景 `Scenes/Pond_Dusk.unity` 和全部 422 个材质，打开工程直接点 Play 就有画面，不需要再点任何菜单。**

1. 解压 `鱼塘整蛊局_Unity工程_CinematicPond.zip`，Unity Hub → **项目 → 添加 → 添加已有项目**，选中解压出来的 `鱼塘整蛊局_CinematicPond` 文件夹（里面能看到 `Assets` / `Packages` / `ProjectSettings` 三个目录）。Hub 会自动匹配本机已安装的 **2022.3.62f3c1**，点击即可打开。
   - 若 Hub 里没有 2022.3.62f3c1：点项目行的版本下拉「选择其他编辑器版本」，选 2022.3.20f1c1（同 LTS）或 Unity 6，确认升级即可；不要选 2021.3.x（未验证）。
   - **之前已经打开过旧版工程的话**：先完全关闭 Unity（弹窗问是否保存 `Untitled` 场景时选 **Don't Save**），把新 zip 解压覆盖到原工程目录（或解压到新目录重新添加），再重新打开。
2. 首次打开等待包解析与脚本编译（右下角进度条走完，Console 无红色报错）。打开后编辑器会**自动进入 `Assets/CinematicPond/Scenes/Pond_Dusk.unity`**（Hierarchy 里能看到 `Main Camera`、`Lights`、`World_DuskPond`、`SM_PondWater`、`Viewers`、`FishSchool`、`FX_Library`、`GiftDirector`）。
   - 若没有自动进入：在 Project 面板双击 `Assets/CinematicPond/Scenes/Pond_Dusk.unity`，或点菜单 **`CinematicPond → 0. 打开暮色山塘场景`**。
   - 如果当前停在空的 `Untitled` 场景且里面有残留的 `World_DuskPond / SM_PondWater / Viewers`：那是旧版半成品，点 Unity 顶部 **File → Open Scene** 选 `Pond_Dusk.unity` 即可（或先关掉 Unity 重开）。
3. 点顶部中央的 **Play ▶**，即看到直播竖屏画面（**主播身后的俯视位，整口鱼塘 + 栈桥 + 对岸观众与头顶 ID 一屏全收**）：屏幕顶部是标题、计费与「观众 N 人」，右上是「视角：第一/第三人称 [V]」和「＋ 模拟『加入』[J]」按钮，底部是 2 列 × 5 行的礼物按钮；点击或按键盘 **1-9**（主键盘数字与右侧小键盘都行）触发与网页版一一对应的 9 款计费 3D 礼物，触发时画面上方会弹出 2.6 秒金色回执（`▶ 礼物名 · 节目名（N 钻）`）；**按 V 键或点右上按钮切换主播第一/第三人称**。
   - **直播竖屏**：把 Game 视图分辨率设成 **1080×1920**（或任意竖屏比例，如 9:16）；16:9 等横屏会自动切到横屏机位。`PondCamera.ApplyAspectPreset(aspect)` 按宽高比自动选机位。
   - **第三人称（俯视全塘）**：相机在主播身后上方俯拍，能同时看到主播、鱼竿/浮漂、整塘水面与对岸两排观众和名牌。
   - **第一人称（真实钓鱼视角）**：隐藏主播本体，画面右下出镜的是主播握着鱼竿的右手、袖管前臂、斜向右上的鱼竿、竿梢甩到浮漂的鱼线，带轻微呼吸晃动；**触发任何礼物都会自动切到第三人称**展示整蛊效果，礼物结束后自动回到第一人称。
   - **弹幕「加入」**：按 **J** 或点右上「＋ 模拟『加入』[J]」→ 随机观众带新昵称落位到岸上空站位，头顶自动出现 ID 名牌（可连按，最多 53 个站位，满员后轮换站位重落）。接入真实弹幕时在回调里调 `ViewerJoinManager.Join("昵称")`。
   - 默认整蛊对象是「主播」，把 `GiftDirector.targetRandomViewer` 勾上则随机挑观众。

> ⚠️ **不要再在 Play 模式下去点构建菜单**：Unity 规定 Play 模式下不能新建/搭建场景，旧版会报 `InvalidOperationException: This cannot be used during play mode, please use SceneManager.CreateScene() instead.` 并留下半成品。新版菜单在 Play 模式下会**自动置灰**，强行调用也会弹窗提示。
> 需要重新搭建场景时（例如删了 `Materials/` 或 `Scenes/`、换了 GLB）：先点蓝色 **■** 退出 Play → 菜单 `CinematicPond → 3. 全部执行`，等待 30~90 秒，Console 出现 `材质库生成完毕`、`材质重映射 World_DuskPond：命中 644，未命中 0`、`场景搭建完成 → Assets/CinematicPond/Scenes/Pond_Dusk.unity` 三条日志即可。

---

## 4. 一键脚本做了什么

`PondProjectBuilder.BuildAll()` 依次执行：

- **贴图导入设置**：法线贴图标记为 NormalMap、平铺贴图设为 Repeat + Aniso 4、`sky_dusk` 设为 Clamp。
- **材质库**：按 `scene_manifest.json` 的 381 条记录生成 `Materials/M_*.mat`（含 `M_skin_*` 皮肤与 `M_face_*` 脸部贴图材质）：
  - `standard` → Unity `Standard`（颜色/金属度/光滑度/法线/自发光/透明模式；铭牌类发光纸灯笼自动开 `_EMISSION`）
  - `basic + additive` → `CinematicPond/AdditiveGlow`（礼物火焰、光环、闪电）
  - `basic + normal` → `CinematicPond/Unlit`
  - 芦苇 `M_Reed_*` → `CinematicPond/PondVertexColor`（顶点色）
- **场景**：`Assets/CinematicPond/Scenes/Pond_Dusk.unity`
  - `Lights`：Sun_Dusk（暖橙主光 + 软阴影）、Rim_Cool（冷蓝轮廓）、Fill_Warm；指数平方雾、三色环境光
  - `SM_SkyDome`：半径 170m 球体 + `SkyDuskDome.mat`（`rotationY=-3π/4`：第三人称正对晚霞最亮橙红区、第一人称看粉紫云层，全景拼缝落在侧方 45° 画面外；`_VShift=0.04` 抬升晚霞带）
  - `World_DuskPond`：实例化 GLB，按材质名重映射到材质库；`SM_Fisherman` 挂 `StreamerController` 并绑定 `Head / Acc_Crown / Acc_Afro / Acc_Nose / Acc_DonutHead / Acc_Jetpack`
  - `SM_PondWater`：19.2m 见方水面 + `Water_Pond.mat` + `PondWater`（Layer=Water，反射相机自动排除水面自身并做斜裁剪）
  - 纸灯笼 / 石灯笼 / 漂流莲花灯：按节点位置自动补点光源 + 加法混合光晕球；荷叶/莲花/莲花灯挂 `PondBobber`
  - `Main Camera`：`PondCamera`（`streamerRoot` 绑主播，竖屏/横屏俯视 + 第一人称三套机位）+ `CinemaPostFX`（数值取自清单 `reference.post`）；默认第三人称竖屏预设
  - `Main Camera/FP_Rig`：第一人称出镜装置（`FP_Assembly` 克隆主播右手 + 鱼竿、`FP_Sleeve` 袖管、`FP_RodTip` 竿梢、`FP_Line` 鱼线），全部放 Water 层避免被水面反射拍到；第一人称时激活，隐藏主播本体全部 Renderer
  - `Viewers`：9 位初始观众（4 种头饰 + 主角「我」金冠）**站在对岸中央弧**（半径 11.3m，避开树/灌木/石/灯笼/香蒲/栈桥），面向塘心并各自带 6°~14° 的随机偏头；整体放大到 1.30 倍（体型 0.94~1.08 微差），9 套亮色衣装轮换；`NameTags` 下每人一块 `NameTag` 切角底板名牌（4 层高度错开）
  - `Backdrop_Dusk`（v7）：`BG_Hillside / BG_Ridges / BG_Trees / BG_Village / BG_GlowStatic / BG_Mist_* / BG_SkyLanterns / BG_Fireflies / BG_NightSky / BG_BankFill` —— 全部由 `BackdropBuilder.Build()` 程序化生成（顶点色网格内嵌在场景，无外部模型）
  - `ViewerTemplate_0..7`：8 个隐藏的观众模板（挂 `ViewerActor`，各带一套衣装配色），供 `ViewerJoinManager.Join()` 运行时轮流实例化
  - `ViewerJoin`：`ViewerJoinManager`（模板、观众根节点、相机、礼物导演、初始观众、53 个站位 `slots`）
  - `FishSchool`：13 尾新鱼（4 种）沿椭圆轨道巡游（`FishSwimmer`），**默认潜在池底 y=-1.02~-1.10 且 Renderer 关闭**，第一/第三人称都看不到；礼物触发时 `FishSwimmer.Surprise()` 让鱼群上浮到 y≈-0.40 亮相数秒再沉回去
  - `FX_Library`：9 个 FX 模板（未激活，置于 y=-100）；`FX_Runtime` 为运行时特效挂载点
  - `GiftDirector`：礼物定义（名称/价格/时长/模板）、计费累计（`diamonds` / `giftCount`）、`joinManager` 引用、可选 UGUI 文本引用

---

## 5. 关键参数速查（与网页版完全一致）

| 项 | 值 |
| --- | --- |
| 池塘半径 / 岸沿 / 水面高度 | 9.44m / 9.86m / y=0 |
| 主播站位 | **(0, 0.62, -5.6)**（v7 后移 1.6m；`PondCamera.streamerBase`、`SM_Fisherman.position`、`StreamerController.basePos` 同步） |
| 栈桥 | v7 截短：木板 z −9.3..−5.12（12 块），纵梁 6.66m→4.63m，前端立柱/横梁/托盘/灯笼柱/纸灯笼/鱼篓/木桶整体后移 1.64m；原位 z∈(−5.05,−3.2) 的前端木板/立柱等 14 个部件隐藏 |
| 浮漂初始位 | (0.42, 0.08, 1.15) |
| 第三人称竖屏机位（9:16，俯视全塘） | 相机世界 pos (0, 12.50, -20.50) → lookAt (0, 0.32, 0.80)，FOV 66（v7 起改以 `PondCamera.tpAnchor=(0,0.62,-4)` 为基准 + 偏移 (0,11.88,-16.5)，主播后移后构图保持不变） |
| 第三人称横屏机位（16:9，俯视全塘） | 相机世界 pos (0, 10.60, -17.20) → lookAt (0, 0.25, 0.80)，FOV 46（相对偏移 `(0,9.98,-13.2)`） |
| 第一人称眼位 | 世界 pos (0, 2.46, -5.30) → lookAt (0.06, 0.56, 0.90)，FOV 60（v7：相对主播 basePos `(0,1.84,0.30)` → `(0.06,-0.06,6.5)`，眼位随主播一起后移 1.6m） |
| 第一人称出镜（FP_Rig） | 右手 `Hand_0` + 鱼竿克隆、袖管圆柱、竿梢 `FP_RodTip`、鱼线 `FP_Line`（`renderQueue=3150`，宽 0.018）终点=主播 basePos+`(-1.42,-0.52,8.04)`（浮漂处）；呼吸晃动 `sin(t*0.8)*0.006 / sin(t*1.25)*0.005` |
| 视角切换 | V 键 / 右上「视角」按钮；`PondCamera.SetFirstPerson(bool)`、`ToggleView()`；礼物触发时 `ForceThirdPerson(时长+0.9s)` 自动切第三人称再回第一人称 |
| 观众站位 | 初始 9 位在远岸中央弧（`viewerSpots`：angle -0.7679 / -0.5760(r12.50) / -0.3840 / -0.1920 / 0 / 0.1920 / 0.3840 / 0.5760(r12.38) / 0.7679，其余半径 11.30，y 0.17）；`ViewerJoinManager.slots` 共 **53 个**预扫站位（含第二排 far1/far2 与前景弧 fore1/fore2，避让半径 0.78m） |
| 头顶 ID 名牌 | `NameTag`（v7 重写）：切角八边形深蓝黑底板（alpha 0.62）+ 暖金描边（alpha 0.55），板宽按 ID 字符数自适应 `max(0.86, units*0.24+0.26)`；`TextMesh` fontSize 72 / characterSize 0.034，暖金 (1,0.94,0.72) + 阴影偏移 (0.016,-0.022,-0.004)；初始 9 位高度 `2.36 + (i%4)*0.46`（四层错开，相邻两位不同层），新加入观众 `2.36 + (r>12.6 ? 1.10 : 0) + (i%3)*0.50`；面向相机，距离缩放 `clamp(dist/14, 0.55, 3.4)` × `tagScale 0.94`，人数 >14 / >22 / >34 时整体再乘 0.86 / 0.74 / 0.64 |
| 弹幕加入 | `ViewerJoinManager.Join(昵称)` / `JoinRandom()`（J 键 / HUD 按钮）：按 `_cursor` 轮询 53 站位，空位从 8 套 `templates` 轮流实例化（自带衣装/体型），满员则复用该站位观众换 ID 重落；新观众追加进 `GiftDirector.viewers` |
| 主光 / 轮廓 / 补光 | `#ffb878` ×2.6 @(10, 9.5, -14) 软阴影 / `#7fa8ff` ×1.4 @(-8, 7, 14) / `#ffc090` ×1.6 @(5.5, 5.2, 14) |
| 半球光 / 雾 | `#93a8e8`↔`#3a4054` ×1.05 / `#2a3258` 指数平方 0.0075 |
| 天空穹顶 | `sky_dusk.jpg`，旋转 **−3π/4**，强度 1.18，色调 (0.94, 0.88, 0.92)，`_VShift` 0.04（所有颜色 `.linear` 转换） |
| 水面 | 深 `#03111b` 浅 `#0c3540`，不透明度 0.90，扰动 0.4，泡沫边 8.95→9.42 |
| 后期 | 曝光 1.18 / 对比 1.06 / 饱和 1.12 / 暗角 0.42 / 颗粒 0.012 / 色差 0.003 |
| 观众站位 | 初始 9 位在远岸中央弧 + 其余 44 个补位见上（已替代 v5 的 9 个环湖站位） |
| 鱼群 | 4 种新鱼 13 尾，默认 y=-1.02~-1.10 且 Renderer 关闭；礼物触发时上浮到 y≈-0.40 亮相（`FishSwimmer.Surprise(时长+0.6s)`） |
| 礼物时长 | 仙女棒 4.4s、药丸 4.7s、魔法镜 5.2s、甜甜圈 4.9s、电池 4.6s、爱心 5.4s、话筒 6.1s、空投 6.6s、喷射 7.6s |
| 礼物热键（v7 修复） | `GiftDirector.Update()` 每帧轮询 `Alpha1..Alpha9` / `Keypad1..Keypad9` → `FireHotkey(n)`（帧号 `_hotkeyFrame` 去重）；`OnGUI()` 的 `EventType.KeyDown` 再兜底一次并 `Event.current.Use()`；触发后金色回执显示在 `topH + 58` |
| 远景背板 `Backdrop_Dusk` | 地形 `BG_Hillside` z 16.4→60（y −0.28→4.3）；远山 3 层 `BG_Ridges` z=122/88/66；`BG_Trees` 约 118 棵 + 16 丛岸侧灌木（z 25..50，x≤36）；`BG_Village` 7 座屋 + 五层塔 @(−10.8, 41) + 2 条渔舟；雾带 `BG_Mist_Near/Mid/Far`（+ 补雾片）；`BG_SkyLanterns` 16 盏孔明灯（`AmbientFloat` 升空循环）；`BG_Fireflies` 48 只；`BG_NightSky` 210 颗星 + 月亮（方位 15.5° / 仰角 13.4°，半径 156m，位于天空穹顶半径 170m 之内）；`BG_BankFill` 4 盏远岸点光（±6.6, 2.7, 13.2 暖橙 2.1/15m；±12, 3.4, 13.8 粉 1.2/13m） |
| 背板材质 | `BG_Backdrop.mat`（`CinematicPond/Backdrop`）：`_HazeColor #5a4a78`、`_HazeStart 24`、`_HazeEnd 150`、`_HazeMax 0.70`；`BG_Additive.mat`（`AdditiveGlow` + `glow_soft.png`，queue 3010）；`BG_Mist.mat`（`MistBand`）；`BG_NightSky.mat`（`StarGlow` + `glow_soft.png`，queue 2950） |
| 9 款礼物总价 | **2399 钻**（1+10+19+52+99+199+299+520+1200） |

---

## 6. 接入直播间与二次开发

- **触发礼物**：`GiftDirector.TriggerGift("heart")` 或 `TriggerGiftByIndex(6)`；键盘热键由 `GiftDirector.PollGiftHotkeys()` 轮询（`FireHotkey(1..9)`，Game 视图需处于焦点状态，即先在 Game 面板点一下）。抖音弹幕/礼物回调（或你们的直播 SDK、MQTT/WebSocket 网关）里按礼物名映射到 `wand / pill / mirror / donut / battery / heart / mic / airdrop / jet` 即可；钻石累计已在 `diamonds` 里，可挂 `diamondsText` / `giftCountText`。
- **弹幕「加入」→ 观众落位 + 头顶 ID**：直接调场景里 `ViewerJoin` 对象上的 `ViewerJoinManager.Join("观众昵称")`（或 `JoinRandom()` 随机演示昵称）。它会在 53 个预扫岸上站位里按顺序找空位，实例化 `ViewerTemplate` 生成 `SM_Viewer_<昵称>`（`ViewerActor.Configure(昵称,false)` + `DropIn(0)`）、挂 `NameTag` 名牌、加入 `GiftDirector.viewers`；满员后轮换站位重落。`joinManager.simulateKey=false` 可关掉 J 键模拟；名牌高度/大小在 `ViewerJoinManager.tagHeight / tagScale` 调。
- **合并 DrawCall**：`World_DuskPond.glb` 的节点按物件分组（SM_DockPier / SM_StoneLantern …），上大屏前建议用编辑器把静态节点勾 Static 并烘焙光照 / 合批；或使用 GPU Instancing。
- **换成 URP/HDRP**：本包着色器为 Built-in RP 编写。URP 下可：
  - 水面：用 `Shader Graph` 参照 `PondWater.shader` 重写，反射仍由 `PondWater.cs` 输出 `_ReflectionTex` + `_ReflectionMatrix`；
  - 天空：材质换 Unlit + 贴图，或用 Skybox/Panoramic；
  - 调色：改用 Volume（Color Adjustments / Vignette / Film Grain / Chromatic Aberration）并照抄第 5 节数值；
  - PBR 材质把 Standard 换成 `Universal Render Pipeline/Lit`（`_BaseColor`、`_Smoothness`、`_BumpMap`）。
- **鱼朝向 / 隐藏**：`FishSwimmer.yawOffset` 默认 0°，若模型头朝后填 180；`hiddenByDefault=true` 默认潜在水底不渲染，`revealY=-0.40` 是上浮亮相高度；想常驻可见把 `hiddenByDefault` 取消勾选即可。
- **特效形态**：Unity 侧 9 个 `FX_*.glb` 是各礼物特效在 Web 版演出中段的**静态 3D 快照**（完整模型 + 正确材质与位置），`GiftDirector` 用「弹出→停留→消退」的生命周期驱动，并同步主播/观众状态与震屏；粒子、闪电抖动、冲击波扩散等动态细节在 Web 版（three.js）里是程序化的，Unity 侧建议用 VFX Graph / Particle System 按 `Data/scene_manifest.json → fx` 的时长重新编排。
- **Bloom**：Built-in RP 可用 Post Processing Stack v2（Bloom: 强度 0.36、阈值 0.9、扩散 0.72）叠加；`CinemaPostFX` 只做了调色部分。

---

## 7. 资产来源声明

包内全部 3D 模型、PBR 贴图、天空全景、主视觉、着色器与脚本均为本项目原创生成（程序化 PBR 贴图管线 `tools/gen_textures.py` + AI 生成主视觉/全景 + three.js 场景构建并经 GLTFExporter 导出），无第三方受版权限制素材；仅依赖 three.js（MIT）、Unity glTFast（Apache-2.0）。
