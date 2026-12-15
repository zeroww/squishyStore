# 研发进度日志

> 最新记录在上。按日期追加，时间使用中国标准时间（UTC+8）。

## 2026-12-15

### 今日完成

- 已激活 Unity Personal 许可证
- 首次打开 `SqueezeDemo` 工程，完成 Unity 包解析和资源导入
- 解决 Input System 1.12.0 与当前编辑器的编译兼容问题：移除未使用的 Input System 包及相关输入资产，改用旧版 Input Manager
- 编辑器内脚本编译通过，已打开 `Assets/Scenes/SampleScene.unity`
- Unity 生成了脚本和资源的 `.meta` 文件，已纳入版本管理

### 当前状态

- Unity 6.3 LTS 编辑器已打开项目，当前场景为 `SampleScene`
- 尚未在自动化环境中完成 Play 模式的运行时验证，需要手动点击 Play 试玩
- 下一步：在编辑器内验证配方切换、试捏判定、评分和单价，修复运行时问题后进入 5 人试玩

## 2026-12-14

### 今日完成

1. **确定项目方向与范围**
   - 项目定位：面向 Steam 的单机「捏捏网店」经营游戏
   - 核心循环：买材料 → 组合配方 → 做样品 → 试捏评分 → 批量上架 → 接待顾客 → 升级店铺
   - 明确首版不做的内容：真实视频导出、联网、账号、3D 店面、剧情、正式美术

2. **完成三份方案文档**
   - `docs/steam-game-plan.md`：Steam 小游戏整体可行性方案
   - `docs/mvp-plan.md`：网店经营 MVP 最简化执行方案
   - `docs/two-week-demo-tech-plan.md`：两周 Demo 技术方案、软件清单与执行计划

3. **开发环境准备**
   - 检查本机硬件与软件环境
   - 安装 Unity CLI 到 `F:\Unity\CLI`
   - 安装 Unity 6000.3.30f1（Unity 6.3 LTS）到 `F:\Unity\Editors\6000.3.30f1`
   - 确认 Windows Build Support 已安装

4. **创建两周 Demo 工程**
   - 工程目录：`D:\project\squeezeToy\SqueezeDemo`
   - 使用 Unity 官方 3D URP 模板搭建工程结构
   - 输入设置改为兼容新版和旧版 Input API
   - 加入 5 个 C# 脚本、配方配置和工程 README

5. **加入试捏原型**
   - 4 种主馅、3 种加料、2 种装饰、2 种袋子、4 个预设配方
   - 试捏事件：袋响 + 脆 / 爆浆 / 拉丝 / 软糯 / 闪
   - 压力判定、完美/普通/失误、连击、评分、建议单价
   - 程序化占位音效
   - 运行时自动创建 3D 场景和 UGUI 界面

6. **验证与版本管理**
   - 使用 Unity 6.3 程序集和 UGUI 程序集做静态编译检查，5 个脚本通过
   - 初始化 Git 仓库并推送到 GitHub
   - 已推送提交：
     - `ecfe38f` — first commit
     - `9cb5bcc` — Add Unity two-week squeeze demo project

### 当前状态

- 工程已完成初始化，Unity 编辑器已安装，Windows Build Support 可用
- **Unity 许可证尚未激活**：`unity license status` 为空
- 因此编辑器还没有启动过，`Library` 尚未生成，运行时效果尚未验证
- 目前可确认：工程结构、配置和 C# 静态编译通过；不能确认：首次包解析、实际运行、输入、音效和性能

### 下一步

1. 登录并激活 Unity 个人许可证
2. 打开 `SqueezeDemo`，等待 URP / Input System 包解析完成
3. 打开 `Assets/Scenes/SampleScene.unity`，点击 Play
4. 验证配方切换、试捏判定、评分和单价
5. 修复首次运行时的问题，并打磨 3D 变形容积与音效
6. 找 5 位测试者试玩，记录反馈后决定是否进入经营层 MVP

### 环境备忘

- Unity CLI：`F:\Unity\CLI\bin\unity.exe`
- Unity 编辑器：`F:\Unity\Editors\6000.3.30f1\Editor\Unity.exe`
- 项目：`D:\project\squeezeToy\SqueezeDemo`
- 远程仓库：<https://github.com/zeroww/squishyStore>
- 注意：C 盘空间偏紧，Unity 安装和下载缓存均放在 F 盘
- 首次打开工程可能需要联网解析 Unity 包；许可证激活后才能正常进入编辑器
