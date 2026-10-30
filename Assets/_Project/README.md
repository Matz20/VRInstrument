# VR Instrument - two-hand prototype

Unity 6.3 LTS (6000.3.27f1). Quest 2 using Virtual Desktop / VDXR, which is the verified working audio route on this PC.

## Play
1. Connect Virtual Desktop to your PC and open InstrumentRoom in Assets/_Project/Scenes.
2. Press Play. Both hands start at their own instrument selector.
3. Tilt each thumbstick left/right to choose Piano, Guitar or Trumpet. Return the stick to centre between choices.
4. Hold that hand comfortably and squeeze its side grip to confirm the choice and calibrate octave 4.
5. Left X/Y/trigger plays C/E/G. Right A/B/trigger plays C/E/G.
6. Raise/lower each hand independently to change its octave. Both hands can play at once with the same or different instruments.
7. Click a thumbstick to reopen that hand's selector. Grip confirms the new choice; while playing it recalibrates that hand and brings the display in front of you.

A hand cannot play until its instrument is confirmed. Losing tracking pauses new notes only for that hand. The other hand continues normally.
The instrument highlight shows the current assignment. LAST NOTE shows the last sounded note, not a new note when you move without pressing.

## Five octaves
Octaves 2, 3, 4, 5 and 6. The middle calibration is octave 4.
Zone centres are approximately -36, -18, 0, +18 and +36 cm relative to each hand's calibration.
A 2.5 cm buffer prevents jitter near the boundaries. From the middle, move more than 11.5 cm for an adjacent octave, or 29.5 cm for an outer octave.
Spacing and buffer can be adjusted on the VR Instrument component in the Inspector.

## Sounds
Piano, nylon acoustic guitar and trumpet use 45 FluidR3 GM samples, rather than synthesized approximations. Credits and licensing are in Resources/InstrumentSamples/ATTRIBUTION.md.
Each press plays the sample including its natural decay. Holding does not sustain indefinitely.
Four voices per hand allow overlap. Samples are normalized to preserve headroom.
The controller diagrams show the face buttons, thumbstick, rear trigger and side grip.
Thumbstick click supports the Quest OpenXR control name plus native XR fallback; selection takes priority over grip in the same frame.

## Desktop controls
Focus Game view.
| Action | Left hand | Right hand |
|---|---|---|
| Browse instrument | Q / E | U / O |
| Confirm / calibrate | F | J |
| Notes C / E / G | 1 / 2 / 3 | 7 / 8 / 9 |
| Octave up / down | W / S | Up / Down |

Keyboard preview affects each hand independently. Use that controller's grip to return it to VR control.

## Verification
VR Instrument > Validate room and render preview checks scene references, disabled locomotion, all five zones and their boundary buffers, and all 45 imported sound clips.
VR Instrument > Run two-hand Play check tests 90 hand/instrument/note/octave combinations through the same input-processing method used by controllers. It also tests selector gating, stick debounce/wrap, simultaneous same/different instruments, tracking loss and recalibration.
These automated checks simulate controller inputs; they do not prove physical button bindings, headset comfort or streamed audio quality. Test those in the Quest.

## Source
- MovementInstrument.cs: per-hand selection/input/calibration, playback, desktop controls and panel.
- InstrumentMath.cs: octave mapping, pitch and octave mapping.
- InstrumentRoomSetup.cs: one-time display migration and scene/math/audio validation.
- InstrumentPlayCheck.cs: Play mode integration checks.

Only the instrument scene and its own scripts are changed. Existing template scenes, XR provider settings and the working Virtual Desktop route are retained.

