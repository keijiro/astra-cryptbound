using UnityEngine;
using static UnityEngine.Mathf;
using static Cryptbound.Manuscript;

namespace Cryptbound {

public sealed partial class CryptboundController
{
    readonly Talent[] _legend = Run.CreateTalents();
    readonly string[] _options = { "Resume", "Music", "Effects", "Camera shake", "Field guide", "Abandon run" };
    readonly int[] _thresholds = { 1, 2, 3, 5, 8 };

    static string Duration(float seconds) => $"{(int)seconds / 60:00}:{(int)seconds % 60:00}";

    void Cover()
    {
        var p = _ink;
        var x = p.Width * .307f;
        var y = p.Y;
        var t = _titleTime;
        var wave = .5f+.5f*Sin(_time*2.86f);
        p.Wash(0,0,p.Width*.67f,p.Height,Fade(Ink,.83f),Fade(Ink,0),true);
        p.Wash(0,p.Height-196,p.Width,196,Fade(Ink,0),Fade(Ink,.84f));
        p.Wash(0,0,p.Width,143,Fade(Ink,.63f),Fade(Ink,0));
        p.Alpha = SmoothStep(0,1,t/.54f);
        p.Logo(x,y-148-20*(1-p.Alpha),Min(p.Width*.56f,935));
        p.Alpha = SmoothStep(0,1,(t-.2f)/.42f);
        var baseY = y+57;
        var edge = Fade(Gold,.67f+wave*.32f);
        p.Wash(x-288,baseY-36,288,72,Fade(Ink,0),Fade(Ink,.89f),true);
        p.Wash(x,baseY-36,288,72,Fade(Ink,.89f),Fade(Ink,0),true);
        for (var i = -1; i <= 1; i += 2)
        {
            var top = baseY+35*i;
            p.Wash(x-273,top,273,1.3f,Fade(Gold,0),edge,true);
            p.Wash(x,top,273,1.3f,edge,Fade(Gold,0),true);
            p.Star(x+i*(229+4*wave),baseY,10+wave*3,edge);
        }
        p.Key("X",x-153,baseY,36,Pale);
        p.Text("Enter the Crypt",x+30,baseY,31,Color.Lerp(Ivory,Pale,wave),true,2.15f);
        p.Key("Z",x-88,baseY+82,29,Gold);
        p.Text("Field Guide",x+24,baseY+82,22,Ivory,true,1.65f);
        if (Unlocked > 0)
        {
            var yy = y+257;
            p.Arrow(x-215,yy,-1,Gold);
            p.Arrow(x+215,yy,1,Gold);
            p.Text("STARTING OATH",x,yy-30,17,Gold,false,3.8f);
            p.Text(_oath == 0 ? "Unsworn" : _legend[(int)_boons[_oath-1]].Name,x,yy+6,26,Ivory,true,1.4f);
            var desc = _oath == 0 ? "Begin without a blessing." : _legend[(int)_boons[_oath-1]].Detail;
            p.Text(desc,x,yy+48,21,Mist);
        }
        if (_best > 0)
        {
            p.Text($"BEST   {_best:N0}",46,p.Height-49,18,Gold,false,2,-1);
            p.Text($"FLOORS CLEARED   {_depth}",p.Width-46,p.Height-49,18,Gold,false,2,1);
        }
        p.Key("Esc",p.X-40,p.Height-50,26,Mist,54);
        p.Text("Quit",p.X+22,p.Height-50,21,Mist);
        p.Alpha = 1;
        p.Shade(1-SmoothStep(0,1,t/.35f));
    }

    void MenuBackground(string label, string title)
    {
        var p = _ink;
        var x = p.X;
        var y = p.Y;
        p.Shade(.92f);
        p.Wash(0,0,p.Width,239,Fade(Ink,.72f),Fade(Ink,0));
        p.Wash(0,p.Height-236,p.Width,236,Fade(Ink,0),Fade(Ink,.76f));
        p.Text(label,x,y-360,20,Gold,false,5);
        p.Text(title,x,y-296,58,Ivory,true,3);
        p.Divider(x,y-237,531,Gold);
    }

