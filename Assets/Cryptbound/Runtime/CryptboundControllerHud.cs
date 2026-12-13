using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Cryptbound.Manuscript;

namespace Cryptbound {

public sealed partial class CryptboundController
{
    struct Number
    {
        public string Text;
        public Vector3 Point;
        public float Age;
        public Color Tint;
        public int Size;
    }

    readonly List<Number> _numbers = new(20);
    readonly Vector2[] _pins = new Vector2[12];
    string _notice;
    Color _noticeColor;
    float _notifyTime, _wound, _echo, _intro;
    int _counterDamage;
    float _staminaGain, _beforeParry;

    void ResetHud()
    {
        _numbers.Clear();
        _notice = null;
        _notifyTime = _echo = 0;
        _intro = 2.25f;
        _wound = 1;
    }

    void Message(string message, Color color, float duration = 1.34f)
    {
        _notice = message;
        _noticeColor = color;
        _notifyTime = duration;
    }

    void Notify(Cue cue)
    {
        var r = Journey;
        void NumberAt(Vector3 at, string label, Color color, int size)
          => _numbers.Add(new Number { Point = at, Text = label, Size = size, Tint = color });
        var world = Art.World(cue.Where,cue.Who?.Boss == true ? 2.48f : 1.87f);
        var hero = Art.World(r.Hero,1.58f);
        switch (cue.What)
        {
            case Signal.Spawn:
                if (cue.Who.Champion) Message("Champion approaches",Gold,2.12f);
                break;
            case Signal.Hit:
            case Signal.Critical:
                if (r.Phase == Phase.Riposte)
                {
                    _counterDamage += cue.Value;
                    break;
                }
                var critical = cue.What == Signal.Critical;
                NumberAt(world+_camera.transform.right*.55f,$"{cue.Value}",critical ? Pale : Ivory,critical ? 40 : 30);
                break;
            case Signal.Denied:
                NumberAt(world+_camera.transform.right*.55f,$"{cue.Value} WARD",Sky,20);
                break;
            case Signal.Kill:
                if (!cue.Who.Boss) NumberAt(world+Vector3.up*.52f,$"+{cue.Value} EXP",Sky,22);
                break;
            case Signal.Hurt:
                NumberAt(hero-_camera.transform.right*.55f,$"-{cue.Value}",Rust,34);
                break;
            case Signal.Heal:
                NumberAt(hero+Vector3.up*.36f,$"+{cue.Value} HP",Jade,24);
                break;
            case Signal.Evade: Message("Evaded",Mist,.73f); break;
            case Signal.Block:
                if (!r.Exhausted) Message("Blocked",Sky,.73f);
                break;
            case Signal.Perfect:
                _numbers.Clear();
                _counterDamage = 0;
                _beforeParry = r.Energy;
                _notifyTime = 0;
                break;
            case Signal.Blast:
                if (cue.Value != 0)
                {
                    _staminaGain = r.Energy-_beforeParry;
                    _echo = 1.6f;
                }
                break;
            case Signal.Miss: Message("Opening lost",Mist); break;
            case Signal.Enrage: Message("Guardian enraged",Rust,1.48f); break;
            case Signal.Learn: Message(r.Talents[cue.Value].Name,Gold); break;
            case Signal.Next:
                ResetHud();
                break;
            case Signal.Siphon:
                Message(cue.Value == 1 ? "Health restored" : "Experience gained",cue.Value == 1 ? Jade : Sky);
                break;
        }
    }

