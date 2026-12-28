# PROJECT NARAYA

**Original PS2-Era-Inspired 3D Open-World Sandbox Game for Android**

> **Godot 4.3 Port (Active APK Builds — Free, No License Required):** Located in [`godot/`](godot/). Built automatically to **ARM64 Android APK (`Naraya.apk`)** via [`.github/workflows/build-godot-android.yml`](.github/workflows/build-godot-android.yml) — download **`Naraya-Godot-Android-APK`** from **GitHub Actions → Artifacts**.
>
> **Original Unity 2022.3 LTS Project (Preserved):** Intact on `main` (`Assets/`, `Packages/`, `ProjectSettings/`) and backed up on branch [`unity-backup`](../../tree/unity-backup).

Project NARAYA is an original third-person open-world sandbox set in a fictional Indonesian-inspired coastal city. It features an articulated low-poly protagonist with 5 outfits, 5 distinct drivable vehicles, functioning NPC AI and traffic, original story missions and side quests, shops, day/night cycle, tropical weather, procedural audio, JSON save/load, and a complete Android touch HUD.

---

## Districts (Interconnected Playable City)

1. **Downtown** — Commercial towers, shopping arcade, parking lot, Warung Kopi Naraya, Streetwear kiosk, palm-lined main avenue.
2. **Residential District** — Kampung-style tiled-roof houses, narrow alleys, local warung.
3. **Industrial District** — Corrugated warehouses, factory hall, smokestacks, shipping containers, Bengkel Naraya garage.
4. **Coastal District** — Sandy beach, ocean water, wooden harbor pier, docked fishing boats, coastal promenade road.
5. **Suburban District** — Naraya School campus with flagpole, city park fountain, larger residential homes.

## Protagonist & Outfit Customization

Configurable via `PlayerCharacterConfig` (default name: **Raka**, age 21, 175 cm, 63 kg, origin Naraya) — matches the reference sheet in `Assets/Art/Characters/protagonist_reference.png`:

- **Dark Jacket & Jeans** (Default unlocked)
- **White Tee & Shorts** (with black cap & white socks)
- **Charcoal Hoodie**
- **Plaid Flannel & Khaki**
- **Street Jersey #12**

## Vehicles (Distinct Handling & Damage Smoke)

| Vehicle | Class | Max Speed | Handling Character |
|---|---|---|---|
| **Kira 125** | Small Motorcycle | 94 km/h | Nimble, fast acceleration, leans on turns |
| **Nara Matic** | Scooter | 72 km/h | Lightweight, tight urban turning |
| **Surya Sedan** | Sedan | 101 km/h | Balanced all-around city car |
| **Bima Pickup** | Pickup Truck | 83 km/h | Heavy, steady torque, cargo flatbed |
| **Angkot Naraya** | City Van | 76 km/h | High durability, wide turning radius |

## Original Missions & Side Quests

- **First Footing** (Main Story) — Meet Pak Hendra at the Downtown Warung and explore the Residential District alley.
- **Harbor Run** (Main Story) — Report to Foreman Darma in the Industrial Yard, take a vehicle, and deliver supplies to the Coastal Harbor dock.
- **Fresh Look** (Side Quest) — Visit Mira at Naraya Streetwear and try on a new outfit.
- **Coastal Cruise** (Side Quest) — Ride the Coastal Road promenade north to the Suburban School plaza.

## Controls

### Android Touch
- **Left Joystick** — Walk / Run movement
- **Right Screen Drag** — Camera look
- **SPRINT / JUMP / CROUCH** — On-foot mobility
- **INTERACT** — Context button (Talk, Enter Vehicle, Shop, Wardrobe)
- **Driving Mode** — `< / >` Steering, `GAS`, `BRAKE/REV`, `DRIFT` (handbrake), `HORN`, `EXIT`
- **|| (Top-Left)** — Pause Menu (Outfits, Settings, Save/Load, Quit)

