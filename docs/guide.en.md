[Knoki](../README.md)　/　[简体中文](guide.zh-CN.md) · [繁體中文](guide.zh-Hant.md) · English · [日本語](guide.ja.md)

# Knoki for Windows

[Download installer](https://github.com/Alvvvvays/knoki/releases/download/v1.0.0/Knoki-Setup-1.0.0.exe)　·　[Run without installing](https://github.com/Alvvvvays/knoki/releases/download/v1.0.0/Knoki-1.0.0.exe)　·　[Release notes](https://github.com/Alvvvvays/knoki/releases/tag/v1.0.0)

You'll need Windows 10 or 11 and your own API key. Your provider bills you for usage. The app and installer use Simplified Chinese.

![Demo with a sample reply](demo.gif)

## Install or try Knoki

If Knoki or Quick AI is running, right-click its tray icon and choose 退出 (Exit) first.

- Run `Knoki-Setup-1.0.0.exe` and click 安装 (Install) or 更新 (Update). Clear the checkbox on first install to skip automatic startup at sign-in. Click 打开 Knoki (Open Knoki).
- To skip installation, run `Knoki-1.0.0.exe` directly.

Both files are unsigned and share the same settings and history under your Windows account.

## Connect a model

Click 连接模型 (Connect a model) at the top. Choose a provider, paste your API key, check 模型 ID (Model ID), then click 保存 (Save). Click the model name to reopen settings.

| Provider | What to enter |
| --- | --- |
| OpenAI | Keep `gpt-5.4-mini` or enter another model ID available to your project through the Responses API. |
| DeepSeek | Use `deepseek-flash` for text and images or V4 Pro · 文字 (text only) for `deepseek-v4-pro`. Knoki requests non-thinking mode. |
| 自定义兼容 (Custom) | Enter a trusted HTTPS base URL and the full model ID, including any prefix. The service must support Bearer authentication and streaming Chat Completions. |

Knoki saves one custom profile. Use a base URL like `https://example.com/v1` or a full URL ending in `/chat/completions`. Omit credentials, query parameters and fragments. Reenter your key if you change the host or path. Knoki sends the full model ID even when the display name is shorter.

[View the settings window](quickstart.png)

## Ask a question

Click the floating icon or the tray icon to open Knoki. Type a question and press `Enter`. The window expands as the answer arrives. Scroll up to read, then click the down arrow to catch up.

Paste a paragraph and click 中英互译 (Chinese-English translation) or 提炼要点 (Summarize) at the bottom left. Edit the instruction before sending, or click the same icon again to remove an unchanged instruction while keeping your text.

Capture a screenshot with `Win+Shift+S`, check it for private information, paste it with `Ctrl+V` and ask "Which setting controls line spacing?" You can also drag in a PNG or JPEG. Each question takes one image. Crop small text closely because Knoki limits the longer side to 1,600 pixels before upload.

Follow-ups include text from completed exchanges. Reattach any image the model needs. The square button stops the answer and keeps the text received so far. 重新回答 (Retry) resends the question and any attached image and may cost extra.

## Keyboard shortcuts

Click the model name, then choose 录制 (Record) under 快捷键与启动 (Shortcuts and startup). Press a combination that includes `Ctrl` or `Alt` and click 保存 (Save).

| Shortcut | Action |
| --- | --- |
| `Ctrl+Alt+Space` | Default shortcut to show or hide Knoki. You can change it. |
| `Enter` / `Shift+Enter` | Send / insert a line break |
| `Ctrl+C` | Copy the latest completed answer when the cursor is in the empty input box and no image is attached |
| `Esc` | Hide the main window |
| `Ctrl+N` | Start a new chat and discard the current draft |
| `Ctrl+H` | Open 提问历史 (History) |
| `Ctrl+F` | Focus the search box in History |
| `Ctrl+,` | Open settings |

## Pick up where you left off

Press `Esc` while Knoki is answering and it continues in the background. Click the floating icon to return. Its clock changes to a check mark when the answer is ready or an exclamation mark if interrupted. If you turn off 显示悬浮球 (Show floating icon), the shortcut and tray icon still work.

Hiding a completed chat with no draft starts a fresh chat next time. Unsent drafts, attachments and interrupted replies stay available while Knoki runs.

复制回答 (Copy answer) preserves Markdown and formula source. Click the star to save a favorite. Search History by question, answer or model, or choose 只看收藏 (Favorites only). Deleting an entry removes the local record and image. The exchange remains in any open chat.

## Privacy and upgrades

Knoki sends your API key, question, conversation context and current attachment directly to the selected provider over HTTPS. The OpenAI preset sends `store: false`. Your provider's data policies apply. Switching endpoints keeps your draft but clears the previous exchanges from future requests. Check the destination before sending.

Knoki uses Windows DPAPI to encrypt settings and history for your Windows account. Other programs running under the same account may still be able to read them. Drafts stay in memory.

Upgrading from Quick AI preserves settings, history and favorites. The installed app keeps the path `%LOCALAPPDATA%\Programs\QuickAI\QuickAI.exe` for compatibility. Uninstalling leaves `%LOCALAPPDATA%\QuickAI\settings.dat` and `%LOCALAPPDATA%\QuickAI\history` on your computer.