    void Paint(float dt)
    {
        if (!_ink.Begin()) return;
        if (_guide) Guide();
        else if (_paused) PausePage();
        else if (Journey == null) Cover();
        else if (Journey.Phase == Phase.End) Epitaph();
        else if (Journey.Phase == Phase.Reward) Rewards();
        else
        {
            var r = Journey;
            _notifyTime -= dt;
            _echo -= dt;
            _intro -= dt;
            var p = _ink;
            var hurt = Fade(new Color(.67f,.023f,.002f),.67f*r.Injury/.46f);
            if (r.Injury > 0)
            {
                p.Wash(0,0,p.Width,150,hurt,Fade(hurt,0));
                p.Wash(0,p.Height-167,p.Width,167,Fade(hurt,0),hurt);
                p.Wash(0,0,177,p.Height,hurt,Fade(hurt,0),true);
                p.Wash(p.Width-177,0,177,p.Height,Fade(hurt,0),hurt,true);
            }
            if (r.Phase == Phase.Fight || r.Phase == Phase.Enter)
            {
                Vitals(dt);
                Forecast();
                Opponents();
                Hints();
            }
            Numbers(dt);
            Cinematic();
        }
        _ink.End();
    }

    void Bar(float x, float y, float w, float h, float ratio, Color light, Color deep, float trail = 0)
    {
        var p = _ink;
        var size = Clamp01(ratio)*w;
        p.Rect(x-2,y-2,w+4,h+4,Fade(Ink,.94f));
        p.Frame(x-2,y-2,w+4,h+4,Fade(Gold,.78f),1.15f);
        if (trail > ratio) p.Rect(x,y,Clamp01(trail)*w,h,Fade(Pale,.79f));
        if (size > 0)
        {
            p.Wash(x,y,size,h,deep,light);
            p.Wash(x,y,size,h*.5f,Fade(Ivory,.32f),Fade(Ivory,0));
            p.Rect(x,y+h-1,size,1,Fade(light,.93f));
            p.Rect(x+size-1.3f,y,1.3f,h,Fade(Ivory,.64f));
        }
    }

    void Vitals(float dt)
    {
        var p = _ink;
        var r = Journey;
        var w = p.Width;
        var health = r.Health/r.MaxHealth;
        _wound = Lerp(_wound,health,1-Exp(-dt*3));
        p.Wash(0,0,w,187,Fade(Ink,.77f),Fade(Ink,0));
        p.Wash(0,0,556,133,Fade(Ink,.47f),Fade(Ink,0),true);
        void Stat(int i, string text, float value, int max, Color light, Color dark)
        {
            var y = 43+i*32;
            var alert = i == 1 && r.Exhausted || i == 0 && health < .25f;
            p.Text(text,37,y,21,alert ? Rust : Ivory,false,.3f,-1);
            Bar(120,y-6,260,13,value/max,light,dark,i == 0 ? _wound : 0);
            p.Text($"{CeilToInt(value)} / {max}",398,y,20,alert ? Rust : Ivory,false,.35f,-1);
        }
        Stat(0,"HP",r.Health,r.MaxHealth,new(.97f,.235f,.12f),new(.49f,.035f,.04f));
        Stat(1,"Stamina",r.Energy,r.MaxEnergy,new(.28f,.87f,.4f),new(.015f,.28f,.135f));
        Stat(2,"EXP",r.Experience,r.Needed,new(.16f,.73f,1),new(.019f,.24f,.6f));
        p.Star(47,145,10,Gold);
        p.Text($"Lv. {r.Level}",66,145,21,Pale,true,1,-1);
        if (r.HasDawn) p.Icon(Gift.Dawn,155,146,28);
        if (r.Empowered) p.Icon(Gift.Pyre,193,146,31);

        p.Text($"B{r.Floor}",w-41,47,36,Ivory,true,1,1);
        p.Text(r.Place,w-42,89,22,Pale,true,1.2f,1);
        p.Text(r.Guardian == null ? $"Next floor    {CeilToInt(r.Distance)} m" : "Guardian",w-42,122,20,Ivory,false,.55f,1);
        var length = 191;
        var start = w-46-length;
        var fraction = r.Guardian == null ? 1-r.Distance/r.Gate : 1;
        p.Rect(start,153,length,1,Fade(Ivory,.4f));
        p.Rect(start,153,length*fraction,1.5f,Gold);
        for (var i = 0; i <= r.Waves; i++)
        {
            var x = start+length*(i/(float)r.Waves);
            var lit = r.Wave > i;
            p.Diamond(x,153,4.6f,6,lit ? Gold : Fade(Ivory,.63f));
            p.Diamond(x,153,2.8f,4,lit ? Pale : Ink);
        }
        p.Star(start+length*fraction,153,10.4f,Ivory);
        if (r.Combo > 1 && r.ChainTime > 0)
        {
            var y = p.Y-102;
            p.Alpha = Clamp01(r.ChainTime*2.5f);
            p.Text($"{r.Combo}",w-90,y,47, Pale,true,1.2f);
            p.Text("HITS",w-90,y+42,18,Gold,false,3);
            p.Rect(w-132,y+64,84,1,Fade(Gold,.45f));
            p.Rect(w-132,y+64,84*r.ChainTime/4,2,Pale);
            p.Alpha = 1;
        }
    }

