namespace StrikeZero.Roguelite
{
    public sealed class SectorNodeSpec
    {
        public int Index { get; }
        public string Code { get; }
        public string Name { get; }
        public bool IsRelaxBeat { get; }
        public bool HasHammerReward { get; }
        public string[] BossPool { get; }
        public int Waves { get; }

        public SectorNodeSpec(int index, string code, string name, bool isRelaxBeat, bool hasHammerReward, int waves, params string[] bossPool)
        {
            Index = index;
            Code = code;
            Name = name;
            IsRelaxBeat = isRelaxBeat;
            HasHammerReward = hasHammerReward;
            Waves = waves;
            BossPool = bossPool;
        }
    }

    /// <summary>8-node pacing graph: Build Up -> Peak -> 3.5 Archangel Relax Beat -> Climax.</summary>
    public sealed class SectorGraph
    {
        public static readonly SectorNodeSpec[] Nodes =
        {
            new SectorNodeSpec(0, "1", "赫利奥波利斯碎片带", false, false, 3),
            new SectorNodeSpec(1, "2", "劳拉西亚封锁线", false, true, 2),
            new SectorNodeSpec(2, "3", "GAT-X 拦截空域 A", false, false, 1, "DUEL", "BUSTER"),
            new SectorNodeSpec(3, "3.5", "大天使号外挂整备甲板", true, false, 0),
            new SectorNodeSpec(4, "4", "阿尔忒弥斯碎片混战", false, false, 2),
            new SectorNodeSpec(5, "5", "GAT-X 拦截空域 B", false, true, 1, "BLITZ"),
            new SectorNodeSpec(6, "5.5", "终战前补给甲板", true, false, 0),
            new SectorNodeSpec(7, "6", "阿格尼终局空域", false, false, 1, "AEGIS"),
        };

        public int CurrentIndex { get; private set; }
        public SectorNodeSpec Current => Nodes[CurrentIndex];
        public bool IsFinalSector => CurrentIndex >= Nodes.Length - 1;

        public void Reset() => CurrentIndex = 0;

        public bool TryAdvance()
        {
            if (IsFinalSector) return false;
            CurrentIndex++;
            return true;
        }
    }
}
