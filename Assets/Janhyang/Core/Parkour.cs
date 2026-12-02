using System;

namespace Janhyang
{
    internal static class Parkour
    {
        const float Gravity = 19.5f;
        public static void Reset(Fighter p)
        {
            p.VelX = p.VelZ = p.Vertical = p.PushX = p.PushZ = p.TravelPhase = 0;
            p.AirCutUntil = p.WhiffUntil = p.LinkUntil = p.AirX = p.AirZ = 0;
            p.JumpBuffer = p.CastBuffer = p.WingBuffer = p.BladeBuffer = 0;
            p.LastGround = p.LastLanding = -10;
            p.AirCutSpent = p.WallSpent = false;
            p.SeenJump = p.SeenWing = p.SeenDash = p.QueuedCast = p.QueuedWing = p.CutVictims = 0;
        }

        static bool Wall(Fighter p, int site, out Point2 normal)
        {
            normal = new Point2();
            float nearest = .68f;
            foreach (var slab in Venue.All[site].Cover)
            {
                if (p.Altitude + .18f >= slab.H)
                    continue;
                float x = p.X - Room.Clamp(p.X, slab.X - slab.W, slab.X + slab.W);
                float z = p.Z - Room.Clamp(p.Z, slab.Z - slab.D, slab.Z + slab.D);
                float d = Room.Len(x, z);
                if (site == 2)
                {
                    float nx = Math.Sign(p.X - slab.X) / slab.W, nz = Math.Sign(p.Z - slab.Z) / slab.D;
                    float projection = Math.Abs(p.X - slab.X) / slab.W + Math.Abs(p.Z - slab.Z) / slab.D - 1.4143f;
                    float mag = Room.Len(nx, nz);
                    if (mag > .01f && projection / mag > d)
                    {
                        d = projection / mag;
                        x = nx * d / mag;
                        z = nz * d / mag;
                    }
                }

                if (d < .005f || d > nearest)
                    continue;
                nearest = d;
                normal = new Point2(x / d, z / d);
            }

            return normal.X != 0 || normal.Z != 0;
        }

