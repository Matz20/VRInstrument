using System;

namespace VRInstrument
{
    public enum InstrumentKind { Piano, Guitar, Trumpet }
    public static class InstrumentMath
    {
        public const int ZoneCount = 5;
        public const int MiddleZone = 2;
        public static int Zone(float offset, int previous, float spacing = 0.18f, float buffer = 0.025f)
        {
            if (spacing <= 0 || buffer < 0 || buffer >= spacing / 2) throw new ArgumentOutOfRangeException();
            previous = Math.Max(0, Math.Min(4, previous));
            while (previous < 4 && offset > (previous - 2 + 0.5f) * spacing + buffer) previous++;
            while (previous > 0 && offset < (previous - 2 - 0.5f) * spacing - buffer) previous--;
            return previous;
        }
        public static int MidiNote(int note, int zone)
        {
            if (note < 0 || note > 2 || zone < 0 || zone > 4) throw new ArgumentOutOfRangeException();
            return 36 + zone * 12 + (note == 0 ? 0 : note == 1 ? 4 : 7);
        }
        public static string NoteName(int note, int zone) => new[] { "C", "E", "G" }[note] + (zone + 2);
        public static float Frequency(int midi) => 440f * (float)Math.Pow(2, (midi - 69) / 12.0);
    }
}
