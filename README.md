# CCT382 Milestone 1: Character Controller

A third-person character controller in a grey-box test course, made in Unity 6 (URP).

## How to run
1. Open the project in Unity 6 (URP).
2. Open `Assets/Scenes/Milestone1_Gym.unity` and press Play.

## Controls
- Move: WASD or left stick (always runs)
- Jump: Space or gamepad south button
- Crouch (hold): Ctrl, C, or gamepad east button
- Camera: mouse or right stick

## What is in it
- New Input System (keyboard/mouse and gamepad)
- Humanoid character with an Animator Controller: idle/walk/run blend tree, plus jump, fall and crouch states
- Cinemachine FreeLook-style camera with damping and dead zones, and a light breathing noise
- Dust particle effect at the character's feet
- Grey-box test course: run lane, steps and ramp, height blocks, and a low ceiling that needs a crouch

## Deliverables
- Post-mortem PDF: [CCT382_Milestone1_PostMortem.pdf](CCT382_Milestone1_PostMortem.pdf)
- Build: [Download the Mac build](https://drive.google.com/file/d/1SEPuZMiJvpy3w6Ph0F09v4xGynAtY6e_/view?usp=drive_link)
- 30-second video: [Watch the video](https://drive.google.com/file/d/1M6Zjlm9xax3auWOJLSqM2hvrhtNme3wT/view?usp=drive_link)

## Milestone 2: Hero Mechanic (Arcane Burst)
A spell cast from the Milestone 1 character. Open `Assets/Scenes/Milestone1_Gym.unity` and press Play, then run up to the orange dummies.
- Cast: Right Mouse, E, or gamepad west button
- Costs energy and has a cooldown; hitting dummies builds a combo, and four hits defeat one
- Data-driven: all spell numbers live in `Assets/Milestone2/Data/ArcaneBurst.asset` (a ScriptableObject), with shared values and events as ScriptableObjects too
- Feedback: particle bursts, hit flash and squash on the dummies, and sounds with random pitch and volume
- HUD: energy bar, cooldown bar, combo counter, and defeated counter
- Post-mortem PDF: [CCT382_Milestone2_PostMortem.pdf](CCT382_Milestone2_PostMortem.pdf)
- Build (Mac, zipped): [Download the Milestone 2 build](https://drive.google.com/file/d/1Gvw3nAcUyMI6fdY2xmxmaQjuUBOwGmM4/view?usp=sharing)
- 30-second video: [Watch the Milestone 2 video](https://drive.google.com/file/d/1qVuEeNQTBXUA6A9rln4JFd6o6YtihOMD/view?usp=sharing)
- Re-create the scene objects any time with the menu item Milestone 2 > Set Up Hero Mechanic

## Milestone 3: Encounter AI (Stealth Hall)
A stealth level with three guards, built on the Milestone 1 character and the Milestone 2 spell. Open `Assets/Scenes/Milestone3_Encounter.unity` and press Play. Reach the green plate in the far room.
- Guards run a state machine: Patrol, Alert, Investigate, Chase, Attack. State shows as body colour, a label, a detection meter and a vision cone
- Hide behind low walls by crouching (crouching halves how far guards can see). Tall walls fully block sight
- Navigation: baked NavMesh, a jump link across a trench in the west doorway, and a sliding barrier in the east doorway that carves the NavMesh while closed
- You can fight back with the Arcane Burst spell (Right Mouse or E). Being caught or falling sends you back to the start
- Post-mortem PDF: [CCT382_Milestone3_PostMortem.pdf](CCT382_Milestone3_PostMortem.pdf)
- Build (Mac, zipped): [Download the Milestone 3 build](https://drive.google.com/file/d/1LSHBn7NYQwkOrUYcsT0T5LMqV1AvY-Mj/view?usp=sharing)
- 30-second video: [Watch the Milestone 3 video](https://drive.google.com/file/d/1a9O3MSy_UhOASMsONVGQ-L4T71yhk-dy/view?usp=sharing)
- Re-create the scene any time with the menu item Milestone 3 > Build Encounter Scene

## Credits
- "Eve" character by J. Gonzales, and the "Jumping" and "Crouched Walking" animations, from Mixamo (https://www.mixamo.com/#/?page=1&query=eve&type=Character)
- Idle, walk and run animations: SazenGames Skeleton animation pack for Unity