        public static SoundKind? VerticalStep(Fighter p, Command c, float now, float dt, int site, out bool launched, float airDurMult = 1f, float airCdMult = 1f)
        {
            launched = false;
            SoundKind? action = null;
            float ground = Room.Support(p.X, p.Z, .31f, site);
            bool grounded = p.Altitude <= ground + .018f && p.Vertical <= .01f && p.WingTier == 0;
            if (grounded)
            {
                p.LastGround = now;
                p.WallSpent = false;
                p.DoubleJumpUsed = false;
            }

            if (c.Jump != p.SeenJump)
                p.JumpBuffer = now + .115f;
            p.SeenJump = c.Jump;
            bool wingPressed = c.Wing != p.SeenWing;
            p.SeenWing = c.Wing;
            if (wingPressed && (p.WingTier > 0 || now + .16f >= p.WingReady))
            {
                if (p.Ear > 0)
                {
                    p.QueuedWing = p.Ear;
                    p.WingBuffer = Math.Max(now + .16f, p.EarAt + .16f);
                }
                else if (!p.Bot)
                {
                    p.QueuedWing = -1; // 청각 0단 즉발 천공 도약!
                    p.WingBuffer = now + .16f;
                }
            }

            if ((p.QueuedWing > 0 && p.Ear != p.QueuedWing) || (p.QueuedWing == -1 && p.Ear > 0) || now > p.WingBuffer)
                p.QueuedWing = 0;
            int oldWing = p.WingTier;
            p.WingTier = Math.Min(p.WingTier, p.EarPower);
            if (p.WingTier < 2 && now < p.AirCutUntil)
            {
                p.AirCutUntil = 0;
                p.VelX *= .42f;
                p.VelZ *= .42f;
            }

            p.WingUntil = Math.Min(p.WingUntil, p.WingAt + Powers.AirDuration(p.WingTier, p, airDurMult));
            if (p.WingTier > 0 && now >= p.WingUntil)
                p.WingTier = 0;
            if (oldWing > 0 && p.WingTier == 0)
                p.Vertical = Math.Min(p.Vertical, -3.2f);
            bool free = now >= p.BrokenUntil && now >= p.WhiffUntil && p.Windup != Strike.Dive;
            if (free && p.QueuedWing == -1 && now >= p.WingReady)
            {
                // 청각 0단 즉발 천공 도약: 공중으로 높게 도약하며 착지/공중 강습 연계!
                p.WingBase = ground;
                p.WingAt = now;
                p.WingReady = now + Powers.WingCooldown(0, p, airCdMult);
                p.QueuedWing = 0;
                p.Vertical = 9.4f;
                p.LastGround = -10;
                p.DoubleJumpUsed = false;
                launched = true;
                action = SoundKind.Lift;
            }
            else if (free && p.QueuedWing > 0 && p.EarPower == p.QueuedWing)
            {
                if (p.WingTier >= 2 && p.AirCutsLeft > 0 && now - p.WingAt >= .12f)
                {
                    var axis = Motion.DashDirection(Motion.Direction(c, p.Yaw), p.Yaw);
                    p.AirX = axis.X;
                    p.AirZ = axis.Z;
                    p.AirCutUntil = now + .26f;
                    p.AirCutsLeft--;
                    p.AirCutSpent = p.AirCutsLeft <= 0;
                    p.CutVictims = 0;
                    p.QueuedWing = 0;
                    action = SoundKind.AirCut;
                }
                else if (p.WingTier == 0 && now >= p.WingReady && (grounded || p.Altitude - ground > .035f))
                {
                    p.WingBase = ground;
                    p.WingTier = p.EarPower;
                    p.WingAt = now;
                    p.WingUntil = now + Powers.AirDuration(p.WingTier, p, airDurMult);
                    p.WingReady = now + Powers.WingCooldown(p.WingTier, p, airCdMult);
                    p.AirCutsLeft = p.WingTier == 3 ? 2 : p.WingTier == 2 ? 1 : 0;
                    p.AirCutSpent = p.AirCutsLeft <= 0;
                    p.QueuedWing = 0;
                    p.Vertical = 0;
                    p.LastGround = -10;
                    if (p.WingTier == 1)
                        p.Vertical = 8.6f;
                    launched = true;
                    action = SoundKind.Lift;
                }
            }

            if (free && p.JumpBuffer >= now && !launched && p.WingTier == 0)
            {
                if (grounded || now - p.LastGround <= .085f)
                {
                    p.Vertical = 7.45f + p.EarPower * .32f;
                    p.LastGround = -10;
                    p.JumpBuffer = 0;
                    action = SoundKind.Jump;
                }
                else if (!p.WallSpent && p.Altitude > ground + .12f)
                {
                    Point2 normal;
                    if (Wall(p, site, out normal))
                    {
                        p.Vertical = 7.65f;
                        p.PushX = normal.X * 13.8f;
                        p.PushZ = normal.Z * 13.8f;
                        p.WallSpent = true;
                        p.DoubleJumpUsed = false;
                        p.JumpBuffer = 0;
                        action = SoundKind.WallKick;
                    }
                    else if (!p.Bot && !p.DoubleJumpUsed)
                    {
                        // 오버워치 겐지식 기본 2단 점프!
                        p.Vertical = 7.75f + p.EarPower * .30f;
                        p.DoubleJumpUsed = true;
                        p.JumpBuffer = 0;
                        action = SoundKind.Jump;
                    }
                }
                else if (!p.Bot && !p.DoubleJumpUsed && p.Altitude > ground + .12f)
                {
                    p.Vertical = 7.75f + p.EarPower * .30f;
                    p.DoubleJumpUsed = true;
                    p.JumpBuffer = 0;
                    action = SoundKind.Jump;
                }
            }

            float previous = p.Altitude;
            if (now < p.DashUntil && Math.Abs(p.DashY) > .01f)
            {
                // 3D 에임 방향 질풍참 수직 상승/하강!
                p.Vertical = p.DashY * Motion.DashSpeed * .58f;
                p.Altitude += p.Vertical * dt;
            }
            else if (p.Windup == Strike.Dive)
            {
                p.Vertical = -13.2f * (Relics.Has(p, RelicId.SkyFeather) ? 1.2f : 1f);
                p.Altitude += p.Vertical * dt;
            }
            else if (p.WingTier <= 1)
            {
                if (p.Vertical > 0 || p.Altitude > ground + .001f)
                {
                    float g = p.WingTier == 1 ? Gravity * .76f : Gravity;
                    p.Vertical -= g * dt;
                    p.Altitude += p.Vertical * dt;
                }
            }
            else
            {
                float age = now - p.WingAt;
                float dur = Powers.AirDuration(p.WingTier, p, airDurMult);
                float climbInput = c.Quiet ? -1f : (p.JumpBuffer >= now ? .85f : 0f);
                float target = p.WingTier == 2
                    ? Math.Max(ground, p.WingBase + 3.4f - .65f * age / Math.Max(.1f, dur))
                    : age < .28f
                        ? Math.Max(p.WingBase + 3.55f, p.Altitude)
                        : Room.Clamp(p.Altitude + (Room.Sin(p.Pitch) * 6.8f + climbInput * 4.5f) * dt, .45f, p.WingBase + 5.6f);
                p.Altitude += Room.Clamp(target - p.Altitude, -6.5f * dt, 10.8f * dt);
                p.Vertical = (p.Altitude - previous) / dt;
            }

            float ceiling = site == Venue.Harbor ? 12.0f : site == Venue.BellCourt ? 8.2f : 3.75f;
            if (p.Altitude >= ceiling)
            {
                p.Altitude = ceiling;
                p.Vertical = Math.Min(0, p.Vertical);
            }

            if (p.Altitude <= ground + .0005f)
            {
                p.Altitude = ground;
                p.Vertical = 0;
                if (previous > ground + .001f)
                {
                    p.LastLanding = now;
                    if (!action.HasValue)
                        action = SoundKind.Land;
                }
            }

            return action;
        }

