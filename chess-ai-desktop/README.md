# KnightMind Chess — Windows AI Chess

A standalone Windows desktop chess program for playing against Stockfish 18.

## Features
- Click a piece, then click a highlighted legal destination
- Standard chess moves: check, checkmate, stalemate, castling, en passant, and all four promotion choices
- AI opponent powered by the official Stockfish 18 engine
- Four playing-strength presets: Easy, Normal, Hard, Strong
- Choose to play as White or Black
- Ask the engine for a suggested move
- Undo the previous turn and flip the board
- Local engine process; after installation, games do not require an internet connection

## Download and install
1. Download KnightMind-Chess-Windows-x64.zip from the GitHub Actions artifact.
2. Extract the entire ZIP to a folder. Do not move KnightMindChess.exe away from the engine folder.
3. Run KnightMindChess.exe.
4. Choose your color and difficulty, then click 새 게임.
5. Select a piece and click a green highlighted destination square.

The package is self-contained and includes the .NET runtime and Stockfish engine. Windows x64 is required.

## AI engine and license
The AI engine is Stockfish 18, downloaded unchanged from the official Stockfish release. Stockfish is distributed under GNU GPL v3. The package includes the license text and a source-code reference for the exact upstream release:
https://github.com/official-stockfish/Stockfish/tree/sf_18

Stockfish runs as a separate local process and communicates with the chess application through the UCI protocol. The KnightMind GUI and chess rules code are separate from the Stockfish project.

## Notes
- Strong difficulty uses more engine thinking time and may use more CPU.
- The AI runs locally; no sign-in or account is required.
- This is a local AI practice application, not a connected online chess service.

## Build from source
Requires Windows and the .NET 8 SDK.

    dotnet publish .\ChessAI.Desktop.csproj -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true /p:IncludeNativeLibrariesForSelfExtract=true -o .\publish
