<p align="center">
  <a href="docs/guide.zh-CN.md">简体中文</a>　·　<a href="docs/guide.zh-Hant.md">繁體中文</a>　·　<a href="docs/guide.en.md">English</a>　·　<a href="docs/guide.ja.md">日本語</a>
</p>

![Knoki 1.0 翻译演示，使用默认快捷键和模拟回答](docs/demo.gif)

<p align="center">
  <strong><a href="https://github.com/Alvvvvays/knoki/releases/download/v1.0.0/Knoki-Setup-1.0.0.exe">下载 Windows 安装版</a></strong>　·　<a href="https://github.com/Alvvvvays/knoki/releases/download/v1.0.0/Knoki-1.0.0.exe">免安装版</a>　·　<a href="https://github.com/Alvvvvays/knoki/releases/tag/v1.0.0">版本说明</a>
</p>

# Knoki

写邮件时卡在一句英文上？把这句话贴进 Knoki，点左下角的翻译图标，按 <kbd>Enter</kbd> 发送。等回答写完，在空输入框里按 <kbd>Ctrl</kbd> + <kbd>C</kbd> 复制。按 <kbd>Esc</kbd> 收起窗口，接着写邮件。

Knoki 原名 Quick AI，适用于 Windows 10 和 11。桌面界面为简体中文，需要你自己的 API 密钥。上面的动图使用模拟回答，实际用量由所选服务商计费。

## 第一次打开

1. 下载安装版，或双击免安装版试用。两者共用同一份设置和历史。两个文件均未签名。
2. 点顶部的「连接模型」，选择 OpenAI、DeepSeek 或「自定义兼容」，填写 API Key 和模型 ID 后点「保存」。以后点模型名就能改设置。
3. 输入问题，或按 <kbd>Ctrl</kbd> + <kbd>V</kbd> 粘贴一张截图。点击缩略图可以先检查要发出去的内容。

你可以点悬浮球、托盘图标或用快捷键唤出 Knoki。想换成顺手的组合，点模型名，在「快捷键与启动」里点「录制」，按下新组合后保存。

[查看连接设置图解](docs/guide.zh-CN.md) · [快捷键和常见问题](docs/guide.zh-CN.md#快捷键) · [下载文件校验值](https://github.com/Alvvvvays/knoki/releases/download/v1.0.0/SHA256SUMS.txt)

从旧版升级时，先在托盘图标上右键选「退出」，再运行安装版。原来的设置、历史记录和收藏都会保留。

## 两个常用场景

| 看图找出变化最快的时段 | 刚开完会，要把任务分下去 |
| --- | --- |
| <img src="docs/screenshot.png" width="410" alt="发送前预览粘贴的趋势图"> | <img src="docs/answer.png" width="410" alt="会议安排整理成时间、事项和负责人三列"> |
| 用 `Win + Shift + S` 截取图表和坐标轴，粘贴后提问。每次可附一张图，需要支持图片的模型。 | 粘贴会议记录，点左下角第二个图标提炼要点。追问「把时间、事项和负责人列成表」，复制时会保留 Markdown。 |

翻译和提炼按钮只在原文前加一行指令。点错了，再点一次就能撤下未改动的指令，原文还在。

还在等回答时，可以先收起窗口。悬浮球上的小钟变成对勾后，点开就能接着读。回答比较长时，往上翻不会被新内容拉回底部。值得留着的答案点一下星标，以后按 `Ctrl + H` 从收藏里找。

## 数据存在哪里

Knoki 通过 HTTPS 把密钥、问题、本次对话的前文和本次附图直接发给所选服务商。发截图前请裁掉无关信息。追问时只附带已完成的问答文字，需要模型再看原图时，请重新附上。

设置和历史保存在 `%LOCALAPPDATA%\QuickAI`，用当前 Windows 账户的 DPAPI 加密。卸载后这些文件仍会保留。[查看数据与升级说明](docs/guide.zh-CN.md#数据与升级)

## 从源码构建

使用 Windows PowerShell 和 .NET Framework 4.8，在仓库根目录运行。构建和测试不需要 API 密钥。

```powershell
.\build.ps1
.\tests\CheckApi.ps1
.\tests\CheckWindow.ps1
.\installer\BuildSetup.ps1
```

`CheckWindow.ps1` 需要能创建独立桌面的本地 Windows 会话。它用临时历史和模拟请求检查窗口。加上 `-Film` 可将操作演示的连续画面导出到 `bin\WindowTests\frames`。

为兼容旧版，构建产物仍叫 `bin\QuickAI.exe`、`bin\QuickAI.msi` 和 `bin\QuickAI-Setup.exe`。发布时两个 EXE 分别命名为 `Knoki-1.0.0.exe` 和 `Knoki-Setup-1.0.0.exe`。

[MIT 许可证](LICENSE) · [报告问题](https://github.com/Alvvvvays/knoki/issues) · 托盘和全局快捷键的交互借鉴了 [FloatingAI](https://github.com/flashthb/FloatingAI)。
