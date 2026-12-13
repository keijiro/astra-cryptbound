using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;
using static Cryptbound.Art;
using Random = UnityEngine.Random;

namespace Cryptbound {

sealed class Stage : System.IDisposable
{
    readonly Art _art = new();
    readonly Camera _camera;
    readonly Vault _vault;
    readonly Radiance _fx;
    readonly List<Spirit> _cast = new();
    readonly Spirit _player;
    readonly VolumeProfile _profile;
    readonly ColorAdjustments _grade;
    readonly ChromaticAberration _prism;
    readonly Vignette _vignette;
    readonly DepthOfField _focus;
    readonly Light _flash;
    readonly List<Particle> _sparks = new(1024);
    readonly List<Wave> _pulses = new(24);
    readonly List<Vector3> _arcs = new(3);
    float _time, _shake, _punch, _roll, _follow, _zoom;
    Vector3 _focusPoint, _eye;
    bool _snap = true;
    public float Intensity { get; set; } = 1;
    public float Shock { get; private set; }

    struct Particle
    {
        public Vector3 Position, Velocity;
        public float Age, Life, Gravity, Size;
        public Color Tint;
    }

    struct Wave
    {
        public Vector3 Position;
        public float Age, Life, Size;
        public Color Tint;
        public bool Ground;
    }

    public Stage(Transform root, Camera camera)
    {
        _camera = camera;
        camera.nearClipPlane = .057f;
        camera.farClipPlane = 53;
        camera.allowHDR = true;
        camera.clearFlags = CameraClearFlags.SolidColor;
        var data = camera.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        data.antialiasingQuality = AntialiasingQuality.High;
        data.dithering = true;
        data.volumeLayerMask = 1;
        _profile = _art.Own(ScriptableObject.CreateInstance<VolumeProfile>());
        var volume = Node("Crypt atmosphere",root).gameObject.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 30;
        volume.sharedProfile = _profile;
        var ao = _profile.Add<ScreenSpaceAmbientOcclusionVolumeOverride>(true);
        ao.mode = ScreenSpaceAmbientOcclusionMode.SSAO;
        ao.quality = ScreenSpaceAmbientOcclusionQuality.Custom;
        ao.afterOpaque = true;
        ao.depthSource = ScreenSpaceAmbientOcclusionDepthSource.Depth;
        ao.sampleCount = ScreenSpaceAmbientOcclusionSampleCount.Medium;
        ao.downsample = true;
        ao.intensity = 1.5f;
        ao.radius = .24f;
        ao.falloffDistance = 28;

        var bloom = _profile.Add<Bloom>();
        bloom.threshold.Override(1.06f);
        bloom.intensity.Override(.46f);
        bloom.scatter.Override(.68f);
        bloom.highQualityFiltering.Override(true);
        _profile.Add<Tonemapping>().mode.Override(TonemappingMode.ACES);
        _grade = _profile.Add<ColorAdjustments>();
        _grade.saturation.Override(-5);
        _grade.contrast.Override(8);
        _grade.postExposure.Override(.17f);
        _vignette = _profile.Add<Vignette>();
        _vignette.intensity.Override(.31f);
        _vignette.smoothness.Override(.42f);
        _prism = _profile.Add<ChromaticAberration>();
        _prism.intensity.Override(.032f);
        _focus = _profile.Add<DepthOfField>();
        _focus.mode.Override(DepthOfFieldMode.Gaussian);
        _focus.gaussianStart.Override(8);
        _focus.gaussianEnd.Override(22);
        _focus.gaussianMaxRadius.Override(.89f);
        _focus.highQualitySampling.Override(true);

        _vault = new Vault(_art,root,camera);
        _fx = new Radiance(_art,root);
        _player = new Spirit(_art,root,Species.Knight);
        _player.Root.gameObject.SetActive(true);
        _flash = Lamp(root,Vector3.zero,Sun,6,0);
        foreach (var kind in new[] { Species.Bones,Species.Lord,Species.Wisp,Species.Revenant,Species.Warden })
            _cast.Add(new Spirit(_art,root,kind));
    }

    public void Clear()
    {
        _sparks.Clear();
        _pulses.Clear();
        _arcs.Clear();
        foreach (var spirit in _cast) spirit.Hide();
        _snap = true;
        _zoom = _shake = _punch = _roll = _follow = Shock = 0;
    }

    public void Dispose()
    {
        foreach (var component in _profile.components) Object.Destroy(component);
        _art.Dispose();
    }

