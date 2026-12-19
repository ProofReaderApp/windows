# ProofReader for Windows

Proofread, rewrite and summarize text with AI, from any app. Select text anywhere, press **Ctrl+Alt+P**, and get the corrected text in a window next to the original. Works with any OpenAI-compatible API (OpenAI, Gemini, Ollama, …).

Also available [for macOS](https://github.com/ProofReaderApp/macos).

## Features

- **System-wide shortcut**: `Ctrl+Alt+P` captures the selected text from any app through Windows UI Automation and proofreads it
- **Tray app**: always one click away, starts at sign-in
- **Goals**: fix grammar and spelling, make the text professional, friendly or concise, or summarize it
- **Diff view**: word-level highlighting of grammar corrections
- **Follow-up prompts**: refine a result with additional instructions

## Download

<a href="https://get.microsoft.com/installer/download/9NHN4G3HQR3P?referrer=appbadge" target="_self">
	<img src="https://get.microsoft.com/images/en-us%20dark.svg" width="200"/>
</a>

## Configuration

ProofReader opens its settings on first launch. Enter:

- **API URL**: the base URL of the API, e.g. `https://api.openai.com/v1` or `https://generativelanguage.googleapis.com/v1beta/openai/`
- **API Key**: your secret API key
- **Model**: the model name, e.g. `gpt-4o` or `gemini-3.8-flash`

Click **Test Connection**, then **Save & Close**. Open the settings again later with the gear button.

## Usage

**Anywhere:** select text in any app and press `Ctrl+Alt+P`. ProofReader opens with the text proofread using the selected goal. If another app already uses `Ctrl+Alt+P`, ProofReader shows a notification at startup.

**Window:** click the tray icon (right-click for **Show** / **Exit**) to:

- paste or type text and pick a goal
- run it and compare the result with the original in the diff view
- send follow-up instructions to refine the result
- copy the result (`Ctrl+Alt+C`), which also hides the window

## Architecture

C# on WinUI 3, the UI and its state are built with [Reactor](https://github.com/microsoft/microsoft-ui-reactor). Release builds are native AOT.

| Folder                  | Contents                                                       |
|-------------------------|----------------------------------------------------------------|
| `ProofReader/Views`     | Reactor components: main window, settings and proofreading     |
| `ProofReader/Shell`     | Global hotkey, tray menu, selected text, single instance       |
| `ProofReader/Services`  | API client, settings storage, word diff, localized strings     |
| `ProofReader/Strings`   | UI text per language (`en-US`, `uk-UA`) as `.resw` files       |
| `ProofReader/Config`    | Proofreading goals and their prompts                           |
| `ProofReader/Assets`    | App icon and package logos                                     |

## Building

Install the .NET SDK and open the folder in VS Code with the C# and WinApp extensions, then **Run / Debug** (F5). The `build` task builds Debug into `build/bin/Debug`, and WinApp registers it as a packaged app and attaches the debugger.

### Release

`dotnet build -t:PackageMsix` publishes native AOT builds for x64 and ARM64 and bundles them into `build/ProofReader.msixbundle`. The **Publish MSIX to the store** GitHub workflow bumps the version, builds the bundle and submits it to the Microsoft Store.

## Requirements

- Windows 10 version 1809 or later
- An API key from an OpenAI-compatible provider

## License

MIT, see [LICENSE](LICENSE).
