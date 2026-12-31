# DodgePuckMod

Two game modes for [Puck](https://store.steampowered.com/app/2994020/Puck/), in a school gym instead of the rink:

- **Dodgeball**: hit the other team with a ball before it bounces. The last team standing wins the round.
- **Volleyball**, played with the sticks and inside walls, like wallyball: the ball stays in play off the side walls, and may not come down on your side of the net.

It's on the Workshop as [Dodgeball & Volleyball](https://steamcommunity.com/sharedfiles/filedetails/?id=3641169488), for game build B1692. The versions have tags here. 2.1.1 only went out as part of 2.2.0.

## Playing

Server and players need the mod, for volleyball in version 2.5.0 or newer. Set `"gameMode": "dodgeball"` or `"volleyball"` in the server's `server_config.json`, or type `/mode dodgeball` or `/mode volleyball` while it runs. Everybody keeps their team and position, and the volleyball court comes up out of the gym's floor. In any other mode the mod only adds `/mode`.

### Dodgeball

- Only balls in the air count. Once a ball has touched the floor, a wall, a goal or another ball, it's harmless until somebody shoots it again. So is a shot that never gets 10 cm off the floor. The dangerous ones have a trail.
- A stick doesn't save you: if a shot comes off your stick, or off the ball you have on it, and then hits you, you're out, even if it brushes the floor right before or after that. Only catching it helps: keep it on your stick for half a second.
- Cross the centre line or your back line and you're out.
- Every goal your team scores brings back the teammate who has been out the longest. Those shots may bounce.
- Whoever is out falls over and then watches their team. Left and right click switch between players.
- Tip an opponent's shot into your own net and they're out.
- When the clock runs out it's sudden death: nobody comes back, the back lines close in to the dotted lines and stop, then everything closes in to the centre circle until one team has nobody left. A countdown shows when the next zone closes in.

### Volleyball

- When the ball comes down on the floor, the other side gets the point and the next serve. A team wins with 15 points if it is two ahead, and with 21 in any case.
- A team may touch the ball three times before it has to be over the net, and the same player may do so twice in a row. Only sticks count: a ball that comes off somebody's body is still in play.
- The side walls are in play, and so is your own back wall. A ball that hits the netting overhead is out, and so is one that hits the back wall of the others before they have touched it: the point goes to the other team.
- A ball that has been at two walls has to be touched by somebody else of your team before it goes over the net (with nobody else in the team, by you).
- A serve may come off one side wall. Off a second wall, a back wall or the netting it is out. Nobody may take it before it is as low as the top of the net, so it can't be blocked, set or smashed. The rest of the team that serves can't touch it either: it goes past their sticks.
- Serves are from the back of the court, where the ball waits. Swing at it and that is the serve: whoever serves can't hit it again, also if it falls short. Or tap it up gently first and hit it out of the air; after a tap there is one more hit. It isn't helped over the net. Whoever doesn't begin within 10 seconds loses the point.
- Hold your stick under a low ball and it goes up about as high as the net. Swing towards the net, and it goes higher and can get over, the third touch as well as the first: nothing gets over by itself. Above the net the ball goes the way it is hit, and that can be a smash. One swing is one touch, and the hardest part of it counts.
- A ring on the floor shows where the ball will come down. It closes until the ball is there, and is yellow on your side. A red one with a cross goes along under a ball that is going to be out: leave it.
- Nobody has to line up again after a point, and whoever joins is in from the next rally on.

### Commands

| Command | Who | What it does |
|---|---|---|
| `/mode` | everyone | shows the game modes |
| `/mode <name>` | everyone | changes the mode: moderators right away, everyone else starts a vote |
| `/test [players per team]` | moderators | puts you in a team, fills both up with bots and starts |
| `/bots [blue\|red] <count>` | moderators | adds bots; `/bots play`, `/bots still` and `/bots clear` make them play, stand still or leave |

`/test` and `/bots` are there in both modes.

### Settings for dodgeball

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

### Settings for volleyball

They are in `volleyball_game_mode_config.json`, which the server writes the first time volleyball runs.

| Setting | Default | |
|---|---|---|
| `phaseDurationMap` | `Play` 10 | seconds of every phase; `Play` is the time to serve |
| `pointsToWin`, `winBy` | 15, 2 | points a team has to win, and how many of them it has to be ahead |
| `pointLimit` | 21 | with this many a team wins however close it is; 0 for no limit |
| `touchesPerSide` | 3 | |
| `warmupBalls` | 6 | up to 20 |
| `courtWidth`, `courtLength`, `netHeight` | 18, 28, 2.2 | in metres; the hall has room for 44 by 90 |
| `ballRadius`, `ballBounciness` | 0.3, 0.75 | |
| `ballFall`, `ballDrag` | 0.7, 0.15 | how fast the ball falls, 1 being like everything else, and how much of its speed the air takes in a second |
| `smashSpeed`, `passSpeed` | 20, 10 | how fast a stick can send the ball off from above the net's top, and from below it, in m/s |
| `passPower` | 0.6 | how much of a stick's push a low ball gets |
| `lift`, `heldLift` | 1, 0 | how far above the net a stick sends a low ball, in metres: one that is swung, and one that is only held there. With `lift` at 0 that is left to the sticks, and they hardly can |
| `serveSpeed` | 13 | the same as `passSpeed` for a serve from the floor |
| `netHelp` | 0.25 | a ball that would miss the top of the net by up to this much, in metres, still gets over; 0 for no help at all |
| `stickReach` | 0.1 | how much larger the ball is for sticks than it looks, in metres |
| `ceilingIsOut`, `backWallIsOut` | true, true | whether the netting overhead and the back wall of the others are out |
| `showLanding` | true | the ring where the ball will come down |

### With Competitive Adjustments

Both mods can be on. What a server sets for its pucks there (size, weight, drag, ball mode and so on) is for hockey, and the balls here stay as they are. If it resizes or moves its arena, the lines, the walls, the net and the gym go along with it.

## Building

Needs the .NET SDK and the game or its dedicated server, whose own assemblies it is built against.

```powershell
dotnet build DodgePuckMod.csproj -c Release
```

**This also puts the mod into the installed game's `Plugins` folder.** To build without touching the game, and against the dedicated server:

```powershell
dotnet build DodgePuckMod.csproj -c Release "-p:PluginDir=C:\some\folder" "-p:GameDir=C:\Program Files (x86)\Steam\steamapps\common\Puck Dedicated Server"
```

Raise `<Version>` in the csproj with every version that goes out: when someone has two copies of the mod on, the newest one runs. Servers and players can play together as long as `Wire.Version` in `src/Net/Wire.cs` is the same, which it has been since 2.1.0. Volleyball has one of its own in `src/Volley/VolleyWire.cs`.

## What's in here

- `src`: the mod, server and client in one. `Game` has the rules of dodgeball and what both modes share, `Volley` those of volleyball, `Client` everything on the screen, `Net` what the server tells the players, `Modes` the `/mode` command. `Debugging` only does something on a test server.
- `assets`: the gym, the ball, the volleyball court and the sounds
- `tools/gym`: what the gym, the ball and the volleyball court are made with ([how](tools/gym/README.md))
- `tools/sounds`: what the sounds are made with ([how](tools/sounds/README.md))
- `legacy`: the first version of the mod, for game build B202. Not compiled, only for reference.

## Credits

The wood of the floor is from Ponce's Dodgeball Court. The other textures, of the gym and the ball, are made from pictures by [ambientCG](https://ambientcg.com).

The sounds are cut from recordings on [Freesound](https://freesound.org) that their authors gave away (CC0): craigsmith, impulse94, alienistcog, yfjesse, amsaenz03, bmacphail, 16HPanskaResatko_Matej, MuteLoops, Shakedown_M, Luisa_Sanchez, SpliceSound and Rosa-Orenes256. [Which ones](tools/sounds/README.md)