    public Spirit Find(Foe e)
    {
        if (e == null) return _player;
        foreach (var a in _cast) if (a.Enemy == e) return a;
        return null;
    }

    void Sync(Run r)
    {
        if (r == null) return;
        foreach (var a in _cast)
            if (a.Enemy != null && !r.Foes.Contains(a.Enemy)) a.Hide();
        foreach (var e in r.Foes)
        {
            if (Find(e) != null) continue;
            Spirit actor = null;
            foreach (var a in _cast)
                if (a.Enemy == null && a.Kind == e.Kind) { actor = a; break; }
            if (actor == null)
            {
                actor = new Spirit(_art,_player.Root.parent,e.Kind);
                _cast.Add(actor);
            }
            actor.Bind(e);
        }
    }

    public void Present(Run r, float dt)
    {
        Sync(r);
        Shock = Max(0,Shock-dt*3.8f);
        _time += dt*(r?.Phase == Phase.Parry ? .1f : 1);
        Shader.SetGlobalFloat("_CryptTime",_time);
        var p = r == null ? Vector3.zero : World(r.Hero);
        Frame(r,p,dt);
        _fx.Begin(_camera);
        _vault.Update(r,p,_camera,_fx,_time,r == null);
        _player.Player(r,_time,dt,_fx);
        foreach (var a in _cast)
            if (a.Enemy != null)
            {
                _fx.Gain = r.IsCounter && a.Enemy != r.Duelist ? .18f : 1;
                a.Animate(r,_time,dt,_fx,_vault.Accent,_player.GuardPoint);
            }
        _fx.Gain = 1;
        if (r != null) Magic(r);
        Effects(dt,r != null && r.IsCounter);
        _fx.End();
        _snap = false;
    }

