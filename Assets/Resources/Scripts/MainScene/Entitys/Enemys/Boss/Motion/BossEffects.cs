using UnityEngine;

internal sealed partial class BossMotion
{
    private static readonly string[] Crowns = { "Crown1", "Crown2", "Crown3", "Crown4", "Crown5" };
    private static readonly string[] RockGlows = { "RockGlow0", "RockGlow1", "RockGlow2", "RockGlow3" };
    private static readonly string[] Flames = FlameNames();
    private static readonly Vector2 Chest = new(0, -55);

    private static string[] FlameNames()
    {
        var names = new string[21];
        for (int i = 0; i < names.Length; i++) names[i] = "Fire/Flame" + i;
        return names;
    }

    private void DrawMarks()
    {
        float pulse = .5f + .5f * Mathf.Sin(7 * _clock);
        foreach (var mark in _trail)
        {
            if (!mark.Mark || !mark.Cell) continue;
            var point = At(mark.Cell);
            _ground.Draw("Fire/Crack", point);
            _ground.Draw("Fire/CrackLight", point, opacity: .31f + .22f * pulse);
            float t = (_clock + mark.Cell.Number * .31f) % 1;
            _ground.Draw("Fire/Cinder", point + new Vector2(16 * Mathf.Sin(t * 3), -28 * t), opacity: 1 - t);
        }
        if (_boss.Rooted)
            _ground.Draw(IsLord ? "Fire/Pinned" : "Pinned", Vector2.zero, opacity: .87f);
        foreach (var signal in _signals)
        {
            if (!signal.Visible || !signal.Cell) continue;
            var point = At(signal.Cell);
            _ground.Draw(IsLord ? "Fire/Target" : "Target", point, opacity: .88f);
            _ground.Draw(IsLord ? "Fire/WarningPulse" : "Pulse", point, opacity: .45f + .55f * pulse);
            if (IsLord) FireMark(signal, point, pulse);
            else if (signal.Clip == "ram")
            {
                _ground.Draw("Arrow", point, rotation: signal.Angle);
                int rock = signal.Cell.GlacierIndex;
                if (rock > 0)
                {
                    _ground.Draw("RockRing", point, scale: .9f + .12f * pulse);
                    _ground.Draw(RockGlows[rock - 1], point, opacity: .55f + .45f * pulse);
                    _front.Draw("RockArrow", point + new Vector2(0, -62 + 6 * pulse));
                }
            }
            else _ground.Draw("Bullseye", point);
            _badges.Draw("Badge", point + new Vector2(28, 20), scale: .87f);
        }
    }

