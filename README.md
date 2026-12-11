# Don't Bet the Farm

## Aliens are invading your farm… but the animals will fight back!

The world is being invaded by aliens! You alone on your farm must survive the waves of incoming martians and space creatures by using your own personal army of genetically modified farm animals!



**Don't Bet the Farm** is an isometric farm-defense RTS: gather wood, hay, and technology by day, then command your farmer and livestock to repel alien raids at night. Breed cows, llamas, and geese, equip them with strange alien mutations, and keep them alive—because a UFO can abduct a downed animal and send it back as an enemy!

## Team Members & Roles

| Team member | Primary ownership                                                             |
|---|-------------------------------------------------------------------------------|
| Justin Cardas | Creative Director, Project integration, Audio integration |
| Andrew Hwang | UI Toolkit/HUD, tutorial UI, breeding and mutation menus                      |
| James Smith | Wave system and environment design                                            |
| Logan Dutton-Anderson | Creature gameplay, RTS controls, combat, and abduction AI                     |
| Sazia Makkar | Buildings, resource gathering, and farm systems                               |

## Prerequisites & Environment Setup

- **Unity Editor:** `6000.3.23f1` (see `ProjectSettings/ProjectVersion.txt`).
- **Build modules:** Install **Windows Build Support (IL2CPP)** for a Windows x86_64 player. Install **macOS Build Support** as well if building for macOS. Match the module architecture to the target Mac hardware in Build Profiles.
- **Key packages:** Unity UI Toolkit (built into the Editor), TextMesh Pro (project resources and `com.unity.ugui`), Universal Render Pipeline (`17.3.0`), Input System (`1.20.0`), AI Navigation (`2.0.14`), ProBuilder (`6.1.2`), Timeline (`1.8.13`), and the Figma importer (`0.3.0-exp.1`). Unity Package Manager resolves the complete dependency list from `Packages/manifest.json`.
- **Asset attributions:** `Assets/Models/Weapons/Quaternius-License.txt` attributes Quaternius low-poly models under CC0 1.0; `Assets/Audio/Sound/Effects/Placeholder-Assets-License.txt` documents the Placeholder Assets sound-pack terms; and `Assets/ThirdParty/QuickOutline/License.txt` contains the MIT license for QuickOutline. See those files for the full terms.
- **Git LFS:** `.gitattributes` configures Git LFS for common large binary assets, including models, audio, images, fonts, and Unity packages. Install Git LFS before cloning so those assets are available.

## How to Build & Run

### Open the project

1. Clone this repository (with Git LFS installed).
2. In Unity Hub, choose **Add > Add project from disk** and select the repository root.
3. Open the project with Unity `6000.3.23f1`; allow the initial `Library` import and package resolution to finish.
4. Open `Assets/Scenes/MainMenu.unity` to start at the title screen. Choose **Play** to enter the farm. The gameplay scene is `Assets/Scenes/Farm.unity`; `Assets/Scenes/Tutorial.unity` is also included in the build.

### Build a standalone player

1. Open **File > Build Profiles** (called **File > Build Settings** in some Unity versions).
2. Select **Windows** and **x86_64**. Add the Windows Build Support module in Unity Hub if prompted, then choose **Switch Platform** if needed.
3. In the scene list / **Scenes In Build**, make sure these scenes are enabled and ordered as follows:
   - `Assets/Scenes/MainMenu.unity`
   - `Assets/Scenes/Farm.unity`
   - `Assets/Scenes/Tutorial.unity`
4. Choose **Build** and select an output folder such as `Builds/Windows/`.

For macOS, select the macOS platform and the desired architecture in Build Profiles, install the matching macOS Build Support module, and build to a folder such as `Builds/macOS/`.

## Controls & Gameplay Loop

### Controls

| Input | Action |
|---|---|
| Left-click | Select a unit; click a farm pen to select its standing animals. Click UI buttons to manage buildings, breeding, and mutations. |
| Left-click + drag | Box-select units. |
| Shift + click/drag | Add units to the current selection. |
| Ctrl + click/drag | Remove units from the selection. |
| Double left-click a unit | Select visible units of the same creature type. |
| Right-click ground or a target | Move selected units, or issue a valid context order (attack, harvest, chop, repair, revive, heal, or interact). |
| W / A / S / D | Pan the camera. |
| Gamepad left stick / D-pad | Pan the camera. |
| Mouse wheel | Zoom the camera. |
| Gamepad left / right trigger | Zoom the camera out / in. |
| Middle mouse + drag | Pan the camera by dragging. |
| Move pointer to screen edge | Pan the camera when edge scrolling is enabled in Options. |
| Space | Fire the farmer's shotgun toward the pointer, when available. |
| F | Select the farmer; hold Shift to add the farmer to the selection. |
| Ctrl + 1 / 2 / 3 | Save the current selection to that control group. |
| 1 / 2 / 3 | Select the saved control group. Hold Shift to add that group to the selection. |
| J | Open or close Barn Research. |
| Escape | Clear the selection; cancel building/demolition placement when those modes are active. |
| R | Restart the current scene (**playtest shortcut**). |
| I | Add 5 Wood, 5 Hay, and 5 Technology (**playtest resource shortcut**). |

### Core loop and outcomes

- **Day:** Harvest fields and resource nodes, collect resources, build and repair structures, and use the barn and pens to research mutations and breed animals.
- **Night:** Defend the farm from alien waves with the farmer and commanded animals. Mutations can alter creature stats and grant capabilities.
- **Abductions:** Protect downed units from UFOs. Abducted farm animals can return in later waves as hostile units; defeating a returned animal brings it back to the farm.
- **Win:** Survive and clear every wave configured in the gameplay scene.
- **Lose:** The farmer is abducted by a UFO.

## Architecture

- **Project Report: https://docs.google.com/document/d/1HVacXxOLmZMa9K54svOTi0vcwCgaPR-lnbB7aLEcHcg/edit?usp=sharing**

## Known Issues & Post-Release Roadmap

- The gamepad input bindings currently cover camera pan and zoom only. Unit selection, orders, and combat use mouse and keyboard.
- The committed `R` and `I` shortcuts are playtest helpers and remain active in gameplay builds; `I` grants resources and can bypass normal progression.
- A natural next step is to remove or gate playtest shortcuts for release and add persistent progression and broader controller support.
- Add More Mutations
- Add More Animals
- Add more Alien Types
- Add More Levels
- Add More Music
