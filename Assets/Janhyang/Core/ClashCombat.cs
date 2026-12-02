using System;

namespace Janhyang
{
    public partial class Arena
    {
        struct BoltPath
        {
            public Fireball Bolt;
            public Fighter Target;
            public float Speed, Distance, Lifetime;
            public bool Stops;
        }

        readonly BoltPath[] paths = new BoltPath[12];
        bool RequestAirburst(Fighter caster)
        {
            if (caster.SightPower != 3)
                return false;
            foreach (var bolt in State.Flames)
                if (bolt.Owner == caster.Id && bolt.Tier == 3 && !bolt.Returned && bolt.Left < Powers.Range[3] - .5f)
                {
                    bolt.BurstRequested = true;
                    return true;
                }

            return false;
        }

        static bool CanSustain(Fighter owner, Fireball bolt)
        {
            if (owner == null) return false;
            if (bolt.Returned) return !bolt.WindPowered || owner.EarPower >= 2;
            return owner.SightPower >= bolt.Tier;
        }

        BoltPath TraceBolt(Fireball bolt, float dt)
        {
            float speed = (float)Math.Sqrt(bolt.VX * bolt.VX + bolt.VY * bolt.VY + bolt.VZ * bolt.VZ);
            if (speed < .1f) speed = Powers.BoltSpeed(bolt.Tier);
            float dx = bolt.VX / speed, dy = bolt.VY / speed, dz = bolt.VZ / speed;
            float reach = Math.Min(speed * dt, bolt.Left);
            float wall = Powers.Obstacle(bolt.X, bolt.Y, bolt.Z, dx, dy, dz, reach, State.Site);
            var path = new BoltPath
            {
                Bolt = bolt,
                Speed = speed,
                Distance = wall,
                Stops = wall < reach - .00001f || bolt.Left <= reach + .00001f
            };
            foreach (var q in State.Fighters)
            {
                if (q == null || q.Id == bolt.Owner || !q.Alive)
                    continue;
                float rx = bolt.X - q.X, rz = bolt.Z - q.Z;
                float v = dx * dx + dz * dz, dot = rx * dx + rz * dz, radius = bolt.Tier == 3 ? .62f : .53f;
                float c = rx * rx + rz * rz - radius * radius;
                float lo = 0, hi = path.Distance;
                if (v < .00001f)
                {
                    if (c > 0)
                        continue;
                }
                else
                {
                    float discriminant = dot * dot - v * c;
                    if (discriminant < 0)
                        continue;
                    float root = (float)Math.Sqrt(discriminant);
                    lo = Math.Max(0, (-dot - root) / v);
                    hi = Math.Min(hi, (-dot + root) / v);
                }

                if (lo > hi || !Room.Slab(bolt.Y, dy, q.Altitude - .05f, q.Altitude + 2.01f, ref lo, ref hi))
                    continue;
                float hx = bolt.X + dx * lo, hz = bolt.Z + dz * lo, hy = bolt.Y + dy * lo;
                float toX = q.X - hx, toZ = q.Z - hz, toY = Room.Clamp(hy, q.Altitude + .04f, q.Altitude + 1.90f) - hy;
                float length = (float)Math.Sqrt(toX * toX + toY * toY + toZ * toZ);
                if (length > .01f && Powers.Obstacle(hx, hy, hz, toX / length, toY / length, toZ / length, length, State.Site) < length - .012f)
                    continue;
                path.Target = q;
                path.Distance = lo;
                path.Stops = true;
            }

            path.Lifetime = path.Distance / speed;
            return path;
        }

        float ClashTime(BoltPath first, BoltPath second, float dt)
        {
            var a = first.Bolt;
            var b = second.Bolt;
            if (a.Owner == b.Owner)
                return float.PositiveInfinity;
            float x = a.X - b.X, y = a.Y - b.Y, z = a.Z - b.Z, dx = a.VX - b.VX, dy = a.VY - b.VY, dz = a.VZ - b.VZ;
            float vv = dx * dx + dy * dy + dz * dz, dot = x * dx + y * dy + z * dz;
            const float radius = .49f;
            float c = x * x + y * y + z * z - radius * radius;
            if (vv < .00001f || dot >= 0 && c > 0)
                return float.PositiveInfinity;
            float disc = dot * dot - vv * c;
            if (disc < 0)
                return float.PositiveInfinity;
            float at = c <= 0 ? 0 : (-dot - (float)Math.Sqrt(disc)) / vv;
            if (at < 0 || at > dt || (first.Stops && at >= first.Lifetime - .00001f) || (second.Stops && at >= second.Lifetime - .00001f))
                return float.PositiveInfinity;
            float gapX = x + at * dx, gapY = y + at * dy, gapZ = z + at * dz;
            float gap = (float)Math.Sqrt(gapX * gapX + gapY * gapY + gapZ * gapZ);
            if (gap > .001f && Powers.Obstacle(b.X + b.VX * at, b.Y + b.VY * at, b.Z + b.VZ * at, gapX / gap, gapY / gap, gapZ / gap, gap, State.Site) < gap - .01f)
                return float.PositiveInfinity;
            return at;
        }