    void PausePage()
    {
        var p = _ink;
        var x = p.X;
        var y = p.Y;
        var r = Journey;
        if (_confirm)
        {
            p.Shade(.87f);
            p.Text("Abandon this run?",x,y-90,52,Ivory,true,2);
            p.Divider(x,y-33,442,Gold);
            p.Text("Your record and unlocked oaths will be saved. This run will end.",x,y+20,25,Mist);
            p.Key("Z",x-191,y+106,32,Gold);
            p.Text("Go back",x-107,y+106,23,Ivory,true,1.2f);
            p.Key("X",x+57,y+106,32,Gold);
            p.Text("Abandon",x+149,y+106,23,Pale,true,1.2f);
            return;
        }
        MenuBackground($"B{r.Floor}     /     {r.Place.ToUpperInvariant()}", "Paused");
        var left = x-565;
        for (var i = 0; i < _options.Length; i++)
        {
            var active = i == _row;
            var yy = y-161+71*i;
            if (active)
            {
                p.Wash(left-22,yy-29,545,58,Fade(Gold,.19f),Fade(Gold,0),true);
                p.Diamond(left-22,yy,5,14,Gold);
            }
            p.Text(_options[i],left+9,yy,25,active ? Pale : Mist,true,1,-1);
            if (i is < 1 or > 3) continue;
            var v = i == 1 ? _score.Music : i == 2 ? _score.Sound : _motion;
            var start = left+275;
            p.Rect(start,yy-3,165,6,Fade(Ivory,.22f));
            p.Rect(start,yy-3,165*v,6,active ? Pale : Gold);
            p.Diamond(start+165*v,yy,4,9,active ? Ivory : Gold);
            if (active)
            {
                p.Arrow(start-21,yy,-1,Gold);
                p.Arrow(start+185,yy,1,Gold);
            }
            p.Text($"{RoundToInt(v*100)}",start+230,yy,22,Ivory);
        }
        var xx = x+315;
        p.Text($"Level  {r.Level}",xx,y-162,31,Pale,true,1.5f);
        p.Text($"{r.Strength} attack     /     {r.Kills} slain     /     {Duration(r.Elapsed)}",xx,y-112,23,Ivory);
        p.Divider(xx,y-70,265,Fade(Gold,.64f));
        var count = 0;
        for (var i = 0; i < r.Ranks.Length; i++)
        {
            if (r.Ranks[i] == 0) continue;
            var sx = xx-235+count%2*257;
            var sy = y-27+38*(count/2);
            p.Icon((Gift)i,sx,sy,34);
            p.Text(r.Talents[i].Name,sx+24,sy,21,Ivory,false,.1f,-1);
            p.Text($"{r.Ranks[i]}",sx+206,sy,21,Gold);
            count++;
        }
        if (count == 0) p.Text("No skills learned yet.",xx,y+20,23,Mist);
        p.Divider(x,y+294,530,Gold);
        p.Text("Arrows   /   Select and adjust      •      X   /   Confirm      •      Esc   /   Resume",x,y+351,23,Ivory);
    }

