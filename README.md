# CodeWrapper
Wraps VSCode on command line for GitHub Copilot CLI on Windows.

# Why?

VSCode on Windows in the command line launches with a batch script which cannot be launched by GitHub Copilot CLI due to [Node security restrictions on launching batch scrips](https://nodejs.org/en/blog/vulnerability/april-2024-security-releases-2) with `child_process.spawn`. Therefore instead of launching the Code.exe directly, this program wraps the batch script with a call to cmd.exe and passes along any command line arguments to VSCode.

# Build

`dotnet publish -r win-x64 --sc`

Will be available at `./bin/Release/net10.0/win-x64/publish/code-wrapper.exe`

# Usage

1. Put `code-wrapper` in your path.
2. Set `$env:COPILOT_EDITOR = "code-wrapper --wait"`
