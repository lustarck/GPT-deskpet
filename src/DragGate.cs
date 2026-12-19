using System;
using System.Drawing;

// The native renderer owns drags. Never chase the moving window with a stale UIA rectangle.
sealed class DragGate
{
    enum Mode
    {
        Free,
        Armed,
        Held,
        Landing
    }

    Mode mode;
    Rectangle previous, anchor;
    Point origin;
    bool wasDown, animateLanding, dragged, fromPet;
    Rectangle grabBox;
    long lastRead = -1, after, stableSince, lateUntil;
    int confirmations;
    public bool Hidden
    {
        get
        {
            return mode == Mode.Held || mode == Mode.Landing;
        }
    }

    public bool Settling
    {
        get
        {
            return mode == Mode.Landing;
        }
    }

    public bool Held
    {
        get
        {
            return mode == Mode.Held;
        }
    }

    public long ResumedAt { get; private set; }

    public bool Armed
    {
        get
        {
            return mode == Mode.Armed;
        }
    }

    public DragGate()
    {
        Reset();
    }

    public void Reset()
    {
        mode = Mode.Free;
        previous = anchor = Rectangle.Empty;
        wasDown = animateLanding = dragged = fromPet = false;
        grabBox = Rectangle.Empty;
        lateUntil = -1;
        lastRead = -1;
        confirmations = 0;
        ResumedAt = -10000;
    }

    static bool Near(Point p, Rectangle r)
    {
        if (r.IsEmpty)
            return false;
        // Include the draggable bar below the pet.
        int pad = Math.Max(12, r.Width / 5);
        return Rectangle.FromLTRB(r.Left - pad, r.Top - pad, r.Right + pad, r.Bottom + r.Height / 2).Contains(p);
    }

    void BeginLanding(long now, bool animate = false)
    {
        animateLanding = animate;
        ResumedAt = -10000;
        mode = Mode.Landing;
        after = now;
        anchor = Rectangle.Empty;
        confirmations = 0;
    }

    public bool Step(long now, bool down, Point point, Rectangle box, long sampledAt, bool selected = true)
    {
        return Step(now,down,point,box,sampledAt,selected,false,true);
    }
    public bool Step(long now, bool down, Point point, Rectangle box, long sampledAt, bool selected,
                     bool desk, bool hit)
    {
        // Task state must never cancel a drag or interrupt the grooming sequence.
        if (!selected)
        {
            Reset();
            return false;
        }

        bool fresh = sampledAt > lastRead;
        bool moved = fresh && !box.IsEmpty && !previous.IsEmpty && box != previous;
        // At startup or after an accessibility control is recreated the first
        // location may still be from the previous desktop/layout. Never paint it.
        if (mode == Mode.Free && fresh && !box.IsEmpty && previous.IsEmpty)
            BeginLanding(now, false);
        if (down && !wasDown)
        {
            grabBox = previous.IsEmpty ? box : previous;
            dragged = false;
            lateUntil = -1;
            fromPet = (Near(point, grabBox) || Near(point, box)) && (!desk || hit);
        }

        // Tooltip/layout changes can move the avatar without a drag. Follow
        // the new location directly while seated. A real grab or a delayed
        // position sample after release still uses the normal landing gate.
        if (desk && mode != Mode.Held && mode != Mode.Landing && moved)
        {
            bool displaced = !grabBox.IsEmpty && (Math.Abs(box.X-grabBox.X)>=3 || Math.Abs(box.Y-grabBox.Y)>=3);
            moved = fromPet && displaced && (down || wasDown || now <= lateUntil);
        }

        if (fresh && (down || wasDown || (Settling && animateLanding)) && !grabBox.IsEmpty && !box.IsEmpty && (Math.Abs(box.X - grabBox.X) >= 3 || Math.Abs(box.Y - grabBox.Y) >= 3))
            dragged = true;
        if (down)
        {
            bool near = (Near(point, previous) || Near(point, box)) && (!desk || fromPet);
            if (mode == Mode.Landing && near)
                mode = Mode.Held;
            if (mode == Mode.Free && previous.IsEmpty && near)
                mode = Mode.Held;
            if (mode == Mode.Free && !wasDown && near)
            {
                mode = Mode.Armed;
                origin = point;
            }

            int minimum = desk ? Math.Max(5,box.Width/22) : 3;
            if (mode == Mode.Armed && (Math.Abs(point.X - origin.X) >= minimum || Math.Abs(point.Y - origin.Y) >= minimum))
                mode = Mode.Held;
            if (moved)
                mode = Mode.Held;
            if (mode == Mode.Held)
                ResumedAt = -10000;
        }
        else
        {
            if (mode == Mode.Held || (mode == Mode.Armed && moved))
                BeginLanding(now, fromPet);
            if (mode == Mode.Armed)
            {
                mode = Mode.Free;
                lateUntil = now + 250;
            }

            if (mode == Mode.Free && moved)
            {
                bool late = fromPet && now <= lateUntil && !grabBox.IsEmpty && (Math.Abs(box.X - grabBox.X) >= 4 || Math.Abs(box.Y - grabBox.Y) >= 4);
                if (late)
                    dragged = true;
                BeginLanding(now, late);
            }
        }

        wasDown = down;
        if (fresh)
        {
            lastRead = sampledAt;
            previous = box;
            if (box.IsEmpty && mode == Mode.Armed)
                mode = Mode.Free;
            if (mode == Mode.Landing && sampledAt > after)
            {
                if (box.IsEmpty)
                {
                    anchor = Rectangle.Empty;
                    confirmations = 0;
                }
                else if (box != anchor)
                {
                    anchor = box;
                    stableSince = sampledAt;
                    confirmations = 1;
                }
                else if (++confirmations >= 3 && sampledAt - stableSince >= 52 && now - sampledAt < 100)
                {
                    mode = Mode.Free;
                    ResumedAt = animateLanding && dragged ? now : -10000;
                    dragged = animateLanding = fromPet = false;
                    grabBox = Rectangle.Empty;
                    lateUntil = -1;
                }
            }
        }

        return Hidden;
    }
}