    private void FireMark(BossMark.Signal signal, Vector2 point, float pulse)
    {
        bool jump = signal.Clip is "jump" or "chase";
        bool occupied = signal.Cell.EntityInside;
        if (jump)
        {
            _ground.Draw("Fire/AimRing", point, scale: .95f + .1f * pulse);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3 + _clock * .75f;
                _ground.Draw("Fire/AimTick", point + new Vector2(46 * Mathf.Cos(a), 34 * Mathf.Sin(a)),
                    rotation: a + Mathf.PI / 2);
            }
            _front.Draw("Fire/AimIcon", point + new Vector2(-40, -26 - pulse * 4));
        }
        if (signal.Clip == "rays")
            _ground.Draw("Fire/Chevron", point, rotation: signal.Angle, scale: 1 + .2f * pulse);
        var where = occupied ? _front : _ground;
        where.Draw(occupied ? "Fire/CrossSmall" : "Fire/Cross",
            occupied ? point + new Vector2(-27, 21) : point, scale: .95f + .08f * pulse);
    }

    private void Impacts()
    {
        float age = _elapsed - _shot.Contact;
        float time = _shot.Resume + _elapsed;
        var point = At(_impact);
        var hit = point + new Vector2(0, -34);
        switch (_action)
        {
            case "step":
                _back.Draw(IsLord ? "Fire/Dust" : IsIce ? "IceMist" : "FireMist",
                    Screen(_path[0] - transform.position), _elapsed, scale: .54f);
                break;
            case "melee":
                BladeTrail();
                _front.Draw(IsIce ? "IceHit" : "FireHit", hit, age, scale: .87f);
                if (IsIce)
                {
                    _back.Draw("MeleeIce", point, age);
                    _back.Draw("MeleeRing", point, age);
                }
                break;
            case "fury":
            case "shield":
                Slam(age, point);
                break;
            case "throw":
                AxeFlight(time, hit);
                break;
            case "shard":
                Shard(time, hit);
                break;
            case "ram":
            case "wave" when IsIce:
                Charge(age, hit);
                break;
            case "rock":
                _back.Draw("RockShock", point, age);
                _front.Draw("IceBreak", point, age, scale: 1.38f);
                _back.Draw("IceMist", point, age, scale: 1.4f);
                if (_armor > 0) _front.Draw("IceBreak", Chest, age, scale: .85f);
                break;
            case "strip":
            case "rays":
            case "jump":
            case "chase":
            case "wave":
            case "echo":
                FireStrike(age, point);
                break;
            case "phase":
            case "hurt":
            case "block":
            case "break":
                _front.Draw(IsLord ? "Fire/Hit" : IsIce ? "IceHit" : "FireHit", Chest, age, scale: .77f);
                if (_action is "break" or "phase" || _previousArmor > _armor && _action == "block")
                {
                    _front.Draw(IsLord ? "Fire/Burst" : IsIce ? "IceBreak" : "FireBreak", Chest, age, scale: .85f);
                    if (!IsLord && !IsIce && _action is "block" or "break") Scatter(age, Chest, false);
                }
                break;
            case "split":
                _front.Draw("Fire/Hit", Chest, _elapsed - .1f);
                _front.Draw("Fire/Burst", new Vector2(0, -131), _elapsed - .28f, scale: 1.14f);
                _front.Draw("Fire/Hit", new Vector2(-55 * _flip, 0), _elapsed - .5f, scale: .64f);
                float spawn = Mathf.Clamp01((_elapsed - .29f) / .81f);
                if (_destination)
                    _front.Draw("Fire/SoulLight", At(_destination) * spawn + Chest, opacity: Mathf.Sin(Mathf.PI * spawn));
                break;
            case "death":
            case "spent":
                _front.Draw(IsLord ? "Fire/Burst" : IsIce ? "IceBreak" : "FireBreak",
                    new Vector2(0, -105), _elapsed, scale: 1.34f);
                _back.Draw(IsLord ? "Fire/Dust" : IsIce ? "IceMist" : "FireMist", Vector2.zero, _elapsed, scale: 1.3f);
                if (IsIce) Scatter(_elapsed, new Vector2(0, -125), true);
                break;
        }
    }

    private void Scatter(float age, Vector2 origin, bool ice)
    {
        float u = age / (ice ? 1.12f : .69f);
        if (u < 0 || u > 1) return;
        int n = ice ? 5 : 3;
        for (int i = 0; i < n; i++)
        {
            float x = (2 * i / (n - 1f) - 1) * (ice ? 144 : 83) * u;
            float y = (ice ? 176 : 100) * u * u - (ice ? 236 : 171) * (1 + (i % 2) * .5f) * u * (1 - u);
            _front.Draw(ice ? Crowns[i] : "ShieldPiece", origin + new Vector2(x, y),
                opacity: 2 * (1 - u), rotation: i * 2.1f + (i % 2 == 0 ? 6 : -8) * u);
        }
    }

    private void Slam(float age, Vector2 point)
    {
        bool fury = _action == "fury";
        if (fury) BladeTrail();
        else if (age >= -.29f && age < .15f)
            _front.Draw("BashLines", point, opacity: Mathf.Clamp01((.15f - age) * 5), flip: -_flip);
        foreach (var signal in _signals)
        {
            if (!signal.Mark || !signal.Cell) continue;
            var cell = At(signal.Cell);
            bool primary = signal.Cell == _impact;
            float t = age - (primary ? 0 : .056f);
            _back.Draw("FloorCrack", cell, t);
            _back.Draw("FloorRing", cell, t);
            _back.Draw("FireMist", cell, t, scale: .74f);
            _front.Draw("FireHit", cell + new Vector2(0, -23), t, scale: primary ? fury ? 1.31f : 1.15f : .77f);
        }
        if (_miss && _armor > 0)
        {
            _front.Draw("FireBreak", Chest, age - .07f, scale: 1.16f);
            Scatter(age - .07f, Chest, false);
        }
    }

    private Vector2 Hand(int id, float t, string key)
    {
        var pose = _atlas.SamplePose(id, t);
        for (int i = 0; i < pose.Count; i++)
        {
            var layer = pose[i];
            if (layer.Art.Name == key) return new Vector2(_flip * layer.X, layer.Y) + _body.Origin;
        }
        return Chest;
    }

    // Both layers must change together. At exactly 250 ms, Resume + elapsed
    // can round one float below .66 even though the release marker was reached.
    private static bool AxeInFlight(float time) => time >= .66f - .000001f && time < 1.6f - .000001f;

    private void AxeFlight(float t, Vector2 hit)
    {
        var start = Hand(6, .66f, "Warden/Grip");
        var end = Hand(6, 1.6f, "Warden/Grip");
        Vector2 Position(float time)
        {
            bool outgoing = time < 1.04f;
            float u = Mathf.Clamp01(outgoing ? (time - .66f) / .38f : (time - 1.04f) / .56f);
            return Vector2.Lerp(outgoing ? start : hit, outgoing ? hit : end, u)
                + new Vector2(0, (outgoing ? -63 : 33) * Mathf.Sin(Mathf.PI * u));
        }

        if (AxeInFlight(t))
        {
            var p = Position(t);
            for (int i = 12; i >= 1; i--)
                _back.Draw("Trail", Position(t - .008f * i), opacity: 1 - i / 13f, scale: 1 - i / 18f);
            float angle = (-.5404f - 6 * Mathf.PI * ((t - .66f) / .94f)) * _flip;
            _back.Draw("SpinLight", p, scale: .95f);
            _front.Draw("Spin", p, rotation: angle);
            _weapon.Draw("Warden/Axe", p, rotation: angle, scale: .313f, flip: _flip);
        }
        _front.Draw("FireHit", hit, t - 1.04f, scale: .89f);
        _front.Draw("FireHit", end, t - 1.6f, scale: .45f);
    }

    private void Shard(float t, Vector2 hit)
    {
        if (t >= 1.13f)
        {
            _front.Draw("IceHit", hit, t - 1.13f, scale: 1.15f);
            return;
        }
        float k = Mathf.Clamp01((t - .23f) / .44f);
        var hand = Hand(8, Mathf.Min(t, .67f), "Jarl/Fist") + new Vector2(-8 * _flip, 0);
        var delta = hit - hand;
        float angle = Mathf.Atan2(delta.y, delta.x);
        var p = Vector2.Lerp(hand, hit, (t - .67f) / .46f);
        _front.Draw("CastLight", hand, opacity: k * Mathf.Clamp01((.86f - t) / .19f), scale: .44f);
        _front.Draw("ShardLight", p, opacity: k, scale: 1.1f);
        _front.Draw("ShardTrail", p, t - .67f, rotation: angle);
        _front.Draw("Shard", p, rotation: angle, scale: k);
    }

    private void Charge(float age, Vector2 hit)
    {
        if (_action == "ram")
        {
            var direction = Screen(_path[^1] - _path[0]);
            float angle = Mathf.Atan2(direction.y, direction.x);
            _back.Draw("RamLines", Vector2.zero, _elapsed, rotation: angle);
            _back.Draw("RamLight", Chest, opacity: Mathf.Clamp01(-age * 6), scale: 1.2f);
            for (int i = 0; i < 12; i++)
            {
                float start = i * .048f;
                float t = _elapsed - start;
                if (t < 0) break;
                var point = Screen(PathAt(start / .61f) - transform.position);
                _back.Draw("IceMist", point, t, scale: .65f);
                if (i % 2 == 0)
                    _back.Draw("RamChip", point, rotation: -1.7f, scale: Mathf.Clamp01(1 - t / .56f));
            }
            if (_impact && _impact.GlacierIndex == 0 && (_impact.EntityInside || _impact.HasAlly || _impact.DroppedShield))
                _front.Draw("IceHit", hit, age, scale: _impact.DroppedShield ? .95f : 1);
            return;
        }

        if (_signals.Count == 0) return;
        for (int i = 0; i < 19; i++)
        {
            float t = _elapsed - .85f * i / 18;
            if (t < 0 || t > .48f) continue;
            float f = _signals.Count * (i + 1) / 19f;
            int k = Mathf.Min((int)f, _signals.Count - 1);
            var from = k == 0 ? Vector2.zero : At(_signals[k - 1].Cell);
            var at = Vector2.Lerp(from, At(_signals[k].Cell), f - k);
            _back.Draw("WaveLight", at, opacity: 1 - t / .48f, scale: .83f);
            _front.Draw("WaveSpike", at, t, flip: -_flip);
        }
        _front.Draw("IceHit", hit, age);
    }

    private void FireStrike(float age, Vector2 point)
    {
        if (_action == "strip")
            BladeTrail();
        if (_action == "wave" && age < 0)
        {
            float u = 1 + age / _shot.Contact;
            _back.Draw("Fire/FlameLight", point * u, opacity: .65f);
            _front.Draw(Flames[Mathf.Min(20, (int)(u * 21))], point * u, u * .55f);
        }
        if (age < 0) return;
        bool landing = _action is "jump" or "chase";
        if (landing)
        {
            _back.Draw("Fire/LandingRing", Vector2.zero, age);
            _front.Draw("Fire/Spray", Vector2.zero, age);
            _back.Draw("Fire/Dust", Vector2.zero, age);
        }
        int index = 0;
        foreach (var signal in _signals)
        {
            if (!signal.Visible || !signal.Cell) continue;
            var p = At(signal.Cell);
            float t = age - (index++ % 3) * .022f;
            if (t < 0) continue;
            if (signal.Clip == "rays")
            {
                float alpha = Mathf.Clamp01(1 - t / .44f);
                _back.Draw("Fire/RayLight", p, opacity: alpha);
                _back.Draw("Fire/Ray", p, opacity: alpha, rotation: signal.Angle);
                _back.Draw("Fire/RayTip", p, opacity: alpha, rotation: signal.Angle);
            }
            _back.Draw("Fire/ImpactRing", p, t);
            _back.Draw("Fire/FlameLight", p, opacity: .75f * Mathf.Clamp01(1 - t / .62f));
            _front.Draw(Flames[signal.Cell.Number % 21], p, t);
            if (signal.Clip == "echo" || landing) _back.Draw("Fire/Shock", p, t, scale: .7f);
            if (signal.Cell == _impact || signal.Cell.EntityInside is Player)
                _front.Draw("Fire/Hit", p + new Vector2(0, -25), t, scale: .77f);
        }
    }
}
