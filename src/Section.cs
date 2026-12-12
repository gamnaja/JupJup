using System;
using System.Collections.Generic;

namespace JupJup {
    /// <summary>Keeps a start/end pair inside the video and at least MinLength long.</summary>
    internal static class Section {
        public const double MinLength = 1;
        private const double WholeTolerance = 0.25;

        /// <param name="keepStart">The start handle was the one moved last, so the end gives way (and the other way round).</param>
        public static SectionRange Clamp(double start, double end, double duration, bool keepStart) {
            double len = Math.Min(MinLength, duration);
            start = Math.Max(0, Math.Min(start, duration));
            end = Math.Max(0, Math.Min(end, duration));
            if (end - start < len) {
                if (keepStart) { end = start + len; if (end > duration) { end = duration; start = end - len; } }
                else { start = end - len; if (start < 0) { start = 0; end = len; } }
            }
            return new SectionRange { Start = start, End = end };
        }

        public const double PreviewEnds = 15;   // a long part is previewed as its first and last 15 s

        /// <summary>What "play part" plays: the whole part, or its head and tail when it is long.</summary>
        public static List<SectionRange> PreviewParts(SectionRange r) {
            var parts = new List<SectionRange>();
            if (r.End - r.Start <= 2 * PreviewEnds + 10) parts.Add(new SectionRange { Start = r.Start, End = r.End });
            else {
                parts.Add(new SectionRange { Start = r.Start, End = r.Start + PreviewEnds });
                parts.Add(new SectionRange { Start = r.End - PreviewEnds, End = r.End });
            }
            return parts;
        }

        /// <summary>Handles move in whole seconds, so the boxes, the file name and the cut agree; the very end stays the end.</summary>
        public static double Snap(double t, double duration) {
            if (t >= duration - 0.5) return duration;
            return Math.Max(0, Math.Round(t, MidpointRounding.AwayFromZero));
        }

        /// <summary>True when there is nothing to cut: no section, or one that covers the whole video.</summary>
        public static bool IsWhole(SectionRange r, double duration) {
            return r == null || (r.Start <= WholeTolerance && r.End >= duration - WholeTolerance);
        }
    }
}