    void Frame(Run r, Vector3 hero, float dt)
    {
        var cam = _camera.transform;
        var t = r?.Clock ?? 0;
        var phase = r?.Phase ?? Phase.Enter;
        var boss = r?.Guardian != null;
        var k = _snap ? 1 : 1 - Exp(-dt*9.2f);
        _follow = Lerp(_follow,hero.x,k);
        var origin = new Vector3(_follow,0,hero.z);
        var shoulder = Lerp(1.21f,.62f,Abs(_follow)*.27f);
        var pos = origin + new Vector3(shoulder,2.08f,-3.53f);
        var aim = origin + new Vector3(.37f,1.37f,4.75f);
        var fov = 47f;
        var roll = 0f;
        var focus = 9f;
        var cine = 0f;
        if (r == null)
        {
            pos = new(1.18f+.16f*Sin(_time*.19f),1.47f+.053f*Cos(_time*.4f),2.91f);
            aim = new(.94f,1.2f,-.55f);
            fov = 43.5f;
            focus = 3.78f;
            cine = .58f;
        }
        else
        {
            if (boss)
            {
                pos += new Vector3(.21f,.35f,-.74f);
                aim.y += .72f;
                fov = 51;
                if (r.Fighting && r.Guardian.State == ActionState.Prepare &&
                    r.Guardian.Art is Technique.Quake or Technique.Rift or Technique.Crush)
                {
                    var lift = SmoothStep(0,1,r.Guardian.Progress*2.3f);
                    aim.y += lift*.48f;
                    pos.z -= lift*.32f;
                    fov += lift*2.5f;
                }
            }
            if (phase == Phase.Enter)
            {
                var blend = 1-SmoothStep(0,1,t/1.5f);
                pos += new Vector3(-1.61f,1.09f,-1.14f)*blend;
                aim.y -= blend*.57f;
            }
            if (phase == Phase.Reveal)
            {
                var z = World(r.Guardian.Pos);
                var q = SmoothStep(0,1,t/2.6f);
                pos = z + new Vector3(Lerp(2.26f,-1.51f,q),.66f+q*.48f,-5.68f-q);
                aim = z+Vector3.up*Lerp(.7f,2.51f,SmoothStep(0,1,t/1.76f));
                roll = Lerp(4,-2,q);
                fov = 41+q*5;
                focus = 7.6f;
                cine = 1;
            }
            if (r.IsCounter)
            {
                var target = World(r.Duelist.Pos, r.Duelist.Boss ? 2.02f : 1.4f);
                var towards = target-hero;
                towards.y = 0;
                var side = Vector3.Cross(Vector3.up,towards).normalized;
                var sign = Abs(hero.x) < .6f ? r.Parries % 2 == 0 ? -1 : 1 : hero.x > 0 ? -1 : 1;
                var close = phase == Phase.Parry;
                var sweep = close ? Clamp01(t/Run.ParryLength) : Clamp01(t/.73f);
                var sideDistance = (boss ? 3.98f : 3.28f)-sweep*.33f;
                var high = r.Parries%3 == 2 && !boss;
                var spell = r.Duelist.Caster;
                if (close)
                {
                    pos = hero+side*(sideDistance*sign) + Vector3.up*(1.31f+sweep*.25f) -
                          towards.normalized*(1.46f-sweep*.95f);
                    aim = hero+Vector3.up*(boss ? 1.8f : 1.36f)+towards.normalized*(boss ? 1.49f : 1.04f);
                    roll = sign*(8.8f-5*sweep);
                    fov = 48-5*sweep+(boss ? 5 : 0);
                    focus = 3.81f;
                    if (boss && r.Parries%2 == 0)
                    {
                        pos += Vector3.up*(1.24f-.65f*sweep);
                        pos -= towards.normalized*.55f;
                        aim -= Vector3.up*.31f;
                        fov += 1.7f;
                        roll *= -.73f;
                    }
                    else if (high)
                    {
                        pos += Vector3.up*(1.34f-.72f*sweep);
                        roll = -sign*(7+sweep*3);
                    }
                    if (spell)
                    {
                        pos -= towards.normalized*.83f;
                        aim += towards.normalized*1.1f+Vector3.up*.18f;
                        focus += 3.3f;
                    }
                }
                else
                {
                    var l = Clamp01(t/.45f);
                    var cut = Abs(hero.x) < 1.19f ? -sign : sign;
                    pos = hero+side*(cut*Lerp(1.57f,3.19f,l))+
                          Vector3.up*(.93f+.82f*sweep) - towards.normalized*Lerp(2.78f,1.05f,l);
                    aim = Vector3.Lerp(hero+Vector3.up*1.32f,target,.43f);
                    fov = 48+6*Sin(sweep*PI);
                    roll = -sign*(7-13*sweep);
                    focus = 4.69f;
                    if (Spirit.Finisher(r) == 2 && !boss)
                    {
                        pos += Vector3.up*(1.98f*SmoothStep(0,1,sweep));
                        roll *= 1.57f;
                    }
                }
                pos.x = Clamp(pos.x,-3.16f,3.16f);
                cine = 1;
            }
            if (phase == Phase.Shatter)
            {
                var enemy = World(r.Guardian.Pos);
                pos = enemy+new Vector3(-2.43f+1.52f*t,1.26f,-5.52f-t);
                aim = enemy+Vector3.up*(2.38f-.5f*t);
                cine = 1;
                roll = 2.65f-t*2.05f;
            }
            if (phase == Phase.Clear || phase == Phase.Descend)
            {
                var u = phase == Phase.Clear ? 0 : SmoothStep(0,1,(t-.18f)/2.09f);
                pos = Vector3.Lerp(hero+new Vector3(.36f,2.13f,-3.15f),
                                   new Vector3(0,1.33f,r.Gate-1.2f),u);
                aim = new(0,1.8f,r.Gate+1);
                cine = 1;
            }
            if (phase == Phase.Death || phase == Phase.End)
            {
                var u = phase == Phase.End ? 1 : SmoothStep(0,1,t/2);
                pos = hero+new Vector3(-1.84f,1.24f+2.5f*u,1.96f);
                aim = hero+Vector3.up*(1-.51f*u);
                cine = 1;
            }
        }
        if (r != null && !r.IsCounter && r.Fighting)
        {
            var q = r.Target;
            if (q != null)
            {
                aim.x = Lerp(aim.x,q.Pos.X,.24f);
                var depth = q.Pos.Y-hero.z;
                var near = boss ? 0 : 1-SmoothStep(0,1,(depth-2.16f)/3.14f);
                var side = Min(2.51f,3.03f-origin.x);
                var wall = Clamp01(1-side/2.4f);
                pos = Vector3.Lerp(pos,origin+new Vector3(side,2.22f+wall*1.39f,-2.51f-wall*.52f),near);
                var center = origin+new Vector3(.24f,1.34f,1.67f);
                center.x += Clamp(q.Pos.X-hero.x,-1.52f,1.52f)*.51f;
                aim = Vector3.Lerp(aim,center,near);
                fov += near*wall*8;
            }
            // Stay on the path. Near the right wall, ease across the player
            // so the hanging standards never fall between lens and hero.
            var atWall = SmoothStep(0,1,(_follow-1.47f)/1.24f);
            pos.x = Min(pos.x,2.44f-.74f*atWall);
            aim.x -= .37f*atWall;
            var movement = Clamp01(r.Velocity.Length()*.21f);
            pos.y += Sin(_time*8.4f)*.022f*movement;
            roll -= r.Velocity.X*.32f;
        }
        _shake = MoveTowards(_shake,0,dt*.72f);
        _punch = Lerp(_punch,0,1-Exp(-12*dt));
        _roll = Lerp(_roll,0,1-Exp(-9*dt));
        var speed = _snap ? 1 : 1 - Exp(-dt*(cine > .98f ? 20 : 12));
        _focusPoint = Vector3.Lerp(_focusPoint,aim,speed);
        _eye = Vector3.Lerp(_eye,pos,speed);
        var offset = Random.insideUnitSphere * (_shake*Intensity*.72f);
        _eye.x = Clamp(_eye.x,-2.82f,2.82f);
        var rot = Quaternion.LookRotation(_focusPoint-_eye,Vector3.up) *
                  Quaternion.Euler(0,0,roll+_roll*Intensity);
        if (dt > 0 || _snap) cam.SetPositionAndRotation(_eye+offset,rot);
        _zoom = Lerp(_zoom,fov,speed);
        _camera.fieldOfView = (_zoom+_punch*Intensity) * Clamp(1.51f/_camera.aspect,1,1.27f);
        _focus.gaussianStart.value = focus;
        _focus.gaussianEnd.value = focus + (cine > .5f ? 7 : 18);
        _prism.intensity.value = .035f + Shock * .54f * Intensity;
        _vignette.intensity.value = .29f + cine*.095f + Shock*.085f;
        _grade.saturation.value = -4 - (phase == Phase.Parry ? 32 : phase == Phase.End ? 88 : 0);
        _grade.postExposure.value = .21f + Shock*.36f*Intensity;
    }

