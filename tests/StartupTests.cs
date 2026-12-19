using System;
using System.Drawing;
using System.Reflection;

class StartupTests
{
    delegate bool GateStep(long now, bool down, Point point, Rectangle box, long sampledAt, bool hasWork);
    static Type implementation;
    static GateStep NewGate()
    {
        object gate = Activator.CreateInstance(implementation);
        return (GateStep)Delegate.CreateDelegate(typeof(GateStep), gate, "Step");
    }

    static int Main(string[] args)
    {
        implementation = Assembly.LoadFile(System.IO.Path.GetFullPath(args[0])).GetType("DragGate", true);
        var pt = new Point(995, 485);
        var oldBox = new Rectangle(104, 87, 113, 122);
        var current = new Rectangle(950, 442, 113, 122);
        int tooEarly = 0, stale = 0, missed = 0;
        for (int i = 0; i < 100; i++)
        {
            var steps = NewGate();
            long t = i * 53 + 300;
            // Cold query began before a drag. A stale box can be nowhere near the cursor.
            if (!steps(t, true, pt, oldBox, t - 145, true))
                tooEarly++;
            if (!steps(t + 18, true, pt, current, t + 14, true))
                missed++;
            if (!steps(t + 38, false, pt, current, t + 14, true))
                missed++;
            if (!steps(t + 130, false, pt, current, t + 14, true))
                missed++;
            for (int j = 0; j < 4; j++)
            {
                bool hidden = steps(t + 150 + 25 * j, false, pt, current, t + 144 + 25 * j, true);
                if (hidden != (j < 3))
                    missed++;
            }

            // An update can briefly recreate the control at a cached position.
            steps(t + 350, false, pt, Rectangle.Empty, t + 347, true);
            if (!steps(t + 410, false, pt, current, t + 380, true))
                stale++;
            for (int j = 0; j < 6; j++)
            {
                var moving = new Rectangle(900 + j * 3, 442, 113, 122);
                if (!steps(t + 450 + 20 * j, false, pt, moving, t + 449 + 20 * j, true))
                    missed++;
            }

            if (steps(t + 660, false, pt, Rectangle.Empty, t + 655, false))
                missed++;
        }

        Console.WriteLine("100 starts, first stale box exposed={0}, recreated target exposed early={1}, other errors={2}", tooEarly, stale, missed);
        return tooEarly + stale + missed == 0 ? 0 : 1;
    }
}
