using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR;
using Unity.XR.CoreUtils;

namespace VRInstrument
{
    [Serializable]
    public class InstrumentHandView
    {
        public Text state, note, height;
        public Image[] instruments, octaves, notes;
    }

    public sealed class MovementInstrument : MonoBehaviour
    {
        public XROrigin origin;
        public Transform display;
        public InstrumentHandView[] handViews;
        public int layoutVersion;
        [Range(0, 0.4f)] public float volume = 0.4f;
        [Min(0.10f)] public float octaveSpacing = 0.18f;
        [Range(0.005f, 0.045f)] public float boundaryBuffer = 0.025f;

        public sealed class Hand
        {
            public InstrumentKind instrument;
            public int zone = 2;
            public bool selecting = true, calibrated, tracked, desktop;
            public float centre, offset;
            public string lastNote = "--";
            public InstrumentKind lastInstrument;
            public readonly float[] flash = new float[3];
            public bool stickReady = true, previousStickClick;
            public InputAction[] notes;
            public InputAction grip, stickClick, stick;
            public AudioSource[] voices;
            public int nextVoice;
        }
        public Hand[] Hands { get; private set; }
        readonly AudioClip[,,] clips = new AudioClip[3, 3, 5];
        float nextUi;
        bool rebuildAudio;
        public bool TestInputOverride { get; set; }
        static readonly Color Dim = new Color(0.12f, 0.19f, 0.27f);
        static readonly Color[] Accent = { new Color(0.22f, 0.83f, 0.76f), new Color(1f, 0.65f, 0.28f) };

