using System;
using System.Drawing;

class DragTests
{
    static Rectangle At(int x)
    {
        return new Rectangle(x, 90, 112, 122);
    }

    static void Check(bool b, string s)
    {
        if (!b)
            throw new Exception(s);
    }

    static Life life = new Life(42);
    static int Scene(DragGate g, long t, bool down, int x, int pointerX, bool working)
    {
        bool hide = g.Step(t, down, new Point(pointerX, 120), At(x), t - 1, true);
        return life.Step(t, g.ResumedAt, working, hide, false);
    }

    static void GroomTests()
    {
        int total = 0;
        foreach (int duration in Motion.Times)
            total += duration;
        Check(total == Motion.TidyMs, "timing");
        for (int scenario = 0; scenario < 4; scenario++)
        {
            bool working = (scenario & 1) != 0, endWork = (scenario & 2) != 0;
            var g = new DragGate();
            for (int t = 10; t <= 150; t += 20)
                Scene(g, t, false, 300, 330, working);
            Check(g.ResumedAt < 0, "startup cannot trigger grooming");
            Scene(g, 180, true, 300, 330, working);
            Scene(g, 205, false, 300, 330, working);
            Check(g.ResumedAt < 0 && !g.Hidden, "ordinary click");
            Scene(g, 500, true, 300, 330, working);
            Check(Scene(g, 516, true, 300, 342, working) == -1, "immediate hide");
            Check(Scene(g, 600, true, 490, 520, working) == -1, "held hidden");
            Check(Scene(g, 700, false, 490, 520, working) == -1, "release hidden");
            for (int t = 720; t <= 820; t += 20)
                Check(Scene(g, t, false, 490 + (t - 700) / 10, 520, working) == -1, "sliding");
            for (int t = 840; t <= 860; t += 20)
                Check(Scene(g, t, false, 502, 520, working) == -1, "stability");
            Check(Scene(g, 880, false, 502, 520, working) == 6, "release starts first frame");
            for (int dt = 0; dt < Motion.TidyMs; dt += 10)
            {
                int pose = Scene(g, 880 + dt, false, 502, 520, dt < 480 ? working : endWork);
                Check(pose >= 6 && pose <= 14, "no laptop mid-tidy");
            }

            int t0 = 880 + Motion.TidyMs;
            Check(Scene(g, t0, false, 502, 520, endWork) == (endWork ? 15 : -1), "correct exit");
            Check(Scene(g, t0 + Motion.SitMs, false, 502, 520, endWork) == (endWork ? 0 : -1), "typing loop or idle");
            Scene(g, 3120, false, 540, 550, endWork);
            for (int t = 3140; t <= 3180; t += 20)
                Scene(g, t, false, 540, 550, endWork);
            Check(g.ResumedAt < 0, "non-user movement");
            Scene(g, 3200, true, 540, 550, working);
            Scene(g, 3230, false, 540, 550, working);
            for (int t = 3270; t <= 3350; t += 20)
                Scene(g, t, false, 570, 590, working);
            Check(g.ResumedAt > 3200, "fast release with delayed UIA");
            Scene(g, 3400, true, 570, 590, working);
            Check(Scene(g, 3450, true, 645, 665, working) == -1 && g.ResumedAt < 0, "regrab cancels");
            Scene(g, 3460, false, 645, 665, working);
            for (int t = 3480; t <= 3560; t += 20)
                Scene(g, t, false, 645, 665, working);
            Check(g.ResumedAt >= 3540, "restart only on new landing");
        }

        Console.WriteLine("PASS grooming idle/work and both mid-action transitions, quick release, re-grab and click");
    }

    static void Main()
    {
        GroomTests();
        var g = new DragGate();
        var a = At(300);
        var p = new Point(337, 136);
        Check(g.Step(0, false, p, a, 0), "startup hidden");
        Check(g.Step(20, false, p, a, 12), "first fresh reading");
        Check(g.Step(45, false, p, a, 36), "second fresh reading");
        Check(!g.Step(74, false, p, a, 71), "stable initial position");
        Check(!g.Step(80, true, p, a, 71), "click");
        Check(!g.Step(90, false, p, a, 71), "click release");
        Check(!g.Step(100, true, p, a, 71), "new press");
        Check(g.Step(110, true, new Point(341, 136), a, 71), "hide before UIA catches up");
        Check(g.Step(160, true, new Point(571, 136), At(445), 145), "head changes");
        Check(g.Step(1990, true, new Point(571, 136), At(534), 1980), "held still");
        Check(g.Step(2000, false, p, At(534), 1980), "release");
        Check(g.Step(2070, false, p, At(534), 1998), "old sample cannot reopen");
        for (int i = 0; i < 35; i++)
            Check(g.Step(2080 + 20 * i, false, p, At(536 + i), 2079 + 20 * i), "inertia");
        Check(g.Step(2780, false, p, At(570), 2778), "not stable");
        Check(g.Step(2800, false, p, At(570), 2798), "two frames");
        Check(!g.Step(2820, false, p, At(570), 2818), "resume stable");
        Check(!g.Step(2830, true, p, At(570), 2825), "other window click");
        Check(!g.Step(2850, true, new Point(25, 40), At(570), 2849), "other window drag");
        Check(!g.Step(2855, false, p, At(570), 2854), "other window released");
        Check(g.Step(2860, false, p, At(605), 2859), "position change without input");
        Check(g.Step(2900, true, new Point(623, 121), At(605), 2890) && g.Held, "regrab");
        Check(g.Step(2910, false, p, At(605), 2890), "release again");
        Check(g.Step(3200, false, p, Rectangle.Empty, 3180), "no stale frame");
        for (int i = 0; i < 4; i++)
            Check(g.Step(3600 + i * 20, false, p, At(-1400), 3590 + i * 20) == (i < 3), "negative monitor");
        Check(!g.Step(4000, true, p, Rectangle.Empty, 3990, false), "idle drag");
        Check(g.Step(4010, true, p, a, 4005, true) && g.Held, "work begins while already held");
        Check(!g.Step(4020, true, p, Rectangle.Empty, 4015, false) && !g.Hidden, "finish while held");
        Check(!g.Step(4040, false, p, Rectangle.Empty, 4035, false) && !g.Settling, "release without work");
        Check(g.Step(4050, false, p, a, 4045, true), "new task rechecks position");
        g.Step(4060, true, p, a, 4045);
        Check(g.Step(4070, true, new Point(340, 136), a, 4045), "second drag");
        Check(g.Step(4080, false, p, a, 4045) && g.Settling, "second release");
        Check(!g.Step(4090, false, p, Rectangle.Empty, 4085, false) && !g.Settling, "completed during landing");
        Console.WriteLine("PASS clicks, drag, hold, lag, inertia, regrab, monitors and task start/finish mid-drag");
    }
}
