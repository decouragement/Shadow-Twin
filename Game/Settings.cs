using System.Text.Json;
namespace ShadowTwin;
public sealed class Settings
{
    public bool TutorialDone {get;set;}
    public bool English {get;set;}
    public bool Fullscreen {get;set;}=true;
    public int Width {get;set;}=1280;
    public int Volume {get;set;}=50;
    public int Unlocked {get;set;}=1;
    public int Current {get;set;}=1;
    public Keys[] Controls {get;set;}=new[]{Keys.W,Keys.S,Keys.A,Keys.D,Keys.Space};
    private static string PathName=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ShadowTwin9","settings.json");
    public static Settings Load(){try{return JsonSerializer.Deserialize<Settings>(File.ReadAllText(PathName))??new();}catch{return new();}}
    public void Save(){try{Directory.CreateDirectory(Path.GetDirectoryName(PathName)!);File.WriteAllText(PathName,JsonSerializer.Serialize(this));}catch{}}
}
