# de_bosh — 3D Multiplayer Shooter (Unity Client)

## Setup Instructions

### 1. Install Unity
- Download **Unity Hub**: https://unity.com/download
- Install **Unity 2022.3 LTS** (or newer) with **iOS Build Support**
- Open Unity Hub → **Add** → select this `de_bosh-client` folder

### 2. Required Unity Packages
After opening the project in Unity, install these via **Package Manager** (Window → Package Manager):
- **TextMeshPro** (usually included by default)
- **Newtonsoft JSON** — Add via git URL: `com.unity.nuget.newtonsoft-json`
- **NativeWebSocket** — Add via git URL: `https://github.com/endel/NativeWebSocket.git#upm`

### 3. Scene Setup

#### Main Scene
1. Create a new Scene: `Assets/Scenes/MainScene`
2. Add an empty GameObject → name it `NetworkManager` → attach `NetworkManager.cs`
3. Add an empty GameObject → name it `GameManager` → attach `GameManager.cs`

#### Map (Warehouse)
1. Create a **Plane** (floor) — scale (10, 1, 10), add a dark gray material
2. Create **Cubes** for walls around the edges
3. Create boxes/crates inside as cover objects
4. Add **Point Lights** or **Spot Lights** for atmosphere
5. Add a few empty GameObjects as **Spawn Points** and assign them to `GameManager.spawnPoints`

#### Local Player Prefab
1. Create empty GameObject → name `LocalPlayer`
2. Add **CharacterController** component (height: 1.8, center: 0, 0.9, 0)
3. Add child **Camera** at position (0, 1.6, 0)
4. Attach scripts: `PlayerController`, `PlayerNetworkSync`, `WeaponController`
5. Set `firePoint` to the Camera transform
6. Save as Prefab in `Assets/Prefabs/`
7. Assign to `GameManager.localPlayerPrefab`

#### Remote Player Prefab
1. Create a **Capsule** → name `RemotePlayer`
2. Add a colored material (e.g., red)
3. Save as Prefab, assign to `PlayerNetworkSync.remotePlayerPrefab`

#### UI Canvas
1. Create **Canvas** → add **LoginScreen** panel:
   - Username InputField (TMP)
   - Password InputField (TMP)
   - Login Button, Register Button
   - Status Text
   - Attach `LoginUI.cs`
2. Add **LobbyScreen** panel (initially hidden):
   - Room list ScrollView with Content area
   - Room name InputField + Create Room button
   - Refresh button
   - Team select panel (Red/Blue buttons)
   - Attach `LobbyUI.cs`
3. Add **HUD** elements:
   - Health text (bottom-left)
   - Armor text
   - Ammo text (bottom-right)
   - Weapon text
   - Crosshair (center dot/image)
   - Kill feed text (top-right)
   - Death screen panel (hidden by default)

### 4. Backend
The game server runs on .NET + PostgreSQL. See `../de_bosh-backend/`
```bash
cd ../de_bosh-backend
dotnet run
```
Server starts at `http://localhost:5228`

### 5. Controls
| Key | Action |
|-----|--------|
| WASD | Move |
| Mouse | Look around |
| Left Click | Shoot |
| R | Reload |
| Space | Jump |
| Shift | Sprint |
| 1-4 / Scroll | Switch weapon |

## Architecture
```
Client (Unity/C#) ←→ SignalR WebSocket ←→ Server (.NET/C#)
                                              ↕
                                         PostgreSQL
```
- **REST API**: Auth (register/login), Room management
- **SignalR Hub**: Real-time game state (position, shooting, damage, kills)
- **Server-authoritative hit detection**: Server validates all shots
