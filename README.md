# Jackpot Slot — Unity

A play-money three-reel slot machine built with Unity UI. The project uses the supplied cabinet, symbol, button, popup, and background artwork.

> The Unity project is the submission target. A vanilla HTML/CSS/JavaScript prototype also remains at the repository root for reference, but it is not the Unity implementation.

## Game overview

Three reels are displayed in the cabinet windows. Each reel shows three symbols, and only the **center row** is the payline.

Winning rules:

| Center line | Pay |
| --- | --- |
| Seven Seven Seven | ×50, jackpot |
| Bar Bar Bar | ×20 |
| Bell Bell Bell | ×10 plus one free spin |
| Cherry Cherry Cherry | ×5 |
| Any two cherries | ×2 |

The player starts with 1000 play credits. Bets are 10, 50, or 100 credits. This is not real-money gambling.

## Controls

- Click **Spin**, pull the lever, or press **Space** / **Enter** to spin.
- Use the on-screen bet buttons or **Left Arrow** / **Right Arrow** to change the bet.
- Press **M** or use the sound button to toggle audio.
- After a win, choose **Double or Nothing** to risk the payout, or **Keep Win** to collect it. A win can be gambled up to five times.
- When you cannot cover the selected bet, the popup offers a 1000-credit refill.

## Bonus features

- **Cherry pair** — any two cherries on the payline pay ×2.
- **Bell free spin** — three bells award an additional free spin.
- **Tease stop** — when the first two reels match, the third reel takes longer to settle.
- **Double or nothing** — optional gamble on any win.
- **Synthesized audio** — lever, reel ticks, reel stops, wins, losses, and mute support are generated at runtime, so no audio binaries are required.

## How to open and run

1. Install Unity **2022.3 LTS** with the **WebGL Build Support** module.
2. In Unity Hub, choose **Add project from disk** and select this repository folder.
3. Open `Assets/Scenes/Main.unity`.
4. Press **Play** to test in the Editor.

## How to build WebGL

In Unity, use the menu:

```text
Slot Machine > Build WebGL
```

This writes the build to:

```text
Build/WebGL
```

After generating the build, commit the contents of `Build/WebGL` to the repository as required by the assignment.

## Running the WebGL build locally

Unity WebGL builds should be served over HTTP rather than opened directly from `file://`.

From the repository root:

```bash
python -m http.server 8000
```

Then open:

```text
http://localhost:8000/Build/WebGL/
```

## Project structure

```text
Assets/
  Animations/       Reserved for animation clips if needed
  Editor/           WebGL build helper
  Plugins/WebGL/    Browser random source
  Prefabs/          Reserved for reusable prefabs
  Resources/Art/    Supplied PNG artwork loaded at runtime
  Scenes/Main.unity Bootstrap scene
  Scripts/          Gameplay, RNG, payout, reel, audio, and UI code
  Sounds/           Reserved for imported audio clips
  UI/               Reserved for reusable UI assets
Packages/           Unity package manifest
ProjectSettings/    Unity project version
Build/WebGL/        Generated WebGL output after running the build command
```

## Implementation approach

The code is separated by responsibility:

- `SlotSymbol` / `SlotSymbolCatalog` — symbol definitions, weights, art names, and payouts.
- `SlotRandom` — OS or browser cryptographic random source with unbiased weighted selection.
- `PayoutEvaluator` — center-payline win and payout rules.
- `SlotReel` — masked vertical reel strip, symbol rendering, and eased spin animation.
- `ReelEasing` — acceleration, cruise, deceleration, and tease-stop curves.
- `SlotAudio` — runtime-generated sound effects.
- `SlotMachineGame` — credits, bets, free spins, gamble flow, keyboard/mouse input, and runtime uGUI construction.

The winning symbols are selected **before** the reels animate. The animation only reveals the predetermined result, which keeps the RNG fair and prevents animation timing from affecting outcomes.
