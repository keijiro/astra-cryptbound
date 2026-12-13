using UnityEngine;
using static UnityEngine.Mathf;
using static Cryptbound.Manuscript;

namespace Cryptbound {

public sealed partial class CryptboundController
{
    readonly string[] _pages = { "Field Guide", "Bestiary", "Enemy Marks", "Gifts I", "Gifts II" };
    readonly string[] _subjects = { "Skeleton", "Skeleton Lord", "Ghost", "Ghost Lord", "Guardian" };
    int _page, _subject;

    void OpenGuide()
    {
        _guide = true;
        _page = _subject = 0;
        _score.Play("Chime");
    }

    void Page(int horizontal, int vertical)
    {
        if (horizontal != 0)
        {
            _page = (_page+horizontal+_pages.Length)%_pages.Length;
            _score.Play("Chime",.46f,1.04f);
        }
        else if (vertical != 0 && _page == 1)
        {
            _subject = (_subject+vertical+_subjects.Length)%_subjects.Length;
            _score.Play("Chime",.32f);
        }
    }

    void Guide()
    {
        var p = _ink;
        var x = p.X;
        var y = p.Y;
        var count = _pages.Length;
        MenuBackground(_page == 0 ? "CRYPTBOUND" : $"FIELD GUIDE     /     {_page+1} OF {count}",_pages[_page]);
        switch (_page)
        {
            case 0: Instructions(); break;
            case 1: Bestiary(); break;
            case 2: Marks(); break;
            default: Gifts((_page-3)*8); break;
        }
        p.Divider(x,y+294,531,Fade(Gold,.8f));
        p.Key("Z",x-54,y+353,31,Gold);
        p.Text("Back",x+25,y+353,25,Ivory,true,1.7f);
        p.Arrow(x-565,y+353,-1,Gold);
        p.Arrow(x+565,y+353,1,Gold);
        p.Text(_pages[(_page+count-1)%count],x-535,y+353,22,Pale,true,1.6f,-1);
        p.Text(_pages[(_page+1)%count],x+535,y+353,22,Pale,true,1.6f,1);
    }

    void Illustration(Species kind, float x, float y, float size, Color color)
    {
        var p = _ink;
        var radius = size*.43f;
        var a = -.1f*_time;
        var pivot = new Vector2(x,y);
        var last = pivot+new Vector2(Cos(a),Sin(a))*radius;
        for (var i = 1; i <= 96; i++)
        {
            var t = i*PI/48+a;
            var axis = new Vector2(Cos(t),Sin(t));
            var end = pivot+axis*radius;
            p.Line(last.x,last.y,end.x,end.y,1.1f,Fade(color,.42f));
            var inner = end-axis*(i%4 == 0 ? 17 : 8);
            p.Line(inner.x,inner.y,end.x,end.y,1.6f,Fade(color,.39f));
            if (i%12 == 0) p.Diamond(end.x,end.y,3,4,color);
            last = end;
        }
        p.Portrait(kind,x,y,size);
    }

    void Bestiary()
    {
        var p = _ink;
        var x = p.X;
        var y = p.Y;
        var (kind, type, behavior, response, color) = _subject switch
        {
            0 => (Species.Bones, "FRONT RANK",
                  "The skeleton lifts its sword before each cut. It tracks you through the first half of its windup.",
                  "Step aside late or parry the downswing. One counter can fell a fresh skeleton at the gate.", Gold),
            1 => (Species.Lord, "FRONT RANK",
                  "The red mantle marks a lord. Its second cut follows quickly. The Oathbreaker can chain a third.",
                  "Parrying interrupts the entire sequence. An early block leaves you facing another cut.", Rust),
            2 => (Species.Wisp, "SPELLCASTER",
                  "A blue flame forms between its hands. The bolt flies straight toward your position at release.",
                  "Move across its path or parry the bolt on arrival. A counter sends it back through the front rank.", Sky),
            3 => (Species.Revenant, "SPELLCASTER",
                  "The ghost lord casts a fan of violet bolts. Its champion, the Pale Cantor, fires a wider spread.",
                  "Watch the closest bolt. A successful counter clears the other projectiles in flight.", (Color)new Color32(207,144,255,255)),
            _ => (Species.Warden, "FLOOR GUARDIAN",
                  "Each golem has a different sequence. Below half health its core burns red and its pace quickens.",
                  "Leave the glowing area or parry at impact. For a pincer attack, stand between the two fists.", Pale)
        };
        for (var i = 0; i < _subjects.Length; i++)
        {
            var xx = x-617;
            var yy = y-134+72*i;
            var on = i == _subject;
            if (on)
            {
                p.Diamond(xx-23,yy,4,13,Pale);
                p.Wash(xx-23,yy-29,300,58,Fade(Gold,.23f),Fade(Gold,0),true);
            }
            p.Text(_subjects[i],xx,yy,24,on ? Pale : Mist,true,1,-1);
        }
        p.Text("UP  /  DOWN     SELECT",x-617,y+218,17,Gold,false,2,-1);
        Illustration(kind,x-96,y+18,448,color);
        var left = x+195;
        p.Text(type,left,y-146,20,color,false,4,-1);
        p.Text(_subjects[_subject],left,y-91,38,Ivory,true,1,-1);
        p.Text(behavior,left,y+3,24,Ivory,false,0,-1,454,122);
        p.Text("TACTICS",left,y+100,19,Gold,false,4,-1);
        p.Text(response,left,y+177,23,Ivory,false,0,-1,454,114);
    }

