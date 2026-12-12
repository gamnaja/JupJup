using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace JupJup {
    /// <summary>The trim timeline: a track with the chosen part filled in, a start and an end handle, and a playhead.
    /// It only reports moves; the window clamps them and sets Start and End back.</summary>
    internal sealed class RangeBar : FrameworkElement {
        private const double Pad = 7, HandleW = 10, HandleH = 24, TrackH = 6, Grab = 12;
        private static readonly Brush TrackBrush = Frozen(Color.FromRgb(0xE3, 0xE3, 0xEF));
        private static readonly Brush BandBrush = Frozen(Color.FromRgb(0x5B, 0x6C, 0xFF));
        private static readonly Brush HandleFill = Frozen(Colors.White);
        private static readonly Pen HandlePen = FrozenPen(Color.FromRgb(0x5B, 0x6C, 0xFF), 2);
        private static readonly Pen FocusPen = FrozenPen(Color.FromRgb(0xB8, 0xC0, 0xFF), 2);
        private static readonly Pen PlayheadPen = FrozenPen(Color.FromRgb(0x1D, 0x1D, 0x29), 2);

        private double duration = 1, start, end = 1, playhead = -1;
        private int dragging;          // 0 none, 1 start, 2 end
        private bool lastWasStart = true;

        /// <summary>(startHandle, seconds) while a handle is dragged or moved with the keyboard.</summary>
        public event Action<bool, double> HandleMoved;
        /// <summary>A handle was let go.</summary>
        public event Action HandleReleased;
        /// <summary>The track was clicked away from the handles.</summary>
        public event Action<double> SeekRequested;

        public RangeBar() {
            Focusable = true; Cursor = Cursors.Hand; Height = HandleH + 4;
            FocusVisualStyle = null;
            SnapsToDevicePixels = true;
        }

        public double Duration { get { return duration; } set { duration = Math.Max(0.001, value); InvalidateVisual(); } }
        public double Start { get { return start; } set { start = value; InvalidateVisual(); } }
        public double End { get { return end; } set { end = value; InvalidateVisual(); } }
        /// <summary>Seconds, or below 0 to hide.</summary>
        public double Playhead { get { return playhead; } set { playhead = value; InvalidateVisual(); } }

        private static Brush Frozen(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }
        private static Pen FrozenPen(Color c, double w) { var p = new Pen(Frozen(c), w); p.Freeze(); return p; }

        private double Usable { get { return Math.Max(1, ActualWidth - 2 * Pad); } }
        private double X(double t) { return Pad + Math.Max(0, Math.Min(1, t / duration)) * Usable; }
        private double T(double x) { return Math.Max(0, Math.Min(duration, (x - Pad) / Usable * duration)); }

        protected override void OnRender(DrawingContext dc) {
            double mid = ActualHeight / 2;
            dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, ActualWidth, ActualHeight));   // whole area takes clicks
            dc.DrawRoundedRectangle(TrackBrush, null, new Rect(Pad, mid - TrackH / 2, Usable, TrackH), 3, 3);
            double xs = X(start), xe = X(end);
            dc.DrawRectangle(BandBrush, null, new Rect(xs, mid - TrackH / 2, Math.Max(0, xe - xs), TrackH));
            if (playhead >= 0) dc.DrawLine(PlayheadPen, new Point(X(playhead), mid - HandleH / 2 + 2), new Point(X(playhead), mid + HandleH / 2 - 2));
            DrawHandle(dc, xs, mid, IsKeyboardFocused && lastWasStart);
            DrawHandle(dc, xe, mid, IsKeyboardFocused && !lastWasStart);
        }

        private static void DrawHandle(DrawingContext dc, double x, double mid, bool focused) {
            var r = new Rect(x - HandleW / 2, mid - HandleH / 2, HandleW, HandleH);
            if (focused) dc.DrawRoundedRectangle(null, FocusPen, Rect.Inflate(r, 2, 2), 4, 4);
            dc.DrawRoundedRectangle(HandleFill, HandlePen, r, 3, 3);
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) {
            base.OnMouseLeftButtonDown(e);
            Focus();
            double x = e.GetPosition(this).X;
            double ds = Math.Abs(x - X(start)), de = Math.Abs(x - X(end));
            if (Math.Min(ds, de) <= Grab) {
                // Handles on top of each other: pick by side so both can still be pulled apart.
                dragging = ds < de || (ds == de && x < X(start)) ? 1 : 2;
                lastWasStart = dragging == 1;
                CaptureMouse();
            } else if (SeekRequested != null) SeekRequested(T(x));
            e.Handled = true;
        }

        protected override void OnMouseMove(MouseEventArgs e) {
            base.OnMouseMove(e);
            if (dragging == 0 || !IsMouseCaptured) return;
            if (HandleMoved != null) HandleMoved(dragging == 1, T(e.GetPosition(this).X));
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) {
            base.OnMouseLeftButtonUp(e);
            if (dragging == 0) return;
            dragging = 0;
            ReleaseMouseCapture();
            if (HandleReleased != null) HandleReleased();
            e.Handled = true;
        }

        protected override void OnLostMouseCapture(MouseEventArgs e) {
            base.OnLostMouseCapture(e);
            if (dragging == 0) return;
            dragging = 0;
            if (HandleReleased != null) HandleReleased();
        }

        /// <summary>Tab picks a handle (start, then end); Left/Right move it 1 s, with Shift 10 s.</summary>
        protected override void OnKeyDown(KeyEventArgs e) {
            base.OnKeyDown(e);
            if (e.Key == Key.Tab && Keyboard.Modifiers == ModifierKeys.None && lastWasStart) { lastWasStart = false; InvalidateVisual(); e.Handled = true; return; }
            if (e.Key == Key.Tab && Keyboard.Modifiers == ModifierKeys.Shift && !lastWasStart) { lastWasStart = true; InvalidateVisual(); e.Handled = true; return; }
            if (e.Key != Key.Left && e.Key != Key.Right) return;
            double step = (Keyboard.Modifiers & ModifierKeys.Shift) != 0 ? 10 : 1;
            if (e.Key == Key.Left) step = -step;
            if (HandleMoved != null) HandleMoved(lastWasStart, (lastWasStart ? start : end) + step);
            if (HandleReleased != null) HandleReleased();
            e.Handled = true;
        }

        protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e) {
            base.OnGotKeyboardFocus(e);
            // Tab in lands on the start handle, Shift+Tab in on the end handle.
            if (dragging == 0) lastWasStart = (Keyboard.Modifiers & ModifierKeys.Shift) == 0;
            InvalidateVisual();
        }
        protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e) { base.OnLostKeyboardFocus(e); InvalidateVisual(); }
    }
}
