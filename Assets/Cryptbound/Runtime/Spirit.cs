using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

namespace Cryptbound {

// These are rigid sculptures. Poses and trails are evaluated in the
// character's own frame, so both hands follow the current target.
sealed class Spirit
{
    public Transform Root { get; }
    public Vector3 Center => _body.position;
    public Vector3 Hand => _right != null ? _right.position : _body.position;
    public Vector3 Tip => _right != null ? _right.TransformPoint(Blade) : _body.position;
    public Vector3 GuardPoint => _left.TransformPoint(new(-.065f,.01f,.086f));
    Vector3 Blade => Kind == Species.Lord ? new(-.011f,.511f,.11f) : up*.556f;
    public Species Kind { get; }
    public Foe Enemy { get; set; }

    readonly Transform _body, _right, _left;
    readonly Material _material;
    readonly Vector3[] _edge = new Vector3[14], _heel = new Vector3[14];
    readonly float[] _age = new float[14];
    readonly float _size;
    readonly Light _light;
    readonly bool _boss, _caster;
    readonly Regalia _regalia;
    int _head, _samples;
    float _turn, _born, _stance, _clash;
    Color _energy;
    int _type;

    public Spirit(Art art, Transform root, Species species)
    {
        Kind = species;
        var name = species.ToString();
        Root = Art.Node(name,root);
        _material = art.Own(new Material(art.Skin(name)));
        _boss = species == Species.Warden;
        _caster = species is Species.Wisp or Species.Revenant;
        (_size, _type, _energy) = species switch
        {
            Species.Knight => (1.96f, 1, Art.Azure),
            Species.Wisp => (1.89f, 2, Art.Azure),
            Species.Revenant => (2.1f, 3, Art.Violet),
            Species.Lord => (2.24f, 0, Art.Blood),
            Species.Warden => (4.75f, 4, Art.Amber),
            _ => (2.05f, 0, Art.Amber)
        };
        Transform Part(string part)
        {
            var t = Art.Draw(part,art.Shape(name,part),_material,Root);
            t.localScale = one * _size;
            return t;
        }
        _body = Part("Body");
        if (_boss) _regalia = new Regalia(art,_body);
        if (!_caster)
        {
            _right = Part("Right");
            _left = Part("Left");
        }
        if (species != Species.Knight)
            _light = Art.Lamp(Root, zero, _energy, _boss ? 7 : 4, 0);
        if (_type != 0) _material.SetVector("_LightColor",_energy);
        Root.gameObject.SetActive(false);
    }

    public void Bind(Foe e)
    {
        Enemy = e;
        _born = _clash = 0;
        _turn = 180;
        Root.localScale = one * (e.Champion ? 1.25f : 1);
        _samples = 0;
        Root.gameObject.SetActive(true);
    }

    public void Hide()
    {
        Enemy = null;
        _samples = 0;
        Root.gameObject.SetActive(false);
    }

    static float Ease(float a, float b, float x)
      => SmoothStep(0,1,InverseLerp(a,b,x));

    static void Pose(Transform node, Vector3 pos, Vector3 angles)
      => node.SetLocalPositionAndRotation(pos,Quaternion.Euler(angles));

    // The impact streak and the animated hand must use the same stroke.
    public static int Finisher(Run run)
      => run.Duelist.Caster ? 0 : run.Duelist.Boss ? run.Parries%2*2 : (run.Parries-1)%3;