    void Magic(Run r)
    {
        foreach (var b in r.Bolts)
        {
            if (!b.Alive || b.Delay > 0) continue;
            var col = (b.Source.Elite ? Violet : Azure) * (r.IsCounter ? .24f : 1);
            var p = World(b.Pos,1.34f+.17f*Min(1, (b.Pos.Y-r.Hero.Y)*.21f));
            var dir = World(b.Velocity).normalized;
            _fx.Halo(p,1.83f,col*1.64f);
            _fx.Sprite(p,.79f,.79f,col*4,11);
            _fx.Sprite(p,1.28f,1.28f,col*1.7f,5,-_time*3);
            var right = Vector3.Cross(Vector3.up,dir);
            for (var i = 0; i < 3; i++)
            {
                var prev = p;
                for (var j = 1; j < 12; j++)
                {
                    var age = Min(b.Age*7,j*.2f);
                    var a = age*7-_time*11+i*2.0944f;
                    var next = p-dir*age+(Vector3.up*Cos(a)+right*Sin(a))*.124f;
                    _fx.Line(prev,next,(12-j)*.006f,col*(12-j)*.089f);
                    prev = next;
                }
            }
            _fx.Ground(World(b.Pos,.04f),1.72f,col*.38f,0);
        }

        if (r.Phase == Phase.Parry)
        {
            var p = _player.GuardPoint;
            var melee = !r.Duelist.Caster && !r.Duelist.Boss;
            var seal = melee ? 1.79f : 2.27f;
            var life = 1-r.Clock/Run.ParryLength;
            _fx.Sprite(p,seal,seal,Sun*1.09f,5,_time);
            _fx.Sprite(p,1.52f,1.52f,Sun*1.52f,7,.42f);
            _fx.Halo(p,1.27f,Sun*.56f);
            for (var i = 0; i < 24; i++)
            {
                var a = i*PI/12+life;
                var dir = _camera.transform.up*Sin(a)+_camera.transform.right*Cos(a);
                _fx.Line(p+dir*.79f,p+dir*(1.5f+Sin(i*14)*.6f),.017f,Sun);
            }
        }
        if (r.Phase == Phase.Riposte && r.Duelist.Caster && r.Clock < .6f)
        {
            // A spell can be returned across an intervening front rank.
            var u = SmoothStep(0,1,(r.Clock-.14f)/.28f);
            var target = World(r.Duelist.Pos,1.7f);
            var p = Vector3.Lerp(_player.Hand,target,u);
            var tail = Vector3.Lerp(_player.Hand,target,Clamp01((r.Clock-.23f)/.32f));
            _fx.Line(tail,p,.36f,Sun*3.8f);
            _fx.Halo(p,1.75f,Sun*1.4f);
            _fx.Sprite(p,1.16f,1.16f,Sun*2,11);
        }
        if (r.Phase == Phase.Riposte && r.Clock > Run.CounterHit)
        {
            var p = World(r.Duelist.Pos,r.Duelist.Boss ? 2.08f : 1.55f);
            var k = 1-Clamp01((r.Clock-Run.CounterHit)*2.34f);
            var v = Spirit.Finisher(r) switch
            {
                1 => _camera.transform.right*2.73f - Vector3.up*1.42f,
                2 => _camera.transform.right*.58f + Vector3.up*2.86f,
                _ => _camera.transform.right*2.73f + Vector3.up*1.42f
            };
            _fx.Line(p-v,p+v,.26f*k,Sun*k*3.7f);
            _fx.Line(p-v,p+v,1.41f*k,Amber*k*.59f);
            _fx.Sprite(p,4,4,Sun*k*1.4f,7,_time);
            foreach (var other in _arcs) Arc(p,other,k);
        }
    }