    bool Project(Vector3 point, out Vector2 screen)
    {
        var v = _camera.WorldToViewportPoint(point);
        screen = new(v.x*_ink.Width,(1-v.y)*_ink.Height);
        return v.z > 0 && v.x > 0 && v.x < 1;
    }

    void Opponents()
    {
        var p = _ink;
        var r = Journey;
        var placed = 0;
        foreach (var e in r.Foes)
        {
            if (!e.Alive) continue;
            if (e.Boss || e.Champion)
            {
                var wd = Min(p.Width*.35f,586);
                var c = e.Furious ? Rust : Pale;
                var title = e.Champion ? (e.Caster ? "The Pale Cantor" : "Oathbreaker") : r.Title;
                if (e.Champion) wd *= .8f;
                p.Text(title,p.X,45,29,c,true,2.1f);
                if (e.Mark != Mark.None && (e.Mark != Mark.Bulwark || e.Armor > 0))
                    p.Text(e.Mark.ToString().ToUpperInvariant(),p.X,135,18,MarkColor(e.Mark),false,2);
                if (e.Armor > 0)
                    p.Rect(p.X-wd/2,70,wd*e.Armor/Round(e.Maximum*.47f),3,Sky);
                Bar(p.X-wd/2,75,wd,11,e.Life/e.Maximum,new(.94f,.22f,.104f),new(.43f,.04f,.06f));
                p.Star(p.X-wd/2-8,80,13,c);
                p.Star(p.X+wd/2+8,80,13,c);
                p.Text($"{CeilToInt(e.Life)} / {CeilToInt(e.Maximum)}",p.X,106,19,Ivory,false,.7f);
                continue;
            }
            var actor = _stage.Find(e);
            if (actor == null) continue;
            var height = e.Elite ? 1.42f : 1.21f;
            if (!Project(actor.Center+Vector3.up*height,out var pin)) continue;
            var x = Clamp(pin.x,84,p.Width-84);
            var y = Clamp(pin.y,179,p.Y-16);
            for (var j = 0; j < placed; j++)
                if (Abs(_pins[j].x-x)<144 && Abs(_pins[j].y-y)<44) y += 45;
            _pins[placed++] = new(x,y);
            var hot = e.State == ActionState.Prepare;
            var selected = r.Target == e;
            var color = e.Elite ? Gold : selected ? Ivory : Mist;
            var length = e.Elite ? 128 : 100;
            var bright = e.Caster ? new Color(.65f,.39f,1) : Rust;
            Bar(x-length/2,y-3,length,6,e.Life/e.Maximum,bright,bright*.43f);
            if (e.Elite)
            {
                p.Diamond(x-length/2-6,y,5,7,Gold);
                p.Diamond(x+length/2+6,y,5,7,Gold);
            }
            if (e.Mark != Mark.None)
            {
                var tint = MarkColor(e.Mark);
                if (e.Armor > 0)
                    p.Rect(x-length/2,y-10,length*e.Armor/Round(e.Maximum*.47f),3,Sky);
                if (e.Mark != Mark.Bulwark || e.Armor > 0)
                    p.Text(e.Mark.ToString().ToUpperInvariant(),x,y-25,17,tint,false,2);
            }
            if (selected || hot) p.Diamond(x,y+14,4,5,hot ? Rust : color);
        }
    }

