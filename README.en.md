# DR1 School Mode Material Helper

[简体中文](README.md) | **English**

<p>
  <a href="../../releases/latest"><img alt="Release" src="https://img.shields.io/badge/release-v0.1.0-ff70a5"></a>
  <img alt="Platform" src="https://img.shields.io/badge/platform-Windows%2010%20%7C%2011-4c8bf5">
  <img alt="Language" src="https://img.shields.io/badge/C%23-.NET%20Framework%204.x-6a5acd">
  <a href="LICENSE"><img alt="License" src="https://img.shields.io/badge/license-MIT-2e9d68"></a>
</p>

An open-source inventory helper for **School Mode** in *Danganronpa: Trigger Happy Havoc*. It is written in C# WinForms and ships as a single ~30 KB executable: no installer, no network access, no background service.

> **Please read:** This is a single-player memory editor in the same category as a game trainer, not normal gameplay. It edits only material counts in the running game process. It does not forge Steam achievements and does not change days, stamina, affection, or goal-completion flags. If you want a wholly legitimate playthrough, do not use it.

## Prior art and where this project fits

School Mode editing is not a new idea. Existing options include:

- **[morgana-x/dr_menu](https://github.com/morgana-x/dr_menu)** and its **[PorcoDio00033/dr_menu](https://github.com/PorcoDio00033/dr_menu)** fork: a much broader C++ in-game menu that can modify materials, presents/items, trip tickets, report cards, collection/cleaning levels, affection, and HP. It is loaded as a DLL, usually through an injector.
- **Community Cheat Engine tables**: these can also edit School Mode materials, trip tickets, and goals, but require Cheat Engine and working with an address table.

This project is not the “first School Mode editor” and does not aim to replace those broader tools. It is a deliberately small alternative: **one standalone EXE, no installation or injection, a simplified Chinese / English GUI, two focused actions, and undo**.

## Features

Two large buttons. Only one modification mode can be active at a time, and both can be undone.

| Button | What it does |
|---|---|
| **① Top up materials for all 10 bears** | Tops up only the missing amounts toward the combined guide requirements for all ten Monokuma backups. Raw materials and processed goods can be selected separately. Stacks that already meet or exceed the target are left alone. `255`, the “not unlocked” sentinel, is treated as missing. |
| **② Max out everything** | Raises every stackable School Mode inventory item to the normal game cap of **99**: 44 raw materials, 13 processed goods, and 12 consumables. The 8 ownership-type tools are set to **1**. Ordinary stacks already above 99 are left unchanged. |

Other details:

- **Click an active button again to undo**: only entries that still equal the value written by the helper are restored. Counts already consumed, crafted, delivered, or changed by gameplay are preserved.
- **Memory only; no direct save-file edits**: rebooting/exiting the game discards the in-memory edits and loading a save restores what that save contains. If you save in-game while edits are active, the game writes the current inventory into that save.
- **No network access, telemetry, or registry writes**. The source is small enough to audit and rebuild yourself.
- The status area shows the current day, remaining goal deadline, cleanliness, and trip tickets. The list displays all 77 inventory entries with their current count, target count, and status.
- **Language toggle**: the GUI starts in Simplified Chinese. Click **English** in the upper-right corner to switch; the button then reads **简体中文** and switches back.

## Download and use

Download `DR1_Material_Helper.exe` or the complete ZIP from **[Releases](../../releases/latest)**.

1. Launch the Steam PC version of *Danganronpa: Trigger Happy Havoc* and enter **School Mode**. The action-settings or inventory screen both work.
2. Run `DR1_Material_Helper.exe`. It opens as a normal window (not always-on-top).
3. Wait for the connected status, then choose either button ① or ②. Clicking the active button again undoes unused changes.
4. If the helper cannot open the game process, try running the helper as administrator when the game is elevated. Reopen the helper after restarting the game.

**Requirements:** Windows 10/11 x64 and .NET Framework 4.x (included with Windows 10/11). Tested only with the Steam PC executable `DR1_us.exe`, including the Traditional Chinese UI of the game. The helper UI is available in Simplified Chinese and English.

## Material targets

The amounts used by button ① are the **combined requirements of all ten Monokuma backups**, including the already-built Cool Monokuma and the raw ingredients consumed while making processed goods. A single playthrough randomly offers seven of the ten backups, so preparing for all ten intentionally leaves some extra materials.

<details>
<summary><b>Raw materials · 32 needed types (click to expand)</b></summary>

| Material | Total required |
|---|---:|
| Marble Slab | 16 |
| Aluminum Can | 48 |
| Chisel | 37 |
| Bag of Screws | 92 |
| Wrench | 47 |
| Soccer Ball | 15 |
| Notebook | 76 |
| Programming Textbook | 108 |
| Dustcloth | 5 |
| Screwdriver | 13 |
| Small Light Bulb | 30 |
| Reference Book | 35 |
| Integrated Circuit | 81 |
| Metal Plate | 72 |
| Tambourine | 41 |
| Cardboard | 120 |
| Tree Branch | 120 |
| Bunsen Burner | 45 |
| Venus Flytrap | 2 |
| Digestive Medicine | 5 |
| Kitchen Knife | 10 |
| Recipe Book | 20 |
| Syringe | 60 |
| Music Score | 80 |
| Sack of Marbles | 40 |
| Watercolor Paints | 140 |
| Bandage | 5 |
| Penlight | 2 |
| Stepladder | 5 |
| Monokuma Photo Album | 1 |
| Iron Plate | 5 |
| Sci-Fi Novel | 30 |

</details>

<details>
<summary><b>Processed goods · 12 needed types (click to expand)</b></summary>

| Material | Total required |
|---|---:|
| Greek Statue | 16 |
| Motor | 15 |
| Binary Converter | 38 |
| Pi Calculator | 15 |
| Micro Chip | 45 |
| Welder | 31 |
| Stainless Steel Sheeting | 40 |
| Gas Burner | 40 |
| Secret Book of Poems | 40 |
| Paint | 70 |
| Power Saw | 10 |
| Program Code | 20 |

</details>

See [docs/material-targets.en.md](docs/material-targets.en.md) for the per-bear breakdown and calculation notes (the Chinese version is [here](docs/material-targets.md)).

## Why 99 and not 999?

Each inventory count occupies **one byte** in memory, so its raw maximum is 255. However, the game uses `255` as a special “not unlocked / undiscovered” sentinel. The normal stack cap is **99**, so button ② writes 99 for stackable items and 1 for ownership-type tools. A value of 999 cannot fit in one byte, and 255 would be interpreted as locked.

## Build from source

No Visual Studio or .NET SDK is required; the build uses the .NET Framework 4.x `csc.exe` included with Windows:

```powershell
git clone https://github.com/1505012440/DR1-SchoolMode-Material-Helper.git
cd DR1-SchoolMode-Material-Helper
.\build.ps1
```

The result is `dist\DR1_Material_Helper.exe`. Windows PowerShell 5.1 and PowerShell 7 are both fine.

## Project layout

```text
DR1-SchoolMode-Material-Helper/
├─ src/DR1MaterialHelper.cs        # single-file C# source: UI, process access, catalog, checks
├─ build.ps1                        # one-command build using the Windows csc.exe
├─ docs/material-targets.md         # per-bear material tables (Chinese)
├─ docs/material-targets.en.md      # per-bear material tables (English)
├─ assets/donate/                   # donation QR images
├─ CHANGELOG.md
├─ LICENSE                          # MIT
├─ README.md                        # Simplified Chinese (default)
└─ README.en.md                     # English
```

## How it works and limitations

- Find the game's top-level window → get its PID → open `DR1_us.exe` → resolve the module base → read/write inventory bytes at verified offsets.
- Before writing, it validates the day, cleanliness, and character HP fields against the School Mode layout. If they do not match, it does not write anything.
- Only the tested Steam PC build is supported. Game updates, remasters, emulators, PSV/PS4/mobile versions, and Microsoft Store builds may use different offsets.
- A connected status only means the process was opened. If the game is not in School Mode, the layout validation prevents writes.
- Windows SmartScreen may warn about a fresh unsigned executable. That is due to the absence of a trusted code-signing certificate and download reputation. The `Sgwr9` author field is metadata, not a digital signature. You can inspect the source and rebuild it with `build.ps1`.

## Donate

If this small tool saved you some grinding time, you may optionally scan a code below to buy the author a coffee. Donations unlock no extra functionality and do not change the project's free and open-source nature.

<table>
  <tr>
    <th align="center">WeChat</th>
    <th align="center">Alipay</th>
  </tr>
  <tr>
    <td align="center"><img src="assets/donate/wechat.png" width="260" alt="WeChat payment QR code"></td>
    <td align="center"><img src="assets/donate/alipay.png" width="260" alt="Alipay payment QR code"></td>
  </tr>
</table>

> The Alipay and WeChat codes are only for voluntary tips. Check the payee name before paying; this project will never request a payment through QQ, group chats, or other channels.

## Data sources and credits

- Material requirements are based on the [GAMELINE School Mode goals reference](https://gameline.jp/danganronpa/school-mode/mokuhyou/) and cross-checked against Chinese community guides.
- Field offsets were located with the help of public community Cheat Engine tables, then individually verified by read-only inspection and reversible write tests against the running Steam PC build. No game binaries, assets, or third-party trainer files are included in this repository.
- Thanks to the authors of the `dr_menu` projects and the Cheat Engine table authors for their prior work. This project does not reuse their source code or binaries.
- Thanks to everyone who writes guides, organizes game data, and shares small open-source tools.

## Disclaimer

This is an unofficial hobby project, not affiliated with Spike Chunsoft, Steam, Valve, or the rights holders of *Danganronpa*. Back up your save and use it only with the single-player game; you assume the risk of using it. Game names and related assets belong to their respective owners.

## License

[MIT](LICENSE) © 2026 Sgwr9
