# VR Digital Twin — Developer Manual

## 1. What this project is

A Unity VR application for **Meta Quest** headsets that renders a shared "digital twin" of a
geographic area — a virtual map/terrain populated with live operational data: drones and their
video streams, mission plans, vehicles (ambulance, police car), CCTV feeds, and connected users.
Operators interact with the map and 3D models using hand tracking / controllers while wearing a
headset (passthrough MR is supported).

Core building blocks:

- **Map / geodata**: [Mapbox](https://www.mapbox.com/) SDK, [Cesium](https://cesium.com/) (3D
  tiles/terrain), Bing Maps controller, WMS layer support, GeoServer integration.
- **Live data / messaging**: MQTT (`com.github.asus4.mqtt-unity`) for drone/sensor telemetry,
  WebRTC (Janus plugin) for video streaming from drones/cameras.
- **VR interaction**: Meta XR SDK (`com.meta.xr.sdk.all`), Meta Interaction SDK, Unity XR
  Interaction Toolkit, hand tracking, hand menus, passthrough.
- **3D content**: glTF (`com.unity.cloud.gltfast` + Draco), imported `.glb`/`.ply` photogrammetry
  models of real locations, vehicle/prop prefabs.
- **App domain model** (`Assets/Scripts/`): Users, Missions, Streams (drone video), MQTT payloads,
  login/session handling — this looks like it talks to a backend API (see `Responses/` DTOs:
  `LoginResponse`, `MissionsResponse`, `UsersResponse`).

The single scene registered in build settings is **`Assets/Scenes/RoomScene.unity`** — that's the
app's entry point when building/running on-device.

## 2. Prerequisites

| Tool | Version | Notes |
|---|---|---|
| Unity Editor | **2022.3.22f1** | Must match exactly — see `ProjectSettings/ProjectVersion.txt`. Install via Unity Hub. |
| Android Build Support module | matching the Editor version | Required for Quest builds (IL2CPP + OpenJDK + Android SDK/NDK components). |
| Git | any recent version | |
| **Git LFS** | 3.x+ | **Required.** Large 3D models/textures (`*.glb`, `*.ply`, `*.zip`, `*.tga`) are stored in LFS. Without it you'll get pointer-file stubs instead of real assets. |
| Meta Quest Developer Hub (MQDH) or `adb` | latest | for deploying/debugging on a physical headset |
| Visual Studio / VS Code / Rider | any recent | C# editing; project ships config for all three (`com.unity.ide.*` packages) |

Optional but referenced by the code:
- A **Mapbox** access token (for map tiles).
- A **GeoServer** endpoint (see `Assets/Scripts/GeoServer/GeoServerManager.cs`).
- An **MQTT broker** address (see `Assets/Scripts/MQTT/MQTTClient.cs`).
- A **Janus WebRTC gateway** (see `Assets/Scripts/WebRTC/JanusPlugin.cs`) for drone video streams.
- A backend REST API for auth/missions/users (see `Assets/Scripts/Responses/*Response.cs` and
  `SessionManager.cs`).

Ask a project lead for the current values of these — they are environment/config, not stored in
source control.

## 3. First-time setup

```bash
git clone https://github.com/OneSourceConsult/vr-digital-twin.git
cd vr-digital-twin

# Git LFS must be installed once per machine, and initialized once per repo clone
git lfs install
git lfs pull        # fetches the real binary content for LFS-tracked files
```

Then open the folder in **Unity Hub → Open → select the repo root**. Unity Hub should prompt to
install the matching editor version (`2022.3.22f1`) if you don't have it. Let Unity resync/import
all packages on first open — with ~5800 assets this can take a while.

If Unity opens with pink/missing materials or the console shows missing `.glb`/`.ply` references,
your LFS pull didn't run — re-check `git lfs install` and `git lfs pull`.

## 4. Running in the Editor

1. Open `Assets/Scenes/RoomScene.unity`.
2. Press Play. For headset input in-editor, use **Meta XR Simulator** (bundled with
   `com.meta.xr.sdk.all`) or a Quest connected via **Meta Quest Link** / Air Link.
3. Backend/broker endpoints (Mapbox token, GeoServer URL, MQTT broker, Janus URL) are configured
   wherever those manager scripts expose fields in the Inspector — check the scene's manager
   GameObjects (`SessionManager`, `MQTTClient`, `GeoServerManager`, `JanusPlugin`) for empty fields
   before running.

## 5. Building for Meta Quest

1. `File → Build Settings → Android`, switch platform if not already active.
2. Confirm `RoomScene.unity` is the only/first enabled scene in the scene list.
3. Player Settings should already have the Oculus/OpenXR loader enabled (see
   `ProjectSettings/XRPackageSettings.asset`) — verify under
   `Edit → Project Settings → XR Plug-in Management`.
4. Build & Run with the Quest connected via USB (developer mode + USB debugging enabled), or build
   an APK and push with `adb install`.

## 6. Repository layout

```
Assets/
  Scripts/            # all custom C# game/app code
    Map/              # map controllers, markers, zoom, drag
    Missions/         # mission list/detail UI + logic
    Streams/          # drone video stream UI + playback
    Users/            # user list/detail, connected sensors
    MQTT/             # MQTT client + message models
    WebRTC/           # Janus signaling + video plugins
    GeoServer/         # WMS/GeoServer requests
    HandMenu/          # in-VR radial/hand menu system
    Interactivity/     # controller & hand-tracking input
    ScriptableObjects/ # in-memory data stores (Users/Missions/Streams/Images)
    3dModel/           # runtime model loading (incl. loading zipped models)
  Scenes/             # RoomScene.unity (main), New Scene.unity (scratch)
  Resources/, StreamingAssets/3DModels/  # imported .glb/.ply models (LFS)
  Mapbox/, CesiumSettings/, Samples/     # third-party SDK content — don't hand-edit
  Ambulance/, FreeModels/, ScifiOfficeLite/, QuickOutline/  # vendored art/asset packages
Packages/manifest.json  # Unity package dependencies (UPM + git package for MQTT)
ProjectSettings/        # Unity project config (do not hand-edit YAML unless you know why)
```

## 7. Git workflow notes

- **Large binary assets are tracked with Git LFS** (`.gitattributes`: `*.glb`, `*.ply`, `*.zip`,
  `*.tga`). If you add a new large 3D model/texture format, `git lfs track "*.ext"` it *before*
  committing — GitHub hard-rejects any single file over 100 MB.
- The repo currently has one ~97 MB PNG (`Assets/Real Materials/Textures/plaster common
  normal.png`) that's under GitHub's block threshold but over its 50 MB warning threshold; prefer
  LFS for any new textures of similar size.
- Unity `.meta` files are committed alongside every asset — never delete/rename an asset without
  its `.meta` file, and never commit an asset without one.
- `Library/`, `Temp/`, `Obj/`, `Build/`, and user-specific editor state are excluded via
  `.gitignore` — if Unity regenerates something under those paths, it's expected to be untracked.

## 8. Known gaps / things to confirm with the team

- No `README`/onboarding doc previously existed beyond a one-line title — this manual is a first
  pass based on repo structure as of 2026-07-22; validate the backend API base URL, Mapbox token,
  and broker addresses with a project lead, since none are committed to source control.
- `test_record.vrs` at the repo root is a Meta/Quest sensor-recording file (used for MR/passthrough
  replay/testing) — confirm with the team whether it's still needed or can be removed.
