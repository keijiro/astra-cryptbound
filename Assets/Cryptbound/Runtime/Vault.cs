using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Cryptbound {

sealed class Vault
{
    const float Bay = 8;
    const float Wall = 4.7f;
    const float Ceiling = 5.7f;
    const int Count = 10;
    readonly Transform[] _bays = new Transform[Count];
    readonly Vector4[] _shadows = new Vector4[4];
    readonly List<MeshRenderer> _pavers = new();
    readonly List<(Light light, float size, float seed)> _fires = new();
    readonly List<Light> _shafts = new();
    readonly List<(Transform art, int type, int side, int index)> _niches = new();
    readonly List<(Transform node, float phase)> _chains = new();
    readonly string[] _monuments =
    {
        "Sentinel", "Catacomb", "Frost", "Caldera", "Archive", "Thorns", "Cage", "Coronation"
    };
    readonly Transform _gate, _door, _threshold, _shrine;
    readonly Light _beacon, _key, _aura, _fill;
    readonly Art _art;
    int _floor;
    Color _fire, _mist;
    float _gateHeight;
    public Color Accent { get; private set; }

    public Vault(Art art, Transform root, Camera camera)
    {
        _art = art;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new(.25f,.26f,.34f);
        RenderSettings.fog = false;
        _key = Art.Lamp(root,Vector3.zero,Color.white, 40, .92f);
        _key.type = LightType.Directional;
        _key.name = "Vault skylight";
        _key.transform.rotation = Quaternion.Euler(49,-138,0);
        _key.shadows = LightShadows.Soft;
        _key.shadowStrength = .86f;
        _key.shadowBias = .105f;
        _key.shadowNormalBias = .21f;
        RenderSettings.sun = _key;
        _aura = Art.Lamp(root,Vector3.zero,Art.Azure,3.85f,1.7f);
        _fill = Art.Lamp(root,Vector3.zero,new(1,.8f,.65f),7,3.8f);
        var stone = Build(art);
        for (var i = 0; i < Count; i++)
        {
            var bay = _bays[i] = Art.Node("Passage " + i, root, Vector3.forward * (Bay * i));
            foreach (var (mesh, mat, casts) in stone)
            {
                var node = Art.Draw(mesh.name,mesh,mat,bay,default,casts);
                if (mat == _art.Floor) _pavers.Add(node.GetComponent<MeshRenderer>());
            }
            Furnish(bay,i);
        }
        _gate = Art.Node("Guardian's seal",root);
        _door = art.Prop("Door",_gate,Vector3.zero,6.4f,180);
        var back = new Stonework();
        back.Block(new(0,3,1.5f),new(11,6.5f,1),.56f,0,0,3.5f);
        _threshold = Art.Draw("Sanctum",back.Finish(art,"Stone seal"),art.Wall,_gate);
        for (var side = -1; side <= 1; side += 2)
        {
            art.Prop("Sentinel", _gate, new(side*3.36f,0,-1.4f), 4.8f, 180 + side*22);
            PlaceFire(_gate,new(side*3.22f,0,-2.65f),1.78f,2.1f);
        }
        _beacon = Art.Lamp(_gate,new(0,3.8f,-1.7f),Art.Sun,8,14);
        _shrine = Art.Node("Offering", root);
        for (var i = -1; i < 2; i+=2)
            Art.Lamp(_shrine,new(i*1.55f,.78f,0),i < 0 ? new Color(.3f,1,.48f) : Art.Azure,3,4);
        Palette(1,camera);
    }

    static List<(Mesh,Material,bool)> Build(Art art)
    {
        var list = new List<(Mesh,Material,bool)>();
        var floor = new Stonework();
        var wall = new Stonework();
        var ribs = new Stonework();
        var metal = new Stonework();
        var gold = new Stonework();
        var flags = new Stonework();
        floor.Face(new(-5,0,4), Vector3.right*10, Vector3.back*8,
                   Vector2.zero, new(2.5f,2));
        wall.Face(new(-5,Ceiling,-4), Vector3.right*10, Vector3.forward*8,
                  Vector2.zero,new(2.5f,2),.67f);
        var dice = new System.Random(486);
        for (var side = -1; side <= 1; side += 2)
        {
            var x = side * Wall;
            wall.Face(new(x,0,-side*4),Vector3.forward*(8*side),Vector3.up*Ceiling,
                      Vector2.zero,new(2.08f,1.6f),.91f);
            for (var row = 0; row < 2; row++)
            {
                var high = row == 1;
                for (var i = 0; i < 6; i++)
                    ribs.Block(new(x,high ? 4.14f : .24f,(i-2.5f)*Bay/6),
                               new(.69f,high ? .32f : .5f,1.316f),
                               (float)dice.NextDouble()*.3f+.72f);
            }
            ribs.Block(new(x,.69f,0), new(.48f,.18f,Bay),.77f);
            ribs.Block(new(x,3.89f,0),new(.55f,.12f,Bay),.8f);
            metal.Block(new(x-side*.26f,3.97f,0),new(.12f,.07f,Bay),.95f,0,0);
            for (var i = 0; i < 3; i++)
                ribs.Block(new(x-side*(.14f+i*.28f),4.53f+i*.355f,0),
                           new(.84f,.5f,Bay),.64f,side*24);

            // The standards hang from forged rails just ahead of each arch.
            var rod = new Vector3(side*3.47f,4.47f,2.64f);
            metal.Block(rod,new(1.94f,.05f,.055f));
            gold.Block(rod-new Vector3(side*.94f,0,0),new(.145f,.105f,.119f),1,45);
            for (var j = 0; j < 26; j++)
            {
                Vector3 Point(int k) => rod + new Vector3((k/26f-.5f)*2.71f,-2.64f,
                                                         -.072f-.039f*Sin(k*1.4f)-.04f*Sin(k*.56f));
                var a = Point(j);
                var b = Point(j+1);
                flags.Face(a,b-a,Vector3.up*2.67f,new(j/26f,0),new(1/26f,1));
            }
            for (var j = 0; j < 48; j++)
            {
                float Next() => (float)dice.NextDouble();
                var s = .035f + Next()*Next()*.205f;
                ribs.Block(new(side*(2.63f+Next()*1.6f), s*.2f,Next()*7.8f-3.9f),
                           new(s*1.4f,s,s*.9f),.33f+Next()*.45f,Next()*70,.03f);
            }
        }

        for (var i = -9; i <= 9; i++)
        {
            var a = i * 8.5f;
            var thick = i == 0 ? .79f : .53f;
            var p = new Vector3(-Sin(a*Deg2Rad)*4.47f,1.05f+Cos(a*Deg2Rad)*4.43f,3.14f);
            ribs.Block(p,new(.674f,thick,.73f),.75f+.1f*(i%3),a,.045f);
            gold.Block(p - Vector3.forward * .365f, new(.671f,.046f,.042f),.87f,a,0);
        }

        list.Add((floor.Finish(art,"Damp limestone"),art.Floor,false));
        list.Add((wall.Finish(art,"Old walls"),art.Wall,false));
        list.Add((ribs.Finish(art,"Vault and debris"),art.Rock,true));
        list.Add((metal.Finish(art,"Sconces"),art.Dark,true));
        list.Add((gold.Finish(art,"Bands"),art.Trim,false));
        list.Add((flags.Finish(art,"Banners"),art.Banner,false));
        return list;
    }

    void PlaceFire(Transform parent, Vector3 pos, float height, float seed)
    {
        _art.Prop("Brazier",parent,pos,height,seed*72);
        var light = Art.Lamp(parent,pos+Vector3.up*(height+.21f),Art.Amber,5.7f,9);
        _fires.Add((light,1.04f,seed));
    }

    void Furnish(Transform parent, int index)
    {
        var dice = new System.Random(8163 + index);
        float Next() => (float)dice.NextDouble();
        for (var side = -1; side <= 1; side += 2)
        {
            var x = side*4.09f;
            _art.Prop("Spire",parent,new(x,.01f,3.14f),4.33f,-side*90);
            var hook = new Vector3(side*4.15f,1.54f,-1.82f*side);
            _art.Prop("Sconce",parent,hook,1.52f,-side*90-43);
            var light = Art.Lamp(parent,new(side*3.91f,3.035f,-1.82f*side),Art.Amber,7.72f,11);
            _fires.Add((light,.88f,Next()*100));
            var type = (index*3 + side*2 + 4) % 5;
            var z = .18f+Next()*.41f;
            if (type == 0) PlaceFire(parent,new(side*3.56f,0,-.64f),1.39f,Next()*100);
            if (type != 0)
            {
                var niche = _art.Prop("Sentinel",parent,new(side*3.93f,0,z),3);
                _niches.Add((niche,type,side,index));
            }
            _art.Prop("Masonry",parent,new(side*3.82f,-.12f,-2.98f+Next()*.62f),
                      1.12f+Next()*.78f,180*Next());
            if (type != 4)
                _art.Prop("Ossuary",parent,new(side*3.29f,.005f,1.76f),.85f+Next()*.43f,
                          -side*(68+Next()*56));
            _art.Prop("Masonry",parent,new(side*4.04f,-.15f,1.64f),1.02f+Next()*.66f,160*Next());
        }
        if (index%2 == 0)
            _shafts.Add(Art.Lamp(parent,new(.7f,4.2f,.2f),new(.34f,.56f,1),9.5f,8.6f));
    }

    void Palette(int floor, Camera cam)
    {
        _floor = floor;
        var cycle = (floor-1)%8;
        foreach (var slab in _pavers) slab.sharedMaterial = cycle is 2 or 4 or 7 ? _art.Floor : _art.Paving;
        (_fire,_mist,Accent) = cycle switch
        {
            1 => (new Color(.93f,.28f,.09f),new Color(.084f,.127f,.126f),new Color(.23f,.88f,.83f)),
            2 => (new Color(.15f,.71f,1),new Color(.058f,.079f,.17f),new Color(.51f,.71f,1)),
            3 => (new Color(1,.205f,.022f),new Color(.18f,.044f,.027f),new Color(1,.27f,.105f)),
            4 => (new Color(.63f,.58f,1),new Color(.108f,.087f,.164f),new Color(.85f,.54f,1)),
            5 => (new Color(.35f,1,.59f),new Color(.046f,.089f,.087f),new Color(.41f,.99f,.49f)),
            6 => (new Color(1,.12f,.06f),new Color(.051f,.028f,.067f),new Color(1,.08f,.29f)),
            7 => (new Color(1,.65f,.26f),new Color(.154f,.10f,.049f),new Color(1,.69f,.18f)),
            _ => (Art.Amber,new Color(.065f,.095f,.16f),new Color(.29f,.55f,1))
        };
        _key.color = Color.Lerp(Accent,new Color(.76f,.81f,1),.56f);
        _key.intensity = .92f;
        Shader.SetGlobalVector("_CryptFog",new Vector4(_mist.r,_mist.g,_mist.b,.089f));
        Shader.SetGlobalVector("_CryptSky",new Vector4(.228f,.274f,.415f,0));
        Shader.SetGlobalVector("_CryptBounce",new Vector4(.14f,.085f,.078f,0));
        cam.backgroundColor = _mist.gamma;
        foreach (var light in _shafts) light.color = Accent;
        _chains.Clear();
        foreach (var (node,type,side,index) in _niches)
        {
            var pattern = type == 4 || cycle == 0 && type == 1 ? -1 : cycle;
            if (floor > 8 && type == 2) pattern = (index+floor)%8;
            var model = pattern < 0 ? "Relics" : _monuments[pattern];
            var variance = Sin(index*6.8f+side*4.2f);
            var (scale, x, y, turn) = pattern switch
            {
                0 => (3.1f,.0f,0f,15f),
                1 => (3.57f,.29f,0f,0f),
                2 => (2.9f,.22f,-.17f,variance*60),
                3 => (3.57f,.29f,-.1f,variance*38),
                4 => (3.76f,.225f,0f,0f),
                5 => (4.52f,.17f,-.13f,variance*45),
                6 => (3.12f,-.51f,2.54f,variance*66),
                7 => (4.47f,.18f,0f,11f),
                _ => (1.69f,-.12f,0f,variance*21)
            };
            if (pattern is -1 or 0 or 2 or 3 or 5) scale *= 1+variance*.125f;
            node.GetComponent<MeshFilter>().sharedMesh = _art.Shape(model);
            node.GetComponent<MeshRenderer>().sharedMaterial = _art.Skin(model);
            node.localScale = Vector3.one*scale;
            node.localRotation = Quaternion.Euler(0,-side*(90+turn),0);
            node.localPosition = new Vector3(side*(3.93f+x),y,pattern == 6 ? .07f : .22f);
            if (pattern == 6) _chains.Add((node,side*2.56f+index));
        }
        foreach (var (light,_,_) in _fires) light.color = _fire;
        _art.Banner.SetColor("_Color", cycle switch
        {
            2 or 4 => new(.56f,.71f,1),
            5 => new(.45f,1,.56f),
            _ => Color.white
        });
    }

    public void Update(Run run, Vector3 hero, Camera cam, Radiance fx, float time, bool title)
    {
        var floor = run?.Floor ?? 1;
        if (floor != _floor) Palette(floor,cam);
        foreach (var (cage,phase) in _chains)
        {
            var swing = Sin(time*1.76f+phase);
            cage.localRotation = Quaternion.Euler(swing*3.9f,phase*27+Cos(time*.66f)*13,0);
            cage.localPosition = new(cage.localPosition.x,2.54f,.07f-swing*.204f);
        }
        var center = FloorToInt(hero.z/Bay);
        for (var i = 0; i < Count; i++)
        {
            var k = center - (title ? 6 : 2) + i;
            var t = _bays[(k % Count + Count) % Count];
            t.localPosition = new(0,0,k*Bay);
            var active = Abs(t.position.z-cam.transform.position.z) < 45;
            if (active != t.gameObject.activeSelf) t.gameObject.SetActive(active);
        }
        Shader.SetGlobalVector("_CryptHero",hero);
        for (var i = 0; i < _shadows.Length; i++)
        {
            var e = run != null && i < run.Foes.Count ? run.Foes[i] : null;
            _shadows[i] = e == null || !e.Alive ? Vector4.zero :
                new Vector4(e.Pos.X,e.Pos.Y,e.Boss ? .31f : 1.47f, e.Caster ? .46f : .77f);
        }
        Shader.SetGlobalVectorArray("_CryptShadows",_shadows);
        _aura.transform.position = hero + new Vector3(0,.46f,-.12f);
        _fill.transform.position = cam.transform.position + cam.transform.forward*1.44f + Vector3.up*.86f;
        var distance = run?.Distance ?? 100;
        _gate.gameObject.SetActive(distance < 43);
        if (_gate.gameObject.activeSelf)
        {
            _gate.localPosition = Vector3.forward*run.Gate;
            _gateHeight = run.Phase == Phase.Descend ? SmoothStep(0,6.4f,run.Clock*.7f) : 0;
            _door.localPosition = Vector3.up*_gateHeight;
            _beacon.intensity = 12+_gateHeight*11;
            if (_gateHeight > .01f)
            {
                var p = _gate.position + Vector3.up*1.74f;
                fx.Halo(p, 12, Art.Sun*_gateHeight*1.35f);
                fx.Sprite(p,9,6,Color.white*_gateHeight);
            }
        }
        bool shrine = run != null && run.Shrine > 0;
        _shrine.gameObject.SetActive(shrine);
        if (shrine)
        {
            _shrine.position = Vector3.forward*run.Shrine;
            for (var i = -1; i <= 1; i+=2)
            {
                var color = i < 0 ? new Color(.23f,1,.37f) : Art.Azure;
                var p = _shrine.position + Vector3.right*(i*1.5f);
                fx.Ground(p+Vector3.up*.03f,2.33f,color);
                p.y = 1.27f+.14f*Sin(time*2.7f);
                fx.Halo(p,2,color);
                fx.Sprite(p,.8f,.8f,color*3,5,time);
                fx.Sprite(p,.62f,.62f,color*3,7);
            }
        }

        foreach (var (light,size,seed) in _fires)
        {
            if (!light.gameObject.activeInHierarchy) continue;
            var pos = light.transform.position;
            var z = Abs(cam.transform.position.z-pos.z);
            light.enabled = z < 32;
            if (z > 37) continue;
            light.intensity = (14.7f+1.9f*Sin(time*9+seed)+1.11f*Sin(time*19+seed*6))*size;
            if (Vector3.Dot(cam.transform.forward,pos-cam.transform.position) < -.1f) continue;
            var fade = 1-SmoothStep(0,1,(z-9)/29);
            var basePos = pos-Vector3.up*.21f;
            fx.Flame(basePos,_fire*fade,size,seed);
            for (var i = 0; i < 8; i++)
            {
                var q = seed + i * 1.614f;
                var age = Repeat(q + time*(.42f+.23f*Sin(q)),1);
                var a = pos + new Vector3(Sin(q*46+time)*age*.44f,age*1.7f,Cos(q+time*3)*.16f);
                fx.Sprite(a,.018f,.052f,_fire*((1-age)*4*fade),2,.25f*Sin(q));
            }
        }
        // Broken shafts from the vents under the soffits.
        for (var j = -1; j < 4; ++j)
        {
            var id = center+j;
            if (id%3 == 1) continue;
            var x = (id%2 == 0 ? 1 : -1)*(1.9f+.57f*Cos(id*41));
            var z = id*Bay+.8f;
            if (z < hero.z+.9f) continue;
            var a = new Vector3(x,5.68f,z);
            var b = new Vector3(x*.13f,-.05f,z-1.65f);
            var hue = Color.Lerp(Accent,new(.55f,.66f,.95f),.43f);
            var depth = z-hero.z;
            var bright = (.044f+.015f*Sin(id*15+time*.65f))*SmoothStep(0,1,depth/4)*
                         (1-SmoothStep(0,1,(depth-12)/14));
            for (var i = 0; i < 4; i++)
            {
                var offset = Vector3.right*(.57f*Sin(i*1.47f+id));
                fx.Shaft(a+offset,b+offset*1.64f,1.26f+.68f*Sin(i+id),hue*bright);
            }
            fx.Ground(b+Vector3.up*.13f,5.13f,hue*bright*1.49f,0);
        }

        for (var i = 0; i < 32; ++i)
        {
            var z = Repeat(2.873f*i-hero.z+7,31)-7;
            var p = new Vector3(3.68f*Sin(i*9+.14f*time),.15f+.32f*Sin(time*.22f+i),hero.z+z);
            fx.Sprite(p,7.9f,1.48f,Accent*.021f,6,0,i);
        }
        for (var i = 0; i < 180; i++)
        {
            var x = 4.2f*Sin(1.617f*i) + .33f*Cos(.54f*time+i);
            var z = Repeat(5.32f*i-hero.z+5,22)-5;
            var y = Repeat(1.358f*i+time*.085f*(i%5+1),5.22f);
            var p = new Vector3(x,y,hero.z+z);
            var a = .13f+.22f*Pow(Abs(Sin(time+i)),6);
            var s = .014f+.018f*(i%3);
            fx.Sprite(p,s,s*1.67f,(i%3 == 0 ? Accent : _fire)*a,2,time+i);
        }
    }
}

} // namespace Cryptbound
