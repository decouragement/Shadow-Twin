using System.Diagnostics;
using System.Drawing.Text;
namespace ShadowTwin;
public sealed class GameForm:Form
{
    private readonly Settings settings=Settings.Load();
    private readonly GameController controller=new();
    private readonly GameRenderer renderer=new();
    private readonly System.Windows.Forms.Timer timer=new(){Interval=15};
    private readonly Stopwatch clock=Stopwatch.StartNew();
    private double last, accumulator;
    private string screen="menu";
    private int binding=-1;
    private GameModel Model=>controller.Model;
    private string T(string ru,string en)=>settings.English?en:ru;
    public GameForm()
    {
        Text="Shadow Twin"; FormBorderStyle=FormBorderStyle.None; DoubleBuffered=true; KeyPreview=true;
        BackColor=Color.FromArgb(19,14,32); ForeColor=Color.Lavender; Font=new Font("Consolas",12);
        controller.Controls=settings.Controls; ApplyWindow(); Start(0);
        timer.Tick+=(_,_)=>Frame(); timer.Start();
        KeyDown+=OnKey; KeyUp+=(_,e)=>controller.Held.Remove(e.KeyCode);
        Deactivate+=(_,_)=>{controller.Held.Clear();if(screen=="game")Pause();};
        FormClosed+=(_,_)=>settings.Save();
    }
    private void ApplyWindow()
    {
        WindowState=FormWindowState.Normal;
        if(settings.Fullscreen)Bounds=Screen.FromControl(this).Bounds;
        else {Size=new Size(settings.Width,settings.Width*9/16);CenterToScreen();}
    }
    private void Clear(string name){screen=name;controller.Held.Clear();Controls.Clear();Invalidate();}
    private void Button(string text,int row,Action action)
    {
        var b=new Button{Text=text,Width=340,Height=42,FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(57,39,87),ForeColor=Color.Lavender,Location=new Point((ClientSize.Width-340)/2,100+row*48),Anchor=AnchorStyles.Top};
        b.FlatAppearance.BorderColor=Color.MediumPurple;b.Click+=(_,_)=>action();Controls.Add(b);
    }
    private void Menu()
    {
        Clear("menu");Button(T("Продолжить","Continue"),0,()=>Start(settings.Current));Button(T("Новая игра","New game"),1,()=>{settings.Unlocked=1;Start(0);});
        Button(T("Выбор уровня","Levels"),2,Levels);Button(T("Обучение","Tutorial"),3,()=>Start(0));Button(T("Настройки","Settings"),4,Options);Button(T("Выход","Exit"),5,Close);
    }
    private void Levels()
    {
        Clear("levels");
        previewLevel=1;
        for(int i=1;i<=5;i++) AddLevelButton(i);
        var back=new Button{Text=T("Назад","Back"),Bounds=new Rectangle(30,380,220,42)};
        back.Click+=(_,_)=>Menu();Controls.Add(back);
    }
    private int previewLevel=1;
    private void AddLevelButton(int n)
    {
        var b=new Button{Text=T("Уровень ","Level ")+n+(n>settings.Unlocked?" 🔒":""),Bounds=new Rectangle(30,100+(n-1)*52,220,44),FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(57,39,87),ForeColor=Color.Lavender};
        b.MouseEnter+=(_,_)=>{previewLevel=n;Invalidate();};
        b.GotFocus+=(_,_)=>{previewLevel=n;Invalidate();};
        b.Click+=(_,_)=>{if(n<=settings.Unlocked)Start(n);};Controls.Add(b);
    }
    private void Start(int level){Model.Load(level);if(level>0)settings.Current=level;settings.Save();Clear("game");}
    private void Pause(){Clear("pause");Button(T("Продолжить","Resume"),0,()=>Clear("game"));Button(T("Заново","Restart"),1,()=>Start(Model.Level));Button(T("Меню","Menu"),2,Menu);}
    private void Options()
    {
        Clear("settings");Button(T("Язык: Русский","Language: English"),0,()=>{settings.English=!settings.English;Options();});
        Button(T("Экран: ","Display: ")+(settings.Fullscreen?T("полный","full"):T("окно","window")),1,()=>{settings.Fullscreen=!settings.Fullscreen;ApplyWindow();Options();});
        Button(T("Разрешение: ","Resolution: ")+settings.Width,2,()=>{settings.Width=settings.Width==960?1280:settings.Width==1280?1600:960;ApplyWindow();Options();});
        Button(T("Звуки: ","Sound: ")+settings.Volume+"%",3,()=>{settings.Volume=(settings.Volume+25)%125;Options();});
        Button(T("Управление","Controls"),4,Bindings);Button(T("Назад","Back"),5,()=>{settings.Save();Menu();});
    }
    private void Bindings()
    {
        Clear("bindings");string[] names={T("Вверх","Up"),T("Вниз","Down"),T("Влево","Left"),T("Вправо","Right"),T("Стоп тени","Freeze")};
        for(int i=0;i<5;i++){int n=i;Button(names[i]+": "+settings.Controls[i],i,()=>{binding=n;Invalidate();});}Button(T("Назад","Back"),5,Options);
    }
    private void OnKey(object? sender,KeyEventArgs e)
    {
        if(binding>=0){if(e.KeyCode!=Keys.Escape&&e.KeyCode!=Keys.R&&!settings.Controls.Contains(e.KeyCode))settings.Controls[binding]=e.KeyCode;binding=-1;Bindings();return;}
        if(e.KeyCode==Keys.Escape){if(screen=="game")Pause();else if(screen=="pause")Clear("game");else Menu();return;}
        if(screen!="game")return;
        if(e.KeyCode==Keys.R){Start(Model.Level);return;}controller.Held.Add(e.KeyCode);
    }
    private void Frame()
    {
        double now=clock.Elapsed.TotalSeconds;accumulator+=Math.Min(.1,now-last);last=now;
        while(accumulator>=1.0/60){accumulator-=1.0/60;if(screen=="game")controller.Tick();}
        if(screen=="game"&&(Model.Dead||Model.Won))Finish();Invalidate();
    }
    private void Finish()
    {
        bool won=Model.Won;int level=Model.Level;Clear(won?"win":"dead");
        if(settings.Volume>0)System.Media.SystemSounds.Asterisk.Play();
        if(won&&level==0)settings.TutorialDone=true;
        if(won&&level<5){settings.Unlocked=Math.Max(settings.Unlocked,level+1);settings.Current=level+1;settings.Save();Button(T("Далее","Next"),0,()=>Start(level+1));}
        Button(T("Повторить","Retry"),1,()=>Start(level));Button(T("Меню","Menu"),2,Menu);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);var g=e.Graphics;g.TextRenderingHint=TextRenderingHint.SingleBitPerPixelGridFit;
        using var title=new Font("Consolas",24,FontStyle.Bold);using var brush=new SolidBrush(Color.Lavender);
        if(screen=="levels"){g.DrawString(T("ВЫБОР УРОВНЯ","LEVEL SELECT"),title,brush,30,25);g.DrawString(T("Уровень ","Level ")+previewLevel,Font,brush,280,80);renderer.Draw(g,new GameModel(previewLevel),new Rectangle(280,115,Math.Max(1,ClientSize.Width-310),Math.Max(1,ClientSize.Height-145)));return;}
        if(screen!="game"){string text=screen switch{"win"=>T("УРОВЕНЬ ПРОЙДЕН","LEVEL COMPLETE"),"dead"=>T("ПОПРОБУЙ СНОВА","TRY AGAIN"),"pause"=>T("ПАУЗА","PAUSE"),_=>"SHADOW TWIN"};g.DrawString(text,title,brush,30,25);if(binding>=0)g.DrawString(T("Нажми новую клавишу","Press a new key"),Font,brush,30,65);return;}
        DrawGame(g,brush,title);
    }
    private void DrawGame(Graphics g,Brush brush,Font title)
    {
        g.DrawString(Model.Level==0?T("ОБУЧЕНИЕ","TUTORIAL"):T("УРОВЕНЬ ","LEVEL ")+Model.Level,title,brush,24,16);
        g.DrawString(T("Энергия тени: ","Shadow energy: ")+(int)Model.Energy+"%",Font,brush,24,60);
        g.FillRectangle(Brushes.DarkSlateBlue,24,84,240,12);g.FillRectangle(Brushes.MediumPurple,24,84,240*Model.Energy/100,12);
        renderer.Draw(g,Model,new Rectangle(24,110,ClientSize.Width-48,ClientSize.Height-190));
        g.DrawString(T("Движение: ","Move: ")+string.Join("/",settings.Controls.Take(4))+"  "+settings.Controls[4]+T(" — стоп тени | Shift — спринт | R — заново | Esc — пауза"," — freeze | Shift — sprint | R — restart | Esc — pause"),Font,brush,24,ClientSize.Height-65);

    }
}