        public static void Travel(Fighter p, Point2 input, bool quiet, float now, int site, float dt)
        {
            float speed = Powers.Travel(p, quiet, now);
            bool dash = now < p.DashUntil, cut = now < p.AirCutUntil;
            bool plunge = p.Windup == Strike.Dive && p.EarPower > 0;
            if (cut || dash || plunge)
            {
                float dSpeed = p.Bot ? 13.8f : Motion.DashSpeed;
                p.VelX = cut ? p.AirX * 14.4f : dash ? p.DashX * dSpeed : Room.Sin(p.StrikeYaw) * 7.0f;
                p.VelZ = cut ? p.AirZ * 14.4f : dash ? p.DashZ * dSpeed : Room.Cos(p.StrikeYaw) * 7.0f;
            }
            else
            {
                bool inAir = p.WingTier > 0 || Math.Abs(p.Vertical) > .02f;
                float acceleration = (inAir ? 27f : 86f) * dt;
                float dx = input.X * speed - p.VelX, dz = input.Z * speed - p.VelZ;
                float length = Room.Len(dx, dz);
                float t = length < .001f ? 1 : Math.Min(1, acceleration / length);
                p.VelX += dx * t;
                p.VelZ += dz * t;
            }

            float ox = p.X, oz = p.Z;
            float dxStep = (p.VelX + p.PushX) * dt, dzStep = (p.VelZ + p.PushZ) * dt;
            int steps = Math.Max(1, (int)Math.Ceiling(Math.Max(Math.Abs(dxStep), Math.Abs(dzStep)) / .23f));
            Point2 next = new Point2(ox, oz);
            for (int i = 0; i < steps; i++)
                next = Motion.Slide(next, dxStep / steps, dzStep / steps, site, p.Altitude);
            p.X = next.X;
            p.Z = next.Z;
            float damp = (float)Math.Exp(-5.45f * dt);
            p.PushX = Math.Abs(p.X - ox) < .0001f ? 0 : p.PushX * damp;
            p.PushZ = Math.Abs(p.Z - oz) < .0001f ? 0 : p.PushZ * damp;
            if (Math.Abs(p.X - ox) < .0001f)
                p.VelX = 0;
            if (Math.Abs(p.Z - oz) < .0001f)
                p.VelZ = 0;
            p.TravelPhase += Room.Len(p.X - ox, p.Z - oz) * (quiet ? 3.35f : 1.8f);
        }
    }