        bool TryClash(int count, float dt)
        {
            float firstTime = float.PositiveInfinity;
            int left = -1, right = -1;
            for (int i = 0; i < count; i++)
                for (int j = i + 1; j < count; j++)
                {
                    float at = ClashTime(paths[i], paths[j], dt);
                    if (at < firstTime)
                    {
                        firstTime = at;
                        left = i;
                        right = j;
                    }
                }

            if (left < 0)
                return false;
            var a = paths[left].Bolt;
            var b = paths[right].Bolt;
            var cue = Emit(State.Fighters[a.Owner], SoundKind.BoltClash, (a.X + b.X + (a.VX + b.VX) * firstTime) * .5f, (a.Z + b.Z + (a.VZ + b.VZ) * firstTime) * .5f, (a.Y + b.Y + (a.VY + b.VY) * firstTime) * .5f);
            cue.Variant = Math.Max(a.Tier, b.Tier);
            State.Fighters[a.Owner].Stats.Clashes++;
            State.Fighters[b.Owner].Stats.Clashes++;
            if (!State.Fighters[a.Owner].Bot) AwardStyle(State.Fighters[a.Owner], 240, "화염 상쇄!", 0xFFD984);
            if (!State.Fighters[b.Owner].Bot) AwardStyle(State.Fighters[b.Owner], 240, "화염 상쇄!", 0xFFD984);
            State.Flames.Remove(a);
            State.Flames.Remove(b);
            return true;
        }

        bool TryReturn(Fireball bolt, Fighter defender)
        {
            if (defender == null || defender.Weapon != 0 || defender.GuardUntil <= State.Time || Math.Abs(Room.Wrap(Room.Angle(-bolt.VX, -bolt.VZ) - defender.Yaw)) > 1.15f)
                return false;
            defender.Parries++;
            defender.LastParry = State.Time;
            defender.ParryHintKind = 0;
            defender.ParryHintUntil = 0;
            defender.CounterUntil = State.Time + 1.45f;
            defender.GuardUntil = State.Time;
            defender.GuardReady = State.Time; // 투사체 패링 성공 시 패링 쿨타임 즉시 초기화!
            if (!defender.Bot && defender.UltUntil <= State.Time)
                defender.UltCharge = Math.Min(100f, defender.UltCharge + 14f);
            int pHeal = (defender.Bot ? 0 : 8 + Meta.ParryHeal) + (Relics.Has(defender, RelicId.GaleRiposte) ? 18 : 0);
            if (pHeal > 0) defender.Hp = Math.Min(defender.MaxHp, defender.Hp + pHeal);
            bool canDeflect = !bolt.Returned && (defender.EarPower >= 2 || (!defender.Bot && (State.Rule == Rule.Gauntlet || State.Rule == Rule.Endless || State.Rule == Rule.Duel)));
            if (!canDeflect)
            {
                Emit(defender, SoundKind.Parry, defender.X, defender.Z);
                if (!defender.Bot) { TriggerHitstop(.060f); AwardStyle(defender, 200, Loc.T("화염 패리", "FLAME PARRY"), 0x9DEFE2); }
                State.Flames.Remove(bolt);
                return true;
            }

            float dx = Room.Sin(defender.Yaw) * Room.Cos(defender.Pitch), dz = Room.Cos(defender.Yaw) * Room.Cos(defender.Pitch), dy = Room.Sin(defender.Pitch);
            bolt.Owner = defender.Id;
            bolt.Returned = true;
            bolt.WindPowered = defender.EarPower >= 2;
            bolt.Left = Powers.Range[bolt.Tier];
            bolt.BurstRequested = false;
            float speed = Powers.BoltSpeed(bolt.Tier, defender) * (bolt.WindPowered ? 1.32f : 1.18f);
            bolt.VX = dx * speed;
            bolt.VY = dy * speed;
            bolt.VZ = dz * speed;
            defender.Stats.Returns++;
            if (!defender.Bot) { TriggerHitstop(.075f); AwardStyle(defender, 350, Loc.T("튕겨내기 반사! · 쿨 초기화", "DEFLECT RETURN! · RESET"), 0x7FF2E3); }
            var cue = Emit(defender, SoundKind.WindReturn, bolt.X, bolt.Z, bolt.Y, defender.Yaw);
            cue.Variant = bolt.Tier;
            return true;
        }

