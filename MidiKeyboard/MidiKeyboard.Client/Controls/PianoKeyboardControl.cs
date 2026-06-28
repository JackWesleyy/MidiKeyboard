using System.Drawing.Drawing2D;
using MidiKeyboard.Client.Models;

namespace MidiKeyboard.Client.Controls;

public sealed class PianoNoteEventArgs : EventArgs
{
    public PianoNoteEventArgs(int midiNote)
    {
        MidiNote = midiNote;
    }

    public int MidiNote { get; }
}

public sealed class PianoKeyboardControl : Control
{
    private readonly List<KeyLayout> whiteKeys = new();
    private readonly List<KeyLayout> blackKeys = new();
    private readonly HashSet<int> activeNotes = new();
    private int startMidiNote = 60;
    private int octaveCount = 2;
    private int? mouseNote;

    public PianoKeyboardControl()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
        MinimumSize = new Size(360, 130);
        BackColor = Color.FromArgb(24, 28, 35);
        ForeColor = Color.FromArgb(32, 36, 44);
        SetStyle(ControlStyles.Selectable, true);
    }

    public event EventHandler<PianoNoteEventArgs>? NoteOn;
    public event EventHandler<PianoNoteEventArgs>? NoteOff;

    public int StartMidiNote
    {
        get => startMidiNote;
        set
        {
            startMidiNote = Math.Clamp(value, 0, 127);
            RebuildLayout();
            Invalidate();
        }
    }

    public int OctaveCount
    {
        get => octaveCount;
        set
        {
            octaveCount = Math.Clamp(value, 1, 8);
            RebuildLayout();
            Invalidate();
        }
    }

    public void SetNoteActive(int midiNote, bool active)
    {
        if (active)
        {
            activeNotes.Add(midiNote);
        }
        else
        {
            activeNotes.Remove(midiNote);
        }

        Invalidate();
    }

    public void ClearActiveNotes()
    {
        activeNotes.Clear();
        Invalidate();
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        RebuildLayout();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.Clear(BackColor);

        foreach (var key in whiteKeys)
        {
            var active = activeNotes.Contains(key.MidiNote);
            using var fill = new SolidBrush(active ? Color.FromArgb(126, 211, 255) : Color.FromArgb(245, 247, 250));
            using var border = new Pen(Color.FromArgb(64, 71, 84), 1);
            e.Graphics.FillRectangle(fill, key.Bounds);
            e.Graphics.DrawRectangle(border, Rectangle.Round(key.Bounds));

            var label = MusicNote.GetName(key.MidiNote);
            TextRenderer.DrawText(
                e.Graphics,
                label,
                Font,
                Rectangle.Round(new RectangleF(key.Bounds.X, key.Bounds.Bottom - 28, key.Bounds.Width, 22)),
                Color.FromArgb(34, 39, 48),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        foreach (var key in blackKeys)
        {
            var active = activeNotes.Contains(key.MidiNote);
            using var path = RoundedRect(key.Bounds, 4);
            using var fill = new LinearGradientBrush(
                key.Bounds,
                active ? Color.FromArgb(33, 185, 214) : Color.FromArgb(32, 36, 44),
                active ? Color.FromArgb(13, 102, 137) : Color.FromArgb(8, 11, 17),
                LinearGradientMode.Vertical);
            using var border = new Pen(Color.FromArgb(8, 10, 14), 1);
            e.Graphics.FillPath(fill, path);
            e.Graphics.DrawPath(border, path);

            var label = MusicNote.GetName(key.MidiNote);
            var labelBounds = Rectangle.Round(new RectangleF(
                key.Bounds.X,
                key.Bounds.Bottom - 28,
                key.Bounds.Width,
                22));
            TextRenderer.DrawText(
                e.Graphics,
                label,
                Font,
                labelBounds,
                active ? Color.FromArgb(8, 35, 48) : Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();

        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        Capture = true;
        var note = HitTest(e.Location);
        if (note.HasValue)
        {
            mouseNote = note.Value;
            NoteOn?.Invoke(this, new PianoNoteEventArgs(note.Value));
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        if (e.Button != MouseButtons.Left || !mouseNote.HasValue)
        {
            return;
        }

        var note = HitTest(e.Location);
        if (note == mouseNote)
        {
            return;
        }

        ReleaseMouseNote();

        if (note.HasValue)
        {
            mouseNote = note.Value;
            NoteOn?.Invoke(this, new PianoNoteEventArgs(note.Value));
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);

        if (e.Button == MouseButtons.Left)
        {
            ReleaseMouseNote();
            Capture = false;
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        ReleaseMouseNote();
        Capture = false;
    }

    private void ReleaseMouseNote()
    {
        if (!mouseNote.HasValue)
        {
            return;
        }

        var note = mouseNote.Value;
        mouseNote = null;
        NoteOff?.Invoke(this, new PianoNoteEventArgs(note));
    }

    private int? HitTest(Point point)
    {
        for (var i = blackKeys.Count - 1; i >= 0; i--)
        {
            if (blackKeys[i].Bounds.Contains(point))
            {
                return blackKeys[i].MidiNote;
            }
        }

        foreach (var key in whiteKeys)
        {
            if (key.Bounds.Contains(point))
            {
                return key.MidiNote;
            }
        }

        return null;
    }

    private void RebuildLayout()
    {
        whiteKeys.Clear();
        blackKeys.Clear();

        if (ClientSize.Width <= 0 || ClientSize.Height <= 0)
        {
            return;
        }

        var noteCount = octaveCount * 12;
        var endNote = Math.Min(127, startMidiNote + noteCount - 1);
        var whiteCount = 0;

        for (var note = startMidiNote; note <= endNote; note++)
        {
            if (!MusicNote.IsBlackKey(note))
            {
                whiteCount++;
            }
        }

        if (whiteCount == 0)
        {
            return;
        }

        var whiteWidth = ClientSize.Width / (float)whiteCount;
        var blackWidth = Math.Max(16, whiteWidth * 0.62f);
        var blackHeight = ClientSize.Height * 0.62f;
        var whiteIndex = 0;

        for (var note = startMidiNote; note <= endNote; note++)
        {
            if (MusicNote.IsBlackKey(note))
            {
                var blackX = whiteIndex * whiteWidth - blackWidth / 2f;
                blackKeys.Add(new KeyLayout(note, new RectangleF(blackX, 0, blackWidth, blackHeight)));
            }
            else
            {
                whiteKeys.Add(new KeyLayout(note, new RectangleF(whiteIndex * whiteWidth, 0, whiteWidth, ClientSize.Height - 1)));
                whiteIndex++;
            }
        }
    }

    private static GraphicsPath RoundedRect(RectangleF bounds, float radius)
    {
        var path = new GraphicsPath();
        var diameter = radius * 2;
        path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
        path.AddLine(bounds.Right, bounds.Y + radius, bounds.Right, bounds.Bottom);
        path.AddLine(bounds.Right, bounds.Bottom, bounds.X, bounds.Bottom);
        path.AddLine(bounds.X, bounds.Bottom, bounds.X, bounds.Y + radius);
        path.CloseFigure();
        return path;
    }

    private readonly record struct KeyLayout(int MidiNote, RectangleF Bounds);
}
