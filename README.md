# ItsStardewTime

Controls for the passage of time in Stardew Valley! This SMAPI mod allows you to customize the length of in-game minutes, 
freeze time under various conditions, and provides advanced multiplayer pause synchronization features.

The current development release is **1.0.4-beta.1**, an opt-in test build. Live
remote multiplayer and split-screen remain unverified, and the reported
disconnects and long stalls are not confirmed resolved. See the
[beta release notes](docs/releases/1.0.4-beta.1.md) for changes, testing scope and
known limitations.

## Overview
ItsStardewTime replaces and enhances features found in older mods like `PauseInMultiplayer` and `TimeSpeed`. It allows for:
- **Custom Time Speed**: Adjust how many real-world seconds make up an in-game minute (default is 0.7s, standard is ~0.7s but varies).
- **Time Freezing**: Automatically freeze time in specific locations (like mines or indoors) or after a certain time of day.
- **Multiplayer Pause**: Voting system for pausing the game in multiplayer, with various modes (Fair, Host, etc.).
- **Clock Customization**: Show/hide minutes, use 24-hour format, and display pause indicators.
- **Smart Integration**: Automatically merges configurations from legacy mods if detected.

## Requirements
- [Stardew Valley](https://www.stardewvalley.net/)
- [SMAPI](https://smapi.io/) (Stardew Modding API) 4.5.0 or higher

## Setup
1.  **Install SMAPI**: Follow the [official instructions](https://smapi.io/#install).
2.  **Download the mod**: Extract the `ItsStardewTime` folder into your `Stardew Valley/Mods` directory.
3.  **Run the game**: Launch the game using the SMAPI executable.

## Configuration
The mod generates a `config.json` file in its folder after the first run. 
You can edit this file directly or use the [Generic Mod Config Menu](https://www.nexusmods.com/stardewvalley/mods/5098) (recommended) to adjust settings in-game.

### Key Bindings (Default)
- **Pause Vote**: `Pause` key (can be remapped).
- **Freeze Time**: `None` (must be configured in `config.json` or GMCM).
- **Increase/Decrease Time Speed**: `None` (must be configured).

### Configuration Options
| Option | Description |
| :--- | :--- |
| `EnableOnFestivalDays` | Whether time scaling applies during festivals. |
| `SecondsPerMinute` | Base time speed (seconds per in-game minute). |
| `FreezeTime` | Locations and times where the game automatically freezes. |
| `ObjectsPassTimeWhenTimeIsFrozen` | If crops/machines should still process while time is frozen. |
| `Use24HourFormat` | Toggles between 12h and 24h clock display. |
| `EnableActivityPause` | Whether ordinary activities request multiplayer pauses and contribute to relative slowdown. Default: `true`. |
| `PauseMode` | How qualifying multiplayer requests pause time: `Fair` (default), `Any`, `All`, `Host`, `Half`, or `Majority`. |
| `AnyCutscenePauses` | Pause for everyone when any player enters a cutscene, independently of activity pausing and `PauseMode`. Default: `true`. |
| `RelativeTimeSpeed` | Slow time according to the number of players with qualifying pause requests, even when `PauseMode` keeps time running. Default: `true`. |

### Multiplayer activity and cutscene pausing

The host controls these settings for all players. In GMCM, **Pause for Menus and
Activities** corresponds to `EnableActivityPause`. With its default value of
`true`, inventories, chests, shops (including Clint's geode/mystery-box menu),
dialogue, fishing and minigames can request a pause. `PauseMode` decides how those
requests affect the shared clock. For example, `All` pauses when everyone
qualifies; `Fair` follows the player with the least accumulated qualifying pause
time that day. In a two-player game, Fair can therefore pause for one player's
inventory but continue during the other's.

`RelativeTimeSpeed` is a separate slowdown. With two players and one qualifying
request, it halves the configured speed even if the selected pause mode keeps
time running. Setting `EnableActivityPause` to `false` excludes ordinary activities
from both this slowdown and Fair-mode pause totals. This works even while players
already have menus open. Single-player pausing is unchanged.

For **cutscene-only activity pausing**, set these fields in the host's existing
`config.json`, or use the corresponding GMCM options:

```json
{
    "EnableActivityPause": false,
    "AnyCutscenePauses": true
}
```

One or both players can then use menus without pausing or slowing the configured
clock. Either player's cutscene pauses time until all active cutscenes finish or
are skipped. `RelativeTimeSpeed` can remain enabled: excluded activities do not
contribute to it. Setting `AnyCutscenePauses` to `false` as well disables these
automatic activity/event pauses. With activity pausing enabled, events can still
request a pause through `PauseMode` even if the cutscene override is disabled.

Voting, manual overrides, and configured location/time freezes retain their
separate controls. Location freeze requests still participate in `PauseMode`,
relative slowdown and Fair accounting; the configured global freeze time still
freezes everyone. To avoid those additional pauses, disable voting with
`EnableVotePause = false`, leave location/time freezes unset, and avoid manual
freeze overrides. An explicit manual unfreeze still takes precedence over
cutscene and automatic freezes. The game's own mandatory pauses are unaffected.

Existing configurations that omit `EnableActivityPause` retain the enabled
default. GMCM reset restores it to `true` along with the other defaults.

## Development
This mod is built using .NET 6.0 and SMAPI's build config.

### Project Structure
- `Framework/`: Core logic for time control, multiplayer states, and notifications.
- `Patches/`: Harmony patches for modifying game behavior (Skull Cavern, Festivals, Clock UI).
- `i18n/`: Translation files for multiple languages (DE, ES, FR, KO, PT, RU, ZH).
- `TimeMaster.cs`: Main entry point for the mod.

### Scripts & Build
- **Build without deployment**: `dotnet build ItsStardewTime.csproj -p:EnableModDeploy=false -p:EnableModZip=false`.
- **Regression tests**: `dotnet run --project tests/Stability/Stability.csproj`. This dependency-free runner compiles production logic against headless game/SMAPI boundary doubles.
- **In-game verification and investigation notes**: [Stability verification](docs/stability-verification.md).

## License
TODO: Add license information (e.g., MIT, GPL).

---
*Created by Caboose Sage.*
