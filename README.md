<h1 align="center">Knoki</h1>

<p align="center">
  <strong>Windows 桌面 AI 助手</strong><br>
  文本与截图问答 · 中英互译 · 要点提炼
</p>

<p align="center">
  <a href="docs/guide.zh-CN.md">简体中文</a> · <a href="docs/guide.zh-Hant.md">繁體中文</a> · <a href="docs/guide.en.md">English</a> · <a href="docs/guide.ja.md">日本語</a>
</p>

<p align="center">
  <strong><a href="https://github.com/Alvvvvays/knoki/releases/download/v1.0.0/Knoki-Setup-1.0.0.exe">下载安装版</a></strong> · <a href="https://github.com/Alvvvvays/knoki/releases/download/v1.0.0/Knoki-1.0.0.exe">免安装版</a> · <a href="https://github.com/Alvvvvays/knoki/releases/tag/v1.0.0">1.0 更新说明</a>
</p>

<p align="center">
  <img src="docs/demo.gif" width="536" alt="粘贴温度曲线截图，查询升温最快的时段">
  <br><em>截图问答演示（模拟数据与回答）</em>
</p>

Knoki 在当前应用上方打开独立的对话窗口，支持通过悬浮球、系统托盘或自定义快捷键调用。收起窗口后，模型继续生成回答，悬浮球显示处理状态。

## 主要功能

- **多轮对话**　逐段显示模型回答。向上滚动时，窗口保留当前阅读位置。单击向下箭头可返回最新内容。
- **截图问答**　粘贴截图或拖入 PNG、JPEG 文件，发送前可放大预览。每次提问可附一张图片，需使用支持图像输入的模型。
- **翻译与摘要**　粘贴原文后，选择「中英互译」或「提炼要点」。发送前可编辑指令，指定术语、摘要长度或输出格式。
- **历史与收藏**　按问题、回答或模型检索历史记录，支持星标收藏。复制回答时保留 Markdown 表格和公式源码。

<details>
<summary>示例 · 将会议记录整理为任务表</summary>

<img src="docs/answer.png" width="510" alt="按时间、事项和负责人三列整理会议安排的示例">

</details>

## 安装与配置

适用于 Windows 10 和 11，需安装 .NET Framework 4.8。应用界面为简体中文。模型调用需使用个人或组织提供的 API 密钥，费用由所选服务商收取。

1. 运行安装程序，或直接启动免安装版。两个版本均未签名。
2. 单击窗口顶部的「连接模型」，选择 OpenAI、DeepSeek 或自定义兼容接口。填写 API 密钥和模型 ID，单击「保存」。
3. 输入问题，按 `Enter` 发送。按 `Esc` 收起窗口。单击顶部模型名称可切换模型或修改全局快捷键。

[模型配置](docs/guide.zh-CN.md#模型配置) · [快捷键](docs/guide.zh-CN.md#快捷键) · [升级说明](docs/guide.zh-CN.md#安装或升级) · [SHA-256 校验值](https://github.com/Alvvvvays/knoki/releases/download/v1.0.0/SHA256SUMS.txt)

<details>
<summary>数据存储与旧版升级</summary>

Knoki 通过 HTTPS 将 API 密钥、问题、当前对话的上下文及本次附图发送至所选服务商。设置和历史记录保存在 `%LOCALAPPDATA%\QuickAI`，使用当前 Windows 账户的 DPAPI 加密。卸载后仍保留本地数据。

从 Quick AI 升级前，请将未发送的草稿另行保存，在系统托盘菜单中选择「退出」，再运行安装程序。升级保留原有设置、历史记录和收藏。

[数据传输与存储说明](docs/guide.zh-CN.md#数据与升级)

</details>

<details>
<summary>源码构建与测试</summary>

在项目根目录下使用 Windows PowerShell 运行以下命令。构建环境需具备 .NET Framework 4.8，测试使用模拟请求，无需 API 密钥。

```powershell
.\build.ps1
.\tests\CheckApi.ps1
.\tests\CheckWindow.ps1
.\installer\BuildSetup.ps1
```

`CheckWindow.ps1` 需要支持创建独立桌面的本地 Windows 会话。添加 `-Film` 参数可将演示帧导出至 `bin\WindowTests\frames`。

为兼容旧版，构建产物沿用 `bin\QuickAI.exe`、`bin\QuickAI.msi` 和 `bin\QuickAI-Setup.exe`。发布时，主程序和安装程序分别命名为 `Knoki-1.0.0.exe` 和 `Knoki-Setup-1.0.0.exe`。

</details>

[MIT 许可证](LICENSE) · [报告问题](https://github.com/Alvvvvays/knoki/issues) · 托盘和全局快捷键的交互借鉴了 [FloatingAI](https://github.com/flashthb/FloatingAI)。
