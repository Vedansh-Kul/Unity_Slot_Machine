#  Unity 2D Slot Machine (WebGL)

A responsive, 3-reel 2D slot machine game built in **Unity 6.3 LTS (URP)** and exported for **WebGL** (desktop and mobile browsers).

> **🔗 Live Playable Demo (GitHub Pages):**  
> `https://YOUR_USERNAME.github.io/YOUR_REPO_NAME/Build/WebGL/`  
> *(Replace with your actual GitHub username and repository name after enabling GitHub Pages.)*

---

## 1. Game Overview

This project is a classic 3-reel, 4-symbol slot machine built with a clean, modular C# architecture and Unity UI (`Canvas` + `RectMask2D`). Players manage a virtual credit balance, adjust their wager, and spin the reels via on-screen controls or keyboard input.

### Controls
* **Spin:** Click/tap the **Spin / Lever** button or press **`Spacebar`**.
* **Adjust Bet:** Use the **Bet +** and **Bet -** buttons (adjusts wager by `10` credits, clamped between `10` and `200`).

### Core Mechanics & Paytable
Players start with **1,000 credits** and a default bet of **50 credits**. Each reel spins with staggered stop timing (`baseSpinDuration` + `reelStopDelay`) for a classic casino feel.

| Outcome | Condition | Payout |
| :--- | :--- | :--- |
| **JACKPOT (3-of-a-Kind)** | All 3 reels match the same symbol | **Up to 3.0x Bet** (hard-capped at `3x`) |
| **BIG PAIR (Premium 2x Match)** | 2 reels match a premium symbol | **2.0x Bet** |
| **NICE PAIR (Standard 2x Match)** | 2 reels match a standard symbol | **1.5x Bet** |
| **LUCKY BONUS (Mystery Win)** | All 3 symbols differ (15% random chance) | **1.5x Bet** |
| **Standard Loss** | All 3 symbols differ | **0x** (`Try Again!`) |

---

## 2. Instructions to Run WebGL Build

Modern browsers block local WebGL files opened directly via `file://` due to CORS security policies. Use any of the three methods below to run the build:

### Option A: Play Live via GitHub Pages (Recommended)
1. Open the live demo link at the top of this README in any modern desktop or mobile browser (Chrome, Edge, Firefox, Safari).
2. Click/tap the lever or press **Spacebar** to spin. *(On mobile, landscape orientation is recommended.)*

### Option B: Run Locally via a Local Web Server
1. Clone or download this repository.
2. Open a terminal inside the `Build/WebGL/` folder.
3. Start a lightweight local server using Python or Node:
   ```bash
   # Using Python 3
   python -m http.server 8000

   # OR using Node.js
   npx serve .
   ```
4. Open `http://localhost:8000` in your browser. *(Alternatively, open the folder in VS Code and use the **Live Server** extension.)*

### Option C: Open & Run in Unity
1. Open the project folder in **Unity 6.3 LTS** via Unity Hub.
2. Open `Assets/Scenes/SampleScene.unity`.
3. Press **Play** in the Editor, or go to **File → Build Profiles → Web → Build And Run**.

---

## 3. Bonus Features

* **Dynamic RTP / House Edge Balancing (Cool-Down Mode):**  
  To create a realistic casino risk-reward arc, the game includes an Inspector-toggleable **Dynamic House Edge** system (`enableDynamicHouseEdge`). Players enjoy generous early momentum until their balance climbs past a randomized peak (**2.0x to 2.3x** their starting balance, e.g., `2000–2300`). Once crossed, Cool-Down Mode activates—disabling Mystery Bonuses and applying an **80% house edge**—allowing the balance to swing back down below the original starting amount until it hits a **0.45x recovery floor** (e.g., `450`), where normal odds resume and a new cycle begins.
* **Tiered Pair Payouts & Mystery Bonus:**  
  Instead of binary win/loss spins, 2-of-a-kind matches award tiered multipliers (`1.5x` for standard symbols, `2.0x` for premium symbols), and non-matching spins have a `15%` chance to trigger a surprise `1.5x` **Lucky Bonus**.