### Editor / Desktop Testing
- `WASD` / Arrow Keys — Move / Drive
- `Right-Mouse Drag` — Look around
- `Shift` — Sprint
- `Space` — Jump / Handbrake

## Project Structure

```
Assets/
  Art/
    Characters/   (protagonist_reference.png)
    Environments/
    Props/
    UI/           (generated NarayaIcon.png)
    Vehicles/
  Audio/
  Editor/         (NarayaBuildScript.cs)
  Materials/
  Prefabs/
  Resources/
  Scenes/         (generated NarayaCity.unity)
  Scripts/
    AI/           (NpcAgent, NpcManager, TrafficVehicleAI)
    Audio/        (ProceduralAudioManager)
    Missions/     (MissionModels, MissionManager, DialogueManager, ShopManager)
    NPC/          (NpcTypes)
    Player/       (PlayerController, ThirdPersonCamera, CharacterMeshBuilder, OutfitCustomizationManager, PlayerCharacterConfig)
    SaveSystem/   (SaveData, SaveManager)
    Settings/     (GameSettingsData)
    UI/           (MobileUIBuilder, MinimapRenderer, VirtualJoystick, TouchButton)
    Vehicles/     (VehicleTypes, VehicleMeshBuilder, VehicleController, VehicleManager)
    World/        (GameBootstrapper, NarayaCityBuilder, ProceduralTextureFactory, TimeAndWeatherSystem, GraphicsSettingsManager, InteractionSystem, EconomyAndInventory, MapMarkerManager)
```

## Build Instructions (Android APK)

### Option 1: Unity Hub (Local)
1. Install **Unity 2022.3.42f1 LTS** with **Android Build Support** (SDK, NDK, OpenJDK).
2. Open this repository in Unity Hub.
3. Run menu **`NARAYA → Build Android APK`**.
4. Output APK is written to **`build/android/Naraya.apk`** (ARM64, IL2CPP, API 24–34, Landscape).

### Option 2: Automated GitHub Actions Build (Unity Personal — Free)
Per [GameCI v4 activation docs](https://game.ci/docs/github/activation):
1. Install **Unity Hub** locally and sign in with your free Unity account.
2. Go to **Unity Hub → Preferences → Licenses → Add → Get a free personal license**.
3. Locate the generated `Unity_lic.ulf` file:
   - Windows: `C:\ProgramData\Unity\Unity_lic.ulf`
   - macOS: `/Library/Application Support/Unity/Unity_lic.ulf`
   - Linux: `~/.local/share/unity3d/Unity/Unity_lic.ulf`
4. In GitHub **Settings → Secrets and variables → Actions**, add all three secrets:
   - `UNITY_LICENSE` — full contents of `Unity_lic.ulf`
   - `UNITY_EMAIL` — your Unity account email
   - `UNITY_PASSWORD` — your Unity account password
5. Sign out of Unity Hub locally so your seat is free for CI.
6. Push to `main`, trigger **`Build Android APK`** manually via Actions, or push a version tag (`git tag v0.1.0 && git push --tags`).
7. Download **`Naraya-Android-APK`** from the workflow artifacts or GitHub Releases.

## Graphics & Android Performance

- Target: Mid-range Android (6–8 GB RAM, MediaTek / Snapdragon, **ARM64**).
- Presets in **Pause → Settings**: **Low** (30 FPS, shadows off), **Medium** (30 FPS, hard shadows 42m), **High** (60 FPS, shadows 75m).
- Distance-based NPC AI simulation throttling, LODGroups on buildings, mobile-friendly diffuse shaders, cached procedural textures, and zero external asset dependencies.

## Verification Status

All C# scripts are compile-checked against Unity API signatures using the .NET SDK, and core logic (economy, inventory, save/load schema, vehicle specs, mission definitions) is unit-tested. Unity APK compilation requires a licensed Unity 2022.3.42f1 Editor (locally or via GitHub Actions with `UNITY_LICENSE` configured).
