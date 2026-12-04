# Projects

## KnightMind Chess — Windows

### Download the existing Windows build
[**Open the GitHub Actions download page**](https://github.com/kihyun03188/-/actions/runs/47227874813)

On that page, find **Artifacts → KnightMind-Chess-Windows-x64** and download it. This existing build artifact is retained until **January 2, 2027**. The current artifact contains the app ZIP inside the downloaded artifact ZIP, so extract the download and then extract `KnightMind-Chess-Windows-x64.zip`.

### Create the latest one-click release
[**Open the build workflow**](https://github.com/kihyun03188/-/actions/workflows/knightmind-chess-windows.yml) → choose **Run workflow** → **Run workflow**. When the run finishes successfully, the program ZIP is published under [GitHub Releases](https://github.com/kihyun03188/-/releases/latest), where it can be downloaded directly without an expiring Actions artifact.

### Run the app
Extract the app ZIP and launch `KnightMindChess.exe`. Keep the `engine` folder beside the executable.

- Stockfish AI 대국
- 쉬움 / 보통 / 어려움 / 강함 난이도
- 백·흑 선택, 힌트, 무르기, 기보
- Windows x64 self-contained application

[Source code](https://github.com/kihyun03188/-/tree/main/chess-ai-desktop)

## Other projects

- [Private Client Companion](https://github.com/kihyun03188/-/tree/main/private-client-app)
- [Repository home](https://github.com/kihyun03188/-)
