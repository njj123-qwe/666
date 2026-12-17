using System;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop
{
    // Per-listener movement is measured only between confirmed samples.
    // The guest's predicted camera and the keyboard are deliberately absent.
    internal sealed class OfficeFoley
    {
        private struct Hit
        {
            private short[] wave;
            private int at;
            private double gain;
            internal bool Active { get { return wave != null; } }
            internal void Start(short[] data, double level) { wave=data; at=0; gain=level; }
            internal double Next()
            {
                if (wave == null) return 0;
                double sample = wave[at++] * gain;
                if (at == wave.Length) wave = null;
                return sample;
            }
        }

        // Force sample creation on the game thread, even if an immediate
        // push makes the wheel the first sound in a newly opened window.
        private readonly short[] wheel = FoleySounds.Wheel;
        private Hit shoe, running, clock;
        private PlanPoint listener, axle, runner;
        private int source = -1, tick, foot, hurry, cooldown;
        private bool driving, returning;
        private double stride, dash, wheelAt, wheelRate, roll, level;
        private int refresh;
        private int quiet;

        internal void Clear()
        {
            shoe = running = clock = new Hit();
            source = -1;
            foot = hurry = refresh = 0;
            wheelAt = roll = level = 0;
            quiet = 0;
        }

        internal void Clock(int second) { clock.Start(FoleySounds.Clock[second & 1],1); }

        internal void Observe(int now, int slot, PlanPoint here, bool pushing, CartBody cart, PassengerBody back,
            FloorMap map=null)
        {
            double dt = (now - tick) / (double)Round.TicksPerSecond;
            bool continuous = slot == source && dt > 0 && dt <= .24;
            roll = 0;
            if (!continuous || driving != pushing || cart.RecoveryCooldown > cooldown)
                stride = .42;
            else if (!pushing)
            {
                double distance = here.DistanceTo(listener);
                // Ignore numerical sliding at a wall and discontinuous poses.
                double speed = distance / dt;
                if (speed >= .12 && speed <= 4.51 && (stride -= distance) <= 0)
                {
                    shoe.Start(FoleySounds.Shoes[foot],1);
                    foot = (foot+1) % FoleySounds.Shoes.Length;
                    stride += 1.41;
                }
            }
            else
            {
                double speed = cart.Position.DistanceTo(axle) / dt;
                if (speed >= .12 && speed <= 5.3 && Math.Abs(cart.Speed) >= .08)
                {
                    roll = .22 + .15 * speed;
                    wheelRate = .37 + .15 * speed;
                    refresh = GameMixer.SampleRate / 7;
                }
            }

            if (!continuous || !returning || !back.Active) dash = .20;
            else
            {
                double distance = runner.DistanceTo(back.Position);
                double range = here.DistanceTo(back.Position);
                if (distance > .1 * dt && distance <= 3.61 * dt && (dash -= distance) <= 0)
                {
                    if (range < 5 && (map??OfficeLayout.Classic).Visible(here,back.Position))
                        running.Start(FoleySounds.Hurry[hurry],.86 * (1-range/5));
                    hurry ^= 1;
                    dash += .76;
                }
            }
            source = slot;
            tick = now;
            listener = here;
            axle = cart.Position;
            cooldown = cart.RecoveryCooldown;
            driving = pushing;
            runner = back.Position;
            returning = back.Active;
        }

        internal void Add(int[] bus, int count, double volume, int foreground)
        {
            if (!shoe.Active && !running.Active && !clock.Active && level == 0 && roll == 0 &&
                quiet == 0 && foreground == 0) return;
            for (int i = 0; i < count; ++i)
            {
                double sample = shoe.Next() + running.Next() + clock.Next();
                // Stop even if a guest loses its connection mid-roll. Slew
                // the gain at sample rate to avoid a click as the cart parks.
                if (refresh > 0 && --refresh == 0) roll = 0;
                level += (roll-level) * .007;
                if (level > .0001)
                {
                    int at = (int)wheelAt;
                    int next = at+1 == wheel.Length ? 0 : at+1;
                    sample += (wheel[at]+(wheelAt-at)*(wheel[next]-wheel[at])) * level;
                    wheelAt += wheelRate;
                    if (wheelAt >= wheel.Length) wheelAt -= wheel.Length;
                }
                else level = 0;
                // Skids start softly. Leave the first contact audible even
                // over full-speed wheels, then restore the floor over 100 ms.
                const int fade = GameMixer.SampleRate / 10;
                if (i < foreground) quiet = fade;
                else if (quiet > 0) --quiet;
                bus[i] += (int)(volume * (1-.90 * quiet/fade) * sample);
            }
        }
    }
}
