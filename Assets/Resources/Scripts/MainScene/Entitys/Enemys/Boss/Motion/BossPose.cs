using UnityEngine;

internal sealed partial class BossMotion
{
    // Scene times in seconds. A held attack samples only the wind-up until the turn resolves.
    private readonly struct Shot
    {
        internal readonly int Id;
        internal readonly float Start, Hold, Resume, Contact, Duration;

        internal Shot(int id, float start, float hold, float resume, float at, float finish)
        {
            Id = id;
            Start = start;
            Hold = hold;
            Resume = resume;
            Contact = at - resume;
            Duration = finish - resume;
        }

        internal Shot(float contact, float duration) : this(0, 0, 0, 0, contact, duration) { }
    }

    private Shot Sequence(string clip) => clip switch
    {
        "melee" => new Shot(IsIce ? 7 : 1, 0, 0, .28f, .9f, 1.49f),
        "shield" => new Shot(2, 0, .72f, 1.51f, 1.83f, 2.67f),
        "fury" => new Shot(4, 0, .77f, 1.61f, 1.92f, 2.8f),
        "throw" => new Shot(6, 0, 0, .18f, 1.04f, 1.94f),
        "shard" => new Shot(8, 0, 0, .18f, 1.13f, 1.72f),
        "ram" => new Shot(12, 0, .72f, 1.44f, 2.05f, 2.28f),
        "wave" when IsIce => new Shot(15, 0, .72f, 1.2f, 2.05f, 2.56f),
        "rock" => new Shot(0, .64f),
        "strip" when _role == "axe" => new Shot(110, .12f, .56f, 1.53f, 1.82f, 2.51f),
        "strip" when _phase == 1 => new Shot(101, 1.09f, 1.53f, 2.67f, 2.96f, 3.65f),
        "strip" when _phase == 2 => new Shot(103, .16f, .6f, 1.65f, 1.94f, 2.63f),
        "strip" when _boss.Turn.Strike == 2 => new Shot(108, 1.7f, 2.14f, 2.93f, 3.22f, 3.91f),
        "strip" => new Shot(108, .11f, .55f, 1.41f, 1.7f, 2.39f),
        "jump" or "chase" when _phase == 1 => new Shot(104, .12f, .74f, 1.38f, 2.02f, 2.44f),
        "jump" or "chase" when _phase == 3 => new Shot(108, 4.23f, 4.85f, 5.33f, 5.97f, 6.69f),
        "jump" or "chase" => new Shot(103, 3.19f, 3.81f, 4.57f, 5.21f, 5.92f),
        "wave" => new Shot(106, .12f, .58f, 1.28f, 2.16f, 2.87f),
        "rays" when _role == "crown" => _boss.Turn.Step == BossStep.Rotate
            ? new Shot(110, 4.87f, 5.23f, 6.64f, 6.64f, 7.36f)
            : new Shot(110, 3.1f, 3.46f, 4.87f, 4.87f, 5.59f),
        "rays" => _boss.Turn.Step == BossStep.Rotate
            ? new Shot(103, 8.05f, 8.41f, 9.78f, 9.78f, 10.5f)
            : new Shot(103, 6.39f, 6.75f, 8.05f, 8.05f, 8.77f),
        "echo" => new Shot(112, 3.42f, 3.6f, 4.81f, 4.81f, 5.49f),
        "phase" when IsLord => new Shot(_boss.Phase == 3 ? 107 : 102, 0, 0, .76f, .86f, 1.9f),
        "phase" => new Shot(.07f, .49f),
        "split" => new Shot(109, 0, 0, .77f, 1.97f, 1.97f),
        "death" when IsLord => new Shot(113, 0, 0, 1.08f, 1.08f, 3.02f),
        "spent" => new Shot(113, 0, 0, 1.08f, 1.08f, 1.82f),
        "death" when IsIce => new Shot(18, 0, 0, 4.1f, 4.1f, 5.22f),
        "death" => new Shot(0, .83f),
        "step" => new Shot(.29f, .34f),
        "break" => new Shot(0, .56f),
        _ => new Shot(0, .22f)
    };

