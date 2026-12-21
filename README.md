<div align="center">

<img src="docs/icon.png" width="88" alt="CoinBar icon">

# CoinBar

**A tiny floating price bar for Windows. Crypto and tokenized-stock prices, always one glance away.**

English · [简体中文](README.zh-CN.md) · [日本語](README.ja.md) &nbsp;|&nbsp; **[Get started →](#getting-started)**

![Windows 10 | 11](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4?logo=windows&logoColor=white)
![.NET Framework 4.8](https://img.shields.io/badge/.NET%20Framework-4.8-512BD4)
![No dependencies](https://img.shields.io/badge/dependencies-none-22C55E)
![Size](https://img.shields.io/badge/exe-~100%20KB-334155)
[![Release](https://img.shields.io/github/v/release/shigure230/CoinBar?color=22C55E&label=release)](https://github.com/shigure230/CoinBar/releases/latest)
[![License: GPL-3.0](https://img.shields.io/badge/license-GPL--3.0-blue)](LICENSE)

<img src="docs/taskbar.png" alt="CoinBar floating above the Windows taskbar" width="335">

</div>

---

CoinBar is a small bar that floats on your desktop, by default in the bottom-right corner just above the taskbar. It shows the latest price and the change for up to ten perpetual or spot markets, so you can check the market without switching to an exchange app. Drag it wherever you like.

> CoinBar was called TickBar up to v1.4. Your settings carry over.

## Why CoinBar

1. **Seven exchanges, one switch.** Binance, OKX, Bybit, Bitget, Gate, KuCoin and Coinbase, perpetual or spot for every pair, straight from their public APIs. No account, no API key.
2. **Next to nothing to run.** One ~100 KB executable: no installer, no runtime to download. About 17 MB of memory and roughly 0.01 % of one CPU core while it runs.
3. **Yours to place and style.** Drag it anywhere, keep it on top, lock it against stray clicks, and tune text and background colour, opacity, font size and weight.
4. **Never in the way.** No flicker and no focus stealing. Turn on **Hide during fullscreen video / games** and it steps aside while a fullscreen app is in front.
5. **Tells you what went wrong.** A missing pair, a region-blocked API or a dead connection each get a plain explanation and a one-time Windows notification.

<div align="center">
<img src="docs/settings.png" alt="CoinBar settings window" width="760">
</div>

## Features

- **Seven exchanges.** Binance (default), Bybit, OKX, Bitget, Gate, KuCoin and Coinbase, via their public market-data APIs. No account or API key.
- **Perpetual or spot, per pair.** Each pair has its own Perp / Spot switch. Tokenized stocks resolve to the exchange's token automatically (e.g. `NVDA` spot on Bybit → `NVDAX`).
- **Up to 10 pairs.** Type `btc`, `BTCUSDT` or `btc/usdt.p` and press Enter. Hold a pair to drag it into a new position.
- **Change over the period you trade.** 1D, 4H, 1H, 30m or 15m, measured against the open of the current candle.
- **Refresh every 5–180 s.** One reused HTTPS connection, one request per pair.
- **Status page.** See whether each of the seven exchanges is reachable from your network, with its response time. It only checks while that page is open.
- **Clear error alerts.** A pair that is not listed, a region-blocked API (HTTP 451/403), an unreachable exchange or rate limiting each get their own message: a warning mark on the bar, details on hover, and a Windows notification (once per new problem).
- **Your look.** Pick text and background colours from a built-in colour picker, set their opacity, font size and weight, and choose green-up or red-up colouring for the change.
- **Stays where you put it.** Floats anywhere on screen and remembers its position. Optional always-on-top and a click-through lock so you never hit it by accident.
- **Start with Windows.** A Task Scheduler logon task with the highest privileges, without the default battery and 72-hour limits.
- **English, 简体中文, 日本語**. Language and dark / light theme follow Windows until you pick one; other languages fall back to English and Traditional Chinese shows Simplified Chinese.

## Supported exchanges

| Exchange | Perpetual | Spot | Quote |
| --- | :---: | :---: | --- |
| Binance | ✅ | ✅ | USDT |
| Bybit | ✅ | ✅ | USDT |
| OKX | ✅ | ✅ | USDT |
| Bitget | ✅ | ✅ | USDT |
| Gate | ✅ | ✅ | USDT |
| KuCoin | ✅ | ✅ | USDT |
| Coinbase | — | ✅ | USDC |

Coinbase's public API only serves reliable spot data, so on Coinbase every pair shows its USDC spot price and the Perp / Spot switch is locked.

## Getting started

1. Open [Releases](https://github.com/shigure230/CoinBar/releases/latest) and download **`CoinBar-v1.41.zip`**.
2. Right-click the zip and choose **Extract All…**. Extract it to a folder you will keep, such as `Documents\CoinBar`.
3. Open that folder and double-click **`CoinBar.exe`**.
4. If Windows says *"Windows protected your PC"*, click **More info → Run anyway**. CoinBar is not code-signed yet, so SmartScreen warns about it on first launch.
5. The bar appears in the bottom-right corner, just above the taskbar, with BTC and ETH from Binance. Double-click it to open settings, add your pairs and choose an exchange. Everything else is under [Usage](#usage).

Run it from the extracted folder, not from inside the zip: autostart remembers where `CoinBar.exe` lives.

CoinBar needs Windows 10 or 11 with .NET Framework 4.8, which both ship with. Nothing is installed and nothing else is downloaded.

### Updating from TickBar

Quit TickBar, delete `TickBar.exe` and run `CoinBar.exe` instead. Your pairs and settings are kept. If you used **Start with Windows**, open Settings → Behavior and click **Restart as admin** once: CoinBar then points the autostart task at the new file by itself.

## Usage

| To | Do this |
| --- | --- |
| Open settings | Double-click the bar, double-click the tray icon, or run `CoinBar.exe` again |
| Add a pair | Type a symbol in **Pairs** and press Enter. Several at once work too: `btc, eth, sol` |
| Reorder pairs | Hold a pair for a moment, then drag it |
| Switch perpetual / spot | Click the **Perp** / **Spot** badge on the pair |
| Remove a pair | Click × on the pair |
| Move the bar | Drag it anywhere. **Reset position** in Behavior puts it back in the bottom-right corner |
| Change a colour | Appearance → click the colour swatch, then drag in the picker, choose a preset or type a HEX value |
| See details or errors | Hover over the bar |
| Check exchange connectivity | Settings → **Status** |

Keyboard users can tab to the pair list and use ← / → to select, Ctrl + ← / → to move, Space to switch Perp / Spot and Delete to remove.

### How the change is calculated

CoinBar reads the current candle of the period you choose. The price is the candle's latest close, and the change compares it with the candle's open, which is the previous candle's close. Daily candles roll over at 00:00 UTC on every exchange, so 1D numbers line up across sources.

Prices are rounded to two decimals.

### Start with Windows

Autostart needs administrator rights. In **Behavior**, click **Restart as admin**, approve the UAC prompt, then turn on **Start with Windows**. CoinBar registers a Task Scheduler task that runs at logon with the highest privileges. It removes two Windows defaults that would otherwise get in the way: "start only on AC power" and the 72-hour run limit.

If you later move or rename `CoinBar.exe`, the switch shows off again. Click **Restart as admin** and CoinBar repairs the task for the new location.

## Privacy

CoinBar only calls the exchanges' public market-data endpoints. It sends no account data, keys or telemetry, and it has no server of its own. Settings live in the registry under `HKEY_CURRENT_USER\Software\TaskbarTicker` (the name is kept from earlier versions so upgrades keep your settings).

## Resource use

Measured over 120 s with three pairs, a 10 s refresh and the settings window closed:

| | |
| --- | --- |
| CPU | ~0.13 ms per second (about 0.013 % of one core) |
| Memory (working set) | ~17 MB |
| Threads | 17 |
| Network | one kept-alive HTTPS connection to the exchange you selected |

The bar is redrawn only when data or settings change. Only the selected exchange is polled; the Status page checks the others on demand.

## Build from source

No SDK or Visual Studio is needed. Windows already includes the C# compiler.

```bat
git clone https://github.com/shigure230/CoinBar.git
cd CoinBar
build.cmd
```

`build.cmd` compiles `CoinBar.exe` with `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe`.

Run the built-in self-test to check every exchange, market and period from your network:

```bat
CoinBar.exe --selftest selftest.txt
```

### Project layout

| File | What it holds |
| --- | --- |
| `CoinBar.cs` | Settings, exchanges and data fetching, the floating bar, autostart, entry point |
| `SettingsUI.cs` | Theme, owner-drawn controls, colour picker and the settings window |
| `Strings.cs` | English, Chinese and Japanese UI text |
| `build.cmd` | One-line build script |

## Troubleshooting

**A pair shows ⚠ and `--`.** Hover over it. "not listed" means that exchange has no such market; switch Perp / Spot or pick another source.

**Every pair fails with HTTP 451 or 403.** The exchange is refusing your network, usually because of regional restrictions. Choose another source in **Market data** or change your network. The **Status** page shows which exchanges you can reach.

**The bar disappeared.** With **Hide during fullscreen video / games** on (Behavior, off by default), it hides while a fullscreen app is in front and comes back when you leave it. If it ended up off-screen, use **Reset position** in Behavior.

**I locked the bar and can't click it.** That is the lock working. Double-click the tray icon or run `CoinBar.exe` again to open settings and turn the lock off.

## Uninstall

1. Turn off **Start with Windows** (or delete the `TaskbarTicker` task in Task Scheduler).
2. Quit CoinBar and delete `CoinBar.exe`.
3. Optionally delete the registry key `HKEY_CURRENT_USER\Software\TaskbarTicker`.

## License

CoinBar is released under the [GNU General Public License v3.0](LICENSE). You may use, study, change and share it. If you distribute a modified version, you must publish its source code under the same license.

## Disclaimer

CoinBar shows prices from public exchange APIs for information only. Data may be delayed or wrong. It is not financial advice.
