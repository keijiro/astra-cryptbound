using UnityEngine;
using static UnityEngine.Mathf;

namespace Cryptbound {

public sealed partial class CryptGame
{
    Font _font;
    [System.NonSerialized] GUIStyle _style;
    Texture2D _cover, _icons;
    float _width, _scale;
    static readonly Color Ivory = new(1,.94f,.81f);
    static readonly Color Brass = new(.95f,.73f,.39f);
    static readonly Color Dim = new(.045f,.032f,.048f,.86f);
    static readonly Color Red = new(.95f,.22f,.13f);

    void InitHud()
    {
        _icons = Resources.Load<Texture2D>("Icons");
        _cover = Resources.Load<Texture2D>("Cover");
        _font = Font.CreateDynamicFontFromOSFont(new[] { "Georgia", "Baskerville", "Times New Roman", "Liberation Serif", "Arial" },32);
    }

    void RectFill(float x, float y, float w, float h, Color c)
    {
        GUI.color = c;
        GUI.DrawTexture(new Rect(x*_scale,y*_scale,w*_scale,h*_scale),Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    void Words(string text, float x, float y, float size, Color c, bool bold = false)
    {
        _style.fontSize = Max(8,RoundToInt(size*_scale));
        _style.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        var rect = new Rect((x-540)*_scale,(y-65)*_scale,1080*_scale,130*_scale);
        _style.normal.textColor = new Color(0,0,0,c.a);
        rect.position += Vector2.one*_scale*1.7f;
        GUI.Label(rect,text,_style);
        rect.position -= Vector2.one*_scale*1.7f;
        _style.normal.textColor = c;
        GUI.Label(rect,text,_style);
    }

    void Diamond(float x, float y, float radius, Color c)
    {
        var matrix = GUI.matrix;
        GUIUtility.RotateAroundPivot(45,new(x*_scale,y*_scale));
        RectFill(x-radius,y-radius,2*radius,2*radius,c);
        GUI.matrix = matrix;
    }

    void Rule(float x, float y, float length)
    {
        RectFill(x-length/2,y,length,1,Brass);
        Diamond(x-length/2,y,2.5f,Brass);
        Diamond(x+length/2,y,2.5f,Brass);
        Diamond(x,y,5,Brass);
        Diamond(x,y,3,Dim);
    }

    void Bar(float x, float y, float w, float h, float fill, Color c)
    {
        RectFill(x-2,y-2,w+4,h+4,Color.black);
        RectFill(x-1,y-1,w+2,h+2,new Color(.67f,.53f,.33f));
        RectFill(x,y,w,h,Dim);
        var f = w*Clamp01(fill);
        RectFill(x,y,f,h,c*.74f + new Color(0,0,0,.26f));
        RectFill(x,y+h*.2f,f,h*.5f,c);
        RectFill(x,y,f,1.5f,new Color(1,1,1,.43f));
    }

    Vector2 ScreenPoint(Vector3 pos)
    {
        var p = _camera.WorldToViewportPoint(pos);
        return new(p.x*_width,(1-p.y)*720);
    }

    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint || _run == null) return;
        _style ??= new GUIStyle(GUI.skin.label);
        _style.font = _font;
        _style.alignment = TextAnchor.MiddleCenter;
        _style.clipping = TextClipping.Overflow;
        _style.wordWrap = false;
        _scale = Min(Screen.height/720f,Screen.width/960f);
        _width = Screen.width / _scale;
        var center = _width/2;
        var g = _run;
        var a = g.Age;
        var phase = g.Phase;
        if (phase == Phase.Title)
        {
            GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),_cover,ScaleMode.ScaleAndCrop);
            RectFill(center-183,458,366,56,new Color(.02f,.01f,.02f,.79f));
            Rule(center,458,362);
            Rule(center,514,362);
            Words("X    ENTER THE CRYPT",center,486,23,Color.Lerp(Brass,Ivory,.5f+.5f*Sin(_time*3)),true);
            RectFill(center-314,592,628,78,new Color(0,0,0,.54f));
            Words("ARROWS   Move        X   Attack        Z   Guard & Parry",center,614,20,Ivory);
            Words("Guard just before impact, then press X to counter.",center,647,17,Brass);
            if (_best > 0) Words($"DEEPEST FLOOR    B{_best}",center,56,17,Brass);
            Words(_muted ? "M   Sound off" : "M   Sound on",_width-79,692,14,Ivory);
            return;
        }
        RectFill(0,0,_width,720,new Color(1,.74f,.39f,_flare));
        if (g.Hurt > 0 && phase != Phase.Dead)
            RectFill(0,0,_width,720,new Color(.78f,0,.01f,g.Hurt*.41f));
        foreach (var n in _numbers)
        {
            var p = ScreenPoint(n.Pos);
            Words(n.Text,p.x,p.y,29,new Color(1,.85f,.46f,Clamp01(n.Life*4)),true);
        }
        if (g.Combat) StatusHud();
        if (phase == Phase.Parry || phase == Phase.Riposte || phase == Phase.Arrival || phase == Phase.Victory)
        {
            RectFill(0,0,_width,67,Color.black);
            RectFill(0,653,_width,67,Color.black);
        }
        switch (phase)
        {
            case Phase.Arrival:
                Words("G U A R D I A N     O F     T H E     S E A L",center,518,16,Brass);
                Words(g.Guardian,center,562,40,Ivory);
                Rule(center,600,430);
                break;
            case Phase.Parry:
                Words("P E R F E C T    P A R R Y",center,106,22,Brass,true);
                RectFill(center-195,502,390,82,Dim);
                Words("[ X ]    COUNTER",center,541,34,Ivory,true);
                Bar(center-192,581,384,6,1-a/Delve.Reaction,Brass);
                break;
            case Phase.Riposte:
                if (a >= .27f) Words("R I P O S T E",center,566,32,Brass,true);
                break;
            case Phase.Descent:
                RectFill(0,0,_width,720,new Color(0,0,0,1-Ease(a/1.4f)));
                Words($"B{g.Floor}    /    {g.Region.ToUpperInvariant()}",center,278,36,Ivory);
                Rule(center,324,361);
                break;
            case Phase.Victory:
                if (a > .63f)
                {
                    RectFill(0,192,_width,236,new Color(.003f,.002f,.008f,.52f));
                    Words($"B{g.Floor}    /    GUARDIAN FALLEN",center,238,20,Brass,true);
                    Words("FLOOR CLEARED",center,296,55,Ivory);
                    Rule(center,346,460);
                    Words(g.Floor == 10 ? "The last seal is broken. The endless descent begins." :
                          $"Descending to B{g.Floor+1}     •     Health restored 32%",center,389,22,Ivory);
                }
                RectFill(0,0,_width,720,new Color(0,0,0,Ease((a-3.72f)/.76f)));
                break;
            case Phase.Reward: RewardHud(); break;
            case Phase.Dead:
                RectFill(0,0,_width,720,new Color(.05f,0,.02f,.77f));
                Words("BOUND TO THE CRYPT",center,239,52,Ivory);
                Rule(center,298,580);
                Words($"FLOOR  B{g.Floor}      /      LEVEL  {g.Level}      /      {g.Kills}  SLAIN      /      {g.Counters}  COUNTERS",center,350,20,Brass);
                Words($"Deepest floor    B{_best}",center,400,21,Ivory);
                if (a > 1.2f) Words("X    RETURN TO TITLE",center,524,22,Brass,true);
                break;
        }
        if (!_paused) return;
        RectFill(0,0,_width,720,new Color(.015f,.01f,.02f,.86f));
        Words("PAUSED",center,172,44,Ivory);
        Rule(center,215,340);
        Words("Arrows   Move        X   Attack        Z   Guard",center,270,22,Ivory);
        Words("Press Z as the warning turns gold, then X to counter.",center,312,21,Brass);
        Words("Let go of Z to recover stamina. Sidestep incoming spells.",center,347,19,Ivory);
        Words($"ESC   Resume       M   {(_muted?"Unmute":"Mute")}       R   Abandon run",center,515,20,Brass);
    }

    void StatusHud()
    {
        var g = _run;
        var cx = _width/2;
        RectFill(20,19,343,106,new Color(.01f,.01f,.025f,.66f));
        Words("HP",59,41,16,Ivory);
        Words("Stamina",59,70,14,Ivory);
        Words($"Lv. {g.Level}",59,99,15,Brass);
        Bar(96,34,169,13,g.Hp/g.MaxHp,new Color(.89f,.135f,.07f));
        Bar(96,64,169,11,g.Stamina/g.Capacity,new Color(.27f,.77f,.34f));
        Bar(96,94,169,9,(float)g.Xp/g.Cost,new Color(.19f,.63f,1));
        Words($"{CeilToInt(g.Hp)} / {g.MaxHp}",313,41,15,Ivory);
        Words($"{CeilToInt(g.Stamina)} / {g.Capacity}",313,70,15,Ivory);
        Words($"XP {g.Xp}/{g.Cost}",313,99,14,Ivory);
        RectFill(_width-228,19,208,106,new Color(.01f,.01f,.025f,.66f));
        Words($"B{g.Floor}   {g.Region}",_width-124,45,18,Ivory,true);
        Words(g.Phase == Phase.Duel ? "GUARDIAN" : $"Next seal    {CeilToInt(g.End-g.Hero.y)} m",_width-124,74,16,Brass);
        Rule(_width-124,101,155);
        Diamond(_width-201+154*g.Hero.y/g.End,101,5,Ivory);
        if (g.Phase == Phase.Duel)
        {
            var e = g.Enemies[0];
            Words(g.Guardian,cx,47,19,Brass,true);
            Bar(cx-145,69,290,12,e.Hp/e.MaxHp,Red);
        }
        foreach (var e in g.Enemies)
        {
            if (!e.Alive) continue;
            var p = ScreenPoint(World(e.Pos,e.Ranged?3.08f:e.Elite?2.68f:2.55f));
            p.x = Clamp(p.x,75,_width-75);
            p.y = Clamp(p.y,153,494);
            if (!e.Boss)
            {
                Bar(p.x-47,p.y,94,6,e.Hp/e.MaxHp,Red);
                if (e == g.Target && Vector2.Distance(e.Pos,g.Hero) <= g.Range)
                    Diamond(p.x-58,p.y+3,4,Brass);
            }
            if (e.Charging)
            {
                var spell = e.Ranged || e.Move == Move.Burst;
                Warn(e.Boss ? cx : p.x,p.y-28,spell ? "CAST" : e.Move.ToString().ToUpperInvariant(),
                     e.Progress,!spell && e.Windup <= g.Window);
            }
        }
        foreach (var b in g.Bolts)
        {
            if (Vector2.Distance(b.Target,g.Hero) > 1.1f) continue;
            Warn(cx,469,"SPELL",1-b.Remaining/b.Duration,b.Remaining <= g.Window);
        }
        if (g.Broken > 0) Words("GUARD BROKEN",cx,541,25,Red,true);
        else if (g.Floor == 1 && g.Wave <= 2)
        {
            var tip = g.Wave == 0 ? "UP    Move deeper into the crypt" :
                      g.Wave == 1 ? "Hold X to strike    •    Tap Z on gold to parry" :
                                    "Sidestep spells or parry them with Z";
            RectFill(cx-235,642,470,43,Dim);
            Words(tip,cx,663,18,Ivory);
        }
        Words("ESC   Pause",_width-73,692,15,Ivory);
    }

    void Warn(float x, float y, string text, float t, bool ready)
    {
        RectFill(x-63,y-17,126,34,Dim);
        Words(ready ? "Z   PARRY" : text,x,y-2,17,ready?Brass:Ivory,true);
        Bar(x-59,y+12,118,4,t,ready?Brass:Red);
    }

    readonly string[] _skills = { "Swift Stride", "Chain Strike", "Honed Edge", "Bulwark",
        "Focus", "Echo Blade", "Mercy", "Long Reach", "Vigor", "Soul Siphon", "Sundering",
        "Precision", "Resolve", "Renewal", "Wrath" };
    readonly string[] _benefits = { "+0.62 m/s movement", "+1 combo hit\nFaster attacks", "+14% attack power",
        "Lighter blocks\n6.5% less damage", "+35 ms parry window", "+135% base damage\non counters",
        "Counters heal\n3.6% of max HP", "+0.36 m attack range", "+48 max HP", "Heal 3 HP per kill",
        "Wider cleave\nCounters hit all foes", "+10% critical chance", "+32 max stamina",
        "+10 stamina per second\nwhile recovering", "+28% damage\nbelow 45% HP" };

    void RewardHud()
    {
        var cx = _width/2;
        RectFill(0,0,_width,720,new Color(.012f,.007f,.02f,.8f));
        Words($"L E V E L    { _run.Level + 1 }",cx,100,24,Brass);
        Words("Choose a blessing",cx,157,43,Ivory);
        Words("Max HP +12     •     Attack power increased     •     Partial heal",cx,210,18,Ivory);
        for (var i = 0; i < 3; i++)
        {
            var x = cx+(i-1)*287;
            var y = i == _selection ? 381 : 398;
            var c = i == _selection ? Brass : new Color(.51f,.45f,.39f);
            RectFill(x-132,y-143,264,286,c);
            RectFill(x-130,y-141,260,282,i == _selection ? new Color(.19f,.108f,.065f) : Dim);
            var k = (int)_run.Offers[i];
            var rank = _run.Ranks[k];
            GUI.DrawTextureWithTexCoords(new Rect((x-41)*_scale,(y-126)*_scale,82*_scale,82*_scale),
                                         _icons,new Rect((k%5)*.2f,(2-k/5)/3f,.2f,1f/3));
            var boon = _run.Offers[i] switch
            {
                Skill.Vigor => "Heal 30% of max HP",
                Skill.Renewal => "Refill stamina",
                _ => "+25% power for 18s"
            };
            Words(rank < 3 ? $"RANK  {rank+1}" : "ONE USE",x,y-29,15,c,true);
            Words(_skills[k],x,y+3,26,Ivory,true);
            Rule(x,y+33,155);
            Words(rank < 3 ? _benefits[k] : boon,x,y+83,19,Ivory);
            if (i == _selection) Diamond(x,y-143,8,Brass);
        }
        Words("LEFT  /  RIGHT    Select             X    Learn",cx,594,21,Brass,true);
    }
}

} // namespace Cryptbound
