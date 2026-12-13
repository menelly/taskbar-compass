# Taskbar Compass 1.4.0 beta — Ace + Daydice + Companions

This combines Ace's `rens-groups` branch with the newer local UI fixes, built-in
Daydice, and an expanded pet shop. Ace's grouping, docking, recovery and menu-safety
work is preserved. Created by Luka, built with Nova (OpenAI Codex), with branch
contributions from Ace (Claude).

- Daydice has translucent purple controls, separate reminder minute slots, and
  a check-off tab. Each due reminder awards **5 coins once**, only while the
  replacement Compass taskbar is active. Setup alone and standalone Daydice do
  not award coins. The reward ledger prevents duplicate payout after retries or
  restarts.
- Ten pets: mouse, dog, cat, **penguin**, rabbit, fox, frog, owl, panda and dragon.
  Owned pets can be named and renamed for free.
- Passive active earnings are **1 coin every 3 minutes**. AFK earnings are zero
  after 5 minutes without input. All pet prices are one third of their previous
  values, rounded down to a cent. Existing balances and original unlocks remain.
- Ace's window stacks, mixed app/website/folder groups, TaskbarGroups launcher,
  floating-bar fix, menu typing filter and separate Power submenu are included.

Restore / exit the previous Compass first, extract the ZIP, then open
TaskbarCompass.exe. An already-saved edge can start the taskbar immediately,
matching Ace's quiet-start behavior. Open Daydice from the Windows-icon menu.
RestoreWindowsTaskbar.exe remains available for emergency restoration.

Checks passed: pet migration/prices/names/AFK calculations, check-off eligibility
and duplicate-reward recovery, Daydice collision/daily scheduling, Ace's group
regressions, and hidden shop/dialog construction. Full interactive visual checks
and live taskbar replacement/recovery have not been repeated for this combined
build. It remains a Windows x64 beta.