    private void PlaySounds(float last)
    {
        bool Reached(float time) => last < time && _elapsed >= time;
        float contact = _shot.Contact;
        switch (_action)
        {
            case "step":
                if (Reached(.16f)) Sound("BossStep", 1);
                break;
            case "melee":
            case "shield":
            case "fury":
                if (Reached(contact - .24f)) Sound("AxeCast", .53f);
                if (_action != "melee" && Reached(contact)) Sound("BossArmor", .53f);
                if (_miss && Reached(contact + .12f)) Sound("WardBreak", .42f);
                break;
            case "throw":
                if (Reached(.37f)) Sound("AxeCast", .58f);
                if (Reached(.96f)) Sound("AxeCast", .49f);
                if (Reached(1.42f)) Sound("AxeFound", .27f);
                break;
            case "shard":
                if (Reached(.38f)) Sound("Magic", .44f);
                break;
            case "wave":
            case "ram":
                if (Reached(.02f)) Sound(_action == "wave" ? "Magic" : "BossStep", .58f);
                if (Reached(.23f)) Sound("AxeCast", .45f);
                break;
            case "rock":
            case "break":
                if (Reached(0)) Sound("WardBreak", .64f);
                break;
            case "strip":
                if (Reached(.08f)) Sound("AxeCast", .53f);
                if (Reached(contact)) Sound("BuildHammer", .52f);
                break;
            case "jump":
            case "chase":
                if (Reached(.12f)) Sound("AxeCast", .48f);
                if (Reached(contact)) Sound("BossStep", .9f);
                if (Reached(contact + .02f)) Sound("Crumble", .44f);
                break;
            case "echo":
            case "rays":
                if (Reached(0)) Sound("Break", .47f);
                break;
            case "phase":
            case "split":
                if (Reached(.15f)) Sound("Crumble", .51f);
                if (_action == "split" && Reached(.5f)) Sound("BuildHammer", .45f);
                if (_action == "split" && Reached(.67f)) Sound("Magic", .49f);
                break;
            case "death":
                if (IsLord && Reached(.45f)) Sound("Rattle", .55f);
                break;
        }
    }

    private int Idle => _role is "axe" or "crown" ? 110 : IsLord ? _phase switch
    {
        1 => 101, 2 => 103, _ => 108
    } : IsIce ? 7 : 1;

    private Vector2 _lunge;

    // The lining pivot stays fixed to the feet in these four exported clips. Reproject
    // its translation along the actual marked cell, retaining the airborne height.
    private Vector2 Lunge(int id, in BossAtlas.Pose sampled)
    {
        _lunge = Vector2.zero;
        if (id is not (1 or 2 or 4 or 7)) return Vector2.zero;
        var target = _action == "melee" ? _impact : _aim;
        if (!target) return Vector2.zero;
        var rest = _atlas.Frame(id, 0)[0];
        var pose = sampled[0];
        var original = new Vector2(pose.X - rest.X, pose.Y - rest.Y);
        var direction = At(target);
        float progress = -original.x / (id == 4 ? 207.3016f : 103.6508f);
        float maximum = id == 4 ? .584f : id == 2 ? .29f : .171f;
        float distance = direction.magnitude;
        float extent = Mathf.Max(distance * maximum, distance - 84);
        float travel = progress > 0 ? extent * progress / maximum : Mathf.Max(-17, progress * distance);
        _lunge = direction.normalized * travel;
        return _lunge - new Vector2(original.x * _flip, id == 4 ? 0 : original.y);
    }

