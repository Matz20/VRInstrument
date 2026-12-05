using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using VRInstrument;

[InitializeOnLoad]
public static class InstrumentRoomSetup
{
    public const string ScenePath = "Assets/Scenes/InstrumentRoom.unity";
    static InstrumentRoomSetup() { EditorApplication.delayCall += UpgradeIfNeeded; }

    static void UpgradeIfNeeded()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(ScenePath)) return;
        var scene = SceneManager.GetSceneByPath(ScenePath);
        if (scene.IsValid() && scene.isLoaded && scene.isDirty)
        {
            Debug.Log("VR Instrument: save your scene, then use VR Instrument > Upgrade display. New UI also appears automatically in Play mode.");
            return;
        }
        Upgrade();
    }
    [MenuItem("VR Instrument/Upgrade display")]
    public static void Upgrade()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var scene = SceneManager.GetSceneByPath(ScenePath);
        bool wasOpen = scene.IsValid() && scene.isLoaded;
        if (wasOpen && scene.isDirty) { Debug.LogWarning("Save your InstrumentRoom edits before upgrading the display."); return; }
        if (!wasOpen) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            var instrument = Find(scene);
            if (!instrument) throw new Exception("Instrument component is missing.");
            if (instrument.layoutVersion != 5)
            {
                instrument.BuildDisplay();
                // Clamp the migrated one-hand volume to keep polyphonic headroom.
                instrument.volume = 0.4f;
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log("VR Instrument: upgraded InstrumentRoom for two hands and five octaves.");
            }
            ValidateMath();
            RenderPreview(scene, instrument);
        }
        finally { if (!wasOpen) EditorSceneManager.CloseScene(scene, true); }
    }
    public static MovementInstrument Find(Scene scene)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            var instrument = root.GetComponentInChildren<MovementInstrument>(true);
            if (instrument) return instrument;
        }
        return null;
    }
    [MenuItem("VR Instrument/Validate room and render preview %&v")]
    public static void ValidateRoom()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        ValidateMath();
        var scene = SceneManager.GetSceneByPath(ScenePath);
        bool wasOpen = scene.IsValid() && scene.isLoaded;
        if (!wasOpen) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            var instrument = Find(scene);
            if (!instrument || !instrument.origin || !instrument.origin.Camera || instrument.layoutVersion != 5
                || instrument.handViews.Length != 2) throw new Exception("Missing scene references.");
            foreach (var view in instrument.handViews)
                if (!view.state || !view.note || !view.height || view.octaves.Length != 5
                    || view.instruments.Length != 3 || view.notes.Length != 3) throw new Exception("Missing hand UI references.");
            foreach (var provider in instrument.origin.GetComponentsInChildren<LocomotionProvider>(true))
                if (provider.enabled) throw new Exception("Locomotion must be disabled.");
            RenderPreview(scene, instrument);
            Debug.Log("VR Instrument: scene validation passed.");
        }
        finally { if (!wasOpen) EditorSceneManager.CloseScene(scene, true); }
    }

    public static void ValidateMath()
    {
        void Check(bool value, string message) { if (!value) throw new Exception(message); }
        for (int zone = 0; zone < 5; zone++)
        {
            Check(InstrumentMath.Zone((zone - 2) * 0.18f, 2) == zone, "Zone centre");
            for (int note = 0; note < 3; note++)
                Check(InstrumentMath.MidiNote(note, zone) == 36 + 12 * zone + new[] { 0, 4, 7 }[note], "MIDI mapping");
        }
        for (int boundary = 0; boundary < 4; boundary++)
        {
            float edge = (boundary - 1.5f) * 0.18f;
            Check(InstrumentMath.Zone(edge + 0.01f, boundary) == boundary, "Upward jitter buffer");
            Check(InstrumentMath.Zone(edge + 0.03f, boundary) == boundary + 1, "Upward crossing");
            Check(InstrumentMath.Zone(edge - 0.01f, boundary + 1) == boundary + 1, "Downward jitter buffer");
            Check(InstrumentMath.Zone(edge - 0.03f, boundary + 1) == boundary, "Downward crossing");
        }
        Check(InstrumentMath.Zone(2, 0) == 4 && InstrumentMath.Zone(-2, 4) == 0, "Clamped large movement");
        Check(Math.Abs(InstrumentMath.Frequency(69) - 440) < 0.01, "Concert A");
        for (int kind = 0; kind < 3; kind++) for (int z = 0; z < 5; z++) for (int n = 0; n < 3; n++)
        {
            string name = (InstrumentKind)kind + "-" + InstrumentMath.NoteName(n,z);
            var clip = Resources.Load<AudioClip>("InstrumentSamples/" + (InstrumentKind)kind + "/" + name);
            Check(clip && clip.length > .1f, "Missing sample: " + name);
            clip.LoadAudioData();
            var samples = new float[clip.samples*clip.channels];
            Check(clip.GetData(samples,0), "Cannot decode: " + name);
            double energy=0;
            foreach(float sample in samples) { Check(!float.IsNaN(sample), "Invalid sample"); energy+=sample*sample; }
            Check(energy>.01, "Silent sample: " + name);
        }
        Debug.Log("VR Instrument: five-zone mapping and all 45 sampled instrument clips passed.");
    }
    public static void RenderPreview(Scene scene, MovementInstrument instrument)
    {
        var cameraObject = new GameObject("Temporary preview");
        SceneManager.MoveGameObjectToScene(cameraObject, scene);
        var camera = cameraObject.AddComponent<Camera>();
        camera.transform.position = instrument.display.position - instrument.display.forward * 2.2f;
        camera.transform.rotation = instrument.display.rotation;
        camera.fieldOfView = 45;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.16f, 0.20f, 0.25f);
        camera.cullingMask = 1 << 31;
        var layers = new System.Collections.Generic.Dictionary<GameObject,int>();
        foreach (var child in instrument.display.GetComponentsInChildren<Transform>())
        { layers[child.gameObject] = child.gameObject.layer; child.gameObject.layer = 31; }
        var target = new RenderTexture(1800, 1100, 24);
        var previous = RenderTexture.active;
        var texture = new Texture2D(1800, 1100, TextureFormat.RGB24, false);
        try
        {
            camera.targetTexture = target;
            Canvas.ForceUpdateCanvases();
            camera.Render();
            RenderTexture.active = target;
            texture.ReadPixels(new Rect(0,0,1800,1100), 0, 0); texture.Apply();
            Directory.CreateDirectory("Library/VRInstrumentChecks");
            File.WriteAllBytes("Library/VRInstrumentChecks/InstrumentRoom-preview.png", texture.EncodeToPNG());
        }
        finally
        {
            foreach (var pair in layers) if (pair.Key) pair.Key.layer = pair.Value;
            RenderTexture.active = previous; camera.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(texture); UnityEngine.Object.DestroyImmediate(target);
            UnityEngine.Object.DestroyImmediate(cameraObject);
        }
    }
}
