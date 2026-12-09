# Where Things Belong

A small pixel-art game set in my childhood bedroom. The room is a mess. Put each thing back where it belongs, and the memories come back with it.

My family is selling the house I grew up in. I moved between countries a lot as a kid, and this was the one room I drew and painted all over. The game is a way to keep it. It's also about my grandmother, who has Alzheimer's: memory doesn't disappear all at once, it slips away piece by piece, and care can bring some of it back.

## How to play

- **Play the Mac build:** download `Where Things Belong (Mac).zip` from this repo's Releases, unzip it, then right-click the app → **Open** the first time (the app isn't signed).
- **Or open it in Unity:** open this folder in Unity 6 (6000.4), open `Assets/Scenes/SampleScene.unity` and press Play.

**Controls**

| Key | Action |
|---|---|
| W A S D | walk |
| Mouse | look around |
| Click | pick something up / put it back |
| Right click or Q | drop what you're holding |
| H | yellow arrows to everything that's left |
| V | switch between third-person and first-person |
| Esc | free the mouse |

Pick up anything sparkling on the floor, follow the yellow arrow to where it belongs, and click again. Things can be put back in any order. The room has five areas:

1. **The desk:** pencils, notebooks, photo frame
2. **Under the bed:** Legos, dolls, wooden puzzle
3. **The pink closet:** clothes
4. **The bookshelf:** Berenstain Bears books, art books, letters from friends when I first left the country
5. **The bed:** blankets, pillow, stuffed animals

Finishing an area brings back a memory. While it plays, the pixel room disappears and a pixel-art version of a real 3D scan of my bedroom appears around you. When all five areas are done, the room is whole again.

## How it was made

1. **Reference:** photos of the real room and a 3D scan, turned into a 360° image.
2. **Illustrator:** the walls, floor, ceiling, window, door and my childhood drawing, designed as a grid of 5 cm pixel squares, exported as one texture.
3. **Blender:** the loft bed, desk, chair, pink closet, curtain and sun lampshade, modeled from small cubes (voxels) and exported as FBX. The whole room was also put together in Blender and rendered as a 360° HDRI.
4. **Unity 6 (URP):** editor scripts build the room from the texture, place the furniture, and generate the 44 small objects, the bookshelf and the player character as procedural voxel models, all at the same 5 cm pixel size.
5. **Scan HDRI:** the real room scan, with its holes filled in and turned into 256×128 pixel art, used as the HDRI that appears during memories.

Lighting and shadows are painted into the colors (unlit materials), to keep a hand-drawn, slightly gloomy look that gets warmer as memories come back.

**Tools:** Illustrator, Blender, Unity 6 (URP, Input System), C#. I used Claude (AI) to help write the Unity scripts and generate the voxel models.

## Project structure

| Folder | What's inside |
|---|---|
| `Assets/Room/Room3D` | room texture (`room_atlas.png`) and wall meshes |
| `Assets/Room/Models` | Blender furniture (FBX + palette textures) |
| `Assets/Room/HDRI` | Blender room HDRI and the pixel-art room scan HDRI |
| `Assets/Room/Game` | gameplay scripts: `GameManager.cs`, `Grabbable.cs`, `PlaceSpot.cs`, `Memories.cs` (all the story text), shaders |
| `Assets/Room/Editor` | menu scripts that build the room and the game (**Room → Build Game**) |
| `Assets/Room/PlayerWalk.cs` | walking, camera and the character's walk animation |

## Presentation

[link to presentation slides]
