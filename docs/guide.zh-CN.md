[Knoki](../README.md)　/　简体中文 · [繁體中文](guide.zh-Hant.md) · [English](guide.en.md) · [日本語](guide.ja.md)

# Knoki 使用指南

[下载安装版](https://github.com/Alvvvvays/knoki/releases/download/v1.0.0/Knoki-Setup-1.0.0.exe)　·　[免安装版](https://github.com/Alvvvvays/knoki/releases/download/v1.0.0/Knoki-1.0.0.exe)　·　[版本说明](https://github.com/Alvvvvays/knoki/releases/tag/v1.0.0)

Knoki 是一个随时能在 Windows 桌面上唤出的 AI 问答窗口。你可以直接打字，粘贴一张图表问数据怎么变，也可以贴一段原文让它翻译、提炼要点。

点悬浮球打开窗口，按 `Enter` 发送。想知道更多，就在同一个窗口里接着问。看完按 `Esc` 收起，回到刚才的工作。

<p align="center">
  <img src="demo.gif" width="536" alt="粘贴温度图并问哪个小时升温最快，演示使用模拟回答">
</p>

## 安装或升级

Windows 10 和 11 都可以用，程序需要 .NET Framework 4.8。两个 EXE 都未做代码签名。

| 下载哪个 | 适合什么情况 |
| --- | --- |
| `Knoki-Setup-1.0.0.exe` | 准备长期用，或从旧版升级。安装后能从开始菜单打开，也能设置登录自启。 |
| `Knoki-1.0.0.exe` | 想先试一试。直接双击运行，和安装版共用设置、历史及收藏。 |

从 Quick AI 或旧版 Knoki 升级前，先把要留的草稿复制出来。右键单击 Windows 托盘里的程序图标，选「退出」，再运行安装版。点窗口右上角的横线只会收起窗口。

## 连接自己的模型

![第一次打开时，点 Knoki 右侧的连接模型](connect.png)

点「连接模型」，选服务商，填入自己的 API Key 和模型 ID，点「保存」。Knoki 不附带共享密钥或试用额度，调用费用由服务商按你的 API 账户计收。请确认该账户有权调用你填的模型。

| 选择 | 怎么填 |
| --- | --- |
| OpenAI | 使用 Responses API。预填 `gpt-5.4-mini`，可改成项目可用的模型。[管理 API 密钥](https://platform.openai.com/api-keys) |
| DeepSeek | 「Flash · 图文」填入 `deepseek-flash`，「V4 Pro · 文字」填入 `deepseek-v4-pro`。Knoki 对官方接口请求关闭思考模式。[管理 API 密钥](https://platform.deepseek.com/api_keys) |
| 自定义兼容 | 填入可信服务商提供的 HTTPS Base URL、密钥和完整模型 ID。接口要支持 Bearer 认证和流式 Chat Completions。 |

<details>
<summary>查看设置窗口</summary>

<img src="quickstart.png" width="420" alt="API 与模型、快捷键与启动、窗口外观三个设置区">

</details>

自定义地址可以是 `https://example.com/v1` 这样的基础地址，也可以直接写到 `/chat/completions`。别在地址里放用户名、密码、查询参数或锚点。只能保存一套自定义配置，改了主机或路径后要重填密钥。

连好后，点顶部模型名就能重新打开设置。比如 `deepseek-v4-pro` 显示成 DeepSeek V4 Pro。鼠标停在名称上能看到完整 ID，发给接口的仍是你填写的原值。

## 翻译和提炼

先粘贴文字，再点输入框左下角第一个图标做中英互译，或点第二个图标提炼要点。指令会出现在原文前面，方便你补一句「保留人名和时间」。没改过指令时，再点一次就能撤下它，原文留在输入框里。

要把会议记录整理成表格，可以直接问「把每件事的截止时间、事项和负责人列出来。没写的留空」。点「复制回答」会保留 Markdown 表格和公式源码。

<img src="answer.png" width="520" alt="会议安排的模拟回答，包含表格、复制回答和收藏按钮">

## 粘贴截图

按 `Win + Shift + S` 截取要问的区域，在 Knoki 里按 `Ctrl + V`，再输入问题。比如看一张温度曲线图，记得截全两边的刻度和单位，再问「哪个小时升温最快？大约升了几度？」点缩略图可放大检查，点右边的叉号能单独移除图片。

<img src="screenshot.png" width="520" alt="发送前预览合成的温度趋势图">

每次可以附一张图，也可以拖入 PNG 或 JPEG 文件。选支持图片的模型。图片长边超过 1600 像素时会在本机缩小，小字看不清就先放大再截。发送前请裁掉账号、姓名和不便外发的内容。

追问时会带上已完成的问答文字。需要模型再看同一张图，请重新附上。点击「重新回答」会连原图一起重发，可能再次计费。

## 看回答和找历史

- 回答还在生成时可以先收起窗口。悬浮球上的小钟变成对勾后，点开继续看。遇到中断会显示叹号。点发送位置的方块可以停止生成，已经收到的文字会留下来。
- 向上滚动时，后续内容不会把你拉回底部。想看新内容，点滚动条下方的箭头。
- 回答已经完成且没有草稿时收起，下次打开会开始新对话。还没发送的文字、附图和中断的回答会留在当前窗口，直到你新建对话或退出程序。
- 点星标收藏。按 `Ctrl + H` 打开历史，可以按问题、回答或模型搜索。删除记录会同时删除对应的本地附图，已经打开的对话还能继续。

## 快捷键

点悬浮球、托盘图标或用快捷键都能打开 Knoki。想自己设唤出键，点顶部模型名，找到「快捷键与启动」里的「录制」，按下含 `Ctrl` 或 `Alt` 的组合键，点「保存」。如果组合键被占用，换一组再试。

| 按键 | 操作 |
| --- | --- |
| `Ctrl + Alt + 空格` | 默认唤出或收起窗口，可修改 |
| `Enter` / `Shift + Enter` | 发送 / 换行 |
| `Ctrl + C` | 回答完成后，光标在空输入框且无附图时，复制最新回答 |
| `Esc` | 收起窗口 |
| `Ctrl + N` | 清空当前对话和草稿，开始新对话 |
| `Ctrl + H` / `Ctrl + F` | 打开历史 / 在历史中搜索 |
| `Ctrl + ,` | 打开设置 |

## 数据与升级

Knoki 通过 HTTPS 直接把密钥、问题、当前对话的前文和本次附图发给所选服务商。OpenAI 预设会传递 `store: false`，服务端怎样处理数据取决于服务商。切换目标地址时不会把旧问答转发过去。草稿还在，发送前请看一眼新地址。

安装位置沿用 `%LOCALAPPDATA%\Programs\QuickAI\QuickAI.exe`，这样旧版升级后仍可使用原来的设置、历史和收藏。设置保存在 `%LOCALAPPDATA%\QuickAI\settings.dat`，问答和附图保存在 `%LOCALAPPDATA%\QuickAI\history`。卸载后这些数据仍会保留。

Knoki 用当前 Windows 账户的 DPAPI 加密设置和历史内容。同一账户下运行的其他程序仍有可能读取这些数据。不要分享密钥或整个配置目录。未发送的草稿只在内存里保存。

文中的问答和图表均为演示样例。
