# The sounds

What `assets/sounds` is made with. The mod only plays the WAV files in there, so none of this is needed to build the mod.

`make.mjs` cuts single knocks out of recordings, changes their pitch and tone, lays two or three over each other and brings all of them to the same loudness. How loud one is in the game depends on how hard the ball knocked (`src/Client/Knocks.cs`).

## The recordings

They are from [Freesound](https://freesound.org), all given away by their authors ([CC0](https://creativecommons.org/publicdomain/zero/1.0/)). They aren't in the repo: before the first time, put the MP3 that each page plays into `sources`, as `<number>.mp3`.

| Number | Recording | By | In |
|---|---|---|---|
| [675335](https://freesound.org/s/675335/) | Bouncing a big red rubber ball | craigsmith | floor, wall, body |
| [264127](https://freesound.org/s/264127/) | large ball bounce | impulse94 | floor, ball |
| [124979](https://freesound.org/s/124979/) | exercise-ball-drumming | alienistcog | floor, stick, ball, hit |
| [734241](https://freesound.org/s/734241/) | Bouncing Ball Recordings | yfjesse | stick |
| [788247](https://freesound.org/s/788247/) | Rubber Impact Drop Exercise Ball | amsaenz03 | wall |
| [569541](https://freesound.org/s/569541/) | Wooden Stick Whacks Medicine Ball | bmacphail | stick |
| [497968](https://freesound.org/s/497968/) | Volleyball outdoor hit-2 | 16HPanskaResatko_Matej | body |
| [520943](https://freesound.org/s/520943/) | Damp Sock Body Hits | MuteLoops | wall, body, hit |
| [685204](https://freesound.org/s/685204/) | BodyHit1 | Shakedown_M | hit |
| [816991](https://freesound.org/s/816991/) | volleyball spike | Luisa_Sanchez | smash |
| [218318](https://freesound.org/s/218318/) | Referee whistle blow, gymnasium | SpliceSound | whistle |
| [538422](https://freesound.org/s/538422/) | Referee whistle sound | Rosa-Orenes256 | serve |

## Making them

Needs Node and ffmpeg.

```bash
node make.mjs                       # into out, with a table of what came out
node make.mjs ../../assets/sounds   # and into the mod
```

A file is called after what the ball knocked against, with a number behind it. In volleyball a hard hit with a stick is "smash", and the umpire has "whistle" and "serve". The mod picks one of them each time, so another `floor-6.wav` is all it takes for more variety. It reads plain 16 bit WAV files only: an MP3 begins with some silence, and a knock has to come at once.
