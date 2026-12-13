using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace Cryptbound {

[RequireComponent(typeof(Camera), typeof(AudioListener))]
public sealed partial class CryptGame : MonoBehaviour
{
    Delve _run;
    Camera _camera;
    AudioSource _sounds, _score, _battle;
    readonly Dictionary<string, AudioClip> _clips = new();
    float _time, _shake, _flare;
    int _selection, _best;
    bool _paused, _muted;
    Vector3 _eye;
    Quaternion _view;
    Phase _last;

    void Awake()
    {
        _camera = GetComponent<Camera>();
        _camera.clearFlags = CameraClearFlags.SolidColor;
        _camera.nearClipPlane = .08f;
        _camera.farClipPlane = 60;
        _sounds = gameObject.AddComponent<AudioSource>();
        foreach (var clip in Resources.LoadAll<AudioClip>("")) _clips.Add(clip.name, clip);
        _score = Music("Depths");
        _battle = Music("Ritual");
        _best = PlayerPrefs.GetInt("Cryptbound.Deepest", 0);
        InitStage();
        InitHud();
        ResetRun();
    }

    AudioSource Music(string name)
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.loop = true;
        source.clip = _clips[name];
        source.volume = 0;
        source.Play();
        return source;
    }

    void ResetRun()
    {
        _run = new Delve(System.Environment.TickCount) { Effect = OnEffect };
        _sparks.Clear();
        _numbers.Clear();
        _selection = 0;
        _flare = _shake = 0;
    }

    void Update()
    {
        var k = Keyboard.current;
        var dt = Min(Time.unscaledDeltaTime, .055f);
        var game = _run;
        var phase = game.Phase;
        if (k != null)
        {
            if (k.mKey.wasPressedThisFrame) _muted = !_muted;
            if (k.escapeKey.wasPressedThisFrame)
            {
                if (phase == Phase.Title) Application.Quit();
                else if (phase == Phase.Dead) ResetRun();
                else _paused = !_paused;
            }
            if (_paused && k.rKey.wasPressedThisFrame)
            {
                ResetRun();
                _paused = false;
            }
            var enter = k.xKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame;
            if (phase == Phase.Dead && enter && game.Age > 1.2f) ResetRun();
            if (!_paused && game == _run && dt > 0)
            {
                if (phase == Phase.Reward)
                {
                    if (k.leftArrowKey.wasPressedThisFrame) _selection = (_selection + 2) % 3;
                    if (k.rightArrowKey.wasPressedThisFrame) _selection = (_selection + 1) % 3;
                }
                var axis = new Vector2(k.rightArrowKey.ReadValue() - k.leftArrowKey.ReadValue(),
                                       k.upArrowKey.ReadValue() - k.downArrowKey.ReadValue());
                var choice = enter ? _selection : -1;
                var accept = phase == Phase.Parry ? k.xKey.wasPressedThisFrame : enter;
                game.Tick(dt, new Controls(axis, k.xKey.isPressed || k.xKey.wasPressedThisFrame, k.zKey.isPressed,
                                           k.zKey.wasPressedThisFrame, accept, choice));
            }
        }
        if (_run.Phase != _last)
        {
            _last = _run.Phase;
            if (_last == Phase.Reward) _selection = 0;
            if (_last == Phase.Descent && _run.Floor > _best)
            {
                _best = _run.Floor;
                PlayerPrefs.SetInt("Cryptbound.Deepest", _best);
                PlayerPrefs.Save();
            }
        }
        var boss = _run.Wave > _run.Waves && _last != Phase.Victory;
        var vol = _muted || _last == Phase.Dead ? 0 : _paused || _last == Phase.Parry ? .24f : 1;
        _sounds.mute = _muted;
        _battle.volume = MoveTowards(_battle.volume, boss ? .15f * vol : 0, dt * .28f);
        _score.volume = MoveTowards(_score.volume, boss ? 0 : .23f * vol, dt * .35f);
        if (_paused) dt = 0;
        _time += dt;
        _shake = Max(0, _shake - dt * 1.7f);
        _flare = Max(0, _flare - dt * 2.7f);
        var previous = _used;
        _used = 0;
        if (_last != Phase.Title)
        {
            FrameCamera();
            DrawStage();
            DrawCast();
            DrawEffects(dt);
        }
        for (var i = _used; i < previous; i++) _pool[i].renderer.enabled = false;
    }

    void OnApplicationFocus(bool focus)
    {
        if (!focus && _run != null && _run.Combat) _paused = true;
    }

    static Vector3 World(Vector2 pos, float y) => new(pos.x, y, pos.y);
    static float Ease(float a) => SmoothStep(0, 1, Clamp01(a));

    void FrameCamera()
    {
        var g = _run;
        var a = g.Age;
        var h = World(g.Hero, 0);
        var pos = h + new Vector3(1.08f - h.x * .21f, 1.96f, -2.84f);
        var angle = new Vector3(6.5f, -7 + 4 * h.x + 12 * g.Aim, 0);
        var fov = 53f;
        if (g.Phase == Phase.Duel || g.Phase == Phase.Arrival || g.Phase == Phase.Victory)
        {
            pos += new Vector3(.22f,.42f,-.72f);
            angle.x = .5f;
            fov = 57;
        }
        if (g.Phase == Phase.Descent)
        {
            pos.z += 2.25f * (1 - Ease(a / 1.85f));
            pos.y += 1.25f * (1 - Ease(a / 1.85f));
        }
        if (g.Phase == Phase.Parry || g.Phase == Phase.Riposte)
        {
            var enemy = World(g.Nemesis.Pos, g.Nemesis.Boss ? 2.3f : 1.45f);
            var riposte = g.Phase == Phase.Riposte;
            var blend = riposte ? 1 - Ease((a - .61f) / .47f) : Ease(a / .17f);
            var strike = riposte ? Ease(a / .27f) : 0;
            var side = h.x > 1 ? -1 : 1;
            var close = h + new Vector3(side * (2.16f + .25f * Sin(a * 2)), 1.34f, -1.6f);
            if (g.Nemesis.Boss) close += new Vector3(0,.18f,-.65f);
            var focus = Vector3.Lerp(h + Vector3.up * 1.35f, enemy, .38f + .52f * strike);
            var q = Quaternion.LookRotation(focus - close) * Quaternion.Euler(0,0,side * (9 - 15 * strike));
            angle = Quaternion.Slerp(Quaternion.Euler(angle), q, blend).eulerAngles;
            pos = Vector3.Lerp(pos, close, blend);
            fov -= blend * ((g.Nemesis.Boss ? 1 : 9) + 7 * strike);
        }
        if (g.Phase == Phase.Arrival)
        {
            var t = Ease(a / .65f) * (1 - Ease((a - 1.97f) / .68f));
            var monster = World(g.Enemies[0].Pos, 2.12f);
            pos = Vector3.Lerp(pos, monster + new Vector3(-1.2f + a * .72f, 1.1f, -5.25f), t);
            angle = Quaternion.Slerp(Quaternion.Euler(angle), Quaternion.LookRotation(monster - pos), t).eulerAngles;
            fov -= t * 7;
        }
        if (g.Phase == Phase.Victory)
        {
            var t = Ease((a - 1) / 3.7f);
            pos = Vector3.Lerp(pos, new Vector3(0,1.7f,g.End + 1), t);
            angle = Vector3.Lerp(angle, Vector3.zero, t);
        }
        if (g.Phase == Phase.Dead) angle.z += Ease(a / 2) * 13;
        _eye = pos + new Vector3(Sin(_time * 152), Cos(_time * 117), 0) * (_shake * .28f);
        _view = Quaternion.Euler(angle);
        _camera.transform.SetPositionAndRotation(_eye, _view);
        _camera.fieldOfView = Max(fov, 2 * Rad2Deg * Atan(Tan(fov * Deg2Rad / 2) * 1.36f / _camera.aspect));
    }
}

} // namespace Cryptbound