    // A fork in the light connects each actual Stormcaller victim to the
    // parried target. Sample a new shape at 24 Hz, independent of frame rate.
    void Arc(Vector3 start, Vector3 end, float power)
    {
        if (power <= 0) return;
        var tick = Floor(_time*24);
        var across = Vector3.Cross(Vector3.up,end-start).normalized;
        for (var i = 0; i < 2; i++)
        {
            var prev = start;
            for (var j = 1; j <= 13; j++)
            {
                var t = j/13f;
                var u = 23*i+9.4f*j+tick;
                var off = across*Sin(u*7.1f)+Vector3.up*(.6f+.45f*Sin(u*3.37f));
                var p = Vector3.Lerp(start,end,t) + off*(Sin(t*PI)*.53f);
                _fx.Line(prev,p,.18f*power,Azure*power*2.2f);
                _fx.Line(prev,p,.049f*power,Color.white*power*3.1f);
                prev = p;
            }
        }
        _fx.Halo(end,1.72f,Azure*power);
    }

    public void React(Cue cue, Run r)
    {
        var e = cue.Who;
        var hit = World(cue.Where, e != null && e.Boss ? 2.08f : 1.36f);
        var player = _player.Root.position;
        if (e != null) hit -= Vector3.forward*(e.Boss ? .84f : .37f);
        var shield = player+_player.Root.forward*.83f;
        switch (cue.What)
        {
            case Signal.Hit:
            case Signal.Critical:
                var heavy = cue.What == Signal.Critical;
                if (r.Phase == Phase.Riposte && e != r.Duelist) _arcs.Add(hit);
                Spray(hit,Sun,heavy ? 39 : 17,heavy ? 7 : 5);
                Pulse(hit,Sun,heavy ? 2.3f : 1,.22f);
                Flash(hit,Amber,heavy ? 18 : 9,heavy ? .066f : .035f);
                break;
            case Signal.Hurt:
                Spray(player,Blood,37,6);
                Flash(player,Blood,12,.119f);
                break;
            case Signal.Perfect:
                _arcs.Clear();
                Spray(shield,Sun,121,7);
                Pulse(shield,Sun,3.66f,.257f);
                Flash(shield,Sun,32,.12f);
                break;
            case Signal.Denied:
                Spray(hit,Azure,31,5);
                Flash(hit,Azure,11,.045f);
                break;
            case Signal.Block:
            case Signal.Break:
                Spray(shield,Azure,46,5);
                Flash(shield,Azure,12,.075f);
                break;
            case Signal.Blast:
                if (cue.Value == 0)
                {
                    Flash(hit,Amber,26,.138f);
                    Spray(hit,Amber,118,9);
                    Pulse(hit,Amber,5,.48f);
                    Pulse(World(cue.Where,.062f),Blood,8,.54f,true);
                    break;
                }
                Flash(hit,Sun,38,.177f);
                Spray(hit,Sun,139,11);
                Spray(hit,Azure,54,9);
                Pulse(hit,Sun,7,.57f);
                Pulse(hit,Azure,10,.74f,true);
                break;
            case Signal.Kill:
                Spray(hit,e.Caster ? Violet : Amber,56,4.4f);
                break;
            case Signal.Launch:
                if (e.Boss)
                {
                    var p = World(e.Aim,.09f);
                    if (e.Art == Technique.Pincer)
                    {
                        for (var side = -1; side <= 1; side += 2)
                        {
                            var point = World(Run.PincerPoint(e,side),.12f);
                            Pulse(point,Blood,3.32f,.56f,true);
                            Spray(point,Amber,62,7);
                        }
                    }
                    else if (e.Art == Technique.Rift)
                    {
                        for (var i = 0; i < 8; i++)
                        {
                            var point = new Vector3(p.x,.077f,e.Pos.Y-1-i);
                            Pulse(point,Blood,2.94f,.31f+i*.07f,true);
                            Spray(point,Amber,19,7.8f);
                        }
                    }
                    else
                    {
                        Pulse(p,Blood,e.Art == Technique.Sweep ? 9 : 5,.44f,true);
                        Spray(p,Amber,81,6);
                    }
                    Flash(p,Amber,25,.136f);
                }
                break;
            case Signal.Enrage:
            case Signal.Destroy:
            case Signal.Appear:
                var c = cue.What == Signal.Enrage ? Blood : Amber;
                Spray(hit,c,166,9);
                Pulse(hit,c,9,1.13f,true);
                Flash(hit,c,44,.149f);
                break;
            case Signal.Learn:
            case Signal.Siphon:
            case Signal.Clear:
                Spray(player,Sun,70,3.8f);
                Pulse(player,Sun,6,.9f,true);
                break;
            case Signal.Next: _snap = true; break;
        }
    }

