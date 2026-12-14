# Member 4 particle effects

The reusable Unity particle prefabs are in `unity/Assets/Prefabs/Member4_VFX/`.

| Prefab | Suggested trigger | Playback |
| --- | --- | --- |
| `Smoke_Burst` | Device impact or destruction | One shot, self-destroys |
| `Sparks_Burst` | Firewall hit or device repair | One shot, self-destroys |
| `Swarm_Pulse` | Drone swarm is active | Loops until stopped |
| `Shield_Pulse` | Shield blocks an attack | One shot, self-destroys |
| `Ghost_Reveal` | Scan or ghost reveal | One shot, self-destroys |
| `Firewall_Activation` | Firewall turns on | One shot, self-destroys |
| `Captured_Flag_Burst` | Fortress capture | One shot, self-destroys |

All seven use the shared URP particle material at `unity/Assets/Materials/Member4_VFX/Member4_VFX_Unlit.mat`. The settings stay local to each effect so the game code can set the prefab transform to the device or event position.

```csharp
var effect = Instantiate(prefab, worldPosition, Quaternion.identity);
```

`Swarm_Pulse` is the only looping prefab. Keep its instance while the swarm event is active, then stop its particle system and destroy the instance when the event ends. The six burst prefabs set `stopAction` to destroy their instance after the particles finish.

To regenerate the set after changing the builder, use **IoT Siege → Build Member 4 VFX Prefabs** in Unity `6000.0.85f2`.