    private void Figure()
    {
        bool dying = _action is "spent" or "death";
        float alpha = dying ? Mathf.Clamp01(1 - _elapsed / .58f) : 1;
        float pulse = Mathf.Sin(_clock * 4.6f);
        float shift = pulse * 1.2f;
        int id = Idle;
        float time = .035f + .035f * pulse;
        if (_warning != null)
        {
            var held = Sequence(_warning);
            id = held.Id;
            time = Mathf.Min(held.Start + _prepared, held.Hold);
        }
        if (_shot.Id != 0 && _action != null)
        {
            id = _shot.Id;
            time = _shot.Resume + _elapsed;
        }
        // Third-phase Lord retains the split helmet during rays and immobilised attacks.
        if (IsLord && _role == "" && (_action == "wave" && _phase != 2 || id == 103 && _phase == 3))
        {
            id = Idle;
            time = .04f;
        }
        var pose = _atlas.SamplePose(id, time);
        float recoil = _action is "hurt" or "block" or "break" ? Mathf.Sin(Mathf.PI * _elapsed / _shot.Duration) : 0;
        float scale = id is 12 or 15 or 18 ? -_flip : _flip;
        float stride = _action == "step" ? Mathf.Sin(Mathf.PI * _elapsed / _shot.Duration) : 0;
        _body.Scale = new Vector2(scale, 1 - .04f * recoil);
        _body.Origin = new Vector2(9 * recoil * _flip, shift - 8 * stride) + Lunge(id, in pose);
        _shade.Draw(IsLord ? "Lord/Shadow" : "FootShadow", _lunge + new Vector2(0, 10), opacity: alpha * .79f,
            scale: IsLord ? .43f : .91f);
        if (!IsLord && _phase == 3)
            _back.Draw(IsIce ? "IceRage" : "FireRage", _lunge + new Vector2(0, -57),
                opacity: (.44f + .11f * Mathf.Sin(9 * _clock)) * alpha, scale: 1.8f);
        bool hasPlates = false;
        for (int i = 0; i < pose.Count; i++)
        {
            var bone = pose[i];
            var offset = Vector2.zero;
            if (IsLord)
            {
                if (_action == "split")
                {
                    if (bone.Role == 3)
                    {
                        if (!_destination) continue;
                        offset = At(_destination) * Mathf.SmoothStep(0, 1, (_elapsed - .29f) / .81f);
                        offset.x *= scale;
                    }
                }
                else if (bone.Role == 2 && _role != "axe" || bone.Role == 3 && _role != "crown") continue;
            }
            else
            {
                string key = bone.Art.Name;
                if (key == "Warden/Shield" && _armor == 0) continue;
                if (key is "Warden/Head" or "Jarl/Head") Eyes(bone, alpha);
                if (key is "Jarl/Plate1" or "Jarl/Plate2" or "Jarl/Plate3" or "Jarl/Plate4")
                {
                    hasPlates = true;
                    if (key[^1] - '0' > _armor) continue;
                }
                if (_action == "throw" && key == "Warden/Axe" && AxeInFlight(time)) continue;
            }
            _body.Bone(bone, offset, alpha);
        }
        if (IsIce && _armor > 0 && !hasPlates)
        {
            var layer = _atlas.Frame(12, 0);
            _body.Scale = new Vector2(-_flip, 1);
            for (int i = 0; i < Mathf.Min(_armor, 4); i++) _body.Bone(layer[16 + i], Vector2.zero, alpha);
        }
        if (_phase == 2 && !IsLord && !dying) Armor();
    }

    private void Eyes(BossAtlas.Layer head, float alpha)
    {
        for (int i = 0; i < 2; i++)
        {
            float x = IsIce ? i == 0 ? 10 : -45 : i == 0 ? -15 : -46;
            float y = IsIce ? i == 0 ? -56 : -49 : i == 0 ? -54 : -48;
            float dx = (head.X + x * head.A + y * head.C) * _body.Scale.x;
            float dy = (head.Y + x * head.B + y * head.D) * _body.Scale.y;
            string art = IsIce ? i == 0 ? "IceEye1" : "IceEye2" : i == 0 ? "FireEye1" : "FireEye2";
            _front.Draw(art, _body.Origin + new Vector2(dx, dy), opacity: alpha * (_phase == 3 ? 1 : .45f), scale: .24f);
        }
    }

    private void Armor()
    {
        int count = _armorLimit;
        var cell = _boss.ThisMapSell;
        var hero = cell && _boss.Map ? _boss.Map.GetPlayerCell() : null;
        // The row above the helmet spans the next two hexes in this column.
        // Keep the hero's face clear after a ram or a move behind the boss.
        bool occupied = hero && hero.X == cell.X && hero.Y > cell.Y && hero.Y <= cell.Y + 2;
        float y = occupied || cell && cell.Y >= 6 ? 26 : -155;
        for (int i = 0; i < count; i++)
        {
            var p = _lunge + new Vector2((i - (count - 1) / 2f) * 32, y);
            _badges.Draw(i < _armor ? IsIce ? "PlateDisc" : "StatusDisc" : "EmptyDisc", p, scale: .64f);
            if (i >= _armor) continue;
            if (IsIce) _badges.Draw("PlateIcon", p, scale: .55f);
            else _weapon.Draw("Warden/Shield", p, scale: .082f);
        }
    }
}
