# Tangled — Prototype v0.1

> **New: Forest scene 01** (camera and visual-direction test). See `Assets/Tangled/README_Forest_01.md`.
> It is built and opened automatically when the project opens.

The first playable test of the boy's basic systems: movement, camera, tangling, one positive
activity, one setback zone, and a flower that responds to progress. Everything visual is a placeholder.

> Status: the scripts compile against Unity reference assemblies (checked outside Unity, C# 9).
> Nothing has been run in Unity Play mode yet. Please follow "How to test" below and report anything odd.

---

## 1. Opening the project

1. **Unity Hub → Projects → Add → Add project from disk** → choose the `TangledUnity` folder.
   It is set to Unity **6000.6.4f1** (the version installed on your PC).
2. Open it. The first open takes a few minutes while Unity imports packages (URP, Input System)
   and builds its `Library` folder.
3. If Unity asks **"enable the new input system backends?"** click **Yes**; the editor restarts once.
4. On first open the project sets itself up automatically: it creates and assigns a URP pipeline asset
   (`Assets/Tangled/Settings`), builds `Assets/Tangled/Scenes/Playground_v01.unity` and opens it.
   The Console says "[Tangled] First-time setup finished".
5. Press **Play**.

If the scene is not open, or everything looks pink: use the **Tangled** menu → **Setup URP Pipeline**,
then **Tangled → Build v0.1 Playground Scene**.

## 2. Controls (PC)

| Key | Action |
| --- | --- |
| WASD / Arrow keys | Move (camera-relative, 8 directions) |
| Shift | Run |
| Space | Jump |
| E | Interact |
| F1 | Hide/show the debug overlay |

A gamepad also works (left stick, A/Cross jump, X/Square interact, left trigger run).

## 3. How to test (v0.1 checklist)

1. **Move** around the park. "Up" should always go toward the top of the screen. Diagonals work.
   The capsule turns smoothly to face where it walks (the small cube is its "nose").
2. **Run** with Shift, **jump** with Space. Jump up the blue blocks in the Jumping area like stairs
   (each one is 0.4 m higher than the last). Walk into walls and trees: you should slide along them, not pass through.
3. Walk to the **Swing** and press **E**. The swing moves, a message appears, entanglement drops by 12
   and Progress goes up by 1. The swing needs 3 seconds before it helps again.
4. Walk into the dark **Setback zone**. Entanglement rises (the red part of the bar is temporary
   tension). While you stay inside, the tension holds; once you leave, it slowly eases back.
   A small part (20%) stays as lasting entanglement.
5. **Max out** entanglement: select `Player_Boy` in the Hierarchy during Play, right-click the
   **Tangle System** component header → **Debug/Tighten to maximum**. The boy moves slower and jumps
   lower but can still walk, run, jump and reach the swing. No Game Over. Use the swing to recover.
6. Walk to the **Flower** and press **E**: it wiggles and tells you its state. After 2 uses of the swing
   it begins opening; after 4 it is fully open (pink). Setbacks do not close it again.

## 4. What's in here

```
Assets/Tangled/
  Scripts/
    Input/        ICharacterInput (device-independent), KeyboardGamepadInput (PC + gamepad)
    Characters/   CharacterProfile (per-character tuning asset), CharacterMotor (body, gravity,
                  ground check, collisions, turning), PlayerCharacter (hub), CharacterAbility (base),
                  IMovementModifier
      Abilities/  GroundMoveAbility (walk/run), JumpAbility, InteractAbility
    Camera/       ThreeQuarterCamera (Preset 01: perspective, FOV 30, pitch 40, yaw -35, distance 12)
    Tangling/     TangleSystem (logic only), TangleMovementInfluence (tangle → movement),
                  TangleVisualPlaceholder (tint + band, delete when real strings exist)
    Interaction/  IInteractable, Interactable base, FeedbackLog (placeholder text messages)
    Progress/     ProgressTracker
    Playground/   PlaygroundActivity (positive), SetbackZone (negative), ProgressFlower
    DebugTools/   TangleDebugHUD, DebugWorldLabel (developer-only overlay)
  Editor/         PlaygroundSceneBuilder (menu: Tangled → Build v0.1 Playground Scene)
```

### How it fits together

* **Input → Abilities → Motor.** `KeyboardGamepadInput` fills an `ICharacterInput`. Each frame
  `PlayerCharacter` ticks every `CharacterAbility` on the object, then the `CharacterMotor` moves.
  A mobile joystick later is just another `ICharacterInput`; no movement code changes.
* **Different characters = different profile + different abilities.** The ballerina will reuse
  `PlayerCharacter`, `CharacterMotor`, `InteractAbility` and `TangleSystem`, and add her own
  abilities (e.g. a spin or leap ability) instead of, or alongside, `JumpAbility`.
* **Tangling is separate from movement.** `TangleSystem` only holds numbers and raises `Changed`.
  `TangleMovementInfluence` is the one bridge that turns entanglement into slower movement, through
  the generic `IMovementModifier` interface. Another character can react to entanglement differently
  by swapping that one component.
* **Entanglement = lasting + tension.** Positive moments loosen tension first, then lasting knots.
  Setbacks mostly add tension, which eases after a short delay once the source is gone.
* **Recovery is always possible.** Nothing treats maximum entanglement as a failure. Movement
  never drops below 60% speed/jump (and the motor has a hard floor of 25% for any future modifier).
* **Progress is separate from entanglement**, so setbacks don't erase what was experienced.

### Tweaking
* Camera: select **Main Camera** → *Three Quarter Camera*. Changes show live, even outside Play mode.
  Try yaw **-35** vs **+35** to compare right/left viewing sides.
* Boy movement & starting entanglement: `Assets/Tangled/Profiles/Boy_Profile`.
* Activity strength / cooldown: *Playground Activity* on `Activity_Swing`.
* Setback strength / how much stays: *Setback Zone* on `SetbackZone (placeholder)`.
* How much tangling slows him: *Tangle Movement Influence* on `Player_Boy`.
* Flower thresholds: *Progress Flower* → Stage Thresholds.

## 5. Placeholders (on purpose)
* Capsule boy, primitive park, flat colours, no animation, no sound.
* Strings are a tinted body + a band around the waist. No strings at the neck or body yet; that
  design is still open and should be handled sensitively.
* The setback zone is an abstract dark patch. The man is **not** represented; what setbacks are in
  the real story is still to be decided.
* Text messages and the debug overlay stand in for the wordless feedback the final game should use.
* The jumping blocks have no mechanic.
* No supportive adult yet, no bag, no mobile UI, no save system.
