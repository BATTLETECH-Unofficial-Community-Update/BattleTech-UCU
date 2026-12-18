// What the launchers' link windows show while a mod pack is linked: the progress lines the linkers and Mech Painter print, and the
// little scene above the bars (a stick figure throws buckets of paint at a stick mech while Mech Painter reads the installed
// models, which takes minutes on a large pack). Toolkit-free, so the WinForms window (LinkForm.cs) and the Avalonia one
// (../mac/MacLinkWindow.cs) show the same thing: each only fills the polygons Frame returns.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace ReleaseGate
{
    /// <summary>
    /// The state of one link run, fed line by line. A progress line is "##ucu|stage|done|total|text" (total 0: no count), printed by
    /// link-mods.ps1, PackLinker and mech-painter-prep/progress.py when UCU_PROGRESS=1; any other line is the linker's own message.
    /// </summary>
    public sealed class LinkProgress
    {
        public const string EnvName = "UCU_PROGRESS";
        public const string Paint = "paint", Finished = "done";
        const string Prefix = "##ucu|";

        // Each stage's heading and the share of the whole bar behind it. Painting is nearly all of a linked pack's time.
        static readonly string[] Stages = { "check", "mods", "modtek", "saves", Paint, Finished };
        static readonly string[] Headings = { "Checking both installs", "Setting up the pack's mods", "Setting up ModTek", "Copying saves", "Mech Painter is preparing the mechs", "Done" };
        static readonly double[] From = { 0, 0.03, 0.30, 0.34, 0.38, 1, 1 };

        int _stage;
        long _done, _total;
        string _text = "";

        public string Stage { get { return Stages[_stage]; } }
        public string Heading { get { return Headings[_stage]; } }
        /// <summary>How far this stage is, 0 to 1, or -1 when it has no count.</summary>
        public double StageFraction { get { return _total > 0 ? Math.Min(1, (double)_done / _total) : -1; } }
        public double Overall { get { return From[_stage] + (From[_stage + 1] - From[_stage]) * Math.Max(0, StageFraction); } }

        public string Detail
        {
            get
            {
                if (_total <= 0) return _text == Heading ? "" : _text;
                string count = Stage == Paint ? string.Format(CultureInfo.CurrentCulture, "{0:N0} of {1:N0} models", _done, _total) : (int)(StageFraction * 100) + "%";
                return count + (_text.Length > 0 ? ": " + _text : "");
            }
        }

        public static string Line(string stage, long done, long total, string text)
        {
            return Prefix + stage + "|" + done + "|" + total + "|" + text;
        }

        public static bool IsProgress(string line) { return line.StartsWith(Prefix, StringComparison.Ordinal); }

        /// <summary>Takes a progress line. False for any other line, and for one this launcher doesn't understand.</summary>
        public bool Feed(string line)
        {
            if (!IsProgress(line)) return false;
            string[] f = line.Split(new[] { '|' }, 5);
            long done, total;
            int stage = f.Length == 5 ? Array.IndexOf(Stages, f[1]) : -1;
            if (stage < _stage || !long.TryParse(f[2], out done) || !long.TryParse(f[3], out total)) return false;
            _stage = stage;
            _done = done;
            _total = total;
            _text = f[4].Trim();
            return true;
        }
    }

    /// <summary>One filled polygon of the scene: x, y pairs in scene units, and 0xAARRGGBB.</summary>
    public struct PaintShape
    {
        public double[] Xy;
        public int Argb;
    }

    /// <summary>What both launchers ask before a mod pack is linked, under PaintScene.StopSign's picture.</summary>
    public static class SupportNotice
    {
        public const string Title = "Before you link", Yes = "I Understand", No = "Huh?";
        public const string Discord = "discord.btucu.org", Issues = "issues.btucu.org";
        public const string Text = "BTUCU supports as many major modpacks as it can. If you require support, please visit our Discord at " + Discord
            + " or report issues to " + Issues + " instead of asking the modpack maintainers. UCU supports the Battletech community modpacks -- "
            + "but they aren't in a position to troubleshoot UCU and we don't want to bother them with our support issues. "
            + "Please confirm that you understand where to get support below.";
    }

    /// <summary>The scene. Times are seconds on the window's own clock.</summary>
    public sealed class PaintScene
    {
        public const double Width = 460, Height = 190;
        const double Ground = 168, MechX = 322, MechTop = 22, ThrowerX = 92;
        // One bucket: wind up, throw, the splash, the paint running down the mech, then a look at the result.
        const double Cycle = 4.4, Release = 0.95, Hit = 1.55, Coated = 3.5;
        const int Floor = unchecked((int)0xFF2B3036), Line = unchecked((int)0xFF565E68), Metal = unchecked((int)0xFF9AA3AD), Glass = unchecked((int)0xFFBFE9F5), Person = unchecked((int)0xFFE8E4DA), Bucket = unchecked((int)0xFFC9CED4);
        static readonly int[] Paints = { unchecked((int)0xFFD8412F), unchecked((int)0xFFF0B429), unchecked((int)0xFF3C82D6), unchecked((int)0xFF45A85A), unchecked((int)0xFF9657C4) };

        readonly List<PaintShape> _out = new List<PaintShape>();
        double _paintFrom = -1, _doneAt = -1;
        // While the mech is drawn: its old colour, the new one, and how far down the new one has run.
        int _old, _new;
        double _front;

        /// <summary>Mech Painter started: the buckets fly from here on.</summary>
        public void StartPainting(double now) { if (_paintFrom < 0) _paintFrom = now; }

        /// <summary>The link finished: the mech and its painter cheer.</summary>
        public void Finish(double now) { if (_doneAt < 0) _doneAt = now; }

        public List<PaintShape> Frame(double now)
        {
            _out.Clear();
            bool done = _doneAt >= 0;
            double t = _paintFrom < 0 ? -1 : Math.Max(0, (done ? _doneAt : now) - _paintFrom);
            int coat = t < 0 ? 0 : (int)(t / Cycle);
            double u = t < 0 ? 0 : t - coat * Cycle;
            _new = Paints[coat % Paints.Length];
            _old = coat == 0 ? Metal : Paints[(coat - 1) % Paints.Length];
            double run = t < 0 ? 0 : Ease((u - Hit) / (Coated - Hit));
            if (done && t >= 0) { run = 1; u = Cycle; }
            _front = run <= 0 ? double.MinValue : MechTop - 14 + (Ground - MechTop + 30) * run;

            Box(0, 0, Width, Height, Floor);
            Box(0, Ground, Width, 2, Line);
            if (run > 0) Oval(MechX, Ground + 8, 62 * run, 6 * run, _new);
            double cheer = done ? Ease((now - _doneAt) / 0.4) : 0;
            Mech(now, cheer, t >= 0 && u > Hit && u < Hit + 0.35 && !done ? Math.Sin((u - Hit) * 40) * 3 * (1 - (u - Hit) / 0.35) : 0);
            Thrower(now, t < 0 || done ? -1 : u, cheer);
            if (t >= 0 && !done) Flight(u);
            return _out;
        }

        // ---- the stop sign ----

        /// <summary>A still picture for SupportNotice: a cartoon mech holding up a stop sign.</summary>
        public List<PaintShape> StopSign()
        {
            const int Ink = unchecked((int)0xFF15181B), Shade = unchecked((int)0xFF7C858F), Red = unchecked((int)0xFFD8412F), White = unchecked((int)0xFFF4F4F2), Wood = unchecked((int)0xFFB98A4E);
            const double x = 150, signX = 316, signY = 68, signR = 58;
            _out.Clear();
            Box(0, 0, Width, Height, Floor);
            Box(0, Ground, Width, 2, Line);
            Oval(x, Ground + 7, 62, 5, Ink);

            // Each piece is drawn over a slightly wider dark one, which gives the cartoon outline.
            Action<double, double, double, double, double, int> limb = (x1, y1, x2, y2, w, argb) =>
            {
                Poly(Ink, Bar(x1, y1, x2, y2, w + 5));
                Oval(x1, y1, w / 2 + 2.5, w / 2 + 2.5, Ink);
                Oval(x2, y2, w / 2 + 2.5, w / 2 + 2.5, Ink);
                Poly(argb, Bar(x1, y1, x2, y2, w));
                Oval(x1, y1, w / 2, w / 2, argb);
                Oval(x2, y2, w / 2, w / 2, argb);
            };
            Action<double, double, double, double, int> plate = (left, up, w, h, argb) =>
            {
                Box(left - 2.5, up - 2.5, w + 5, h + 5, Ink);
                Box(left, up, w, h, argb);
            };

            foreach (int side in new[] { -1, 1 })
            {
                double hipX = x + side * 15, kneeX = x + side * 34, footX = x + side * 31;
                limb(hipX, 112, kneeX, 135, 11, Shade);
                limb(kneeX, 135, footX, 157, 10, Metal);
                plate(footX - 16, 158, 32, 10, Metal);
            }
            plate(x - 20, 101, 40, 15, Shade);
            plate(x - 30, 58, 60, 45, Metal);
            plate(x - 9, 82, 18, 12, Shade);

            // The near arm: a gun barrel, at rest.
            limb(x - 40, 66, x - 56, 94, 11, Shade);
            limb(x - 56, 94, x - 52, 122, 15, Metal);
            Oval(x - 52, 126, 6, 4, Ink);

            // Shoulders: an armour block and a missile pod.
            plate(x - 50, 52, 22, 24, Metal);
            plate(x + 28, 46, 24, 28, Metal);
            for (int i = 0; i < 4; i++) Oval(x + 35 + i % 2 * 11, 54 + i / 2 * 12, 3.5, 3.5, Ink);

            // The head, with two cartoon eyes and a frown.
            limb(x + 13, 34, x + 22, 14, 2, Metal);
            Oval(x + 22, 13, 4, 4, Red);
            plate(x - 21, 28, 42, 32, Metal);
            Oval(x - 8, 41, 7.5, 8.5, White);
            Oval(x + 10, 41, 7.5, 8.5, White);
            Oval(x - 5, 43, 3.2, 3.8, Ink);
            Oval(x + 13, 43, 3.2, 3.8, Ink);
            Poly(Ink, Bar(x - 17, 30, x - 1, 35, 3.5));
            Poly(Ink, Bar(x + 19, 30, x + 3, 35, 3.5));
            Poly(Ink, Bar(x - 8, 55, x + 1, 52, 2.5));
            Poly(Ink, Bar(x + 1, 52, x + 10, 55, 2.5));

            // The sign on its post, then the arm that holds it.
            limb(signX, signY + signR - 6, signX, Ground - 3, 6, Wood);
            Action<double, int> octagon = (r, argb) =>
            {
                var p = new double[16];
                for (int i = 0; i < 8; i++)
                {
                    double a = Math.PI / 8 + i * Math.PI / 4;
                    p[2 * i] = signX + r * Math.Cos(a);
                    p[2 * i + 1] = signY + r * Math.Sin(a);
                }
                Poly(argb, p);
            };
            octagon(signR + 4, Ink);
            octagon(signR, White);
            octagon(signR - 5, Red);

            // STOP, in strokes, so both launchers draw the same letters without a font.
            Action<double[]> stroke = p =>
            {
                for (int i = 0; i + 3 < p.Length; i += 2)
                {
                    Poly(White, Bar(p[i], p[i + 1], p[i + 2], p[i + 3], 5));
                    Oval(p[i], p[i + 1], 2.5, 2.5, White);
                    Oval(p[i + 2], p[i + 3], 2.5, 2.5, White);
                }
            };
            double top = signY - 14, mid = signY, low = signY + 14, at = signX - 40;
            stroke(new[] { at + 14, top, at, top, at, mid, at + 14, mid, at + 14, low, at, low });    // S
            at += 22;
            stroke(new[] { at, top, at + 14, top });                                                  // T
            stroke(new[] { at + 7, top, at + 7, low });
            at += 22;
            stroke(new[] { at, top, at + 14, top, at + 14, low, at, low, at, top });                  // O
            at += 22;
            stroke(new[] { at, low, at, top, at + 14, top, at + 14, mid, at, mid });                  // P

            limb(x + 46, 70, x + 94, 112, 12, Shade);
            limb(x + 94, 112, signX - 2, 140, 14, Metal);
            plate(signX - 10, 132, 20, 17, Shade);
            return _out;
        }

        // ---- the mech ----

        void Mech(double now, double cheer, double shake)
        {
            double x = MechX + shake, bob = Math.Sin(now * 2.2) * 1.6 - cheer * 3, hip = 104 + bob;
            foreach (int side in new[] { -1, 1 })
            {
                double foot = x + side * 30, knee = x + side * 34 + 7, kneeY = 134 + bob / 2;
                Limb(x + side * 13, hip, knee, kneeY, 9);
                Limb(knee, kneeY, foot, Ground - 5, 8);
                Part(foot - 15, Ground - 7, foot + 11, Ground - 7, foot + 14, Ground, foot - 18, Ground);
            }
            Part(x - 19, hip - 5, x + 19, hip - 5, x + 14, hip + 8, x - 14, hip + 8);
            // Arms: gun barrels that point at the painter, and go up when the job is done.
            foreach (int side in new[] { -1, 1 })
            {
                double sx = x + side * 33, sy = 58 + bob, up = cheer * 1.0;
                double ex = sx + side * (10 + 6 * up), ey = sy + 24 - 44 * up;
                Limb(sx, sy, ex, ey, 8);
                Limb(ex, ey, ex - 26 * (1 - up) + side * 4 * up, ey + 6 - 34 * up, 11);
            }
            Part(x - 30, 44 + bob, x + 30, 44 + bob, x + 20, hip - 3, x - 20, hip - 3);
            Part(x - 40, 40 + bob, x - 22, 40 + bob, x - 22, 62 + bob, x - 40, 62 + bob);
            Part(x + 22, 34 + bob, x + 44, 34 + bob, x + 44, 60 + bob, x + 22, 60 + bob);
            Part(x - 13, 28 + bob, x + 11, 28 + bob, x + 14, 46 + bob, x - 17, 46 + bob);
            Limb(x + 8, 30 + bob, x + 13, MechTop - 8 + bob, 2);
            // What paint never covers: the cockpit glass and the missile tubes.
            Poly(Glass, x - 13, 33 + bob, x + 1, 33 + bob, x - 1, 40 + bob, x - 15, 40 + bob);
            for (int i = 0; i < 4; i++) Oval(x + 28 + i % 2 * 10, 42 + i / 2 * 10 + bob, 3, 3, Floor);
        }

        void Limb(double x1, double y1, double x2, double y2, double w) { Part(Bar(x1, y1, x2, y2, w)); }

        /// <summary>A convex piece of the mech: its old colour, with the new coat over what the paint has reached.</summary>
        void Part(params double[] p)
        {
            Poly(_old, p);
            double edge = _front + 7 * Math.Sin((p[0] + p[2]) * 0.21);   // each piece a little ahead or behind, so the edge drips
            double[] wet = Above(p, edge);
            if (wet.Length >= 6) Poly(_new, wet);
        }

        /// <summary>The part of a convex polygon with y at or above (on screen) the line.</summary>
        static double[] Above(double[] p, double line)
        {
            var r = new List<double>();
            for (int i = 0; i < p.Length; i += 2)
            {
                int j = (i + 2) % p.Length;
                if (p[i + 1] <= line) { r.Add(p[i]); r.Add(p[i + 1]); }
                if (p[i + 1] <= line != p[j + 1] <= line)
                {
                    r.Add(p[i] + (p[j] - p[i]) * (line - p[i + 1]) / (p[j + 1] - p[i + 1]));
                    r.Add(line);
                }
            }
            return r.ToArray();
        }

        // ---- the painter ----

        /// <summary>The throwing arm's angle: at rest low in front, back behind, then over and forward.</summary>
        static double ArmAngle(double u)
        {
            const double rest = 0.95, back = 2.75, forward = -0.75;   // radians, clockwise from pointing at the mech
            if (u < 0) return rest;
            if (u < 0.65) return rest + (back - rest) * Ease(u / 0.65);
            if (u < Release + 0.1) return back + (forward - back) * Ease((u - 0.65) / (Release + 0.1 - 0.65));
            return forward + (rest - forward) * Ease((u - 2.2) / 0.8);
        }

        void Thrower(double now, double u, double cheer)
        {
            double jump = cheer * Math.Abs(Math.Sin(now * 6)) * 7, x = ThrowerX, y = Ground - jump;
            double lean = u < 0 ? 0 : -6 * Pulse(u, 0.1, 0.8) + 8 * Pulse(u, 0.75, 1.7);
            double hipY = y - 26, neckX = x + lean, neckY = y - 54;
            Poly(Person, Bar(x, hipY, x - 10, y, 3.5));
            Poly(Person, Bar(x, hipY, x + 11, y, 3.5));
            Poly(Person, Bar(x, hipY, neckX, neckY, 3.5));
            Oval(neckX + 1, neckY - 9, 8, 8, Person);
            double a = ArmAngle(u) * (1 - cheer) - 1.2 * cheer;
            double hx = neckX + 24 * Math.Cos(a), hy = neckY + 5 + 24 * Math.Sin(a);
            Poly(Person, Bar(neckX, neckY + 5, neckX - 14 + 2 * cheer, neckY + 20 - 36 * cheer, 3.5));
            Poly(Person, Bar(neckX, neckY + 5, hx, hy, 3.5));
            // The bucket hangs while it is at rest and follows the arm through the throw; its mouth shows paint until it leaves.
            double swing = u < 0 || cheer > 0 ? 0 : Pulse(u, 0.1, 1.9), bx = Math.Cos(a) * swing, by = Math.Sin(a) * swing + (1 - swing);
            double len = Math.Sqrt(bx * bx + by * by);
            if (len < 0.01) { bx = 0; by = 1; } else { bx /= len; by /= len; }
            double nx = -by, ny = bx;
            // The mouth (wider) faces up at rest and outward in the throw.
            double mouth = swing > 0.5 ? 17 : 3, foot = swing > 0.5 ? 1 : 18;
            Poly(Bucket, hx + bx * mouth + nx * 9, hy + by * mouth + ny * 9, hx + bx * mouth - nx * 9, hy + by * mouth - ny * 9,
                hx + bx * foot - nx * 6, hy + by * foot - ny * 6, hx + bx * foot + nx * 6, hy + by * foot + ny * 6);
            bool full = u < Release || u > 2.6;
            if (full) Poly(u > 2.6 && u >= 0 ? Paints[(Array.IndexOf(Paints, _new) + 1) % Paints.Length] : _new,
                Bar(hx + bx * mouth + nx * 8, hy + by * mouth + ny * 8, hx + bx * mouth - nx * 8, hy + by * mouth - ny * 8, 4));
        }

        /// <summary>The paint in the air, and the drops off the mech where it lands.</summary>
        void Flight(double u)
        {
            double fromX = ThrowerX + 40, fromY = Ground - 72;
            for (int i = 0; i < 14; i++)
            {
                double f = (u - Release - i * 0.018) / (Hit - Release);
                if (f <= 0 || f >= 1) continue;
                double toX = MechX - 24 + i * 7 % 30, toY = 34 + i * 23 % 52;
                double r = 8.5 - i * 0.42;
                Oval(fromX + (toX - fromX) * f, fromY + (toY - fromY) * f - 46 * 4 * f * (1 - f), r * 1.25, r, _new);
            }
            double s = u - Hit;
            if (s <= 0 || s >= 0.8) return;
            for (int i = 0; i < 16; i++)
            {
                double a = -Math.PI * (0.05 + 0.9 * i / 15), v = 70 + i * 37 % 60;
                double y = 58 + v * Math.Sin(a) * s + 260 * s * s;
                if (y < Ground) Oval(MechX - 12 + v * 1.3 * Math.Cos(a) * s, y, 3.4 * (1 - s), 3.4 * (1 - s), _new);
            }
        }

        // ---- geometry ----

        static double Ease(double f) { f = f < 0 ? 0 : f > 1 ? 1 : f; return f * f * (3 - 2 * f); }
        /// <summary>0 outside from..to, 1 in the middle of it.</summary>
        static double Pulse(double u, double from, double to) { return Ease((u - from) / 0.25) * Ease((to - u) / 0.25); }

        static double[] Bar(double x1, double y1, double x2, double y2, double w)
        {
            double dx = x2 - x1, dy = y2 - y1, k = w / 2 / Math.Max(0.001, Math.Sqrt(dx * dx + dy * dy)), nx = -dy * k, ny = dx * k;
            return new[] { x1 + nx, y1 + ny, x2 + nx, y2 + ny, x2 - nx, y2 - ny, x1 - nx, y1 - ny };
        }

        void Box(double x, double y, double w, double h, int argb) { Poly(argb, x, y, x + w, y, x + w, y + h, x, y + h); }

        void Oval(double x, double y, double rx, double ry, int argb)
        {
            var p = new double[36];
            for (int i = 0; i < 18; i++) { p[2 * i] = x + rx * Math.Cos(i * Math.PI / 9); p[2 * i + 1] = y + ry * Math.Sin(i * Math.PI / 9); }
            Poly(argb, p);
        }

        void Poly(int argb, params double[] p) { _out.Add(new PaintShape { Xy = p, Argb = argb }); }
    }
}
