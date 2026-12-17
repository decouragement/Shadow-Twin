using System.Numerics;
namespace ShadowTwin;
/// <summary>Состояние клавиш и фиксированный шаг игры.</summary>
public sealed class GameController
{
    public GameModel Model {get;}=new();
    public HashSet<Keys> Held {get;}=new();
    public Keys[] Controls {get;set;}=new[]{Keys.W,Keys.S,Keys.A,Keys.D,Keys.Space};
    public void Tick()
    {
        int x=(Held.Contains(Controls[3])?1:0)-(Held.Contains(Controls[2])?1:0);
        int y=(Held.Contains(Controls[1])?1:0)-(Held.Contains(Controls[0])?1:0);
        Model.Tick(new Vector2(x,y),Held.Contains(Controls[4]),Held.Contains(Keys.ShiftKey));
    }
}
