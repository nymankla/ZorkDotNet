# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project

A C#/.NET 11 (C# 15) reimplementation of the 1977 MIT Zork (MDL source: https://github.com/MITDDC/zork). Console app, assembly name `Zork`, plus an xUnit test project. Code comments refer to the original MDL files and routine names (`dung.56`, `act1.37`, `np.92`/`np.93`, `defs.63`; `SPARSE`, `SYN-MATCH`, `GWIM`, `CEVENT`, `FIGHT-DEMON`, ...). Keep that convention when you port more behavior, and treat the MDL source as the reference for how things should behave.

## Commands

Use the repo-root `ZorkDotNet.sln`. `ZorkDotNet/ZorkDotNet.sln` is a leftover that contains only the game project, without the tests.

```sh
dotnet build ZorkDotNet.sln
dotnet run --project ZorkDotNet                     # play
dotnet test ZorkDotNet.sln                          # all tests (CI runs with -c Release)
dotnet test ZorkDotNet.sln --filter "FullyQualifiedName~QUIT_stops_game"   # single test
dotnet format ZorkDotNet.sln --verify-no-changes    # lint check, also run in CI (`dotnet format ZorkDotNet.sln` auto-fixes)
```

### Lint setup

- `Directory.Build.props` turns on the .NET analyzers (`AnalysisLevel` pinned to `11.0-recommended` to match CI's SDK), `EnforceCodeStyleInBuild`, and **`TreatWarningsAsErrors`**. Any analyzer or code-style warning fails the build, so fix it rather than suppressing it.
- `end_of_line` is deliberately not set. Git stores LF, and `core.autocrlf` converts per platform.
- Object/room action handlers must match a fixed delegate signature. If a parameter is unused, name it `_`, `_1`, `_2` to satisfy IDE0060.

CI (`.github/workflows/dotnet-desktop.yml`) runs lint and tests, then publishes **Native AOT** executables for win/linux (x64/arm64), each on its own OS's runner. macOS isn't built: GitHub often had no macOS runner, which blocked releases. linux-arm (32-bit) has no Native AOT and is published trimmed single-file. `PublishAot` is set in `ZorkDotNet.csproj`, so the AOT and trim analyzers run on every build and their warnings fail it: avoid reflection, reflection-based JSON, `Type.GetType` and runtime code generation. A local `dotnet publish ZorkDotNet/ZorkDotNet.csproj -c Release -r win-x64` needs the Visual Studio C++ build tools. When you push a `v*` tag or start the workflow manually, it creates a GitHub Release. The Linux binaries are renamed to `zork`.

## Architecture

The game lives in `ZorkDotNet/Game/` (namespace `ZorkDotNet.Game`), the two front ends in `ZorkDotNet/Ui/`. `ClassicUi`, `FancySession` and `GameRunner.Execute` in the tests all call `Parser.PlayTurn(state, line)`.

The details are in a `CLAUDE.md` in each folder. **Read the folder's file before changing code there** (it may not load by itself when files are only read through the shell):

- [ZorkDotNet/Game/CLAUDE.md](ZorkDotNet/Game/CLAUDE.md): which file owns what (state, world, parser, verbs, object and room actions, clocks, save/restore, turns) and how to add to each.
- [ZorkDotNet/Ui/CLAUDE.md](ZorkDotNet/Ui/CLAUDE.md): the classic and full-screen interfaces.
- [ZorkDotNet.Tests/CLAUDE.md](ZorkDotNet.Tests/CLAUDE.md): `GameRunner` and the comparison with the original.

Hard rules:

- Game code writes to `state.Output`, never to `Console`.
- Use `Flag.X`, `Obj.X` and `RoomId.X`, never a string, for flags and ids.
- Move an object only with `obj.MoveTo(place)`.
- Every death goes through `GameState.JigsUp`; never end the game for a death by setting `Running = false`.
- Never schedule a lambda as a clock event: it couldn't be saved.
- Code that moves the player must not change `Moves`; only `Parser.PlayTurn` counts a turn.

## Goal: a complete, faithful port

The goal is a complete port of the original game. Behavior should match the MDL source, not what seems plausible. When the port and the original disagree, the original is right unless a code comment explains the difference. The tracking issue lists everything that's still missing: https://github.com/nymankla/ZorkDotNet/issues/1 (label `full-port`).

## Tests

**Every change needs tests.** Each bug fix, ported feature, room, object, verb or puzzle gets a test that would fail without the change. Puzzles get a test that plays the whole solution. Keep `dotnet test` green and the lint check clean before you commit.

Never edit `ZorkDotNet.Tests/Original/dung.56` (the original dungeon data). How to write tests with `GameRunner`, how the comparison against the original works, and how to update `KnownDifferences.txt` after a fix, is in [ZorkDotNet.Tests/CLAUDE.md](ZorkDotNet.Tests/CLAUDE.md).
