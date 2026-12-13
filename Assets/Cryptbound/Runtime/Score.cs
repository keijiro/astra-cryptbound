using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Cryptbound {

sealed class Score
{
    readonly AudioSource[] _tracks = new AudioSource[2];
    readonly AudioSource[] _effects = new AudioSource[26];
    readonly AudioSource _wind;
    readonly Dictionary<string,AudioClip> _clips = new();
    readonly Camera _cam;
    readonly HashSet<AudioClip> _voices = new();
    int _selected, _head, _frame;
    float _duck;
    string _song;
    public float Music { get; set; }
    public float Sound { get; set; }

    public Score(Transform root, Camera camera)
    {
        _cam = camera;
        camera.gameObject.AddComponent<PeakGuard>();
        Music = PlayerPrefs.GetFloat("Music",.65f);
        Sound = PlayerPrefs.GetFloat("Sound",.85f);
        var node = Art.Node("Sound",root);
        AudioSource Source(bool loop)
        {
            var a = node.gameObject.AddComponent<AudioSource>();
            a.playOnAwake = false;
            a.loop = loop;
            a.volume = 0;
            a.spatialBlend = 0;
            return a;
        }
        for (var i = 0; i < _tracks.Length; i++) _tracks[i] = Source(false);
        for (var i = 0; i < _effects.Length; i++) _effects[i] = Source(false);
        _wind = Source(true);
        _wind.clip = Clip("Air");
        _wind.Play();
        Change("Lament");
    }

    AudioClip Clip(string name)
    {
        if (!_clips.TryGetValue(name,out var clip))
            _clips[name] = clip = Resources.Load<AudioClip>("Audio/" + name);
        return clip;
    }

    void Change(string song, float offset = 0)
    {
        _selected = 1 - _selected;
        var source = _tracks[_selected];
        source.clip = Clip(song);
        source.volume = 0;
        source.time = song == "Procession" ? .55f : offset;
        source.Play();
        _song = song;
    }

    public void Update(Run r, bool paused, float dt)
    {
        // Let the fight resolve in the same cue, then bring in the next
        // floor's music over the open gate. Each guardian enters later in
        // the score so shorter fights still build to the final movement.
        var cleared = r?.Phase is Phase.Clear or Phase.Descend;
        var next = (r?.Floor ?? 1) + (cleared ? 1 : 0);
        string music = r == null || r.Phase is Phase.End or Phase.Death ? "Lament" :
                       r.Guardian != null && !cleared ? "Throne" :
                       next%2 == 0 ? "Ashes" : "Procession";
        var current = _tracks[_selected];
        if (music != _song) Change(music,music == "Throne" ? (next-1)%8 * 10 : 0);
        else if (current.isPlaying && current.time > current.clip.length - 2.05f) Change(music);
        var dip = paused ? .28f : r != null && (r.IsCounter || r.Phase is Phase.Reward or Phase.Shatter) ? .42f : 1;
        _duck = MoveTowards(_duck,dip,dt*2.9f);
        _wind.volume = .62f * Sound * _duck;
        for (var i = 0; i < 2; i++)
        {
            var s = _tracks[i];
            var target = i == _selected ? Music*_duck*(music == "Lament" ? .39f : .32f) : 0;
            s.volume = MoveTowards(s.volume,target,dt*.27f);
            if (s.isPlaying && s.volume == 0 && i != _selected) s.Stop();
        }
    }

    public void Play(string name, float volume = 1, float pitch = 1, float pan = 0)
    {
        if (_frame != Time.frameCount)
        {
            _frame = Time.frameCount;
            _voices.Clear();
        }
        var a = _effects[_head++ % _effects.Length];
        a.clip = Clip(name);
        a.pitch = pitch;
        a.volume = volume * Sound * (_voices.Add(a.clip) ? 1 : .36f);
        a.panStereo = pan;
        a.Play();
    }

    public void React(Cue cue)
    {
        var e = cue.Who;
        var pan = e != null ? Clamp((e.Pos.X-_cam.transform.position.x)*.15f,-.55f,.55f) : 0;
        var tone = Random.Range(.91f,1.11f);
        switch (cue.What)
        {
            case Signal.Spawn:
                if (e.Champion) Play("Bells",.65f,e.Caster ? 1.26f : .74f);
                break;
            case Signal.Swing: Play("Steel",.68f,tone+.15f*cue.Value); break;
            case Signal.Hit: Play("Hit",.86f,tone,pan); break;
            case Signal.Critical: Play("Hit",1,tone*.76f,pan); break;
            case Signal.Hurt: Play("Hurt",.97f,tone); break;
            case Signal.Block: Play("Guard",.95f,tone); break;
            case Signal.Denied: Play("Guard",.78f,tone*1.29f,pan); break;
            case Signal.Break: Play("Crush",.67f,1.7f); break;
            case Signal.Perfect: Play("Riposte",1); break;
            case Signal.Retaliate: Play("Steel",1,.69f); break;
            case Signal.Blast: Play("Execute",1); break;
            case Signal.Evade: Play("Steel",.69f,.85f,pan); break;
            case Signal.Miss: Play("Wind",.65f,.67f); break;
            case Signal.Windup:
                if (e.Caster) Play("Cast",.55f,tone,pan);
                else Play("Wind",1,e.Boss ? .78f : tone,pan);
                break;
            case Signal.Launch:
                if (e.Boss)
                {
                    Play("Slam",1,tone);
                    if (e.Art is Technique.Rift or Technique.Pincer) Play("Crush",.76f,tone*.89f);
                }
                else if (e.Caster) Play("Bolt",1,tone,pan);
                break;
            case Signal.Kill:
                if (!e.Boss) Play(e.Caster ? "Bolt" : "Break",.64f,tone,pan);
                break;
            case Signal.Enrage: Play("Giant",.68f,1.44f); break;
            case Signal.Appear: Play("Giant"); break;
            case Signal.Destroy: Play("Crush",1,.95f); break;
            case Signal.Siphon:
            case Signal.Clear:
            case Signal.Level: Play("Ascend",.68f); break;
            case Signal.Gate: Play("Gate",.7f); break;
            case Signal.Learn: Play("Chime",.85f,.84f); break;
            case Signal.Fall: Play("Bells",.88f,.8f); break;
        }
    }
}

} // namespace Cryptbound