    public void Player(Run run, float time, float dt, Radiance fx)
    {
        var title = run == null;
        var guard = !title && (run.Guarding || run.Phase == Phase.Parry);
        var counter = !title && run.Phase == Phase.Riposte;
        var injury = title ? 0 : run.Injury / .46f;
        var recoil = title ? 0 : run.BlockRecoil / .29f;
        var dying = !title && run.Phase is Phase.Death or Phase.End;
        var death = dying ? (run.Phase == Phase.End ? 1 : Ease(.1f,2,run.Clock)) : 0;
        var velocity = title ? zero : Art.World(run.Velocity);
        var moving = Clamp01(velocity.magnitude * .23f);
        var facing = title ? 0 : run.Facing * Rad2Deg;
        if (!title && run.IsCounter) facing = Atan2(run.Duelist.Pos.X-run.Hero.X,run.Duelist.Pos.Y-run.Hero.Y)*Rad2Deg;
        if (!title && run.Phase == Phase.Descend) facing = 0;
        _turn = LerpAngle(_turn, facing, title ? 1 : 1-Exp(-dt*18));
        _stance = MoveTowards(_stance,guard ? 1 : 0,dt*12);
        var p = title ? zero : Art.World(run.Hero);
        if (!title && run.Phase == Phase.Descend)
            p.z += Ease(.42f,2.28f,run.Clock) * run.Distance;
        var bob = .045f*Sin(time*2.4f)+moving*.046f*Sin(time*8);
        p.y = 1.16f+bob - .84f*death;
        Root.SetPositionAndRotation(p,Quaternion.Euler(0,_turn,0));
        var over = !title && run.Phase == Phase.Parry;
        var rightPos = new Vector3(.5f,-.14f+.046f*Sin(time*3),.36f);
        var sword = new Vector3(51,14,-29);
        var yaw = -13f;
        var lean = 0f;
        var lunge = 0f;
        if (title)
        {
            rightPos = new(.47f,-.31f,.47f);
            sword = new(14,-15,-18);
            yaw = 7;
        }
        else if (counter || run.Striking)
        {
            var k = counter ? run.Clock / .96f : run.Stroke;
            var form = counter ? Finisher(run) : run.SwingIndex;
            var follow = form == 1;
            var slam = form == 2;
            var swing = Ease(counter ? .28f : .17f,counter ? .535f : .49f,k);
            var heft = Ease(0,.15f,k)*(1-Ease(.59f,1,k));
            var s = follow ? -1 : 1;
            var from = follow ? new Vector3(-.54f,.04f,.57f) : new Vector3(.85f,.44f,.08f);
            var to = follow ? new Vector3(.85f,.42f,.42f) : new Vector3(-.47f,-.15f,.6f);
            if (slam) { from = new(.31f,.82f,.07f); to = new(.14f,-.44f,.73f); }
            var center = Lerp(from,to,swing);
            center.z += .58f*Sin(swing*PI);
            rightPos = Lerp(rightPos,center,heft);
            var start = follow ? new Vector3(60,-84,8) : new Vector3(17,93,-43);
            var end = follow ? new Vector3(55,89,-19) : new Vector3(103,-77,22);
            if (slam) { start = new(-54,0,-12); end = new(158,-4,0); }
            sword = Lerp(sword,Lerp(start,end,swing),heft);
            yaw += s*(40-85*swing)*heft;
            lean = (swing*27-11)*heft;
            lunge = .21f*Sin(k*PI);
        }
        var leftPos = Vector3.Lerp(new(-.48f,-.085f,.39f),new(-.005f,.12f,.92f-recoil*.26f),_stance);
        var shield = Vector3.Lerp(new(8,-19,9),new(-5,34,-7),_stance);
        if (title)
        {
            leftPos = new(-.43f,-.16f,.38f);
            shield = new(5,35,-8);
        }
        if (over)
        {
            leftPos += up*.17f;
            shield.z -= 14;
            // Keep the blade poised below the opponent's face.
            sword += new Vector3(41,18,8)*Ease(0,.15f,run.Clock);
        }
        rightPos += new Vector3(.15f,.1f,-.15f)*_stance;
        Pose(_body,new(0,-.09f*_stance,lunge-.16f*injury),
             new(lean+moving*9+_stance*13-injury*24+death*57,yaw+_stance*32,-velocity.x*2+injury*10));
        Pose(_right,rightPos+down*death*.46f,sword);
        Pose(_left,leftPos+down*death*.31f,shield);
        _material.SetVector("_Effect",new Vector4(injury*injury*.51f,death*.86f,_stance*.51f,1));
        var charge = title ? .28f : run.Empowered ? 1.6f : .6f;
        var hue = title || !run.Empowered ? Art.Azure : Art.Amber;
        Veil(fx, p, time,Art.Azure,.8f*(1-death));
        fx.Halo(_right.position,.49f,hue*.36f);
        fx.Halo(_left.position,.53f,Art.Azure*.41f);
        if (_stance > .04f)
        {
            var front = GuardPoint;
            var scale = over ? 1.67f : 1.44f;
            fx.Sprite(front,scale,scale,(over ? Art.Sun : Art.Azure)*(_stance*.79f),5,time*.18f);
            fx.Halo(front,scale,Art.Azure*(_stance*.48f));
        }
        if (!title && run.Empowered) fx.Line(Hand,Tip,.094f,hue*.96f);
        Ribbon(fx,dt,counter ? run.Clock is > .23f and < .6f : !title && run.Stroke is > .14f and < .55f,
               counter ? Art.Sun*3.8f : hue*(.86f+charge));
    }

