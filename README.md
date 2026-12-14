# squishyStore

捏捏网店小游戏项目，目标平台为 Steam。

## Unity Demo 工程

- 工程目录：[SqueezeDemo](SqueezeDemo/)
- 引擎：Unity 6000.3.30f1（Unity 6.3 LTS）
- 编辑器位置：`F:\Unity\Editors\6000.3.30f1\Editor\Unity.exe`
- Unity CLI：`F:\Unity\CLI\bin\unity.exe`

### 打开方式

1. 用 Unity Hub 或 Unity Editor 打开 `SqueezeDemo`
2. 打开 `Assets/Scenes/SampleScene.unity`
3. 点击 Play

首次打开需要登录 Unity 账号并激活许可证。命令行登录：

```powershell
F:\Unity\CLI\bin\unity.exe auth login
```

原型使用运行时引导自动创建 3D 场景和 UI，不需要手动拖拽对象。

### 当前 Demo 范围

- 圆馒头 × 4 种主馅 × 3 种加料 × 2 种装饰 × 2 种袋子
- 试捏事件：袋响 + 脆 / 爆浆 / 拉丝 / 软糯 / 闪
- 试捏判定、评分、建议单价
- 程序化占位音效
- 详细说明见 [SqueezeDemo/README.md](SqueezeDemo/README.md)

## 文档

- [Steam 小游戏可行性方案](docs/steam-game-plan.md)
- [捏捏网店 MVP 最简化执行方案](docs/mvp-plan.md)
- [两周 Demo 技术方案与开发软件清单](docs/two-week-demo-tech-plan.md)
- [研发进度日志](docs/dev-progress.md)
