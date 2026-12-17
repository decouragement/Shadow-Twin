using System.Numerics;
namespace ShadowTwin;
/// <summary>Карта и правила симуляции, без зависимости от интерфейса.</summary>
public sealed class GameModel
{
    public static readonly string[][] Maps = {
        new[]{"###############","#......########","#.P....########","#......#......#","#..f...D......#","#......#......#","#......#....E.#","########......#","###############"},
        new[]{"#######################","#........##############","#.P......########.....#","#...b.p..########...E.#","#........########.....#","#........########.....#","#........########.....#","####.############.....#","#........#......#.....#","#........#......#.....#","#..f.....D......#.....#","#........#..f...D.....#","#........#......#.....#","#........#......#.....#","#######################"},
        new[]{"#########################","#.........#######.......#","#.P.....k.#######.....E.#","#.........#######.......#","#.........#######.......#","#.........#########K#####","###.#############.......#","#.....#.........#.......#","#.....#.....f...D.......#","#.....#.........#.......#","#..f..D.........#.......#","#.....#.........#.......#","#.....#.........#.......#","#.....#.........#.......#","#########################"},
        new[]{"#########################","#.......#.......#......##","#.......#....f..D......##","#...f...D.......#....c.##","#.......#.......#......##","#.......#...t...#########","#.P.....####L############","#.......#...t...#########","#########.......#########","#########.......#.......#","#########..k....#.......#","#########.......#.......#","#########...f...D.......#","#########.......####K####","#########.......#.....E.#","#########.......#.......#","#########################"},
        new[]{"#########################","#......#.........#......#","#......#..k......#.a....#","#..f...D.........#......#","#......#.........#....c.#","#......#.........#......#","#......#....t....########","#......#####T############","#......#....t....#......#","#......#.........#......#","#......#..a......#......#","#......#.....f...D......#","#......#.........#......#","#......#.........###K####","#.P....#.........#....E.#","#......#.........#......#","#########################"},
        new[]{"#############################","#........#..#...#..#........#","#.P.b.p..#..#...#..#.....k..#","#........#..#####..#........#","#....f...D........tLt.......#","#........#.........#........#","#........#.........#........#","#........#..#.#....#........#","########################K####","#........#.........#........#","#........#.........#........#","#........#.........#.....a..#","#........#.........#........#","#........#........tTt.......#","#........D...f.....#...######","#........#.........#...#.a..#","#.E......#.........#...#..c.#","#........#.........#...#....#","#############################"}
    };
    public int Level {get;private set;}
    public Vector2 Player {get;private set;}
    public Vector2 Shadow {get;private set;}
    public float Energy {get;private set;}
    public bool Won {get;private set;}
    public bool Dead {get;private set;}
    public bool HasKey {get;private set;}
    public bool Frozen {get;private set;}
    // Each switch controls only the explicitly assigned beam.
    private static readonly Dictionary<(int Level,int X,int Y),(int X,int Y)> LaserLinks = new()
    {
        [(3,12,5)]=(12,6), [(3,12,7)]=(12,6),
        [(4,12,6)]=(12,7), [(4,12,8)]=(12,7),
        [(5,18,4)]=(19,4), [(5,20,4)]=(19,4),
        [(5,18,13)]=(19,13), [(5,20,13)]=(19,13)
    };
    private readonly HashSet<(int X,int Y)> collectedEnergy = new();
    public bool EnergyTaken(int x,int y)=>collectedEnergy.Contains((x,y));
    public bool PlatePressed(int x,int y)=>OnTile(Player,x,y)||OnTile(Shadow,x,y);
    private static bool OnTile(Vector2 p,int x,int y)=>(int)p.X==x&&(int)p.Y==y;
    public bool IsLaserActive(int x,int y)
    {
        char tile=At(new Vector2(x+.5f,y+.5f));
        if(tile!='L'&&tile!='T')return false;
        if(LaserLinks.Any(link=>link.Key.Level==Level&&link.Value==(x,y)&&PlatePressed(link.Key.X,link.Key.Y)))return false;
        return tile=='L'||Time%180<90;
    }
    public bool IsLaserDanger(Vector2 p)=>IsLaserActive((int)p.X,(int)p.Y);
    private void CollectEnergy()
    {
        if(At(Player)=='c'&&collectedEnergy.Add(((int)Player.X,(int)Player.Y)))
            Energy=Math.Min(100,Energy+50);
    }
    public int Time {get;private set;}
    public bool DoorOpen => OpenGates.Count > 0;
    public HashSet<(int X,int Y)> OpenGates {get;}=new();
    private readonly HashSet<(int X,int Y)> passedGates=new();
    public bool IsGateOpen(int x,int y)=>OpenGates.Contains((x,y))||passedGates.Contains((x,y));
    public bool KeyTaken {get;private set;}
    public bool KeyDoorOpen {get;private set;}
    public List<Vector2> Boxes {get;}=new();
    private readonly Queue<Vector2> history=new();
    private bool playerPortal;
    public string[] Map=>Maps[Level];
    public GameModel(int level=0)=>Load(level);
    /// <summary>Сбрасывает состояние уровня.</summary>
    public void Load(int level)
    {
        Level=level; Energy=100; Won=Dead=HasKey=KeyTaken=KeyDoorOpen=false;
        Frozen=false; collectedEnergy.Clear(); Time=0; playerPortal=false; Boxes.Clear(); history.Clear(); OpenGates.Clear(); passedGates.Clear(); gateCharge.Clear();
        for(int y=0;y<Map.Length;y++) for(int x=0;x<Map[y].Length;x++)
        {
            var pos=new Vector2(x+.5f,y+.5f);
            if(Map[y][x]=='P') Player=Shadow=pos;
            if(Map[y][x]=='b') Boxes.Add(pos);
        }
        for(int i=0;i<180;i++) history.Enqueue(Player);
    }
    public char At(Vector2 p)
    {
        int x=(int)MathF.Floor(p.X),y=(int)MathF.Floor(p.Y);
        return y<0||y>=Map.Length||x<0||x>=Map[y].Length?'#':Map[y][x];
    }
    private bool Blocked(Vector2 p,bool player=true)
    {
        foreach(float x in new[]{-.22f,.22f}) foreach(float y in new[]{-.22f,.22f})
        { char c=At(p+new Vector2(x,y)); if(c=='#'||c=='g'&&player||c=='D'&&!IsGateOpen((int)(p.X+x),(int)(p.Y+y))||c=='K'&&!KeyDoorOpen&&!HasKey)return true; }
        return false;
    }
    private Vector2 Axis(Vector2 p,Vector2 d,bool player)
    {
        var n=p+d; if(Blocked(n,player))return p;
        if(!player)return n;
        int i=Boxes.FindIndex(b=>Vector2.Distance(b,n)<.58f);
        if(i<0)return n;
        var b=Boxes[i]+d;
        if(Blocked(b)||Boxes.Where((_,j)=>j!=i).Any(q=>Vector2.Distance(q,b)<.65f))return p;
        Boxes[i]=b; return n;
    }
    private Vector2 Move(Vector2 p,Vector2 d,bool player)=>Axis(Axis(p,new(d.X,0),player),new(0,d.Y),player);
    private Vector2 Portal(Vector2 p,ref bool latch)
    {
        if(At(p)!='a'){latch=false;return p;} if(latch)return p; latch=true;
        for(int y=0;y<Map.Length;y++)for(int x=0;x<Map[y].Length;x++)
            if(Map[y][x]=='a'&&(x!=(int)p.X||y!=(int)p.Y))return new(x+.5f,y+.5f);
        return p;
    }
    /// <summary>Расход энергии за секунду заморозки в зависимости от уровня.</summary>
    public float FreezeDrainPerSecond => Level switch
    {
        0 => 20f,
        1 => 25f,
        2 => 25f,
        3 => 35f,
        4 => 40f,
        _ => 40f
    };
    /// <summary>Количество кадров заморозки для зарядки двери финального уровня.</summary>
    public const int FinalGateTicks = 84;
    private readonly Dictionary<(int X,int Y),int> gateCharge = new();
    public float GateProgress(int x,int y) => gateCharge.GetValueOrDefault((x,y))/(float)FinalGateTicks;
    private void ChargeFinalGates(bool white)
    {
        if (!Frozen || !white || At(Shadow)!='f') return;
        int y=(int)Shadow.Y;
        for(int x=0;x<Map[y].Length;x++)
        {
            if(Map[y][x]!='D'||GateProgress(x,y)>=1) continue;
            gateCharge[(x,y)]=gateCharge.GetValueOrDefault((x,y))+1;
        }
    }
    private bool CanOpenGate(int x,int y,bool white)
    {
        if(Level==5) return GateProgress(x,y)>=1;
        return Frozen && (int)Shadow.Y==y && At(Shadow)=='f' && white;
    }
    private void UpdateDoors()
    {
        bool white=Boxes.Count==0||Boxes.Any(b=>At(b)=='p');
        OpenGates.Clear();
        for(int y=0;y<Map.Length;y++)
            for(int x=0;x<Map[y].Length;x++)
                if(Map[y][x]=='D' && CanOpenGate(x,y,white))
                    OpenGates.Add((x,y));
        if(At(Player)=='D' && OpenGates.Contains(((int)Player.X,(int)Player.Y)))
        {
            passedGates.Add(((int)Player.X,(int)Player.Y));
        }
        if(At(Player)=='k'&&!KeyTaken){HasKey=true;KeyTaken=true;}
        if(At(Player)=='K'&&HasKey){HasKey=false;KeyDoorOpen=true;}
    }
    /// <summary>Один фиксированный шаг симуляции: 1/60 секунды.</summary>
    public void Tick(Vector2 input,bool freeze, bool sprint=false)
    {
        if(Won||Dead)return;
        Time++;
        Frozen=freeze&&Energy>0;
        if(input.LengthSquared()>1)input=Vector2.Normalize(input);
        UpdateDoors();
        var d=input*((sprint?4.5f:3f)/60); Player=Portal(Move(Player,d,true),ref playerPortal);
        history.Enqueue(Player);
        if(Frozen)
        {
            if(Level==5) ChargeFinalGates(Boxes.Count==0||Boxes.Any(b=>At(b)=='p'));
            Energy=Math.Max(0,Energy-FreezeDrainPerSecond/60);
        }
        else Shadow=history.Dequeue();
        UpdateDoors(); CollectEnergy();
        Dead=IsLaserDanger(Player)||IsLaserDanger(Shadow)||At(Shadow)=='H';
        Won=!Dead&&At(Player)=='E'&&(Level<2||KeyDoorOpen)&&passedGates.Count==Map.Sum(r=>r.Count(c=>c=='D'));
    }
}
