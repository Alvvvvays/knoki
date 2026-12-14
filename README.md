<h1 align="center">Knoki</h1>

<p align="center">
  <strong>随时唤出的 Windows AI 助手</strong><br>
  打字或贴图提问，也能翻译和总结。
</p>

<p align="center">
  <a href="docs/guide.zh-CN.md">简体中文</a> · <a href="docs/guide.zh-Hant.md">繁體中文</a> · <a href="docs/guide.en.md">English</a> · <a href="docs/guide.ja.md">日本語</a>
</p>

<p align="center">
  <strong><a href="https://github.com/Alvvvvays/knoki/releases/download/v1.0.0/Knoki-Setup-1.0.0.exe">下载安装版</a></strong> · <a href="https://github.com/Alvvvvays/knoki/releases/download/v1.0.0/Knoki-1.0.0.exe">免安装版</a> · <a href="https://github.com/Alvvvvays/knoki/releases/tag/v1.0.0">1.0 更新说明</a>
</p>

<p align="center">
  <img src="docs/demo.gif" width="536" alt="把温度曲线截图贴进 Knoki，问哪个小时升温最快，窗口展开显示回答">
  <br><em>截图提问演示，图表和回答均为示例。</em>
</p>

读文档、查资料或看表格时，点一下悬浮球，输入框就会浮在当前窗口上方。看完按 `Esc` 收起。没空等回答？先收起窗口，等悬浮球上的小钟变成对勾，再点开看。

## 第一次使用

1. **打开 Knoki**　Windows 10 和 11 都能用。想先试试，双击免安装版即可。两个版本均未签名。
2. **连接模型**　点顶部「连接模型」，选 OpenAI、DeepSeek 或自定义兼容接口，填入自己的 API Key 和模型 ID。调用费用由服务商收取。
3. **问一句**　输入问题，按 `Enter` 发送。也可以先贴一段文字或一张截图，再说你想知道什么。看图需要支持图片的模型。

点窗口顶部的模型名就能换模型、修改 API 设置，或在「快捷键与启动」里录制自己的唤出键。桌面界面为简体中文。

[连接模型图解](docs/guide.zh-CN.md#连接自己的模型) · [快捷键](docs/guide.zh-CN.md#快捷键) · [升级说明](docs/guide.zh-CN.md#安装或升级) · [SHA-256](https://github.com/Alvvvvays/knoki/releases/download/v1.0.0/SHA256SUMS.txt)

## 可以怎么问

**看图表**　截下曲线和坐标轴，粘贴后问「哪一小时升温最快？大约升了几度？」点缩略图可以在发送前放大检查。每次能附一张图，追问时要再看原图，请重新附上。

**读外文**　贴一段原文，点左下角第一个图标做中英互译。可以在发送前补一句「保留术语和单位」，也可以接着问某个词在这段话里是什么意思。

**整理记录**　贴入会议记录，点第二个图标提炼要点。接着问「把时间、事项和负责人列成表，没写的留空」。

<details>
<summary>看整理成表格的效果</summary>

<img src="docs/answer.png" width="510" alt="模拟回答将会议安排整理成时间、事项和负责人三列">

</details>

## 阅读、复制和收藏

- 回答较长时，往上翻就能停在想读的地方。点向下箭头回到最新内容。
- 回答完成后，在空输入框里按 `Ctrl + C` 复制最新回答，保留 Markdown 表格和公式源码。
- 点星标收藏有用的回答。按 `Ctrl + H` 打开历史，按问题、回答或模型搜索。

<details>
<summary>数据存在哪里？从 Quick AI 升级会保留什么？</summary>

Knoki 通过 HTTPS 把密钥、问题、当前对话的前文和本次附图直接发给所选服务商。发截图前请裁掉无关信息。

Knoki 原名 Quick AI。升级前先复制要保留的草稿，在托盘菜单里选「退出」，再运行安装版。原来的设置、历史和收藏都会保留。

设置和历史保存在 `%LOCALAPPDATA%\QuickAI`，用当前 Windows 账户的 DPAPI 加密。卸载后这些文件仍会保留。[查看数据与升级说明](docs/guide.zh-CN.md#数据与升级)

</details>

<details>
<summary>从源码构建和运行测试</summary>

使用 Windows PowerShell 和 .NET Framework 4.8，在仓库根目录运行。构建和测试不需要 API 密钥。

```powershell
.\build.ps1
.\tests\CheckApi.ps1
.\tests\CheckWindow.ps1
.\installer\BuildSetup.ps1
```

`CheckWindow.ps1` 需要能创建独立桌面的本地 Windows 会话。它用临时历史和模拟请求检查窗口。加上 `-Film` 可将操作演示的连续画面导出到 `bin\WindowTests\frames`。

为兼容旧版，构建产物仍叫 `bin\QuickAI.exe`、`bin\QuickAI.msi` 和 `bin\QuickAI-Setup.exe`。发布时两个 EXE 分别命名为 `Knoki-1.0.0.exe` 和 `Knoki-Setup-1.0.0.exe`。

</details>

[MIT 许可证](LICENSE) · [报告问题](https://github.com/Alvvvvays/knoki/issues) · 托盘和全局快捷键的交互借鉴了 [FloatingAI](https://github.com/flashthb/FloatingAI)。
