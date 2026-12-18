# Godot 4 特效转译 Unity Built-in（内置渲染管线）手册与对照表

本目录包含从 `res/10_Godot与跨引擎特效源码保留` 中各套 Godot 4 程序化特效包（`Earth/Water/Wind Spells`、`REEBOO Stylized VFX Pack 2`、`Binbun ElectricFX / ExplosionFX / LootVFX / HitFX`、`Tornado VFX`、`Cozy 3D VFX`）转译而成的 **Unity Built-in (`UnityCG.cginc`) 着色器与运行时粒子系统方案**。

---

## 一、核心渲染架构与管线映射

Godot 4 的 3D 粒子特效由 **模拟层（`GPUParticles3D` / `CPUParticles3D` + `ParticleProcessMaterial`）** 与 **绘制层（`shader_type spatial;` `.gdshader` / `VisualShader .tres`）** 两部分组成；转译到 Unity Built-in 时采用 **Shuriken `ParticleSystem`（开启 Custom Vertex Streams） + `ShaderLab CGPROGRAM`** 一一对应：

| Godot 4 语法 / 节点属性 | Unity Built-in 对应实现 | 转译注意事项 |
| :--- | :--- | :--- |
| `INSTANCE_CUSTOM.y / INSTANCE_CUSTOM.w` (`FX_AGE`) | `ParticleSystemVertexStream.AgePercent` (`TEXCOORD0.z`) | 粒子生命周期归一化进度 `0..1`；若挂在普通 `MeshRenderer` 上则通过材质 `_ManualAge` 属性驱动 |
| `INSTANCE_CUSTOM.x`（随机初始角/种子） | `ParticleSystemVertexStream.StableRandomX` (`TEXCOORD0.w`) | 每个粒子恒定随机数 `0..1`，用于水花分叉数、泡沫破裂顺序、烟雾噪波偏移 |
| `UV`（Godot Quad 左上角为 `(0,0)`） | `float2(uv.x, 1.0 - uv.y)` | Unity Quad 左下角为 `(0,0)`，对闪电顶底方向（`y: 0->1`）与受光烟团需翻转 `V` 轴 |
| `mod(x, y)` | `x - y * floor(x / y)` (`gd_mod`) | **严禁直接换为 `fmod`**，HLSL `fmod` 对负数保留负号，会导致极坐标条纹与哈希断裂 |
| `mix` / `fract` / `atan(y,x)` / `dFdx` | `lerp` / `frac` / `atan2(y,x)` / `ddx` | `fwidth(x)` 在 `#pragma target 3.0` 下可直接保留用于程序化图形抗锯齿 |
| `TIME` / `FRONT_FACING` | `_Time.y` / `dot(worldNormal, viewDir) >= 0` | 避免部分平台 `VFACE` 语义差异，直接用世界法线与视线点积判断正背面 |
| 轴向广告牌（`vfx_bolt.gdshader` 绕 Y 轴朝向相机） | 顶点着色器提取 `unity_ObjectToWorld` 第 2 列（局部 Y 轴）与视线叉积重构右向量 | 支持任意两点连线拉伸闪电面片并自动朝向主相机与水面反射相机 |
| `VisualShader (.tres)`（如 `tornado/whiteT.tres`） | 读取 `.tres` 内嵌 `code = "shader_type spatial; ..."` 段落转译 | 保留原图极坐标/双层噪波滚动与顶点正弦摇摆（Wobble），合并至 `GD_TornadoSwirl.shader` |

---

## 二、已转译着色器清单与原包对应关系

| Unity 着色器文件 | 源 Godot 文件 | 在《青岚湖》中的实际应用 |
| :--- | :--- | :--- |
| `GodotVfxCommon.cginc` | `fx/shared/common.gdshaderinc` + `Binbun util/*.gdshaderinc` | 提供 `gd_mod`、程序化哈希/FBM 噪波、色相偏移 `gd_shift_hue`、Overlay 混合与粒子寿命解析 |
| `GD_WaterRippleSplash.shader` | `ripple.gdshaderinc` + `water_splash.gdshader` | **彻底解决原工程全局只能显示 1 个波纹的缺陷**：支持全场 8 钓位并发多层抗锯齿水波纹环（含径向飞溅短线）与多指破水水花 |
| `GD_WaterBand.shader` | `water_band.gdshader`（`tidal_nova.tscn`） | 无盖圆柱体上的 3D 立体水冠（带飞溅水滴指）、扩散浪墙与盘旋水带，用于起大鱼、金鳞跃水与苍龙破水/入水 |
| `GD_FoamAndPuff.shader` | `water_foam.gdshader` + `puff.gdshader` + `explosion_smoke.gdshader` | Mode 0：7 气泡逐个破裂的卡通水沫团（咬钩挣扎/落水）；Mode 1：三色阶 FBM 侵蚀烟雾团（仙女棒恶作剧紫烟、炸鱼桶浓烟、空投落地尘） |
| `GD_LightningBolt.shader` | `REEBOO vfx_bolt.gdshader` + `ElectricFX zap.gdshader` | 5 阶 FBM 分叉高频闪烁雷电链，用于礼物 5「能量电池 · 雷霆过载」从空中电池劈向全场各钓位 |
| `GD_TornadoSwirl.shader` | `REEBOO vfx_magic_swirl.gdshader` + `tornado/whiteT.tres` | 配合 `tornado.obj` 实现双层滚动噪波 3D 漏斗旋风，用于礼物 4「甜甜圈 · 糖霜漩涡」与礼物 8「苍龙出水」高压水柱 |
| `GD_LootGlowTube.shader` | `GodotLootVFX glow_tube.gdshader` + `billboard_flare.gdshader` | 菲涅尔柔边流光神光柱与极坐标放射星芒，用于礼物 7「神秘空投」开箱冲天金光与礼物 3「能力药丸」增益光柱 |
| `GD_StylizedParticle.shader` | `REEBOO vfx_particle.gdshaderinc` + `HitFX four_point_star.gdshader` | 通用风格化粒子与序列帧（Flipbook）着色器，内置四角星芒、十字闪光、冲击环、流光条与 4x4/6x5 序列帧播放 |

---

## 三、`ParticleProcessMaterial`（`.tscn`）参数转 Unity Shuriken 速查

1. **`explosiveness = 1.0` + `one_shot = true` + `amount = N`**：对应 Unity `Emission` 关闭 `rateOverTime`，改用 `ParticleSystem.Emit(EmitParams, N)` 单次爆发（多处共用同一发射器即可合批为 **1 个 DrawCall** 且 **0 GC**）。
2. **`initial_velocity_min / max` + `spread` + `direction`**：对应 Unity `EmitParams.velocity` 在锥角内按随机速率采样，或 `ShapeModule (Cone, angle = spread)`.
3. **`damping_min / max`**：对应 Unity `LimitVelocityOverLifetimeModule.dampen`。
4. **`scale_curve` / `alpha_curve` / `color_ramp`**：对应 Unity `SizeOverLifetimeModule` 与 `ColorOverLifetimeModule` 渐变。
5. **开启自定义顶点流（C# 代码）**：
   ```csharp
   var psr = ps.GetComponent<ParticleSystemRenderer>();
   psr.SetActiveVertexStreams(new List<ParticleSystemVertexStream> {
       ParticleSystemVertexStream.Position,
       ParticleSystemVertexStream.Normal,
       ParticleSystemVertexStream.Color,
       ParticleSystemVertexStream.UV,
       ParticleSystemVertexStream.AgePercent,
       ParticleSystemVertexStream.StableRandomX
   });
   ```
