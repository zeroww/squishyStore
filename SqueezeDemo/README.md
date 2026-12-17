# SqueezeDemo — 两周试捏评分原型

Unity 版本：**6000.3.30f1（Unity 6.3 LTS）**

## 打开方式

1. 用 Unity Hub / Unity Editor 打开本目录（`D:\project\squeezeToy\SqueezeDemo`）
2. 打开 `Assets/Scenes/SampleScene.unity`
3. 点击 Play

本原型使用运行时引导（`SqueezeDemoBootstrap`）自动构建 3D 场景和 UI，所以不需要手动拖拽对象或绑定预制体。如果工程里还没有可用场景，任何空场景都可以按 Play。

> 首次打开 Unity 需要登录 Unity 账号并激活许可证。若在 CLI 环境中，可先执行 `F:\Unity\CLI\bin\unity.exe auth login`。

## 操作

- 主界面：用 `<` / `>` 切换主馅、加料、装饰、袋子；也可以点“快速配方”
- 点击“开始试捏”
- 鼠标移到捏捏上，按住左键直接捏压；拖动可以改变受力点
- 按得越久，局部凹陷越深；松手后回弹
- 试捏 15 秒后自动结束并显示评分和建议单价
- 结果页可“再来一次”或“换配方”

## 当前原型范围

- 圆馒头造型 × 4 种主馅 × 3 种加料 × 2 种装饰 × 2 种袋子
- 试捏事件：袋响 + 脆 / 爆浆 / 拉丝 / 软糯 / 闪（由材料标签决定）
- 直接鼠标射线捏压，按命中点产生局部凹陷
- 连续挤压音效 + 事件音效（程序化占位，正式素材后续替换）
- 临时评分：触发爽点 + 最大挤压强度
- 建议单价：基础价值 × 评分倍率
- 仅验证试捏手感与评分；购买、库存、经营、顾客、存档、视频导出均未实现

## 源码结构

```text
Assets/
  Resources/demo-config.json      材料、价格、预设配方
  Scripts/DemoData.cs             数据类型与配方计算
  Scripts/DemoAudio.cs            程序化音效
  Scripts/DemoUi.cs               运行时生成的 UGUI 界面
  Scripts/SqueezeBody.cs          挤压变形
  Scripts/SqueezeDemoController.cs 状态机、事件、评分、特效
  Scripts/SqueezeDemoController.cs 末尾的 Bootstrap 负责自动启动
```

## 已知限制

- 3D 画面是程序化占位效果，不是正式美术
- 当前是直接鼠标捏压的第一版：局部凹陷 + 整体压缩 + 回弹，还不是完整软体
- 脆壳暂时隐藏，避免遮挡本体捏痕；真正的壳裂、剥落和内部露出尚未实现
- 音效仍由代码合成，只是比上一版多了连续挤压循环；正式版需要录制或委托制作
- 输入只支持鼠标，暂不支持手柄
- 没有存档和设置菜单
