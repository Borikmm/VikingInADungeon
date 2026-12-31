using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Tests/pack-boss-motion.cjs stores canvas units (positive Y down), including transparent borders.
internal sealed partial class BossAtlas
{
    internal const float Unit = .53f * 1.7320508f / 89.3176f;
    private const string Path = "Saga/Motion/";
    private readonly Dictionary<string, Part> _parts = new();
    private readonly Dictionary<int, Layer[][]> _clips = new();
    private readonly Dictionary<string, Material> _sheets = new();
    internal readonly Part[] Parts;
    internal readonly float[][] Drops, Embers, Flames, Links, Chips, Flash, Shards;

    private static BossAtlas _instance;
    internal static BossAtlas Current => _instance ??= new BossAtlas();
    internal Part this[string id] => _parts[id];

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() => _instance = null;

    internal sealed class Part
    {
        internal readonly string Name, Sheet;
        internal readonly float Width, Height, PivotX, PivotY;
        internal readonly bool Add;
        internal readonly int Span;
        internal readonly Rect[] Frames;
        private readonly float[] _times;
        private readonly float _interval;
        private Sprite _sprite;

        internal Part(BinaryReader r)
        {
            Name = r.ReadString();
            Sheet = r.ReadString();
            Width = r.ReadSingle();
            Height = r.ReadSingle();
            PivotX = r.ReadSingle();
            PivotY = r.ReadSingle();
            _interval = r.ReadSingle();
            Add = r.ReadByte() == 1;
            Span = r.ReadByte();
            Frames = new Rect[r.ReadUInt16()];
            _times = new float[Frames.Length];
            for (int i = 0; i < Frames.Length; i++)
            {
                Frames[i] = new Rect(r.ReadUInt16(), r.ReadUInt16(), r.ReadUInt16(), r.ReadUInt16());
                _times[i] = r.ReadSingle();
            }
        }

        internal Sprite Sprite
        {
            get
            {
                if (_sprite) return _sprite;
                var pivot = new Vector2(PivotX / Width, 1 - PivotY / Height);
                _sprite = Sprite.Create(Resources.Load<Texture2D>(Path + Sheet), Frames[0], pivot, 100, 0,
                    SpriteMeshType.FullRect);
                _sprite.name = Name;
                return _sprite;
            }
        }

        internal int Sample(float time)
        {
            if (time < 0) return -1;
            if (Frames.Length == 1) return 0;
            int index = Mathf.Clamp(Mathf.RoundToInt((time - _times[0]) / _interval), 0, _times.Length - 1);
            return Mathf.Abs(time - _times[index]) <= _interval * .501f ? index : -1;
        }
    }

    internal readonly partial struct Layer
    {
        internal readonly Part Art;
        internal readonly int Role;
        internal readonly float A, B, C, D, X, Y, Alpha, Length;

        internal Layer(BinaryReader r, Part[] parts)
        {
            Art = parts[r.ReadUInt16()];
            Role = r.ReadByte();
            Alpha = r.ReadByte() / 255f;
            A = r.ReadInt16() / 4096f;
            B = r.ReadInt16() / 4096f;
            C = r.ReadInt16() / 4096f;
            D = r.ReadInt16() / 4096f;
            X = r.ReadInt16() / 16f;
            Y = r.ReadInt16() / 16f;
            Length = r.ReadUInt16() / 16f;
        }
    }

    private BossAtlas()
    {
        var file = Resources.Load<TextAsset>(Path + "Motion");
        using var r = new BinaryReader(new MemoryStream(file.bytes));
        Parts = new Part[r.ReadUInt16()];
        for (int i = 0; i < Parts.Length; i++)
        {
            var art = new Part(r);
            Parts[i] = art;
            _parts.Add(art.Name, art);
        }
        int count = r.ReadByte();
        for (int n = 0; n < count; n++)
        {
            int id = r.ReadByte();
            var frames = new Layer[r.ReadUInt16()][];
            for (int j = 0; j < frames.Length; j++)
            {
                var frame = new Layer[r.ReadByte()];
                for (int k = 0; k < frame.Length; k++) frame[k] = new Layer(r, Parts);
                frames[j] = frame;
            }
            _clips.Add(id, frames);
        }
        Drops = ReadRows(r);
        Embers = ReadRows(r);
        Flames = ReadRows(r);
        Links = ReadRows(r);
        Chips = ReadRows(r);
        Flash = ReadRows(r);
        Shards = ReadRows(r);
    }

    private static float[][] ReadRows(BinaryReader r)
    {
        var rows = new float[r.ReadUInt16()][];
        int fields = r.ReadByte();
        for (int i = 0; i < rows.Length; i++)
        {
            rows[i] = new float[fields];
            for (int j = 0; j < fields; j++) rows[i][j] = r.ReadSingle();
        }
        return rows;
    }

    internal Layer[] Frame(int id, float t)
    {
        var frames = _clips[id];
        return frames[Mathf.Clamp(Mathf.FloorToInt(t * 30), 0, frames.Length - 1)];
    }

    internal Material Material(string sheet)
    {
        if (!_sheets.TryGetValue(sheet, out var material) || !material || !material.mainTexture)
        {
            material = new Material(Resources.Load<Shader>("Shaders/BossMotion"))
            {
                mainTexture = Resources.Load<Texture2D>(Path + sheet)
            };
            _sheets[sheet] = material;
        }
        return material;
    }
}