    void Flash(Vector3 p, Color color, float power, float kick)
    {
        _flash.transform.position = p-Vector3.forward*.31f;
        _flash.color = color;
        _flash.intensity = power;
        Shock = Max(Shock,kick*4);
        _shake = Max(_shake,kick);
        _punch = -kick*28;
        _roll = Random.Range(-1f,1f)*kick*19;
    }

    void Pulse(Vector3 pos, Color tint, float diameter, float duration, bool ground = false)
    {
        if (ground) pos.y = .061f;
        _pulses.Add(new Wave { Position = pos, Tint = tint, Size = diameter, Life = duration, Ground = ground });
    }

    void Spray(Vector3 p, Color c, int count, float speed)
    {
        for (var i = 0; i < count && _sparks.Count < 1250; i++)
        {
            var dir = Random.onUnitSphere;
            dir.y += .29f;
            _sparks.Add(new Particle {
                Position = p+dir*Random.Range(.04f,.36f),
                Velocity = dir*(Random.Range(.34f,1.14f)*speed),
                Age = 0, Life = Random.Range(.29f,.81f), Gravity = Random.Range(4,14),
                Size = Random.Range(.012f,.057f), Tint = c*Random.Range(.72f,4.12f)
            });
        }
    }

    void Effects(float dt, bool slow)
    {
        var step = dt*(slow ? .52f : 1);
        _flash.intensity *= Exp(-step*21);
        for (var i = _sparks.Count-1; i >= 0; --i)
        {
            var s = _sparks[i];
            s.Age += step;
            if (s.Age >= s.Life)
            {
                _sparks[i] = _sparks[^1];
                _sparks.RemoveAt(_sparks.Count-1);
                continue;
            }
            s.Velocity *= Exp(-step*2.61f);
            s.Velocity.y -= step*s.Gravity;
            s.Position += s.Velocity*step;
            if (s.Position.y < .01f)
            {
                s.Velocity.y = Abs(s.Velocity.y)*.52f;
                s.Position.y = .01f;
            }
            var q = 1-s.Age/s.Life;
            _fx.Line(s.Position,s.Position-s.Velocity*.047f,s.Size*q,s.Tint*q);
            _fx.Halo(s.Position,.19f*q,s.Tint*(q*.39f));
            _sparks[i] = s;
        }
        for (var i = _pulses.Count-1; i >= 0; --i)
        {
            var s = _pulses[i];
            s.Age += step;
            if (s.Age >= s.Life) { _pulses.RemoveAt(i); continue; }
            var q = 1-s.Age/s.Life;
            var size = s.Size*(1-q*q);
            if (s.Ground) _fx.Ground(s.Position,size,s.Tint*q*2,10);
            else
            {
                _fx.Sprite(s.Position,size,size,s.Tint*q*1.18f,10);
                _fx.Sprite(s.Position,s.Size*1.13f,s.Size,s.Tint*q*q*q*2.15f,7,.52f);
            }
            _pulses[i] = s;
        }
    }
}

} // namespace Cryptbound