    void Veil(Radiance fx, Vector3 p, float time, Color col, float brightness)
    {
        for (var i = 0; i < 6; i++)
        {
            var k = i*1.8f;
            var q = p + Root.right * (.28f*Sin(k+time*.68f)) -
                    Root.forward * (.15f+.12f*Sin(k*3)) + down*(.64f+.18f*Cos(k+time));
            fx.Sprite(q,.51f,.95f,col*(brightness*.62f),4,.24f*Sin(k+time),k);
        }
        fx.Halo(p+down*.81f,1.7f,col*brightness*.46f);
    }

    public void Animate(Run r, float time, float dt, Radiance fx, Color accent, Vector3 guard)
    {
        var e = Enemy;
        var near = r.IsCounter && r.Duelist == e;
        var locked = near && r.Phase == Phase.Parry && !_caster;
        _clash = MoveTowards(_clash,locked ? 1 : 0,dt*(locked ? 7.5f : 4.6f));
        var lockWeight = SmoothStep(0,1,_clash);
        var speed = r.IsCounter ? .09f : 1;
        if (!e.Alive && r.Phase == Phase.Shatter) speed = 1;
        _born += dt*speed;
        var appear = _boss ? Ease(0,1.4f,_born) : Ease(0,.43f,_born);
        var dying = !e.Alive;
        var death = !dying ? 0 : _boss ?
                    (r.Phase == Phase.Shatter ? Ease(.11f,1.74f,r.Clock) : r.IsCounter ? 0 : 1) :
                    Ease(0,.8f,e.Time);
        var phase = time + e.Serial*2;
        var target = r.Hero-e.Pos;
        var face = Atan2(target.X,target.Y)*Rad2Deg;
        _turn = LerpAngle(_turn,face,1-Exp(-dt*7));
        var prep = e.State == ActionState.Prepare;
        var impact = e.State == ActionState.Release;
        var wind = prep ? Ease(0,.76f,e.Progress) : impact ? 1-Ease(0,.31f,e.Progress) : 0;
        var lash = prep ? Ease(.8f,1,e.Progress) :
                   impact ? 1-Ease(.28f,1,e.Progress) : 0;
        var daze = e.State == ActionState.Dazed ? 1-Ease(.48f,1,e.Progress) : 0;
        var floatY = .073f*Sin(phase*2.6f)+(_caster ? .12f*Sin(phase*2) : 0);
        var h = _boss ? 2.55f : _caster ? 1.81f : 1.28f;
        if (e.Champion) h += .28f;
        var p = Art.World(e.Pos,h+floatY);
        p.y -= (1-appear)*(_boss ? 3.3f : 1.55f);
        p.y -= death * h * .56f;
        if (_boss && prep && e.Art == Technique.Rush)
        {
            var charge = Ease(.67f,1,e.Progress);
            var goal = Art.World(e.Aim,p.y) + forward*2.38f;
            p = Lerp(p,goal,charge);
            p.y += Sin(charge*PI)*.63f;
            fx.Halo(p+up*.56f,5.6f,Art.Amber*charge);
        }
        // Recoil for the close-up without changing range in the simulation.
        if (lockWeight > 0)
        {
            var recoil = (_boss ? 3.55f : e.Champion ? 2.86f : 2.62f) - target.Length();
            p -= Art.World(target).normalized*(lockWeight*Clamp(recoil,-.62f,1.52f));
        }
        Root.SetPositionAndRotation(p,Quaternion.Euler(0,_turn,0));
        var tilt = e.Flinch*49 + daze*18;
        var turn = e.Mirrored ? -1 : 1;
        var kick = e.Flash > 0 ? .37f : 0;
        if (_boss)
        {
            var hue = e.Furious ? Art.Blood : Color.Lerp(Art.Amber,accent,r.Floor == 1 ? 0 : .61f);
            _energy = hue;
            _material.SetVector("_LightColor",hue);
            Pose(_body,new(0,wind*.24f,.42f*lash-death*.71f),
                 new(-wind*14+lash*32-tilt*.52f,turn*(wind*20-lash*34),death*44));
            var targetArm = e.Mirrored ? _left : _right;
            void Fist(Transform hand, float side)
            {
                var both = e.Art is Technique.Quake or Technique.Pincer or Technique.Rift;
                var active = hand == targetArm || both;
                var w = active ? wind : 0;
                var s = active ? lash : 0;
                var sweep = e.Art == Technique.Sweep;
                var rest = new Vector3(side*1.47f,-.84f+.12f*Sin(phase*3+side),.89f);
                var high = new Vector3(side*1.75f,sweep ? .12f : 1.48f,sweep ? .47f : .56f);
                var smash = new Vector3(side*(sweep ? -1.75f : both ? .74f : .1f),
                                        sweep ? -.97f : -1.84f,sweep ? 2 : 2.64f);
                if (e.Art == Technique.Rift)
                {
                    high = new Vector3(side*.57f,1.81f,.73f);
                    smash = new Vector3(side*.61f,-1.82f,1.79f);
                }
                if (e.Art == Technique.Pincer)
                {
                    high = new Vector3(side*2.59f,.61f,1.12f);
                    var goal = Art.World(Run.PincerPoint(e,-(int)side),.63f);
                    smash = Root.InverseTransformPoint(goal);
                }
                if (e.Art == Technique.Rush && active)
                {
                    high = new Vector3(side*1.04f,.15f,1.55f);
                    smash = new Vector3(side*.44f,-.95f,2.18f);
                }
                var pos = Lerp(Lerp(rest,high,w),smash,s);
                if (lockWeight > 0)
                {
                    var strike = Root.InverseTransformPoint(guard) +
                                 new Vector3(side*.15f,.23f,-.73f);
                    pos = Lerp(pos,hand == targetArm ? strike : rest+up*.91f,lockWeight);
                }
                pos += new Vector3(side*1.81f,-1.57f,1.23f)*death;
                Pose(hand,pos,new(-w*39+s*58,side*(w*35-13),-side*(w*42+s*59)));
                fx.Halo(hand.position,2.4f,hue*(.49f+w));
                if (active && prep)
                    fx.Sprite(hand.position+Root.forward*.65f,1.95f,1.95f,hue*(1.8f*w),5);
            }
            Fist(_right,1);
            Fist(_left,-1);
            hue *= 1-death;
            var gem = _body.TransformPoint(new(0,.032f,.124f));
            fx.Halo(gem,2.66f,hue*(1+wind));
            fx.Sprite(gem,1.67f,1.67f,hue*4,7,time*.24f);
            fx.Sprite(gem,.82f,.82f,hue*3.7f,11);
            fx.Ground(Art.World(e.Pos,.037f),5.55f,hue*.73f);
            _light.transform.position = gem + Root.forward;
            _light.color = hue;
            _light.intensity = 4.3f+9*wind;
            _regalia.Dress(r.Floor,time,death,hue,fx);
        }
        else if (_caster)
        {
            Pose(_body,new(0,.12f*wind,.27f*lash),new(-wind*18+lash*34-tilt,13*Sin(phase),death*37));
            var eyes = _body.TransformPoint(new(0,.319f,.103f));
            fx.Halo(eyes,.52f,_energy*.83f*(1-death));
            fx.Sprite(eyes,.27f,.27f,_energy*1.34f*(1-death),7);
            Veil(fx,p,time,_energy,.5f*(1-death));
            for (var i = -1; i <= 1; i+=2)
            {
                var palm = _body.TransformPoint(new(i*.26f,-.017f,.269f));
                fx.Halo(palm,.84f,_energy*.62f*(1-death));
                if (!prep) continue;
                float d = .11f+.51f*wind;
                fx.Sprite(palm,d,d,_energy*3,11);
                fx.Sprite(palm,d*1.86f,d*1.86f,_energy*2,5,time*2);
            }
            _light.transform.localPosition = new(0,.2f,1);
            _light.intensity = 2.1f+4.1f*wind;
        }
        else
        {
            var right = new Vector3(.58f,.005f+Sin(phase*3)*.055f,.38f);
            var high = e.Mirrored ? new Vector3(-.57f,.41f,.59f) : new Vector3(.84f,.67f,.08f);
            var low = new Vector3(-turn*.45f,-.3f,.92f);
            var sword = new Vector3(14,11,-17);
            var windAngles = new Vector3(-52,turn*43,-turn*32);
            var strikeAngles = new Vector3(127,-turn*51,turn*25);
            Pose(_right,Lerp(Lerp(right,high,wind),low,lash)+down*(daze*.42f+death),
                 Lerp(Lerp(sword,windAngles,wind),strikeAngles,lash)+forward*death*104);
            Pose(_left,new(-.5f-.16f*wind,-.07f-.23f*wind-.4f*daze,.5f-.31f*wind),
                 new(7,-9-25*wind,12-33*wind+51*death));
            Pose(_body,new(0,.1f*wind,.27f*lash-.22f*daze),
                 new(-wind*19+31*lash-tilt+death*58,turn*(wind*31-52*lash),death*37));
            if (lockWeight > 0)
            {
                // Track the shield with the tip of the sword. Both models
                // keep the hand as their pivot but have different blades.
                var to = Root.InverseTransformPoint(guard);
                var axis = new Vector3(-.41f,-.64f,1).normalized;
                var point = to - axis * (Blade.magnitude * _size * .97f);
                var pose = Quaternion.FromToRotation(Blade,axis);
                _right.localPosition = Lerp(_right.localPosition,point,lockWeight);
                _right.localRotation = Quaternion.Slerp(_right.localRotation,pose,lockWeight);
                _body.localRotation *= Quaternion.Euler(new Vector3(7,-13,6*turn)*lockWeight);
                _left.localPosition -= forward*.33f*lockWeight;
            }
            var brow = _body.TransformPoint(new(0,.341f,.104f));
            fx.Halo(brow,.37f,_energy*(.16f+wind*.49f)*(1-death));
            if (prep)
            {
                fx.Halo(Tip,.52f+wind,Art.Blood*wind*2.5f);
                fx.Line(Hand,Tip,.12f,Art.Blood*wind);
            }
            Ribbon(fx,dt*speed,lash > .03f,Art.Amber*1.7f);
            _light.transform.localPosition = new(.4f,.6f,.78f);
            _light.intensity = .32f+1.98f*wind+2.7f*lockWeight;
        }
        _light.intensity *= (1-death)*appear*fx.Gain;
        var tint = _boss ? _regalia.Tint : r.IsCounter && !near ? new(.31f,.31f,.38f,.32f) : Color.white;
        _material.SetColor("_Color",tint);
        _material.SetVector("_Effect",new Vector4(kick,death,wind*.83f+(near ? .41f : 0),_type));
        if (e.Alive && e.Champion)
        {
            var crown = p+up*.56f-Root.forward*.38f;
            fx.Sprite(crown,2.61f,2.61f,Art.Amber*.87f,5,time*.42f);
            fx.Halo(crown,2.93f,Art.Sun*.21f);
            fx.Ground(Art.World(e.Pos,.054f),2.83f,Art.Sun*.38f);
            _light.intensity *= 1.3f;
        }
        if (e.Alive && !_boss && e.Mark != Mark.None)
        {
            var hue = e.Mark switch
            {
                Mark.Swift => Art.Sun,
                Mark.Bulwark => Art.Azure,
                Mark.Ravenous => Art.Blood,
                _ => Art.Violet
            };
            if (e.Armor > 0)
            {
                var center = p+Root.forward*.59f;
                fx.Sprite(center,1.96f,1.96f,hue*.55f,5,time*.24f);
                fx.Halo(center,1.7f,hue*.26f);
            }
            else if (e.Mark != Mark.Bulwark)
            {
                for (var i = 0; i < 5; i++)
                {
                    var t = phase*2.3f+i*PI*.4f;
                    var a = p + new Vector3(.71f*Sin(t),-.37f+.14f*Sin(t+phase),.62f*Cos(t));
                    fx.Sprite(a,.048f,.118f,hue*3,2,t);
                    fx.Halo(a,.36f,hue*.83f);
                }
            }
        }
        if (prep && !_caster && r.Fighting)
        {
            var hit = Art.World(e.Aim,.044f);
            var size = (e.Art == Technique.Quake ? 2.12f : e.Boss ? 1.68f : 1.48f) * (2/.9f);
            var bright = e.Remaining <= r.PerfectWindow;
            var color = (bright ? Art.Sun : Art.Blood)*(.43f+wind);
            if (e.Art == Technique.Pincer)
            {
                for (var side = -1; side <= 1; side += 2)
                {
                    var center = Art.World(Run.PincerPoint(e,side),.065f);
                    fx.Ground(center,3.24f,color,10);
                    fx.Ground(center,3.24f*e.Progress,color*.75f);
                }
                return;
            }
            if (e.Art is Technique.Rift or Technique.Rush)
            {
                var length = e.Art == Technique.Rift ? 9 : e.Origin.Y-e.Aim.Y+1.52f;
                hit.z = e.Origin.Y-length*.5f;
                fx.Lane(hit,e.Art == Technique.Rift ? 1.29f : 1.38f,length,color,e.Progress);
                return;
            }
            if (e.Art == Technique.Sweep)
            {
                size = 9.2f/.9f;
                hit = Art.World(e.Pos,.045f);
            }
            fx.Ground(hit,size,color,10);
            fx.Ground(hit,size*e.Progress,color*.75f);
        }
    }

    void Ribbon(Radiance fx, float dt, bool on, Color color)
    {
        const float duration = .176f;
        for (var i = 0; i < _age.Length; i++) _age[i] += dt;
        if (on && dt > 0)
        {
            _head = (_head+1)%_edge.Length;
            _edge[_head] = Tip;
            _heel[_head] = _right.TransformPoint(up*.066f);
            _age[_head] = 0;
            _samples = Min(_samples+1,_age.Length);
        }
        else if (_age[_head] > duration) _samples = 0;

        for (var i = 0; i < _samples-1; i++)
        {
            var k = (_head+_age.Length-i)%_age.Length;
            var j = (k+_age.Length-1)%_age.Length;
            if (_age[j] > duration) break;
            var col = color * Pow(1-_age[j]/duration,1.4f);
            col.a = 1;
            fx.Quad(_heel[j],_heel[k],_edge[k],_edge[j],col,9);
            fx.Line(_edge[j],_edge[k],.042f,col);
        }
    }
}

} // namespace Cryptbound