* **Tactile Lever Pull Feedback:**  
  Spinning triggers a timed visual toggle between custom-sized **Normal** and **Pressed** lever UI states so the machine reacts physically to both clicks and Spacebar presses.
* **Keyboard Support (Unity New Input System):**  
  Full `Spacebar` spin support integrated via `UnityEngine.InputSystem`, automatically locked while reels are spinning or popups are open.
* **Out-of-Credits Refill System:**  
  Built-in event hook (`OnOutOfCredits`) and optional refill popup dialog to grant `+500` credits and reset the Dynamic House Edge cycle when a player runs out of funds.
* **Mobile Browser Compatibility:**  
  Built using Unity UI with `Canvas Scaler` (`Scale With Screen Size`) and uncompressed WebGL export (`Compression Format: Disabled`) for smooth loading and touch support on Android and iOS browsers.

---

## 4. Thought Process & Approach

### 1. Decoupled OOP Architecture
To keep the codebase clean, testable, and easy to extend, responsibilities are separated across four focused C# scripts:
* **`SymbolData.cs`**: A serializable data container storing each symbol's sprite, display name, and payout multiplier.
* **`ReelController.cs`**: Handles individual reel scrolling physics, symbol wrapping, target snapping, and stop callbacks.
* **`SlotMachineManager.cs`**: The single source of truth for game state, RNG (`System.Random` seeded with `Guid.NewGuid().GetHashCode()`), bet clamping, win evaluation, and Dynamic RTP balancing.
* **`UIManager.cs`**: Strictly handles presentation and input. It subscribes to C# events (`OnStateUpdated`, `OnSpinStateChanged`, `OnOutOfCredits`) from `SlotMachineManager` so game logic has zero direct dependency on UI components.

### 2. Seamless Reel Scrolling with `RectMask2D`
Each reel uses a prefab containing **4 child `Image` slots** clipped inside a `RectMask2D` window. At any moment during a spin, one slot occupies the center, one enters from the top, one exits at the bottom, and one wraps around off-screen. This guarantees smooth, gap-free scrolling without instantiating or destroying objects at runtime (zero GC allocation per spin).

### 3. Probability & Economy Balancing
With 3 reels and 4 equally weighted symbols, pure uniform RNG produces a **6.25%** chance (1 in 16) for a 3-of-a-kind and a **56.25%** chance for a 2-of-a-kind. Traditional casino jackpot multipliers (like 50x) would immediately break the economy. Capping Jackpots at **3x**, splitting pairs into **1.5x / 2.0x**, and layering the **Dynamic RTP Cool-Down** system keeps early sessions exciting while preventing infinite balance inflation.

### 4. Practical UI & WebGL Engineering
* **Aspect-Ratio Safe Lever Toggle:** Because the normal and pressed lever art assets had different sprite dimensions relative to the machine frame, swapping sprites on a single `Image` caused distortion. Toggling two pre-positioned, pre-scaled UI GameObjects via `SetActive()` solved the issue cleanly without extra animation overhead.
* **Frictionless WebGL Deployment:** Exporting with **Compression Format: Disabled** and **Shorter Build Time** ensures the build runs reliably on static hosts like GitHub Pages without server-side Gzip/Brotli header configuration errors.

---

## Project Structure

```text
├── Assets/
│   ├── Prefabs/           # Reusable Reel prefab (RectMask2D + 4 symbol slots)
│   ├── Scenes/            # SampleScene.unity
│   ├── Scripts/           # SymbolData, ReelController, SlotMachineManager, UIManager
│   └── Sprites/           # Machine frame, reel windows, symbols, buttons, lever
├── Build/
│   └── WebGL/             # Exported WebGL build (index.html, Build/, TemplateData/)
├── Packages/
├── ProjectSettings/
└── README.md
```