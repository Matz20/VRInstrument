using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VRInstrument;

[InitializeOnLoad]
public static class InstrumentPlayCheck
{
    const string Pending = "VRInstrument.PlayCheck";
    const string Previous = "VRInstrument.PreviousStartScene";
    static MovementInstrument instrument;
    static double nextStep;
    static int index;
    static bool oldBackground;
    static Vector3 guidePosition;
    static Quaternion guideRotation;
    static InstrumentPlayCheck() { EditorApplication.playModeStateChanged += Changed; }

    [MenuItem("VR Instrument/Run two-hand Play check %&t")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var old = EditorSceneManager.playModeStartScene;
        SessionState.SetString(Previous, old ? AssetDatabase.GetAssetPath(old) : "");
        SessionState.SetBool(Pending, true);
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(InstrumentRoomSetup.ScenePath);
        EditorApplication.isPlaying = true;
    }
    static void Changed(PlayModeStateChange state)
    {
        if (!SessionState.GetBool(Pending, false)) return;
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            instrument = UnityEngine.Object.FindFirstObjectByType<MovementInstrument>();
            if (!instrument) { Finish("FAIL: instrument missing"); return; }
            instrument.TestInputOverride = true;
            guidePosition = instrument.display.position;
            guideRotation = instrument.display.rotation;
            oldBackground = Application.runInBackground;
            Application.runInBackground = true;
            index = 0; nextStep = EditorApplication.timeSinceStartup + 0.5;
            EditorApplication.update += Tick;
        }
        if (state == PlayModeStateChange.ExitingPlayMode)
        { EditorApplication.update -= Tick; Application.runInBackground = oldBackground; }
        if (state == PlayModeStateChange.EnteredEditMode)
        {
            string path = SessionState.GetString(Previous, "");
            EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
            SessionState.SetBool(Pending, false);
        }
    }
    static void Check(bool valid, string message) { if (!valid) throw new Exception(message); }
    static void Input(int h, float y = 1, bool grip = false, bool menu = false, float axis = 0, int note = -1, bool tracked = true)
        => instrument.ProcessHand(h, tracked, y, grip, menu, axis, note == 0, note == 1, note == 2);
    static void Tick()
    {
        if (EditorApplication.timeSinceStartup < nextStep) return;
        nextStep = EditorApplication.timeSinceStartup + 0.08;
        try
        {
            if (index == 0)
            {
                Check(instrument.Hands.All(h => h.selecting && !h.calibrated), "Selection must come first");
                Input(0, note: 0);
                Check(instrument.Hands[0].lastNote == "--", "Notes must not play before selection");
                Input(0, axis: 1); Input(0, axis: 1);
                Check(instrument.Hands[0].instrument == InstrumentKind.Guitar, "Stick must advance once per tilt");
                Input(0); Input(0, axis: 1);
                Check(instrument.Hands[0].instrument == InstrumentKind.Trumpet, "Stick rearm");
                Input(0); Input(0, axis: 1);
                Check(instrument.Hands[0].instrument == InstrumentKind.Piano, "Selector wraps");
                Input(0, grip: true); Input(1, grip: true);
                // A click wins over simultaneous grip, and works even when pose tracking drops.
                Input(0, menu: true, grip: true, tracked: false);
                Check(instrument.Hands[0].selecting, "Click must reopen selection despite grip or missing pose");
                Input(0, grip: true);
                var device = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.XR.OpenXR.Features.Interactions.OculusTouchControllerProfile.OculusTouchController>();
                try
                {
                    UnityEngine.InputSystem.InputSystem.SetDeviceUsage(device, UnityEngine.InputSystem.CommonUsages.LeftHand);
                    Check(instrument.Hands[0].stickClick.controls.Contains(device.thumbstickClicked), "Left Quest click binding");
                    UnityEngine.InputSystem.InputSystem.SetDeviceUsage(device, UnityEngine.InputSystem.CommonUsages.RightHand);
                    Check(instrument.Hands[1].stickClick.controls.Contains(device.thumbstickClicked), "Right Quest click binding");
                }
                finally { UnityEngine.InputSystem.InputSystem.RemoveDevice(device); }
            }
            if (index < 45)
            {
                int kind = index / 15, zone = index % 15 / 3, note = index % 3;
                for (int h = 0; h < 2; h++)
                {
                    if (instrument.Hands[h].instrument != (InstrumentKind)kind)
                    { Input(h, menu: true); Input(h, axis: 1); Input(h, grip: true); }
                    Input(h, 1 + (zone - 2) * 0.18f, note: note);
                    var hand = instrument.Hands[h];
                    Check(hand.lastNote == InstrumentMath.NoteName(note, zone), "Hand note/height mapping");
                    Check(hand.lastInstrument == (InstrumentKind)kind, "Assigned instrument");
                    var voice = hand.voices[(hand.nextVoice - 1) % hand.voices.Length];
                    Check(voice.isPlaying && voice.clip.name.StartsWith(((InstrumentKind)kind).ToString()), "Audio voice/clip");
                }
                instrument.RefreshDisplay();
                Check(instrument.handViews[0].note.text.Contains(instrument.Hands[0].lastNote), "Left note UI");
                Check(instrument.handViews[1].note.text.Contains(instrument.Hands[1].lastNote), "Right note UI");
                index++;
                return;
            }
            // Different instruments concurrently; selection or tracking loss only pauses that hand.
            Input(0, menu: true); Input(0, axis: 1); Input(0, grip: true);
            Input(0, note: 0); Input(1, note: 2);
            Check(instrument.Hands[0].lastInstrument == InstrumentKind.Piano &&
                instrument.Hands[1].lastInstrument == InstrumentKind.Trumpet, "Independent assignments");
            string last = instrument.Hands[0].lastNote;
            Input(0, tracked: false, note: 1);
            Check(instrument.Hands[0].lastNote == last, "Lost tracking must not sound notes");
            Input(0, menu: true, note: 1); Input(1, note: 1);
            Check(instrument.Hands[0].selecting && instrument.Hands[1].lastNote.StartsWith("E"), "Independent selector");
            Input(0, 1.7f, grip: true);
            Check(instrument.Hands[0].zone == 2 && Mathf.Abs(instrument.Hands[0].centre - 1.7f) < .001f, "Recalibration");
            if (instrument.wallMountedGuide)
                Check(Vector3.Distance(guidePosition, instrument.display.position) < .001f
                    && Quaternion.Angle(guideRotation, instrument.display.rotation) < .01f, "Wall guide must stay fixed during calibration");
            Finish("PASS: 90 hand/instrument/note/octave plays; same/different instrument pairing; selector debounce/wrap; tracking loss; recalibration; audio voices and both note displays; fixed wall guide.");
        }
        catch (Exception error) { Finish("FAIL: " + error.Message); }
    }
    static void Finish(string message)
    {
        Directory.CreateDirectory("Library/VRInstrumentChecks");
        File.WriteAllText("Library/VRInstrumentChecks/play-check.txt", message);
        if (message.StartsWith("PASS")) Debug.Log("VR Instrument: " + message); else Debug.LogError("VR Instrument: " + message);
        EditorApplication.update -= Tick;
        EditorApplication.isPlaying = false;
    }
}
