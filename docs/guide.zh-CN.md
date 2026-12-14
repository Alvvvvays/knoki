[Knoki](../README.md)　/　简体中文 · [繁體中文](guide.zh-Hant.md) · [English](guide.en.md) · [日本語](guide.ja.md)

# Knoki 使用指南

[下载安装版](https://github.com/Alvvvvays/knoki/releases/download/v1.0.0/Knoki-Setup-1.0.0.exe)　·　[免安装版](https://github.com/Alvvvvays/knoki/releases/download/v1.0.0/Knoki-1.0.0.exe)　·　[版本说明](https://github.com/Alvvvvays/knoki/releases/tag/v1.0.0)

Knoki 是一款 Windows 桌面 AI 助手，支持多轮对话、截图问答、中英互译和要点提炼。应用界面为简体中文。模型服务由用户配置的 API 提供。

<p align="center">
  <img src="demo.gif" width="536" alt="粘贴温度曲线截图，查询升温最快的时段">
  <br><em>截图问答演示（模拟数据与回答）</em>
</p>

## 安装或升级

Knoki 支持 Windows 10 和 11，运行环境需具备 .NET Framework 4.8。安装版与免安装版共用当前 Windows 账户的设置和历史记录，两个可执行文件均未签名。

| 版本 | 适用场景 |
| --- | --- |
| [安装版](https://github.com/Alvvvvays/knoki/releases/download/v1.0.0/Knoki-Setup-1.0.0.exe) | 首次安装或升级。支持开始菜单快捷方式和登录时自动启动。 |
| [免安装版](https://github.com/Alvvvvays/knoki/releases/download/v1.0.0/Knoki-1.0.0.exe) | 双击可执行文件直接运行，无需安装。 |

从 Quick AI 或旧版 Knoki 升级前，请将未发送的草稿另行保存。右键单击系统托盘中的程序图标，选择「退出」，再运行安装程序。窗口右上角的「收起」按钮不会退出程序。

## 模型配置

![首次启动时的「连接模型」入口](connect.png)

1. 单击窗口顶部的「连接模型」，选择服务商或自定义兼容接口。
2. 输入 API 密钥和模型 ID，确认当前账户具备相应模型的调用权限。
3. 单击「保存」。配置完成后，单击顶部模型名称可重新打开设置。

Knoki 不提供共享密钥或试用额度。调用费用由所选服务商按 API 账户用量计收。

| 接口 | 配置说明 |
| --- | --- |
| OpenAI | 使用 Responses API。默认模型 ID 为 `gpt-5.4-mini`，可按项目权限修改。[管理 API 密钥](https://platform.openai.com/api-keys) |
| DeepSeek | 「Flash · 图文」对应 `deepseek-flash`，「V4 Pro · 文字」对应 `deepseek-v4-pro`。Knoki 调用 DeepSeek 官方接口时关闭思考模式。[管理 API 密钥](https://platform.deepseek.com/api_keys) |
| 自定义兼容 | 输入可信服务商提供的 HTTPS Base URL、API 密钥和完整模型 ID。接口需支持 Bearer 认证和流式 Chat Completions。 |

<details>
<summary>设置界面</summary>

<img src="quickstart.png" width="420" alt="API 与模型、快捷键与启动、窗口外观设置">

</details>

**自定义地址**　支持基础地址（如 `https://example.com/v1`）或以 `/chat/completions` 结尾的完整地址。地址中不得包含用户名、密码、查询参数或锚点。当前版本仅保存一套自定义配置。更改主机或路径后需重新输入密钥。

**模型名称**　窗口顶部显示格式化名称。例如，`deepseek-v4-pro` 显示为 DeepSeek V4 Pro。将指针悬停在名称上可查看完整 ID。API 请求使用配置中填写的原始 ID。

## 文本问答与翻译

通过悬浮球、系统托盘图标或全局快捷键打开对话窗口。输入问题，按 `Enter` 发送，按 `Shift + Enter` 换行。回答完成后可在同一窗口继续追问。

粘贴原文后，选择输入框左下角的「中英互译」或「提炼要点」。Knoki 会在原文前插入可编辑的指令。若尚未修改指令，再次单击同一图标即可移除指令并保留原文。

**示例 · 整理会议记录**

> 请将会议安排整理为表格，按时间、事项和负责人分列。原文未提供的信息留空。

<img src="answer.png" width="520" alt="会议记录摘要示例，包含表格、复制回答和收藏按钮">

选择「复制回答」可保留 Markdown 表格和公式源码。

## 粘贴截图

1. 选择支持图像输入的模型。按 `Win + Shift + S` 截取目标区域，或准备 PNG、JPEG 文件。
2. 在 Knoki 中按 `Ctrl + V` 粘贴截图，或将文件拖入窗口。单击缩略图可放大预览，单击右侧的「×」可移除图片。
3. 输入问题并发送。分析温度曲线时，请保留坐标轴、刻度和单位。

> 示例问题　哪个时段升温最快？该时段的温度上升了多少？

<img src="screenshot.png" width="520" alt="发送前预览温度趋势图">

每次提问可附一张图片。若图片长边超过 1600 像素，Knoki 会在本机缩小图片。为保留细小文字，建议先放大目标区域再截图。发送前请移除账号、姓名及其他不宜外发的信息。

追问时仅附带已完成问答的文字内容。需要再次分析原图时，请重新附图。选择「重新回答」会一并发送原问题和原图，可能产生额外费用。

## 回答状态与历史记录

- **后台生成**　按 `Esc` 收起窗口后，模型继续生成回答。悬浮球上的时钟表示正在生成，对勾表示已完成，感叹号表示生成中断。
- **停止生成**　单击发送位置的方形停止按钮。已接收的文字保留在当前窗口中。
- **阅读定位**　向上滚动时，新增内容不会改变阅读位置。单击滚动条下方的箭头可返回最新内容。
- **对话状态**　回答完成且无草稿或附图时，收起窗口后再次打开将开始新对话。未发送的文字、附图和中断的回答会保留至新建对话或退出程序。
- **检索与收藏**　单击星标收藏回答。按 `Ctrl + H` 打开历史记录，可按问题、回答或模型搜索。删除记录时将同时删除对应的本地附图，已打开的对话仍可继续。

## 快捷键

单击顶部模型名称，在「快捷键与启动」中选择「录制」，按下包含 `Ctrl` 或 `Alt` 的组合键，单击「保存」。若快捷键已被占用，请更换组合键。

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

**数据传输**　Knoki 通过 HTTPS 将 API 密钥、问题、当前对话的上下文和本次附图直接发送至所选服务商。OpenAI 预设在请求中使用 `store: false`。服务端的数据处理方式以服务商政策为准。

**切换接口**　更换目标地址后，Knoki 不会将之前的问答发送至新地址。未发送的草稿仍保留在输入框内，发送前请核对目标地址。

**本地存储**　为兼容旧版，程序和数据目录沿用 Quick AI 的路径。升级保留设置、历史记录及收藏，卸载后仍保留本地数据。

- 主程序　`%LOCALAPPDATA%\Programs\QuickAI\QuickAI.exe`
- 设置　`%LOCALAPPDATA%\QuickAI\settings.dat`
- 问答与附图　`%LOCALAPPDATA%\QuickAI\history`

Knoki 使用当前 Windows 账户的 DPAPI 加密设置和历史内容。同一账户下运行的其他程序仍可能读取这些数据，请勿共享密钥或配置目录。未发送的草稿仅保存在内存中。