    void Rewards()
    {
        var p = _ink;
        var r = Journey;
        var x = p.X;
        var y = p.Y;
        var fade = SmoothStep(0,1,_rewardTime/.31f);
        p.Alpha = fade;
        p.Shade(.9f);
        p.Text($"LEVEL  {r.Level}   /   +12 HEALTH   /   +4 STAMINA   /   {r.Strength} ATTACK",x,y-362,20,Gold,false,3);
        p.Text("Choose a Gift",x,y-292,58,Ivory,true,2);
        p.Divider(x,y-225,537,Gold);
        var wave = Sin(_time*3)*.5f+.5f;
        for (var i = 0; i < r.ChoiceCount; i++)
        {
            var gift = r.Choices[i];
            var info = r.Talents[(int)gift];
            var rank = r.Rank(gift);
            var active = i == _selected;
            var xx = x+434*(i-(r.ChoiceCount-1)*.5f);
            var yy = y+46-(active ? 12 : 0)+36*(1-fade);
            var left = xx-197;
            var top = yy-218;
            var col = active ? Pale : Fade(Gold,.65f);
            p.Wash(left,top,394,436,active ? new(.21f,.158f,.102f,.98f) : new(.081f,.086f,.113f,.96f),Fade(Ink,.96f));
            p.Frame(left,top,394,436,col,active ? 2 : 1);
            p.Frame(left+7,top+7,380,422,Fade(col,.27f));
            for (var side = -1; side <= 1; side += 2)
            {
                var q = xx+side*190;
                p.Diamond(q,top+7,7,7,col);
                p.Diamond(q,top+429,7,7,col);
                if (active)
                {
                    p.Line(q,top+7+39,q-side*39,top+7,1.25f,col);
                    p.Line(q,top+429-39,q-side*39,top+429,1.25f,col);
                }
            }
            if (active)
            {
                p.Star(xx,top,14+wave*4,Pale);
                p.Star(xx,top+436,14+wave*4,Pale);
            }
            p.Icon(gift,xx,yy-116,active ? 131 : 119,active ? 1 : .86f);
            p.Text(info.Name,xx,yy-9,30,active ? Pale : Ivory,true,1);
            p.Divider(xx,yy+27,145,Fade(col,.68f));
            p.Text(info.Detail,xx,yy+95,23,active ? Ivory : Mist,false,0,0,322,110);
            var next = rank == 0 ? "NEW" : "UPGRADE";
            p.Text($"{next}    /    RANK  {rank+1} OF {info.MaxRank}",xx,yy+170,17,active ? Gold : Mist,false,2.4f);
        }
        p.Arrow(x-187,y+351,-1,Gold);
        p.Arrow(x-150,y+351,1,Gold);
        p.Text("Select",x-81,y+350,24,Ivory,true,1);
        p.Key("X",x+51,y+351,33,Pale);
        p.Text("Learn",x+135,y+350,24,Pale,true,1);
        p.Alpha = 1;
    }

    void Epitaph()
    {
        var p = _ink;
        var x = p.X;
        var y = p.Y;
        var r = Journey;
        p.Alpha = SmoothStep(0,1,r.Clock/.65f);
        MenuBackground($"B{r.Floor}     /     {r.Place.ToUpperInvariant()}", "You Have Fallen");
        p.Text("SCORE",x,y-168,20,Gold,false,5);
        p.Text($"{r.Score:N0}",x,y-101,64,Pale,true,2);
        p.Text($"Best   {_best:N0}       /       Run   {_runs}",x,y-37,24,Mist);
        void Stat(int i, string title, string value)
        {
            var xx = x+(i-2)*228;
            p.Text(value,xx,y+79,35,Ivory,true,1);
            p.Text(title,xx,y+134,19,Gold,false,2);
        }
        Stat(0,"LEVEL",$"{r.Level}");
        Stat(1,"SLAIN",$"{r.Kills}");
        Stat(2,"COUNTERS",$"{r.Counters}");
        Stat(3,"BEST CHAIN",$"{r.BestCombo}");
        Stat(4,"TIME",Duration(r.Elapsed));
        p.Divider(x,y+211,531,Gold);
        var message = Unlocked < _boons.Length ? $"Clear B{_thresholds[Unlocked]} to unlock the oath of {_legend[(int)_boons[Unlocked]].Name}." :
                                               "All starting oaths unlocked.";
        p.Text(message,x,y+262,23,Mist);
        p.Key("X",x-245,y+352,36,Pale);
        p.Text("Try Again",x-127,y+351,27,Pale,true,1.5f);
        p.Key("Z",x+61,y+352,34,Gold);
        p.Text("Main Menu",x+189,y+351,25,Ivory,true,1.5f);
        p.Alpha = 1;
    }
}

} // namespace Cryptbound