    void Forecast()
    {
        var p = _ink;
        var r = Journey;
        if (!r.NextThreat(out var foe,out var due,out var interval)) return;
        var name = foe.Art switch
        {
            Technique.Quake => "QUAKE",
            Technique.Crush => "CRUSH",
            Technique.Sweep => "SWEEP",
            Technique.Rush => "RUSH",
            Technique.Pincer => "PINCER",
            Technique.Rift => "RIFT",
            _ => foe.Caster ? "SPELL" : "SLASH"
        };
        var ready = due <= r.PerfectWindow;
        var x = p.X;
        var y = p.Height*.714f;
        var opening = r.CanParry;
        var col = ready ? Pale : Rust;
        var value = 1-Clamp01(due/interval);
        p.Wash(x-190,y-28,190,65,Fade(Ink,0),Fade(Ink,.84f),true);
        p.Wash(x,y-28,190,65,Fade(Ink,.84f),Fade(Ink,0),true);
        if (ready && opening)
        {
            p.Key("Z",x-55,y,31,Pale);
            p.Text("Parry",x+27,y-1,26,Pale,true,1.75f);
        }
        else
        {
            var message = !r.Guarding ? name : r.GuardTime+due <= r.PerfectWindow ? "PARRY" : "GUARD";
            p.Text(message,x,y-2,22,r.Guarding ? Sky : col,false,4);
        }
        p.Rect(x-103,y+25,206,2,Fade(Gold,.35f));
        p.Rect(x-103,y+24,value*103,3,col);
        p.Rect(x+103-value*103,y+24,value*103,3,col);
        var dist = 187-104*value;
        p.Arrow(x-dist,y,1,col);
        p.Arrow(x+dist,y,-1,col);
        if (ready) p.Star(x,y+25,9,col);
    }

    void Hints()
    {
        var p = _ink;
        var r = Journey;
        var y = p.Height-63;
        var x = p.X;
        var first = r.Floor == 1 && r.Kills == 0 && r.Elapsed < 15;
        if (r.Shrine > 0)
        {
            p.Wash(0,p.Height-205,p.Width,205,Fade(Ink,0),Fade(Ink,.85f));
            var left = r.Hero.X < 0;
            p.Text("PASS THROUGH THE SHRINE",x,y-68,18,Pale,false,3);
            p.Arrow(x-298,y,-1,Jade);
            p.Icon(Gift.Renewal,x-246,y,47);
            p.Text("Heal 25%",x-128,y,26,left ? Jade : Ivory,true,1.3f);
            p.Star(x,y,17,Gold);
            p.Icon(Gift.Crystal,x+79,y,47);
            p.Text("Gain EXP",x+197,y,26,!left ? Sky : Ivory,true,1.3f);
            p.Arrow(x+298,y,1,Sky);
            p.Divider(x+(left ? -171 : 171),y+37,150,left ? Jade : Sky);
        }
        else if (r.Exhausted)
        {
            p.Text(r.Energy < r.MaxEnergy*.27f ? "Guard Broken" : "Release Z",x,y,29,Rust,true,2);
        }
        else if (_notifyTime > 0 && _notice != null)
        {
            p.Alpha = Clamp01(_notifyTime*4);
            p.Wash(0,p.Height-145,p.Width,145,Fade(Ink,0),Fade(Ink,.86f));
            p.Text(_notice,x,y,26,_noticeColor,true,2.4f);
            p.Alpha = 1;
        }
        else if (_echo > 0)
        {
            p.Alpha = Clamp01(_echo*3.2f);
            p.Wash(0,p.Height-150,p.Width,150,Fade(Ink,0),Fade(Ink,.83f));
            p.Text($"Counter   /   {_counterDamage} damage   /   +{RoundToInt(_staminaGain)} stamina",x,y,24,Pale,true,1.25f);
            p.Alpha = 1;
        }
        else if (first)
        {
            p.Wash(0,p.Height-155,p.Width,155,Fade(Ink,0),Fade(Ink,.83f));
            p.Key("Arrows",x-340,y,30,Gold,107);
            p.Text("Move",x-242,y,23,Ivory);
            p.Key("X",x-160,y,30,Gold);
            p.Text("Strike",x-95,y,23,Ivory);
            p.Key("Z",x-11,y,30,Gold);
            p.Text("Guard  /  Tap on impact to parry",x+163,y,23,Ivory);
            p.Key("Esc",x+386,y,30,Gold,58);
            p.Text("Pause",x+458,y,23,Ivory);
        }
        else if (r.Target == null && r.Fighting)
        {
            p.Alpha = 1-SmoothStep(0,1,r.Velocity.Y*.45f);
            p.Key("Up",x-74,y,30,Gold,48);
            p.Text("Advance",x+25,y,23,Ivory,true,2.4f);
            p.Star(x,y-34-4*Sin(_time*3),9,Gold);
            p.Alpha = 1;
        }
        if (_intro > 0 && r.Guardian == null)
        {
            var a = Clamp01(_intro*2.8f)*SmoothStep(0,1,(2.25f-_intro)*2.7f);
            p.Alpha = a;
            var yy = 152+15*(1-a);
            p.Text($"B{r.Floor}",x,yy-52,21,Gold,true,3);
            p.Text(r.Place,x,yy,37,Ivory,true,2.6f);
            p.Divider(x,yy+41,248,Gold);
            p.Alpha = 1;
        }
    }

