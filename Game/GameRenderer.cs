using System.Drawing.Drawing2D;
using System.Numerics;
namespace ShadowTwin;
/// <summary>Отрисовка текстур и анимированных спрайтов.</summary>
public sealed class GameRenderer
{
    private readonly Dictionary<string, Image> textures = new();
    private Vector2 lastPlayer, lastShadow;
    private int playerFrame, shadowFrame;
    private long playerStep, shadowStep;
    private Image Texture(string name)
    {
        if (!textures.TryGetValue(name, out var image))
        {
            image = Image.FromFile(Path.Combine(AppContext.BaseDirectory, "Assets", name + ".png"));
            textures.Add(name, image);
        }
        return image;
    }
    private void Sprite(Graphics g,string name,float x,float y,float size=1)
        => g.DrawImage(Texture(name),new RectangleF(x,y,size,size));
    public void Draw(Graphics g,GameModel m,Rectangle area)
    {
        float s=Math.Min(area.Width/(float)m.Map.Max(r=>r.Length),area.Height/(float)m.Map.Length);
        var state=g.Save();
        g.InterpolationMode=InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode=PixelOffsetMode.Half;
        g.TranslateTransform(area.X+(area.Width-s*m.Map[0].Length)/2,area.Y+(area.Height-s*m.Map.Length)/2);
        g.ScaleTransform(s,s);
        for(int y=0;y<m.Map.Length;y++)
            for(int x=0;x<m.Map[y].Length;x++) Tile(g,m,x,y);
        foreach(var b in m.Boxes) Sprite(g,"box",b.X-.45f,b.Y-.45f,.9f);
        Animate(m);
        Sprite(g,"shadow"+shadowFrame,m.Shadow.X-.45f,m.Shadow.Y-.45f,.9f);
        Sprite(g,"player"+playerFrame,m.Player.X-.45f,m.Player.Y-.45f,.9f);
        g.Restore(state);
    }
    private void Animate(GameModel m)
    {
        long now=Environment.TickCount64;
        if(m.Player!=lastPlayer && now-playerStep>140){playerFrame=1-playerFrame;playerStep=now;}
        if(m.Shadow!=lastShadow && now-shadowStep>140){shadowFrame=1-shadowFrame;shadowStep=now;}
        lastPlayer=m.Player;lastShadow=m.Shadow;
    }
    private static void DrawGateCharge(Graphics g,GameModel m,int x,int y)
    {
        g.FillRectangle(Brushes.DarkSlateBlue,x+.1f,y+.82f,.8f,.12f);
        g.FillRectangle(Brushes.Gold,x+.1f,y+.82f,.8f*m.GateProgress(x,y),.12f);
    }
    private void Tile(Graphics g,GameModel m,int x,int y)
    {
        Sprite(g,"floor",x,y);
        string? name=m.Map[y][x] switch
        {
            '#'=>"wall",'f'=>"purple",'g'=>"ghostwall", 't'=>m.PlatePressed(x,y)?"white":"switch",'c' when !m.EnergyTaken(x,y)=>"lightning",'L' or 'T'=>m.IsLaserActive(x,y)?"laser":null,'p'=>"white",'s'=>"purple",
            'D' when !m.IsGateOpen(x,y)=>"door",'K' when !m.KeyDoorOpen=>"locked",
            'k' when !m.KeyTaken=>"key",'H'=>"light",
            'a'=>"portal",'E'=>"exit",_=>null
        };
        if(name!=null) Sprite(g,name,x,y);
        if(m.Level==5 && name=="door") DrawGateCharge(g,m,x,y);
    }
}
