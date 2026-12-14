[Knoki](../README.md)　/　[简体中文](guide.zh-CN.md) · [繁體中文](guide.zh-Hant.md) · English · [日本語](guide.ja.md)

# Knoki for Windows

[Download installer](https://github.com/Alvvvvays/knoki/releases/download/v1.0.0/Knoki-Setup-1.0.0.exe)　·　[Run without installing](https://github.com/Alvvvvays/knoki/releases/download/v1.0.0/Knoki-1.0.0.exe)　·　[Release notes](https://github.com/Alvvvvays/knoki/releases/tag/v1.0.0)

Knoki is a Windows desktop AI assistant. Its compact window opens over the current application. It supports questions and follow-ups about text or screenshots, Chinese–English translation and text summarization.

Knoki requires Windows 10 or 11, .NET Framework 4.8 and an API key from a supported provider. The provider bills API usage to your account. The application and installer use Simplified Chinese.

<p align="center">
  <img src="demo.gif" width="536" alt="Knoki identifies the largest temperature increase in a screenshot of a chart">
  <br><em>The chart and reply are examples.</em>
</p>

## Installation and updates

Before updating, copy any unsent drafts to another application. Right-click the Knoki or Quick AI icon in the system tray and select 退出 (Exit). The update preserves settings, history and favorites.

- To install or update Knoki, run `Knoki-Setup-1.0.0.exe` and select 安装 (Install) or 更新 (Update). On first installation, clear the startup checkbox to disable automatic startup at sign-in. Select 打开 Knoki (Open Knoki).
- To run Knoki without installation, open `Knoki-1.0.0.exe` directly.

The executables are unsigned. Both versions use the same settings and history for the current Windows account.

## Model configuration

Select 连接模型 (Connect a model) at the top of the window. Choose a provider, enter your API key, verify 模型 ID (Model ID) and select 保存 (Save). To reopen settings, select the model name.

| Provider | Configuration |
| --- | --- |
| OpenAI | Use the default model, `gpt-5.4-mini`, or enter another model ID available to your project through the Responses API. |
| DeepSeek | Use `deepseek-flash` for text and images or V4 Pro · 文字 (text only) for `deepseek-v4-pro`. Knoki requests non-thinking mode. |
| 自定义兼容 (Custom) | Enter a trusted HTTPS base URL and the full model ID, including any prefix. The service must support Bearer authentication and streaming Chat Completions. |

Knoki stores one custom profile. Enter a base URL such as `https://example.com/v1` or a full URL ending in `/chat/completions`. Omit credentials, query parameters and fragments. Changing the host or path requires reentering the API key. Knoki sends the full model ID even when the display name is shorter.

[View the settings window](quickstart.png)

## Questions and follow-ups

Click the floating icon or the system tray icon to open Knoki. Type a question and press `Enter`. The window expands as the response streams in. Scroll up to review earlier text or click the down arrow to return to the latest response.

For translation or summarization, paste the source text and select 中英互译 (Chinese–English translation) or 提炼要点 (Summarize) at the lower left. Edit the instruction before sending if needed. Selecting the same icon again removes the unedited instruction and preserves the source text.

### Screenshot example

1. Select a model that supports image input. Capture a temperature chart with `Win+Shift+S`. Include the axes and units, and check the screenshot for private information.
2. Paste the screenshot with `Ctrl+V` and ask “During which hour did the temperature rise the most, and by how much?”
3. To convert the result, ask “What was that temperature increase in degrees Fahrenheit?”

Knoki accepts one image per question, either a pasted screenshot or a PNG or JPEG file dropped into the window. Knoki resizes images locally to a maximum of 1,600 pixels on the longer side. Crop the image before attaching it to keep small text legible.

Follow-up requests include text from completed exchanges. Reattach the image if the model needs to examine it again.

Click the square button to stop generation. The partial response remains visible. 重新回答 (Retry) resends the question and any attached image. Additional API charges may apply.

## Keyboard shortcuts

To change the global shortcut, select the model name, then 录制 (Record) under 快捷键与启动 (Shortcuts and startup). Press a combination that includes `Ctrl` or `Alt` and select 保存 (Save).

| Shortcut | Action |
| --- | --- |
| `Ctrl+Alt+Space` | Show or hide Knoki (default global shortcut) |
| `Enter` / `Shift+Enter` | Send / insert a line break |
| `Ctrl+C` | Copy the latest completed answer when the cursor is in the empty input box and no image is attached |
| `Esc` | Hide the main window |
| `Ctrl+N` | Start a new chat and discard the current draft |
| `Ctrl+H` | Open 提问历史 (History) |
| `Ctrl+F` | Focus the search box in History |
| `Ctrl+,` | Open settings |

## Window behavior and history

Press `Esc` to hide the window. An active request continues in the background. The floating icon displays a clock while the request is in progress, a check mark on completion or an exclamation mark on interruption. Click the icon to reopen Knoki. The global shortcut and tray icon remain available when 显示悬浮球 (Show floating icon) is disabled.

If the response is complete and the input box has no draft or attachment, hiding the window starts a new chat the next time it opens. Knoki retains drafts, pending attachments and interrupted responses while running.

复制回答 (Copy answer) preserves Markdown and formula source. Select the star to mark an answer as a favorite. In History, search by question, answer or model, or select 只看收藏 (Favorites only). Deleting an entry removes the local record and attached image. The exchange remains in the open chat.

## Privacy and upgrades

Knoki sends the API key, question, conversation context and current attachment directly to the selected provider over HTTPS. The OpenAI preset sends `store: false`. The provider's data policies apply. Switching endpoints preserves the draft and excludes previous exchanges from subsequent requests. Verify the destination before sending.

Knoki uses Windows DPAPI to encrypt settings and history for the current Windows account. Other programs running under the same account may still be able to read them. Knoki stores drafts only in memory.

Upgrading from Quick AI preserves settings, history and favorites. The installed app keeps the path `%LOCALAPPDATA%\Programs\QuickAI\QuickAI.exe` for compatibility. Uninstalling leaves `%LOCALAPPDATA%\QuickAI\settings.dat` and `%LOCALAPPDATA%\QuickAI\history` on your computer.
