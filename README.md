# CCT382 Final Portfolio: Prototyping Digital Games

**Mohammed Faakhir** · University of Toronto Mississauga · Unity 6 (6000.6.3f1, URP)

Three milestones in one Unity project: a third-person **character controller**, a **hero mechanic** (the Arcane Burst spell), and **encounter AI** (a stealth level with state-machine guards on a NavMesh).

## Deliverables
| Item | Link |
|---|---|
| Showreel video (1:18, 1080p) | [Watch](https://drive.google.com/file/d/1mBUhXTRweu7qquYTSQxpF5dg72Gr7tsM/view?usp=sharing) |
| Milestone 1 post-mortem | [CCT382_Milestone1_PostMortem.pdf](CCT382_Milestone1_PostMortem.pdf) |
| Milestone 2 post-mortem | [CCT382_Milestone2_PostMortem.pdf](CCT382_Milestone2_PostMortem.pdf) |
| Milestone 3 post-mortem | [CCT382_Milestone3_PostMortem.pdf](CCT382_Milestone3_PostMortem.pdf) |
| Build, Milestone 1 (Mac, zipped) | [Download](https://drive.google.com/file/d/1SEPuZMiJvpy3w6Ph0F09v4xGynAtY6e_/view?usp=drive_link) |
| Build, Milestone 2 (Mac, zipped) | [Download](https://drive.google.com/file/d/1Gvw3nAcUyMI6fdY2xmxmaQjuUBOwGmM4/view?usp=sharing) |
| Build, Milestone 3 (Mac, zipped) | [Download](https://drive.google.com/file/d/1LSHBn7NYQwkOrUYcsT0T5LMqV1AvY-Mj/view?usp=sharing) |

## How to run
**Build (Mac):** download a zip, unzip it, then right-click the `.app` and choose **Open** the first time (macOS asks before running an unsigned app).

**Project:** open this folder in Unity 6 (6000.6.3f1, URP). Then open a scene and press Play:
- `Assets/Scenes/Milestone1_Gym.unity` runs Milestones 1 and 2 (the controller and the spell, with practice dummies)
- `Assets/Scenes/Milestone3_Encounter.unity` runs Milestone 3 (the stealth level)

## Controls
| Action | Input |
|---|---|
| Move (always runs) | WASD or left stick |
| Camera | Mouse or right stick |
| Jump | Space or gamepad south button |
| Crouch (hold) | Ctrl, C, or gamepad east button |
| Cast Arcane Burst | Right Mouse, E, or gamepad west button |
| Melee (logs only) | Left Mouse or F |

## Milestone 1: Character Controller
A third-person controller in a grey-box test course.
- New Input System (keyboard, mouse and gamepad), run-only movement with a buffered jump and a crouch that lowers the collider
- Humanoid character with an Animator: idle/walk/run blend tree plus jump, fall and crouch states
- Cinemachine camera with damping and dead zones, and a dust effect at the feet
- Test course: run lane, steps and ramp, height blocks, and a low ceiling that needs a crouch

![Milestone 1 test course](Docs/img/m1_gym.png)

## Milestone 2: Hero Mechanic (Arcane Burst)
A spell cast from the Milestone 1 character. Costs energy, has a cooldown, builds a combo, and four hits defeat a dummy.

![Arcane Burst spell hitting practice dummies](Docs/m2_spell.gif)

- All spell numbers live in a ScriptableObject (`Assets/Milestone2/Data/ArcaneBurst.asset`)
- Shared values (energy, combo, defeated count) are `FloatVariableSO` assets, and events are `GameEventSO` assets, so the spell and the HUD never reference each other
- Feedback: particle burst, hit flash and squash on the dummies, and sound with random pitch and volume (made in code, no audio files)
- HUD: energy bar, cooldown bar, combo counter, defeated counter

## Milestone 3: Encounter AI (Stealth Hall)
Reach the green plate in the far room. Three guards patrol the hall, see with a vision cone, and chase and attack when they spot you.

![Guards going from patrol to alert to chase and attack](Docs/m3_guards.gif)

- **State machine:** Patrol, Alert, Investigate, Chase, Attack, each with its own rules
- **Telegraphing:** body colour per state, a floating label, a detection meter, and a vision cone drawn on the floor that stops at walls
- **Detection:** distance + angle + a raycast for line of sight. Crouching halves the view range
- **Navigation:** baked NavMesh, a jump link over a trench in the west doorway, and a sliding barrier in the east doorway that cuts the NavMesh while closed
- **Level:** low walls (crouch behind them) and tall walls (full cover) make tactical choices. One guard patrols through the east door and re-routes through the trench when the barrier is closed
- You can fight back with the Arcane Burst spell. Getting caught or falling sends you back to the start

![Top-down plan of the Milestone 3 level](Docs/img/m3_level_top.png)

## Architecture summary
```
Input System ──► PlayerInputReader ──► PlayerMotor (CharacterController + Animator)
                                           │  Teleport(), IsCrouching
                                           ▼
 SpellCaster ──(OverlapSphere + LayerMask)──► IDamageable ◄── TargetDummy
     │  raises GameEventSO / writes FloatVariableSO                ▲
     ▼                                                              │
  SpellHUD (listens, never references the caster)             GuardAI (FSM)
                                                                │ NavMeshAgent, vision cone, MaterialPropertyBlock
 EncounterManager ── respawn, goal, health text, resets guards ─┘
 SlidingBarrier (NavMeshObstacle carving) · NavMeshLink (jump) · NavMeshSurface (baked)
```
- **Decoupling (M2):** ScriptableObject variables and events keep the spell, the HUD and the targets independent.
- **One damage interface (M3):** the spell hits anything that implements `IDamageable`, so the same spell works on dummies and guards.
- **Editor menus:** `Milestone 2 > Set Up Hero Mechanic` and `Milestone 3 > Build Encounter Scene` rebuild each setup in one click.

## Project structure
```
Assets/
  Scripts/Milestone/      PlayerMotor, PlayerInputReader (M1)
  Scripts/Milestone2/     SpellCaster, SpellSO, FloatVariableSO, GameEventSO, SpellHUD, TargetDummy, IDamageable
  Scripts/Milestone3/     GuardAI, SlidingBarrier, EncounterManager, CameraObstructionFix, NavMeshBootstrap
  Scripts/Portfolio/      FrameRecorder (capture tool used to make the GIFs above)
  Scripts/Lab3, Lab4/     course lab scripts (health ScriptableObject, melee)
  Scenes/                 Milestone1_Gym, Milestone3_Encounter
  Milestone2/, Milestone3/  generated data assets, materials, baked NavMesh
Docs/                     GIFs and screenshots used in this README and the report
```

## Credits
- "Eve" character by J. Gonzales, and the "Jumping" and "Crouched Walking" animations, from Mixamo (https://www.mixamo.com/#/?page=1&query=eve&type=Character)
- Idle, walk and run animations: SazenGames Skeleton animation pack for Unity
- Code, scene setup, and documentation were completed by the author with guidance and assistance from Claude (Anthropic). All implementation decisions, testing, and final work were carried out by the author.