    public partial class Arena
    {
        struct Push
        {
            public float X, Z;
            public bool Interrupt, Wind;
        }

        void SweepWind(Fighter flyer)
        {
            foreach (var other in State.Fighters)
            {
                if (other == null || other == flyer || !other.Alive || (flyer.CutVictims & (1 << other.Id)) != 0)
                    continue;
                float x = other.X - flyer.X, z = other.Z - flyer.Z, h = other.Altitude - flyer.Altitude;
                float along = x * flyer.AirX + z * flyer.AirZ, side = x * flyer.AirZ - z * flyer.AirX;
                if (along < -.8f || along > .61f || Math.Abs(side) > 1.04f || h > 1.0f || h < -3.95f)
                    continue;
                float length = Room.Len(Room.Len(x, z), h);
                if (length > .02f && Powers.Obstacle(flyer.X, flyer.Altitude + 1.08f, flyer.Z, x / length, h / length, z / length, length, State.Site) < length - .10f)
                    continue;
                flyer.CutVictims |= 1 << other.Id;
                float srcX = flyer.X - flyer.AirX * .72f, srcZ = flyer.Z - flyer.AirZ * .72f;
                float angle = Math.Abs(Room.Wrap(Room.Angle(srcX - other.X, srcZ - other.Z) - other.Yaw));
                if (other.GuardUntil > State.Time && angle < 1.02f)
                {
                    other.Parries++;
                    other.LastParry = State.Time;
                    other.CounterUntil = State.Time + 1.05f;
                    flyer.AirCutUntil = State.Time;
                    flyer.VelX *= .25f;
                    flyer.VelZ *= .25f;
                    Emit(other, SoundKind.Parry, other.X, other.Z);
                    return;
                }

                int raw = flyer.WingTier == 3 ? 19 : 15;
                int damage = GuardDamage(other, srcX, srcZ, raw, false);
                hits[flyer.Id, other.Id] += damage;
                flyer.Stats.WindHits++;
                if (damage == raw)
                {
                    pushes[other.Id].X += flyer.AirX * 6.4f;
                    pushes[other.Id].Z += flyer.AirZ * 6.4f;
                    pushes[other.Id].Wind = true;
                    pushes[other.Id].Interrupt = true;
                }
            }
        }

        readonly Push[] pushes = new Push[3];
        void QueuePush(Fighter caster, Fighter victim, float power, bool interrupt)
        {
            float x = victim.X - caster.X, z = victim.Z - caster.Z, d = Room.Len(x, z);
            if (d < .01f)
            {
                x = Room.Sin(caster.Yaw);
                z = Room.Cos(caster.Yaw);
                d = 1;
            }

            pushes[victim.Id].X += power * x / d;
            pushes[victim.Id].Z += power * z / d;
            pushes[victim.Id].Interrupt |= interrupt;
        }

        void ApplyPushes()
        {
            foreach (var p in State.Fighters)
            {
                if (p == null || !p.Alive)
                    continue;
                var push = pushes[p.Id];
                if (push.X == 0 && push.Z == 0)
                    continue;
                float scale = 19f / Math.Max(19f, Room.Len(push.X, push.Z));
                p.PushX = push.X * scale;
                p.PushZ = push.Z * scale;
                if (!push.Interrupt)
                    continue;
                if (p.Windup == Strike.Blade || push.Wind && p.Windup == Strike.Flame)
                {
                    p.Windup = Strike.None;
                    p.Combo = 0;
                    p.LastBlade = -10;
                }

                p.NextAttack = Math.Max(p.NextAttack, State.Time + .18f);
                Emit(p, push.Wind ? SoundKind.GustHit : SoundKind.Repel, p.X, p.Z, p.Altitude + .91f, Room.Angle(push.X, push.Z));
            }
        }
    }
}
