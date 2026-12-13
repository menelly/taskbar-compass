# Taskbar Compass + Daydice 1.4.0 beta

Created by **Luka**, built with **Nova (OpenAI Codex)**, with the `rens-groups`
contributions from **Ace (Claude)**. Published on Ren's `menelly/taskbar-compass`.

## Start

1. Choose **Exit / Restore** in the old Taskbar Compass first.
2. Extract the whole ZIP and open **TaskbarCompass.exe**.
3. With a saved edge, Compass starts quietly and applies it immediately. On a
   first run, choose an edge in setup and click Continue.
4. Open **Windows icon → Daydice reminders** or **Pet Shop**.

The replacement taskbar uses the primary display. Secondary displays keep their
Windows taskbars. Exit restores the original taskbar; the matching
**RestoreWindowsTaskbar.exe** provides emergency recovery. Do not run multiple
versions concurrently. The bundle does not enable automatic startup.

## Daydice

Set random reminder windows or fixed clock times. Reminder occurrences use
different minute slots across goals; fixed clashes are rejected. Old overlapping
saved times are moved to free slots and reported. The actual next time is shown.

The **Check-offs +5** tab contains scheduled reminders. When a reminder is due,
check it off for **5 coins**, once per occurrence. Rewards require the replacement
Compass taskbar to be active. A durable wallet ledger prevents duplicate rewards
after retries or restarts. The 5-coin check-off reward is separate from passive
earnings. Future reminders cannot be claimed early.

Controls use translucent purple surfaces; no browser is required. Existing goals
remain in `%LOCALAPPDATA%\DaydiceNative\goals.json`. Complete history is retained;
closing Daydice hides it while reminders continue until Compass exits.

## Ten companions

| Default name | Pet | Coins |
| --- | --- | ---: |
| Bert | Mouse | Free |
| Bark | Dog | 100 |
| Sulverster | Cat | 33.33 |
| Pippin | Penguin | 50 |
| Clover | Rabbit | 25 |
| Ember | Fox | 83.33 |
| Sprout | Frog | 133.33 |
| Hoot | Owl | 200 |
| Bamboo | Panda | 283.33 |
| Cinder | Dragon | 400 |

Click **Name...** on an owned pet to give it a name of up to 24 characters.
Renaming is free; leave it blank to restore the default. Names appear in the shop,
feed menu and clock tooltip. Each pet has a feeding response and saved snack count.

Passive earnings: **1 coin per 3 active minutes**. Earnings stop after **5 minutes
AFK**. Sleep, app closure and long timer gaps do not generate catch-up coins.
Prices are reduced by the same factor of three, rounded down to a cent. Existing
coins are not reduced. Original mouse/dog/cat ownership, snacks and equipped pet
migrate into the ten-pet save. Updated saves use a newer format: retain the backup
before reverting to an older executable.

## Ace's branch and source

The combined code includes the complete `rens-groups` snapshot at
`7419e556e6a0c535f1961c6b1e3688994b15346a`, plus the recent local UI fixes.
Window stacks, window-count badges, websites/folders in groups, standalone
TaskbarGroups.exe, the floating-bar fix, safer menu typing and the Power submenu
are preserved. Her original branch notes are included in ACE_BRANCH_NOTES.md.

Source/ and Tests/ contain the code and checks. Build on Windows with the .NET
Framework desktop/WPF components using Source/BuildReplacement.ps1 and
Source/BuildGroupPanel.ps1. Tests/RunCombinedTests.ps1 runs focused checks without
replacing the taskbar. Tests/RunMenuTests.ps1 opens test windows; run it only when
you are ready for that. Full live validation moves/restores taskbars and requires
explicit approval on the affected computer.

## Verification and limits

The combined build passed pet save migration, naming, economy, check-off reward
eligibility/duplicate/restart/save-failure checks, reminder scheduling, Ace's group
regressions and hidden UI construction. See Verification/ for the build's logs.
Full interactive visual review and live appbar recovery have not been repeated
for this combined version. This is a beta, not a guarantee of compatibility with
every Windows setup.

No personal settings, goals, private backups or development logs are bundled.
SHA256SUMS.txt fingerprints the included files. Attribution and assembly markers
identify the project but cannot prevent copying or prove ownership. No open-source
license has been selected; the existing repository's licensing status is retained.
