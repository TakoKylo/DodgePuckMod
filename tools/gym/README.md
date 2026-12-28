# The gym

What `assets/gym/gym.bundle` is made with. The mod only loads the bundle, so none of this is needed to build the mod.

1. `builder` (C#, no game needed) models the hall (`Hall.cs`), draws the signs and banners (`Art.cs`), makes the textures (`Textures.cs`) and works out the light of the lamps (`Baker.cs`). It writes to `out`.
2. `unity` (Unity 6000.2.15f1, no packages) turns that into the bundle. The shaders are in `unity/Assets/Gym`. The floor's shader also paints the lines of the court.

## The pictures

They are too big for the repo. Before the first time, put them into `sources`, each in a folder with its own name, like `sources/WoodFloor051/WoodFloor051_4K-JPG_Color.jpg`.

From [ambientCG](https://ambientcg.com) (free, CC0):

- 1K-JPG: Fabric030, Fingerprints002, PaintedMetal004, Rubber003
- 2K-JPG: Concrete046, CorrugatedSteel007A, Leather037, PaintedBricks004, SurfaceImperfections003, SurfaceImperfections013, WoodFloor062
- 4K-JPG: WoodFloor051

`sources/wood.jpg` is the floor of Ponce's Dodgeball Court. Versions 2.0.0 to 2.1.1 of the mod came with it, in `textures`.

## Making it

In Git Bash:

```bash
cd builder && dotnet run -c Release -- textures && cd ..   # the first time, and after a change in Textures.cs
./go.sh 1                                                  # model and light, then a quick bundle; ./go.sh 0.2 is rougher and faster
WAIT=900 ./unity.sh Gym.Build                              # the best compression, for what goes out
cp unity/Build/gym.bundle ../../assets/gym/
```

`out/cube.bin` is what the floor mirrors: a picture of the hall, taken in the game. Without it the builder's own, rougher one is used.

## Fonts

Barlow Condensed, Graduate and Alfa Slab One are under the SIL Open Font License, Permanent Marker is under the Apache License 2.0. Each file holds its own copyright and licence.
