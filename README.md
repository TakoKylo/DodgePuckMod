# DodgePuckMod

A dodgeball game mode for [Puck](https://store.steampowered.com/app/2994020/Puck/): a school gym instead of the rink, and dodgeballs instead of pucks. Hit the other team with a ball before it bounces. The last team standing wins the round.

It's on the Workshop as [Dodgeball](https://steamcommunity.com/sharedfiles/filedetails/?id=3641169488), for game build B1692. The versions have tags here. 2.1.1 only went out as part of 2.2.0.

## Playing

Server and players need the mod. Set `"gameMode": "dodgeball"` in the server's `server_config.json`, or type `/mode dodgeball` while it runs. In any other mode the mod only adds `/mode`.

- Only balls in the air count. Once a ball has touched the floor, a wall, a goal or another ball, it's harmless until somebody shoots it again. So is a shot that never gets 10 cm off the floor. The dangerous ones have a trail.
- A stick doesn't save you: if a shot comes off your stick, or off the ball you have on it, and then hits you, you're out, even if it brushes the floor right before or after that. Only catching it helps: keep it on your stick for half a second.
- Cross the centre line or your back line and you're out.
- Every goal your team scores brings back the teammate who has been out the longest. Those shots may bounce.
- Whoever is out falls over and then watches their team. Left and right click switch between players.
- Tip an opponent's shot into your own net and they're out.
- When the clock runs out it's sudden death: nobody comes back, the back lines close in to the dotted lines and stop, then everything closes in to the centre circle until one team has nobody left. A countdown shows when the next zone closes in.

### Commands

| Command | Who | What it does |
|---|---|---|
| `/mode` | everyone | shows the game modes |
| `/mode <name>` | everyone | changes the mode: moderators right away, everyone else starts a vote |
| `/test [players per team]` | moderators | puts you in a team, fills both up with bots and starts |
| `/bots [blue\|red] <count>` | moderators | adds bots; `/bots play`, `/bots still` and `/bots clear` make them play, stand still or leave |

### Settings

The server writes `dodgeball_game_mode_config.json` the first time dodgeball runs. An update keeps the values in it, except that the 3 minute rounds saved by 2.0.0 become 1 minute.

| Setting | Default | |
|---|---|---|
| `phaseDurationMap` | `Play` 60 | seconds of every phase; `Play` is the length of a round |
| `pointsToWin` | 10 | rounds a team has to win |
| `ballCount` | 9 | |
| `ballRadius`, `ballBounciness` | 0.25, 0.8 | |
| `minimumHitSpeed` | 5 | how fast a ball must be to put someone out, in m/s |
| `friendlyFire` | false | |
| `backLine` | 29 | metres from the centre line; the goals are at 40 |
| `lineMargin` | 0.25 | how far past a line someone can be before they're out |
| `spawnSetback` | 11.5 | how far everyone starts behind their hockey position |
| `spectateAfterSeconds` | 1.5 | how long someone who is out lies on the floor |
| `reviveProtection` | 2 | seconds a player who came back can't be put out |
| `tipSeconds` | 2 | how long a tipped shot has to get into the net; 0 turns that rule off |
| `suddenDeath` | true | |
| `dottedLineSeconds`, `dottedLineHoldSeconds`, `circleSeconds` | 20, 10, 25 | closing in to the dotted lines, waiting there, closing in to the circle |

### With Competitive Adjustments

Both mods can be on. What a server sets for its pucks there (size, weight, drag, ball mode and so on) is for hockey, and dodgeballs stay as they are. If it resizes or moves its arena, the lines, the walls and the gym go along with it.

## Building

Needs the .NET SDK and the game or its dedicated server, whose own assemblies it is built against.

```powershell
dotnet build DodgePuckMod.csproj -c Release
```

**This also puts the mod into the installed game's `Plugins` folder.** To build without touching the game, and against the dedicated server:

```powershell
dotnet build DodgePuckMod.csproj -c Release "-p:PluginDir=C:\some\folder" "-p:GameDir=C:\Program Files (x86)\Steam\steamapps\common\Puck Dedicated Server"
```

Raise `<Version>` in the csproj with every version that goes out: when someone has two copies of the mod on, the newest one runs. Servers and players can play together as long as `Wire.Version` in `src/Net/Wire.cs` is the same, which it has been since 2.1.0.

## What's in here

- `src`: the mod, server and client in one. `Game` has the rules, `Client` everything on the screen, `Net` what the server tells the players, `Modes` the `/mode` command. `Debugging` only does something on a test server.
- `assets`: the gym, the ball and the sounds
- `tools/gym`: what the gym and the ball are made with ([how](tools/gym/README.md))
- `tools/sounds`: what the sounds are made with ([how](tools/sounds/README.md))
- `legacy`: the first version of the mod, for game build B202. Not compiled, only for reference.

## Credits

The wood of the floor is from Ponce's Dodgeball Court. The other textures, of the gym and the ball, are made from pictures by [ambientCG](https://ambientcg.com).

The sounds are cut from recordings on [Freesound](https://freesound.org) that their authors gave away (CC0): craigsmith, impulse94, alienistcog, yfjesse, amsaenz03, bmacphail, 16HPanskaResatko_Matej, MuteLoops and Shakedown_M. [Which ones](tools/sounds/README.md)
