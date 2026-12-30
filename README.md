# Orderwise - Your Deals in One Block

> 🛟 **Need help or found a bug?** Get support at [support.doodesch.de/orderwise](https://support.doodesch.de/orderwise).

📖 **Documentation:** [docs.doodesch.de/mods/orderwise/](https://docs.doodesch.de/mods/orderwise/)

**Download:** [Nexus Mods](https://www.nexusmods.com/schedule1/mods/3519) · [Thunderstore](https://thunderstore.io/c/schedule-i/p/DooDesch/Orderwise/) · [GitHub Releases](https://github.com/DooDesch-Mods/ScheduleOne-Orderwise/releases)

> 🕕 **Updates on Thunderstore:** To avoid flooding Thunderstore with small releases, I upload there at most once a day, so it can be a bit behind. If you want the newest version right away, get it from [Nexus Mods](https://www.nexusmods.com/schedule1/mods/3519) or [GitHub](https://github.com/DooDesch-Mods/ScheduleOne-Orderwise/releases/latest).

> Too many open deals and the list runs down your whole screen? From four deals on, Orderwise shows them as one block.

![Version](https://img.shields.io/badge/version-1.0.0-blue)
![Game](https://img.shields.io/badge/game-Schedule%20I-purple)
![MelonLoader](https://img.shields.io/badge/MelonLoader-0.7.3+-green)
[![Discord](https://mods.doodesch.de/img/badge.svg)](https://mods.doodesch.de)

[![MLVScan Orderwise.dll](https://mlvscan.com/attestations/att_t9kmboNN0wY_aFG_bmhBWIgo/badge.svg)](https://mlvscan.com/attestations/att_t9kmboNN0wY_aFG_bmhBWIgo)

![Orderwise](https://raw.githubusercontent.com/DooDesch-Mods/ScheduleOne-Orderwise/main/docs/img/header.jpg)

![Orderwise in motion](https://raw.githubusercontent.com/DooDesch-Mods/ScheduleOne-Orderwise/main/media/orderwise.gif)

## Features

- Per product: how much you need and how much you carry packaged in your hotbar, with a tick when it is enough.
- The deal that ends first: who, how long, what and where. It turns red and pulses under two hours.
- **O** unfolds the normal deal list, **O** again folds it.
- Numbers count up, new deals drop in and filled lines light up, with short sounds that follow your game volume.
- Deals your dealers handle and deals you stopped tracking are not counted.

## Screenshots

| | |
|---|---|
| ![The block](https://raw.githubusercontent.com/DooDesch-Mods/ScheduleOne-Orderwise/main/docs/img/block.jpg) | ![Filled line](https://raw.githubusercontent.com/DooDesch-Mods/ScheduleOne-Orderwise/main/docs/img/filled.jpg) |
| Eight deals, one block. | Enough in your hotbar: the line gets its tick. |

## Requirements

| Component | Version / Source |
|---|---|
| Schedule I | IL2CPP, 0.4.7f12 or the 0.4.8 beta |
| MelonLoader | `0.7.3+` |

## Installation

### Recommended: Nexus Mods

1. Install **MelonLoader 0.7.3** for Schedule I ([melonwiki.xyz](https://melonwiki.xyz/)).
2. Download Orderwise from [Nexus Mods](https://www.nexusmods.com/schedule1/mods/3519) and install it with Vortex,
   or put **`Orderwise.dll`** into your Schedule I `Mods/` folder.

### Thunderstore mod manager

Install with r2modman / Gale from the Schedule I community; MelonLoader is pulled in automatically.

### Manual

1. Install **MelonLoader 0.7.3** for Schedule I.
2. Drop **`Orderwise.dll`** from the [latest release](https://github.com/DooDesch-Mods/ScheduleOne-Orderwise/releases) into your Schedule I `Mods/` folder.

## Configuration

`UserData/MelonPreferences.cfg`, section `[Orderwise]`. Changes apply at once.

| Setting | Default | What it does |
|---|---|---|
| `Enabled` | `true` | Show the block at all |
| `BundleFrom` | `4` | From how many open deals it bundles |
| `ShowCarried` | `true` | Carried and needed per product, or only the amounts |
| `ToggleKey` | `O` | Unfold and fold the normal list |
| `Sounds` | `true` | Short sounds |
| `Animations` | `true` | Counting numbers, sparks and bounces |

## Compatibility

- Only your own HUD changes, so nobody else in co-op needs it.
- English, German, Spanish, French, Italian, Japanese, Portuguese and Chinese. The language follows the game on
  0.4.8 and your system on 0.4.7; `Language` in section `[DooDesch]` overrides it.
- Other mods that redraw the deal entries on the HUD can clash with it.

## Ideas welcome

So far Orderwise only bundles your deals, and I'd like it to live up to its name someday. If there's something you want it to group or sort, tell me in the [Nexus comments](https://www.nexusmods.com/schedule1/mods/3519?tab=posts) or in a [GitHub issue](https://github.com/DooDesch-Mods/ScheduleOne-Orderwise/issues). No promises which ideas make it in.

## Build it yourself

You need Windows, the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0), and Schedule I with MelonLoader and
this mod's requirements installed. Start the game once with them, then run this in an empty folder:

```powershell
git clone https://github.com/DooDesch-Mods/ScheduleOne-Stash Stash
git clone https://github.com/DooDesch-Mods/ScheduleOne-Orderwise
powershell -ExecutionPolicy Bypass -File Stash/tools/copy-game-libs.ps1 -GameRoot "C:\Program Files (x86)\Steam\steamapps\common\Schedule I"
dotnet build ScheduleOne-Orderwise -c Release
```

The DLL is in `ScheduleOne-Orderwise/bin/Release/net6.0/`. [Stash](https://github.com/DooDesch-Mods/ScheduleOne-Stash) holds the build files my mods share, and the
script copies the DLLs you need out of your own game. Pull requests are welcome.

## Credits

This mod is written with help from generative AI tools (Anthropic Claude, OpenAI Codex).

## License

MIT, see [LICENSE.md](LICENSE.md).