    void Marks()
    {
        var p = _ink;
        var x = p.X;
        var y = p.Y;
        Illustration(Species.Revenant,x-383,y+2,438,new Color32(207,144,255,255));
        p.Text("Look for a mark by the health bar.",x-383,y+249,22,Gold);
        void Entry(int row, Mark mark, string copy)
        {
            var top = y-183+122*row;
            var tint = MarkColor(mark);
            p.Star(x-64,top,13,tint);
            p.Text(mark.ToString(),x-34,top,26,tint,true,1.7f,-1);
            p.Text(copy,x-34,top+55,23,Ivory,false,0,-1,648,74);
        }
        Entry(0,Mark.Swift,"These enemies close the distance and wind up faster. Follow the warning instead of relying on a familiar rhythm.");
        Entry(1,Mark.Bulwark,"A blue ward absorbs sword blows. One counter breaks the entire ward and deals full damage.");
        Entry(2,Mark.Ravenous,"A hit that wounds you restores twice that much health to its attacker. Guard or dodge to deny the healing.");
        Entry(3,Mark.Echoing,"Expect another cut or a delayed bolt. Parry the first hit and counter to stop the follow-up.");
    }

    static Color MarkColor(Mark mark) => mark switch
    {
        Mark.Swift => Pale,
        Mark.Ravenous => Rust,
        Mark.Echoing => new Color32(216,163,255,255),
        _ => Sky
    };

    void Gifts(int start)
    {
        var p = _ink;
        for (var i = 0; i < 8; i++)
        {
            var gift = (Gift)(start+i);
            var x = p.X-643+i/4*684;
            var y = p.Y-180+i%4*126;
            var talent = _legend[(int)gift];
            var rank = Journey?.Rank(gift) ?? 0;
            p.Icon(gift,x+36,y+29,73);
            p.Text(talent.Name,x+94,y,25,rank > 0 ? Jade : Pale,true,1,-1);
            for (var j = 0; j < talent.MaxRank; j++)
            {
                var px = x+575-j*18;
                p.Diamond(px,y,6,8,j < rank ? Jade : Gold);
                if (j >= rank) p.Diamond(px,y,4,6,Ink);
            }
            p.Text(talent.Detail,x+94,y+51,22,Ivory,false,0,-1,504,66);
        }
    }

    void Instructions()
    {
        var p = _ink;
        var x = p.X;
        var y = p.Y;
        void Entry(int column, int row, Gift gift, string heading, string copy)
        {
            var xx = x+(column-.5f)*665-315;
            var yy = y-177+row*147;
            p.Icon(gift,xx+34,yy+26,71);
            p.Text(heading,xx+97,yy,26,Pale,true,1,-1);
            p.Text(copy,xx+97,yy+64,23,Ivory,false,0,-1,515,93);
        }
        Entry(0,0,Gift.Stride,"Arrow keys    /    Move",
              "Move forward to descend. Strafe or retreat to evade. Your sword and shield face the threat automatically.");
        Entry(0,1,Gift.Flurry,"X    /    Strike",
              "Hold X to keep attacking. Close the gap to slay ghosts. Avoid taking damage to build a hit chain.");
        Entry(0,2,Gift.Bastion,"Z    /    Guard",
              "Hold Z to block. Both time and impacts drain stamina. Release Z to recover, especially after a guard break.");
        Entry(1,0,Gift.Wrath,"Z    /    Perfect parry",
              "Press Z just before a hit, as the warning turns gold. Guard against spells just before they reach you.");
        Entry(1,1,Gift.Arc,"X    /    Counter",
              "Press X again during the golden opening. A counter deals heavy damage and restores stamina.");
        Entry(1,2,Gift.Crystal,"Beyond the gate",
              "Earn skills from kills. Pass left at the shrine for health or right for experience. Slay the guardian to reach the next floor.");
        p.Text("Clear eight floors to enter the endless Abyss. Each milestone unlocks a new starting oath.",x,y+257,22,Gold);
    }

}

} // namespace Cryptbound