    void Numbers(float dt)
    {
        var p = _ink;
        for (var i = _numbers.Count-1; i >= 0; --i)
        {
            var n = _numbers[i];
            n.Age += dt;
            if (n.Age > .94f) { _numbers.RemoveAt(i); continue; }
            _numbers[i] = n;
            if (!Journey.Fighting || !Project(n.Point,out var at)) continue;
            var size = Round(n.Size*Lerp(1.4f,1,Clamp01(n.Age/.16f)));
            var y = at.y-72*Sqrt(n.Age);
            if (y < 139) continue;
            p.Alpha = Clamp01((.94f-n.Age)*3);
            p.Text(n.Text,at.x,y,size,n.Tint,n.Size >= 29,.8f);
        }
        p.Alpha = 1;
    }

    void Bars(float amount)
    {
        var p = _ink;
        var h = p.Height*amount;
        p.Rect(0,0,p.Width,h,Color.black);
        p.Rect(0,p.Height-h,p.Width,h,Color.black);
    }

    void Cinematic()
    {
        var p = _ink;
        var r = Journey;
        var t = r.Clock;
        var x = p.X;
        var y = p.Y;
        var h = p.Height;
        switch (r.Phase)
        {
            case Phase.Enter:
                p.Shade(1-SmoothStep(0,1,t/.59f));
                break;
            case Phase.Reveal:
                Bars(.09f*SmoothStep(0,1,t/.4f));
                p.Alpha = SmoothStep(0,1,(t-.48f)/.63f)*Clamp01((3.05f-t)*3);
                p.Wash(0,h*.55f,p.Width,h*.45f,Fade(Ink,0),Ink);
                p.Text($"GUARDIAN OF B{r.Floor}",x,h*.704f,20,Gold,false,6);
                p.Text(r.Title,x,h*.792f,65,Ivory,true,3+1.5f*t);
                p.Divider(x,h*.866f,430,Gold);
                break;
            case Phase.Parry:
                var k = 1-Clamp01(t/Run.ParryLength);
                var size = 67+5*Cos(t*10);
                Bars(.092f*SmoothStep(0,1,t/.17f));
                p.Wash(0,h*.59f,p.Width,h*.41f,Fade(Ink,0),Ink);
                p.Rect(0,0,p.Width,h,Fade(Pale,.69f*Clamp01(1-9*t)*_motion));
                p.Text("PERFECT PARRY",x,h*.047f,21,Gold,false,6);
                p.Divider(x,h*.047f,429,Fade(Gold,.84f),181);
                p.Wash(x-399,h*.746f,399,h*.113f,Fade(Ink,0),Fade(Ink,.8f),true);
                p.Wash(x,h*.746f,399,h*.113f,Fade(Ink,.8f),Fade(Ink,0),true);
                p.Key("X",x-208,h*.8f,size,Pale);
                p.Text("Counter",x+48,h*.795f,68,Pale,true,4);
                p.Divider(x,h*.884f,440,Fade(Gold,.76f));
                p.Rect(x-260,h*.884f-1,520,3,Fade(Ink,.94f));
                p.Rect(x-260*k,h*.884f-2,520*k,4,Pale);
                p.Diamond(x-260*k,h*.884f,7,7,Pale);
                p.Diamond(x+260*k,h*.884f,7,7,Pale);
                break;
            case Phase.Riposte:
                var impact = t-Run.CounterHit;
                Bars(.092f*(1-SmoothStep(0,1,(t-.78f)/.24f)));
                if (impact < 0) break;
                p.Rect(0,0,p.Width,h,Fade(Pale,.63f*Clamp01(1-9*impact)*_motion));
                p.Alpha = Clamp01(impact*13);
                p.Wash(0,h*.69f,p.Width,h*.31f,Fade(Ink,0),Ink);
                p.Wash(x-225,h*.737f,225,h*.145f,Fade(Ink,0),Fade(Ink,.81f),true);
                p.Wash(x,h*.737f,225,h*.145f,Fade(Ink,.81f),Fade(Ink,0),true);
                p.Text($"{_counterDamage}",x,h*.804f,76,Pale,true,4);
                p.Divider(x,h*.804f,430,Gold,149);
                p.Text($"+{RoundToInt(_staminaGain)} STAMINA",x,h*.94f,23,Jade,false,3);
                break;
            case Phase.Shatter:
                Bars(.096f);
                p.Rect(0,0,p.Width,h,Fade(Pale,.56f*Clamp01(1-5*t)*_motion));
                break;
            case Phase.Clear:
                Bars(.096f);
                p.Alpha = SmoothStep(0,1,t/.51f);
                p.Shade(.58f);
                p.Wash(0,y-189,p.Width,179,Fade(Ink,0),Fade(Ink,.76f));
                p.Wash(0,y-10,p.Width,214,Fade(Ink,.76f),Fade(Ink,0));
                p.Text(r.Title.ToUpperInvariant()+"   /   VANQUISHED",x,y-108,21,Gold,false,4.5f);
                p.Text($"B{r.Floor}  Cleared",x,y-27,79,Ivory,true,3);
                p.Divider(x,y+53,491,Gold);
                var next = r.Floor >= Run.LastCircle ? "The Abyss" : r.FloorNames[r.Floor];
                p.Text($"Next   /   B{r.Floor+1}   {next}",x,y+118,29,Pale,true,1.5f);
                if (r.Floor == Run.LastCircle)
                    p.Text("THE LAST SEAL IS BROKEN     /     ENDLESS DESCENT",x,h*.807f,20,Pale,false,3);
                if (_newOath > 0)
                {
                    var gift = _boons[_newOath-1];
                    p.Icon(gift,x-192,h*.051f,41);
                    p.Text($"Oath unlocked   /   {_legend[(int)gift].Name}",x+31,h*.05f,23,Gold,true,1.5f);
                }
                if (t > 1)
                {
                    p.Key("X",x-77,h*.952f,32,Gold);
                    p.Text("Descend",x+32,h*.952f,24,Ivory,true,1.5f);
                }
                break;
            case Phase.Descend:
                Bars(.096f);
                p.Shade(SmoothStep(0,1,(t-1.43f)/.82f));
                break;
            case Phase.Death:
                Bars(.091f*Clamp01(t*2));
                p.Shade(SmoothStep(0,.9f,t/2));
                break;
        }
        p.Alpha = 1;
    }
}

} // namespace Cryptbound
