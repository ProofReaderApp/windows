# ProofReader

A Windows proofreading application. Select text anywhere, press **Ctrl+Alt+P**, and get AI-powered corrections, rewrites, and summaries.

## Features

- **Global Hotkey** — `Ctrl+Alt+P` captures selected text from any application via Windows UI Automation
- **OpenAI-compatible API** — Works with any API that implements the `/chat/completions` endpoint
- **Multiple Modes** — Fix grammar, make text professional/friendly/concise, or summarize
- **Diff View** — Inline word-level diff highlighting for grammar corrections
- **Follow-up Prompts** — Refine results with additional instructions

## Architecture

C# on WinUI 3, the UI and its state are built with [Reactor](https://github.com/microsoft/microsoft-ui-reactor). Release builds are native AOT.

| Folder                  | Contents                                                       |
|-------------------------|----------------------------------------------------------------|
| `ProofReader/Views`     | Reactor components: main window, settings and proofreading     |
| `ProofReader/Shell`     | Global hotkey, tray menu, selected text, single instance       |
| `ProofReader/Services`  | API client, settings storage, word diff                        |
| `ProofReader/Config`    | Proofreading goals and their prompts                           |
| `ProofReader/Assets`    | App icon and package logos                                     |

## Building

Install the .NET SDK and open the folder in VS Code with the C# and WinApp extensions.

You can then **run / debug** by pressing F5. The `build` task builds Debug into `build/bin/Debug`, and WinApp registers it as a packaged app and attaches the debugger.

## Download

<a href="https://get.microsoft.com/installer/download/9NHN4G3HQR3P?referrer=appbadge" target="_self">
	<img src="https://get.microsoft.com/images/en-us%20dark.svg" width="200"/>
</a>