        void Awake()
        {
            Hands = new Hand[2];
            for (int h = 0; h < 2; h++)
            {
                var hand = Hands[h] = new Hand();
                string prefix = h == 0 ? "<XRController>{LeftHand}/" : "<XRController>{RightHand}/";
                hand.notes = new[] {
                    new InputAction("C", InputActionType.Button, prefix + "primaryButton"),
                    new InputAction("E", InputActionType.Button, prefix + "secondaryButton"),
                    new InputAction("G", InputActionType.Button, prefix + "triggerPressed") };
                hand.grip = new InputAction("Confirm / calibrate", InputActionType.Button, prefix + "gripPressed");
                hand.stickClick = new InputAction("Select instrument", InputActionType.Button, prefix + "primary2DAxisClick");
                hand.stickClick.AddBinding(prefix + "thumbstickClicked");
                hand.stick = new InputAction("Browse instruments", InputActionType.Value, prefix + "primary2DAxis", expectedControlType: "Vector2");
                hand.voices = new AudioSource[4];
                for (int i = 0; i < hand.voices.Length; i++)
                {
                    var voice = hand.voices[i] = gameObject.AddComponent<AudioSource>();
                    voice.playOnAwake = false;
                    voice.spatialBlend = 0;
                    voice.panStereo = h == 0 ? -0.12f : 0.12f;
                }
            }
            if (layoutVersion != 4 || handViews == null || handViews.Length != 2) BuildDisplay();
            RefreshDisplay();
        }
        void OnEnable()
        {
            if (Hands == null) return;
            foreach (var h in Hands)
            {
                foreach (var action in h.notes) action.Enable();
                h.grip.Enable(); h.stickClick.Enable(); h.stick.Enable();
            }
            AudioSettings.OnAudioConfigurationChanged += AudioChanged;
        }
        void AudioChanged(bool deviceChanged) { rebuildAudio = true; }
        void OnDisable()
        {
            AudioSettings.OnAudioConfigurationChanged -= AudioChanged;
            if (Hands == null) return;
            foreach (var h in Hands)
            {
                foreach (var action in h.notes) action.Disable();
                h.grip.Disable(); h.stickClick.Disable(); h.stick.Disable();
                foreach (var source in h.voices) if (source) source.Stop();
            }
        }
        void OnDestroy()
        {
            if (Hands != null) foreach (var h in Hands)
            {
                foreach (var action in h.notes) action.Dispose();
                h.grip.Dispose(); h.stickClick.Dispose(); h.stick.Dispose();
            }
            ReleaseClips();
        }
        void ReleaseClips()
        {
            for (int i = 0; i < 3; i++) for (int n = 0; n < 3; n++) for (int z = 0; z < 5; z++)
            { if (clips[i,n,z]) Destroy(clips[i,n,z]); clips[i,n,z] = null; }
        }
        AudioClip Clip(InstrumentKind kind, int note, int zone)
        {
            if (clips[(int)kind,note,zone]) return clips[(int)kind,note,zone];
            string name = kind + "-" + InstrumentMath.NoteName(note, zone);
            var source = Resources.Load<AudioClip>("InstrumentSamples/" + kind + "/" + name);
            if (!source) throw new InvalidOperationException("Missing instrument sample: " + name);
            source.LoadAudioData();
            var data = new float[source.samples * source.channels];
            if (!source.GetData(data, 0)) throw new InvalidOperationException("Cannot decode sample: " + name);
            float peak = 0;
            foreach (float value in data) peak = Mathf.Max(peak, Mathf.Abs(value));
            if (peak < 0.0001f) throw new InvalidOperationException("Silent sample: " + name);
            for (int i = 0; i < data.Length; i++) data[i] *= 0.30f / peak;
            var clip = AudioClip.Create(name, source.samples, source.channels, source.frequency, false);
            clip.SetData(data, 0);
            clips[(int)kind,note,zone] = clip;
            return clip;
        }
        void WarmInstrument(InstrumentKind kind)
        {
            for (int z = 0; z < 5; z++) for (int n = 0; n < 3; n++) Clip(kind, n, z);
        }
        void Update()
        {
            if (rebuildAudio)
            {
                rebuildAudio = false;
                foreach (var h in Hands) foreach (var voice in h.voices) voice.Stop();
                ReleaseClips();
                foreach (var h in Hands) if (h.calibrated) WarmInstrument(h.instrument);
            }
            if (!TestInputOverride)
            {
                for (int h = 0; h < 2; h++)
                {
                    var hand = Hands[h];
                    var device = InputDevices.GetDeviceAtXRNode(h == 0 ? XRNode.LeftHand : XRNode.RightHand);
                    Vector3 pos = default;
                    bool tracked = device.isValid && device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.isTracked, out bool valid)
                        && valid && device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.devicePosition, out pos);
                    device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxisClick, out bool nativeClick);
                    bool click = nativeClick || hand.stickClick.IsPressed();
                    bool clickDown = click && !hand.previousStickClick;
                    hand.previousStickClick = click;
                    ProcessHand(h, tracked, pos.y, hand.grip.WasPressedThisFrame(), clickDown,
                        hand.stick.ReadValue<Vector2>().x, hand.notes[0].WasPressedThisFrame(),
                        hand.notes[1].WasPressedThisFrame(), hand.notes[2].WasPressedThisFrame());
                }
                ReadKeyboard();
            }
            if (Time.unscaledTime >= nextUi) { nextUi = Time.unscaledTime + 0.05f; RefreshDisplay(); }
        }
        // Same state transition path is used by live controllers and the integration checks.
        public void ProcessHand(int index, bool tracked, float height, bool grip, bool menu, float axis, bool c, bool e, bool g)
        {
            var hand = Hands[index];
            hand.tracked = tracked;
            if (menu)
            {
                hand.selecting = true; hand.desktop = false; hand.lastNote = "--";
                hand.stickReady = Mathf.Abs(axis) < 0.25f;
                foreach (var voice in hand.voices) voice.Stop();
                nextUi = 0;
                return; // A click must not also confirm or change the selection.
            }
            if (!tracked) { hand.stickReady = true; return; }
            if (Mathf.Abs(axis) < 0.25f) hand.stickReady = true;
            if (hand.selecting && hand.stickReady && Mathf.Abs(axis) > 0.65f)
            {
                Browse(index, axis > 0 ? 1 : -1);
                hand.stickReady = false;
            }
            if (grip) { Confirm(index, height, false); PositionDisplay(); return; }
            if (hand.selecting || !hand.calibrated || hand.desktop) return;
            hand.offset = height - hand.centre;
            hand.zone = InstrumentMath.Zone(hand.offset, hand.zone, octaveSpacing, boundaryBuffer);
            if (c) PlayNote(index, 0);
            if (e) PlayNote(index, 1);
            if (g) PlayNote(index, 2);
        }
        public void Browse(int hand, int direction)
        {
            var state = Hands[hand];
            state.selecting = true;
            state.instrument = (InstrumentKind)(((int)state.instrument + (direction >= 0 ? 1 : 2)) % 3);
            nextUi = 0;
        }
        public void Confirm(int hand, float height, bool desktop)
        {
            var state = Hands[hand];
            state.centre = height; state.offset = 0; state.zone = 2;
            state.calibrated = true; state.selecting = false; state.desktop = desktop;
            state.lastNote = "--";
            WarmInstrument(state.instrument);
            nextUi = 0;
        }
        public void PlayNote(int hand, int note)
        {
            var state = Hands[hand];
            if (state.selecting || !state.calibrated || note < 0 || note > 2) return;
            var voice = state.voices[state.nextVoice++ % state.voices.Length];
            voice.clip = Clip(state.instrument, note, state.zone);
            voice.volume = Mathf.Clamp(volume, 0, 0.4f);
            voice.Play();
            state.lastNote = InstrumentMath.NoteName(note, state.zone);
            state.lastInstrument = state.instrument;
            state.flash[note] = Time.unscaledTime + 0.22f;
            nextUi = 0;
        }
        void ReadKeyboard()
        {
            var k = Keyboard.current;
            if (k == null) return;
            if (k.qKey.wasPressedThisFrame) Browse(0, -1);
            if (k.eKey.wasPressedThisFrame) Browse(0, 1);
            if (k.uKey.wasPressedThisFrame) Browse(1, -1);
            if (k.oKey.wasPressedThisFrame) Browse(1, 1);
            if (k.fKey.wasPressedThisFrame) { Confirm(0, 0, true); PositionDisplay(); }
            if (k.jKey.wasPressedThisFrame) { Confirm(1, 0, true); PositionDisplay(); }
            if (k.wKey.wasPressedThisFrame) DesktopZone(0, 1);
            if (k.sKey.wasPressedThisFrame) DesktopZone(0, -1);
            if (k.upArrowKey.wasPressedThisFrame) DesktopZone(1, 1);
            if (k.downArrowKey.wasPressedThisFrame) DesktopZone(1, -1);
            if (k.digit1Key.wasPressedThisFrame) DesktopNote(0, 0);
            if (k.digit2Key.wasPressedThisFrame) DesktopNote(0, 1);
            if (k.digit3Key.wasPressedThisFrame) DesktopNote(0, 2);
            if (k.digit7Key.wasPressedThisFrame) DesktopNote(1, 0);
            if (k.digit8Key.wasPressedThisFrame) DesktopNote(1, 1);
            if (k.digit9Key.wasPressedThisFrame) DesktopNote(1, 2);
        }
        void DesktopZone(int h, int direction) { Hands[h].desktop = true; Hands[h].zone = Mathf.Clamp(Hands[h].zone + direction, 0, 4); nextUi = 0; }
        void DesktopNote(int h, int n) { Hands[h].desktop = true; PlayNote(h, n); }
        void PositionDisplay()
        {
            if (!origin || !origin.Camera || !display) return;
            var head = origin.Camera.transform;
            var forward = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < 0.1f) forward = Vector3.forward;
            display.position = head.position + forward * 2.2f + Vector3.down * 0.05f;
            display.rotation = Quaternion.LookRotation(forward);
        }
        public void RefreshDisplay()
        {
            if (handViews == null || handViews.Length != 2) return;
            for (int h = 0; h < 2; h++)
            {
                var view = handViews[h];
                var state = Hands == null ? null : Hands[h];
                bool selecting = state == null || state.selecting;
                int kind = state == null ? 0 : (int)state.instrument;
                view.state.text = selecting ? "CHOOSE YOUR INSTRUMENT"
                    : !state.tracked && !state.desktop ? "CONTROLLER NOT TRACKED" : state.instrument.ToString().ToUpperInvariant();
                view.note.text = selecting ? "" : state.lastNote;
                view.height.text = selecting ? "" : "OCTAVE";
                for (int i = 0; i < 3; i++)
                {
                    view.instruments[i].color = i == kind ? Accent[h] : Dim;
                    view.notes[i].color = state != null && Time.unscaledTime < state.flash[i] ? Accent[h] : Dim;
                }
                for (int z = 0; z < 5; z++) view.octaves[z].color = !selecting && state.zone == z ? Accent[h] : Dim;
            }
        }

        public void BuildDisplay()
        {
            if (display)
            {
                if (Application.isPlaying) { display.gameObject.SetActive(false); Destroy(display.gameObject); }
                else DestroyImmediate(display.gameObject);
            }
            var board = new GameObject("Instrument Display", typeof(RectTransform), typeof(Canvas));
            board.transform.SetParent(transform, false);
            board.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var rect = board.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(1200, 730);
            rect.position = new Vector3(0, 1.55f, 2.2f);
            rect.localScale = Vector3.one * 0.0019f;
            display = rect;
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Image Panel(string name, float x, float y, float w, float ht, Color color)
            {
                var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
                var r = obj.GetComponent<RectTransform>(); r.SetParent(rect, false);
                r.sizeDelta = new Vector2(w, ht); r.anchoredPosition = new Vector2(x, y);
                var image = obj.GetComponent<Image>(); image.color = color; image.raycastTarget = false; return image;
            }
            Text Label(string content, float x, float y, float w, float ht, int size)
            {
                var obj = new GameObject(content, typeof(RectTransform), typeof(Text));
                var r = obj.GetComponent<RectTransform>(); r.SetParent(rect, false);
                r.sizeDelta = new Vector2(w, ht); r.anchoredPosition = new Vector2(x, y);
                var text = obj.GetComponent<Text>(); text.font = font; text.text = content;
                text.fontSize = size; text.color = Color.white; text.alignment = TextAnchor.MiddleCenter;
                text.raycastTarget = false; return text;
            }
            Panel("Background", 0, 0, 1200, 730, new Color(0.025f, 0.055f, 0.095f));
            Label("VR INSTRUMENT", 0, 316, 1140, 56, 40);
            Panel("Divider", 0, -10, 2, 570, Dim);
            handViews = new InstrumentHandView[2];
            for (int h = 0; h < 2; h++)
            {
                float x = h == 0 ? -296 : 296;
                float side = h == 0 ? -1 : 1;
                var v = handViews[h] = new InstrumentHandView();
                Label(h == 0 ? "LEFT" : "RIGHT", x, 261, 550, 40, 25);
                v.state = Label("", x, 221, 550, 40, 22);
                v.instruments = new Image[3]; v.notes = new Image[3]; v.octaves = new Image[5];
                for (int i = 0; i < 3; i++)
                {
                    float cx = x + (i - 1) * 177;
                    v.instruments[i] = Panel("Instrument choice", cx, 169, 165, 50, Dim);
                    Label(((InstrumentKind)i).ToString(), cx, 169, 160, 48, 24);
                }
                var diagram = new GameObject("Controller diagram", typeof(RectTransform), typeof(ControllerDiagram));
                var dr = diagram.GetComponent<RectTransform>(); dr.SetParent(rect, false);
                dr.sizeDelta = new Vector2(530,290); dr.anchoredPosition = new Vector2(x,-22);
                var graphic = diagram.GetComponent<ControllerDiagram>(); graphic.left = h == 0;
                graphic.accent = Accent[h]; graphic.raycastTarget = false;
                Label("G / trigger", x+side*185, 82, 155, 44, 22);
                Label("back", x+side*185, 57, 150, 24, 16);
                Label("Click: select\nTilt: browse", x-side*185, 44, 155, 65, 20);
                Label("Grip\nconfirm / centre", x-side*185, -98, 160, 64, 20);
                Label(h == 0 ? "X" : "A", x+side*35, -10, 28, 28, 18);
                Label(h == 0 ? "Y" : "B", x+side*52, 25, 28, 28, 18);
                v.notes[0] = Panel("C feedback", x+side*185, -30, 148, 40, Dim);
                Label("C / " + (h == 0 ? "X" : "A"), x+side*185, -30, 145, 40, 24);
                v.notes[1] = Panel("E feedback", x+side*185, 25, 148, 40, Dim);
                Label("E / " + (h == 0 ? "Y" : "B"), x+side*185, 25, 145, 40, 24);
                v.notes[2] = Panel("G feedback", x+side*65, 65, 12, 12, Dim);
                Label("Raise / lower hand", x, -176, 400, 32, 20);
                v.height = Label("", x, -212, 500, 28, 17);
                for (int z = 0; z < 5; z++)
                {
                    float cx = x + (z - 2) * 80;
                    v.octaves[z] = Panel("Octave", cx, -250, 68, 44, Dim);
                    Label((z+2).ToString(), cx, -250, 64, 40, 24);
                }
                v.note = Label("", x, -310, 500, 64, 43);
            }
            layoutVersion = 4;
            RefreshDisplay();
        }
    }
}
