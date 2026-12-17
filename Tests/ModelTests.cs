using NUnit.Framework;
using System.Numerics;
using ShadowTwin;
namespace Tests;
public class ModelTests
{
    [Test] public void ShadowWaitsThreeSeconds(){var m=new GameModel();var p=m.Shadow;for(int i=0;i<180;i++)m.Tick(Vector2.UnitX,false);Assert.That(m.Shadow,Is.EqualTo(p));m.Tick(Vector2.Zero,false);Assert.That(m.Shadow.X,Is.GreaterThan(p.X));}
    [Test] public void FreezeConsumesEnergy(){var m=new GameModel();for(int i=0;i<60;i++)m.Tick(Vector2.Zero,true);Assert.That(m.Energy,Is.EqualTo(80).Within(.01));}
    [Test] public void WallBlocksPlayer(){var m=new GameModel();for(int i=0;i<100;i++)m.Tick(-Vector2.UnitX,false);Assert.That(m.Player.X,Is.GreaterThanOrEqualTo(1.2f));}
    [Test] public void ResetRestoresEnergy(){var m=new GameModel();m.Tick(Vector2.Zero,true);m.Load(0);Assert.That(m.Energy,Is.EqualTo(100));}
    [Test] public void LaserVisualStateMatchesDanger()
    {
        var m=new GameModel(5);
        Assert.That(m.IsLaserActive(19,4),Is.True);
        Assert.That(m.IsLaserDanger(new Vector2(19.5f,4.5f)),Is.True);
        Assert.That(m.IsLaserDanger(new Vector2(18.5f,4.5f)),Is.False);
    }
    [Test] public void TimedLaserTurnsOff()
    {
        var m=new GameModel(5);
        for(int i=0;i<90;i++)m.Tick(Vector2.Zero,false);
        Assert.That(m.IsLaserActive(19,13),Is.False);
        Assert.That(m.IsLaserActive(19,4),Is.True);
    }
    [TestCase(0, 80f)]
    [TestCase(1, 75f)]
    [TestCase(2, 75f)]
    [TestCase(3, 65f)]
    [TestCase(4, 60f)]
    [TestCase(5, 60f)]
    public void FreezeDrainDependsOnLevel(int level, float expected)
    {
        var m = new GameModel(level);
        for (int i = 0; i < 60; i++) m.Tick(Vector2.Zero, true);
        Assert.That(m.Energy, Is.EqualTo(expected).Within(.01));
    }
}
