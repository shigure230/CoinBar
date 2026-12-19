# Performance log

Every optimisation attempt, kept or reverted, so a dead idea is not tried twice.

## Method

`perf.ps1`-style sampling of the running process for a fixed 120 s window: CPU time delta, working set, private bytes, threads, handles, GDI/USER objects, distinct TCP connections. Conditions: 3 pairs (BTC, ETH, ANT perpetual on Binance), 10 s refresh, settings window closed, process warmed up (≥ 2 min uptime).

## Results

| Build | CPU | Working set | Private | Threads | Handles | GDI | TCP conns |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Previous build, baseline (13 min uptime) | 16 ms / 120 s (0.13 ms/s) | 52.7 MB | 35.9 MB | 19 | 668 | 29 | 2 |
| v1.2, 30 s after start | 47 ms / 120 s (0.39 ms/s) | 13.5 MB | 29.7 MB | 17 | 590 | 29 | 2 |
| v1.2 warm (165 s uptime) | 16 ms / 120 s (0.13 ms/s) | 17.0 MB | 32.1 MB | 17 | 643 | 29 | 2 |

The 30 s run still includes start-up JIT; the warm run is the comparable one.

## Ledger

| Idea | Baseline → Result | Verdict | Why |
| --- | --- | --- | --- |
| Trim working set 8 s after start and after the settings window closes (`SetProcessWorkingSetSize(-1,-1)`) | WS 52.7 MB → 17.0 MB | kept | Idle tray tool has no reason to hold start-up pages; pages fault back only when used. |
| Replace 250 ms polling with a foreground WinEvent hook + 1 s timer; reassert topmost once instead of every tick (taskbar owner keeps z-order) | CPU 0.13 → 0.13 ms/s | kept for behaviour, not speed | CPU within noise. Kept because the hook reacts to fullscreen apps immediately and the owner relationship is what removes the taskbar-click flicker. |
| One shared `HttpClient` instead of a `WebClient` per request | TCP conns 2 → 2, CPU unchanged | kept for behaviour, not speed | `WebClient` already reused connections through `ServicePoint`. Kept because error classification needs status codes for 451/403/429/5xx without exceptions as control flow. |
| Submit position, size and pixels in one `UpdateLayeredWindow` call; cell widths only grow for the same pairs and fonts | n/a (visual) | kept | Removes the resize-then-paint flash on price updates; no measurable CPU change. |
| Thread count | 19 → 17 | — | Side effect of dropping `WebClient` async machinery. |

## Not tried

- Replacing GDI+ text rendering with DirectWrite: CPU is already ~0.013 % of a core; no measured problem to fix.
