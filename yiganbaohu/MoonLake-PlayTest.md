# MoonLake 写实鱼获实测

Unity 2022.3.62f3c1 · Windows DX11 · 编辑器 Play · 默认开局 · 1 倍速 · VSync 1。

使用原场景的 240 秒回合计时与结算逻辑。没有注入观众或礼物，未进行直播并发压测。

## 结果

从进入 Play 后首次采样到结算，18,687 次采样，平均 77.5 FPS，中位帧间隔 11.88 ms，P95 21.82 ms，P99 26.50 ms，最大 216.83 ms。

排除最初 5 秒后，18,355 次采样，平均 77.7 FPS，中位帧间隔 11.86 ms，P95 21.78 ms，P99 26.44 ms，最大 216.83 ms。

| 帧间隔超过 | 整局次数 | 最初 5 秒后次数 |
|---|---:|---:|
| 33.33 ms | 32 | 30 |
| 50 ms | 15 | 13 |
| 100 ms | 4 | 3 |
| 150 ms | 1 | 1 |
| 500 ms | 0 | 0 |
| 1000 ms | 0 | 0 |

## 每分钟采样

- 第 1 分钟，4,590 次采样，平均 76.5 FPS，中位帧间隔 12.10 ms，P95 22.24 ms，P99 25.98 ms，最大 106.72 ms。
- 第 2 分钟，4,637 次采样，平均 77.3 FPS，中位帧间隔 11.53 ms，P95 22.30 ms，P99 28.32 ms，最大 216.83 ms。
- 第 3 分钟，4,612 次采样，平均 76.9 FPS，中位帧间隔 12.00 ms，P95 21.65 ms，P99 26.60 ms，最大 40.56 ms。
- 第 4 分钟，4,766 次采样，平均 79.4 FPS，中位帧间隔 11.74 ms，P95 20.79 ms，P99 25.69 ms，最大 39.62 ms。

## 最长的五次帧间隔

- 第 68.73 秒，216.83 ms
- 第 101.41 秒，120.65 ms
- 第 0.11 秒，106.72 ms
- 第 70.67 秒，102.05 ms
- 第 69.89 秒，95.73 ms

## 测量范围

通过 EditorApplication.update 检测 Time.frameCount 变化，使用 Stopwatch 记录相邻采样间隔。包含编辑器负载，不能代表独立包 GPU 耗时。脚本重载和进入 Play 前的等待不计入平均帧率。

对照鱼获表核对了 47 个键与预制体名称。19 个新增模型已在独立工程通过加载、材质检查和渲染。整局为随机抽取，不能证明每种模型都在本局被钓到。

## 日志

```
21:34:19 Starting MoonLake
21:34:23 duration=240 goal=1000 timeScale=1 target=-1 vSync=1
21:34:23 game=0 frame=1 ms=106.7 errors=0
21:34:43 game=20 frame=1298 ms=14.8 errors=0
21:35:03 game=40 frame=2603 ms=11.9 errors=0
21:35:23 game=60 frame=4601 ms=13.8 errors=0
21:35:32 game=68 frame=5361 ms=216.8 errors=0
21:35:43 game=80 frame=6066 ms=12.3 errors=0
21:36:03 game=100 frame=7513 ms=9.2 errors=0
21:36:23 game=120 frame=9239 ms=9.7 errors=0
21:36:43 game=140 frame=10886 ms=11.7 errors=0
21:37:03 game=160 frame=12291 ms=12.1 errors=0
21:37:23 game=180 frame=13851 ms=7.9 errors=0
21:37:43 game=200 frame=15847 ms=22.1 errors=0
21:38:03 game=220 frame=17304 ms=19.8 errors=0
21:38:23 game=240 frame=18613 ms=13.0 errors=0
21:38:24 finished=True frames=18687 errors=0 seconds=241.24
21:38:25 Returned to edit mode
```
