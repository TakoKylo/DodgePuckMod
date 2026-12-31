# The gym, the ball and the volleyball court

What the bundles in `assets/gym`, `assets/ball` and `assets/volley` are made with. The mod only loads them, so none of this is needed to build the mod.

1. `builder` (C#, no game needed) models the hall and what is seen through its windows, draws everything that is printed or painted, makes the textures and works out the light of the lamps. It writes to `out`.
2. `unity` (Unity 6000.2.15f1, no packages) turns that into bundles. The shaders are in `unity/Assets/Gym`. The floor's shader also paints the lines of the court.

## What is where in `builder`

| Files | |
|---|---|
| `Hall.cs`, `Hall.Court.cs`, `Hall.Ends.cs`, `Hall.Walls.cs`, `Hall.Roof.cs`, `Hall.Gallery.cs`, `Hall.Rooms.cs` | the hall itself: floor, walls round the court, end walls, long walls with the windows, roof, galleries, and what is behind the doors |
| `Hall.Bleachers.cs`, `Hall.Basket.cs`, `Hall.Courtside.cs`, `Hall.Around.cs` | where the big things stand |
| the other `Hall.*.cs` | the things themselves, one method each: `Hall.Snacks.cs`, `Hall.Sport.cs`, `Hall.Desk.cs`, `Hall.Cabinets.cs` and so on. `Hall.Upstairs.cs` has the far ends of the galleries, things and places both |
| `Outside.cs`, `Trees.cs`, `Hills.cs`, `Evening.cs` | the school yard, the village, the woods and the sky |
| `Kit.cs`, `Local.cs`, `Shapes.cs`, `Model.cs` | what all of it is built with |
| `Art.cs` (posters, signs, banners), `Small.cs` (labels, screens, papers), `Atlas.cs`, `Textures.cs` | the pictures |
| `Afar.cs` | what things are drawn with from further away, made from the full ones |
| `Baker.cs`, `Rays.cs`, `Export.cs` | the light, and the files for Unity |
| `Ball.cs`, `Ball.Skins.cs` | the ball of the game, and those that lie around |
| `Hall.Volley.cs`, `Ball.Volley.cs` | the volleyball court that is put up in the hall, and the ball for it: see below |
| `Check.cs`, `Loose.cs`, `Rests.cs`, `Through.cs`, `Stretch.cs`, `Studio.cs` | tools, see below |

Things are built in a place of their own (`In`, `Stood`, `Hung`, `Up`): x to the right, y up, z away from whoever uses them, in metres.

Everything small comes in two versions: one with all its detail, and a rougher one that takes over 18 to 24 m away. The rougher one is made from the full one by `Afar.cs`. It merges corners as long as nothing moves more than 8 mm (a pixel is 33 mm wide at 24 m), leaves out what would be smaller than a pixel, and gives each corner the light of the full one's corners it replaces. So nothing should change when the game goes from one to the other. `Twice` still models a rough version by hand as well, without anything in `Fine(...)`, but only the groups listed in `ByHand` use it: they hardly look different that way and are far simpler.

## The volleyball court

It is a small bundle of its own, for as long as volleyball is played: the walls with their pads and panes, the netting above them, the net, what stands beside the court, the banners over "DODGEBALL" on the end walls, another floor and another ball. It has hardly any pictures or materials of its own. The parts are painted with the hall's (`Atlas.cs`), and the mod gives them those of the gym that is up (`Furnish` in `src/Client/Gym.cs`). So whatever is written or drawn on them has to be in the hall's pictures already, or `art` and the whole gym have to be made anew.

- It is made 18 x 28 m, with the net at 2.2 m. For other sizes the mod stretches the walls, the netting and the net, and moves what stands beside them (`Fit` in `src/Client/VolleyView.cs`). The numbers are in `Hall.Volley.cs` and there, and have to match.
- The names of the parts say what happens to them: "Walls", "Netting" and "Net" move as a whole, what begins with "volley banner" rolls down from its top, and everything else that begins with "volley" comes up out of the floor beside the court.
- `VolleyFloor.shader` is the hall's floor with a painted court in it. The size of the paint comes from the mod, so it can grow from the middle. `Floor.hlsl` is what both floors share; `VolleyMaker.Same` in `unity` says whether dodgeball's floor still compiles to the same as before a change there.
- `VolleyNet.shader` draws the net's cords and tapes, and has it swing where the mod says a ball has hit it.

`./volley.sh Quick` makes all of it in half a minute, from what the last `go.sh` has left in `out`.

## What isn't drawn

The only windows are high up in the long walls. So from the court nobody can see what is outside and lower than their sills (6.2 m), and what is straight behind the end walls can't be seen from inside at all. `Export.cs` sorts everything outside by that (`Seen`): "Outside", "Low" and "Shell". The mod leaves the last two out for a camera that is inside (`OnDrawing` in `src/Client/Gym.cs`), which is most of the car park, the school and the ground for everybody who plays. `check windows` looks out of the windows from 60,000 places and says if something was in sight that would be left out, or if something was in sight without a pane in front of it: then there is a gap between frame and wall. Another window somewhere else has to go into `Seen`, or there will be holes in what is behind it.

## Two mods at once

A server can have Competitive Adjustments resize its arena, and the gym with it. So the shaders look everything up by the place in the hall as it was made (`InHall` in `Gym.hlsl`). That mod also takes every part with "glass" in its name for the rink's, which is why panes are called `Panes` here, and why `Safe` in `Gym.cs` keeps the word out of all names.

Such a server can also make the glass behind the goals higher. Then it pulls up everything under the level that stands within the rink's outline near its ends and stops within 0.36 m of the glass's top (3.63 m), whatever it is called. The mod's `StandClear` (`src/Client/Gym.cs`) makes such parts look taller than they are, so that they are left alone. `kc-look.mjs` in the test tools tries it with `PARTS=same`: the gym as it was made, then 1.25 times as large with higher glass. Seen from as much further away, both have to give the same pictures.

## Three things that went wrong unseen

- **Places on textures.** By itself Unity squeezes them into 16 bits when it packs a bundle. Here they were metres from the middle of the hall, so far out they were off by centimetres: the grain on the pads was drawn out into stripes. Now `Export.cs` moves whatever hangs together as near to nought as whole repeats of its picture bring it (`Closer`), keeps 32 bits where 16 would still show (`Bent`), and `Gym.cs` in `unity` switches the squeezing off. `formats` says what would be lost.
- **Light at the corners of things.** It is measured a little way off each corner. Where a thin rod stood exactly there, or the corner was stuck into the floor, that corner came out black, and with it half of the face: the lower half of the backboards, stripes on the big drum. `Baker.cs` now looks for a free place close by (`Free`). `places` says where the light around a point is measured.
- **When the rougher versions take over.** Setting the levels of a LODGroup in the game makes Unity measure the group again. By then `StandClear` had made some of them look taller, so 42 things near the end walls stayed in full detail from up to 277 m away. `SetDetail` in the mod now puts each group's `size` and `localReferencePoint` back afterwards.

## The pictures

They are too big for the repo. Before the first time, put them into `sources`, each in a folder with its own name, like `sources/WoodFloor051/WoodFloor051_4K-JPG_Color.jpg`.

From [ambientCG](https://ambientcg.com) (free, CC0):

- 1K-JPG: Fabric030, Fingerprints002, PaintedMetal004, Rubber003, Snow010A, Wood049
- 2K-JPG: Concrete046, CorrugatedSteel007A, Leather037, PaintedBricks004, Rubber001, SurfaceImperfections003, SurfaceImperfections013, WoodFloor062
- 4K-JPG: WoodFloor051

`sources/wood.jpg` is the floor of Ponce's Dodgeball Court. Versions 2.0.0 to 2.1.1 of the mod came with it, in `textures`.

## Making it

In Git Bash:

```bash
cd builder && dotnet run -c Release -- textures && dotnet run -c Release -- balls && cd ..   # the first time, and after a change in Textures.cs
(cd builder && dotnet run -c Release -- art)               # the first time, and after a change in Art.cs or Small.cs
./go.sh 1                                                  # model and light, then quick bundles; ./go.sh 0.3 is rougher and faster
WAIT=290 ./unity.sh Gym.Build                              # the best compression, for what goes out
cp unity/Build/gym*.bundle ../../assets/gym/               # ./release.sh does the two before this, in about 6 minutes

./ball.sh Build                                            # the ball, all of it
cp unity/Build/ball.bundle ../../assets/ball/

./volley.sh Build                                          # the volleyball court and its ball
cp unity/Build/volley.bundle ../../assets/volley/
```

The gym comes in eight files, so that the game can read them side by side: `gym.bundle` has the prefab, the materials and the shaders, `gym-1` to `gym-5` the shapes, `gym-6` and `gym-7` the pictures. How many there are is written down in two places that have to match: `ShapeFiles` and `PictureFiles` in `unity/Assets/Editor/Gym.cs`, and `Parts` in the mod's `src/Client/Gym.cs`.

`out/cube.bin` is what the floor mirrors: a picture of the hall, taken in the game. Without it the builder's own, rougher one is used.

## Looking at it without the game

```bash
./look.sh "Bin(true,3);wall:Extinguisher()" "-30,20,1,0.5" bins   # single things in good light, in out/looks/bins.png
cd builder
dotnet run -c Release -- check hall                        # looks around everywhere for holes, surfaces seen from behind, and two in one place (they flicker)
dotnet run -c Release -- check outside
dotnet run -c Release -- check at 29,0.53,-7.4             # the same with everybody looking at that one place
dotnet run -c Release -- check windows                     # if anything outside can be seen that the mod leaves out, or past the panes
dotnet run -c Release -- loose                             # what touches nothing and so hangs in the air ("loose outside" for the yard)
dotnet run -c Release -- rests                             # what stands or lies there without touching what is under it, and what would tip over (TOUCH=1: where it touches)
dotnet run -c Release -- through 1                         # what goes through what, and how deep. 0: only whole groups, up to 9: ever smaller parts. "through 1 costumes": only what is called that
dotnet run -c Release -- stretch 3                         # textures that are drawn out more than three times (AT=x,y,z: every triangle there)
dotnet run -c Release -- formats                           # what 16 bits for places on textures would cost
dotnet run -c Release -- places 9.4,6.5,-52.4 0.3          # where the light of the corners around there is measured
dotnet run -c Release -- views                             # groups of things that go through a floor, a wall or each other; out/views.txt says from where each fills a picture
dotnet run -c Release -- who 9.4,6.5,-52.4 0.25            # which lines of the code made what is at that place
dotnet run -c Release -- afar 1                            # how many triangles each thing has, in full and from further away, and what Afar.cs leaves out ("afar 1 castle": only what starts with that; 2: twice as coarse)
COSTS=1 dotnet run -c Release -- costs 40                  # what takes the most triangles
```

What the last `check hall` still lists is known: thin wires in the fans, looks out of a window onto the roof of the equipment room, and gaps of a millimetre. No holes. `rests` and `through` always list something, too: posts that go into floors, ropes round beams, cushions, what lies in bins, paper on cloth. Compare their lists with those of the last time. Two things it has found more than once: a turned shape whose outline is given in the wrong direction is inside out (from the foot outwards, up, and back to the axis is right), and what looks solid from the front can be open where a side was left out.

## Fonts

All but one are under the SIL Open Font License: Alfa Slab One (`Slab`), Alumni Sans Collegiate One (`Collegiate`), Anton, Bangers, Barlow Condensed, Bebas Neue, Graduate, Kaushan Script, Lobster, Pacifico, Racing Sans One, Righteous and Saira Condensed. Permanent Marker (`Marker`) is under the Apache License 2.0. Each file holds its own copyright and licence.
