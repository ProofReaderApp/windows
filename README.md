# ProofReader for Windows

Proofread, rewrite and summarize text with AI, from any app. Select text anywhere, press **Ctrl+Shift+P**, and get the corrected text in a window next to the original. Works with any OpenAI-compatible API (OpenAI, Gemini, Ollama, …).

## Features

- **System-wide shortcut**: `Ctrl+Shift+P` captures the selected text from any app through Windows UI Automation and proofreads it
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

## Requirements

- Windows 10 version 1809 or later
- An API key from an OpenAI-compatible provider

## License

MIT, see [LICENSE](LICENSE).