        void EndBolt(Fireball b, Fighter victim, bool manual)
        {
            Fighter owner = State.Fighters[b.Owner];
            float speed = (float)Math.Sqrt(b.VX * b.VX + b.VY * b.VY + b.VZ * b.VZ);
            if (speed < .1f) speed = Powers.BoltSpeed(b.Tier, owner);
            float dx = b.VX / speed, dy = b.VY / speed, dz = b.VZ / speed;
            if (!manual && TryReturn(b, victim))
                return;
            var cue = Emit(owner, manual ? SoundKind.Airburst : SoundKind.FireImpact, b.X, b.Z, b.Y);
            cue.Variant = b.Tier;
            bool scored = false;
            float blastRadius = 3.2f * (Relics.Has(owner, RelicId.SolarCore) ? 1.35f : 1f);
            foreach (var q in State.Fighters)
            {
                if (q == null || !q.Alive || q == owner || q != victim && b.Tier != 3)
                    continue;
                float x = q.X - b.X, z = q.Z - b.Z, h = q.Altitude + 1 - b.Y, d = (float)Math.Sqrt(x * x + z * z + h * h);
                if (q != victim && (d > blastRadius || d > .01f && Powers.Obstacle(b.X - dx * .055f, b.Y - dy * .055f, b.Z - dz * .055f, x / d, h / d, z / d, d, State.Site) < d - .12f))
                    continue;
                float dmgF = (q == victim ? Powers.FireDamage[b.Tier] : (int)(68 - 32 * d / blastRadius)) * (owner.Bot ? 1f : Meta.FireMult);
                if (Relics.Has(owner, RelicId.EmberBlade)) dmgF *= 1.30f;
                if (b.Returned) dmgF *= Relics.Has(owner, RelicId.GaleRiposte) ? 1.95f : 1.55f;
                if (owner.WingTier > 0) dmgF *= 1.20f;
                if (Relics.Has(q, RelicId.WindShield) && q.WingTier > 0) dmgF *= .55f;
                if (owner.Bot && (State.Rule == Rule.Gauntlet || State.Rule == Rule.Endless)) dmgF *= AscensionEnemyDmgMult();
                int damage = Math.Max(1, (int)Math.Ceiling(dmgF));
                bool hitTarget = FlameHit(owner, q, b.Returned ? 3 : b.Tier, b.X - dx * .75f, b.Z - dz * .75f, damage);
                if (hitTarget && b.Returned)
                {
                    q.StunUntil = Math.Max(q.StunUntil, State.Time + .95f);
                    QueuePush(owner, q, 14f, true);
                }
                scored |= hitTarget;
            }

            if (manual)
                owner.Stats.Airbursts++;
            if (scored)
            {
                if (!owner.Bot) TriggerHitstop(b.Returned ? .105f : .055f);
                if (b.Returned)
                {
                    owner.Stats.ReturnHits++;
                    owner.LastReturnHit = State.Time;
                    owner.LastContactHeavy = true;
                    if (!owner.Bot)
                    {
                        // 역풍 반사 적중 특대 5중 보상: +750 스타일/콤보 · 궁극기 +25% · HP +18 · 전 스킬 쿨 초기화 · 슬로우모션+범종 공명!
                        MarkRunAchieve(AchieveId.WindReturner);
                        if (owner.UltUntil <= State.Time)
                            owner.UltCharge = Math.Min(100f, owner.UltCharge + 25f);
                        owner.Hp = Math.Min(owner.MaxHp, owner.Hp + 18);
                        owner.DashReady = owner.FlameReady = owner.GuardReady = owner.PulseReady = State.Time;
                        owner.LastDashReset = State.Time;
                        State.StyleCombo += 2;
                        State.SlowmoUntil = State.Time + .28f;
                        Emit(owner, SoundKind.BellToll, b.X, b.Z, b.Y + .5f);
                        Emit(owner, SoundKind.BossPulse, b.X, b.Z, b.Y);
                        AwardStyle(owner, 750, Loc.T("✦ 역풍 반사 직격! · 전 스킬 초기화", "✦ WIND RETURN HIT! · ALL RESET"), 0x7CF7E8);
                    }
                }
                else
                {
                    owner.Stats.Contacts[b.Tier]++;
                    if (!owner.Bot)
                    {
                        if (manual) AwardStyle(owner, 320, "공중 기폭 명중!", 0xFFB85C);
                        else if (b.Tier == 3) AwardStyle(owner, 400, "암전 폭발 직격!", 0xFF6B4A);
                        else AwardStyle(owner, 180, "화염탄 적중", 0xFF9852);
                    }
                }
            }

            State.Flames.Remove(b);
        }

        void FlyFlames(float dt)
        {
            for (int i = State.Flames.Count - 1; i >= 0; i--)
            {
                var b = State.Flames[i];
                if (!CanSustain(State.Fighters[b.Owner], b))
                    State.Flames.RemoveAt(i);
                else if (b.BurstRequested)
                    EndBolt(b, null, true);
            }

            int count;
            do
            {
                count = State.Flames.Count;
                for (int i = 0; i < count; i++)
                    paths[i] = TraceBolt(State.Flames[i], dt);
            }
            while (count > 1 && TryClash(count, dt));
            for (int i = 0; i < count; i++)
            {
                var path = paths[i];
                var b = path.Bolt;
                b.X += b.VX * path.Lifetime;
                b.Y += b.VY * path.Lifetime;
                b.Z += b.VZ * path.Lifetime;
                b.Left -= path.Distance;
                if (path.Stops)
                    EndBolt(b, path.Target, false);
                else if (b.Tier == 3 && !b.Returned && State.Time >= b.NextBeat)
                {
                    b.NextBeat = State.Time + .32f;
                    Emit(State.Fighters[b.Owner], SoundKind.EmberBeat, b.X, b.Z, b.Y);
                }
            }
        }
    }
}
