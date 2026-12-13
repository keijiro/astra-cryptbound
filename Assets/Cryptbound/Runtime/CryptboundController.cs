using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using static UnityEngine.Mathf;

namespace Cryptbound {

public sealed partial class CryptboundController : MonoBehaviour
{
    [SerializeField] Camera _camera = null;
    [SerializeField] PanelRenderer _panel = null;

    public Run Journey { get; private set; }
    public VisualElement Root { get; private set; }
    Stage _stage;
    Score _score;
    Manuscript _ink;
    int _revision = -1;
    int _depth, _best, _runs, _oath, _selected, _row, _newOath;
    bool _paused, _guide, _confirm, _settled;
    float _time, _rewardTime, _titleTime, _freeze, _motion;
    Phase _previous;
    readonly Gift[] _boons = { Gift.Stride, Gift.Flurry, Gift.Vigor, Gift.Wrath, Gift.Dawn };

    int Unlocked => _depth >= 8 ? 5 : _depth >= 5 ? 4 : _depth >= 3 ? 3 : _depth >= 2 ? 2 : _depth >= 1 ? 1 : 0;

    void OnEnable() => _panel.RegisterUIReloadCallback(OnReload);
    void OnDisable()
    {
        _panel.UnregisterUIReloadCallback(OnReload);
        _ink?.Detach();
        _ink = null;
        _revision = -1;
    }

    void OnReload(PanelRenderer panel, VisualElement root, int version)
    {
        if (Root == root && version == _revision) return;
        _ink?.Detach();
        _revision = version;
        Root = root;
        _ink = new Manuscript(root);
    }

    void Start()
    {
        Application.targetFrameRate = 120;
        _depth = PlayerPrefs.GetInt("Deepest");
        _best = PlayerPrefs.GetInt("Score");
        _runs = PlayerPrefs.GetInt("Runs");
        _oath = Clamp(PlayerPrefs.GetInt("Oath"),0,Unlocked);
        _motion = PlayerPrefs.GetFloat("Impact",1);
        _stage = new Stage(transform,_camera) { Intensity = _motion };
        _score = new Score(transform,_camera);
    }

    void OnDestroy() => _stage?.Dispose();

    void OnApplicationFocus(bool focus)
    {
        if (!focus && !Application.isEditor && Journey != null && Journey.Phase != Phase.End)
        {
            _paused = true;
            _row = 0;
        }
    }

    void StartRun()
    {
        _stage.Clear();
        _paused = _confirm = _guide = _settled = false;
        _rewardTime = _selected = _row = _newOath = 0;
        _freeze = .21f;
        _previous = Phase.Enter;
        var oath = _oath > 0 ? 1 + (int)_boons[_oath-1] : 0;
        Journey = new Run(System.Environment.TickCount,oath);
        Journey.Event += React;
        _score.Play("Bells",.52f);
        _runs++;
        PlayerPrefs.SetInt("Runs",_runs);
        PlayerPrefs.SetInt("Oath",_oath);
        PlayerPrefs.Save();
        ResetHud();
    }

    void SaveRecord()
    {
        if (Journey == null) return;
        _best = Max(_best,Journey.Score);
        _depth = Max(_depth,Journey.Cleared);
        PlayerPrefs.SetInt("Score",_best);
        PlayerPrefs.SetInt("Deepest",_depth);
        PlayerPrefs.Save();
    }

    void Title()
    {
        SaveRecord();
        Journey = null;
        _paused = _confirm = _guide = false;
        _titleTime = _row = 0;
        _stage.Clear();
        _score.Play("Chime");
        ResetHud();
    }

    void Update()
    {
        var dt = Min(.1f,Time.deltaTime);
        _time += dt;
        _freeze -= dt;
        var kb = Keyboard.current;
        if (kb != null) ReadKeys(kb,dt);
        if (Journey == null) _titleTime += dt;
        if (Journey?.Phase == Phase.Reward) _rewardTime += dt;
        if (Journey?.Phase != Phase.Reward && _previous == Phase.Reward) _rewardTime = 0;
        if (Journey?.Phase == Phase.End && !_settled)
        {
            _settled = true;
            SaveRecord();
            _freeze = .27f;
        }
        if (Journey != null) _previous = Journey.Phase;
        var hold = _paused || Journey?.Phase == Phase.Reward;
        _score.Update(Journey,hold,dt);
        _stage.Present(Journey,hold ? 0 : dt);
        if (_ink != null) Paint(hold ? 0 : dt);
    }

    void ReadKeys(Keyboard kb, float dt)
    {
        bool x = kb.xKey.wasPressedThisFrame;
        bool z = kb.zKey.wasPressedThisFrame;
        bool accept = x || kb.enterKey.wasPressedThisFrame;
        bool esc = kb.escapeKey.wasPressedThisFrame;
        int horizontal = (kb.rightArrowKey.wasPressedThisFrame ? 1 : 0) - (kb.leftArrowKey.wasPressedThisFrame ? 1 : 0);
        int vertical = (kb.downArrowKey.wasPressedThisFrame ? 1 : 0) - (kb.upArrowKey.wasPressedThisFrame ? 1 : 0);

        if (_guide)
        {
            if (accept || z || esc) { _guide = false; _score.Play("Chime"); }
            else Page(horizontal,vertical);
            return;
        }
        if (_paused)
        {
            if (_confirm)
            {
                if (accept) Title();
                if (esc || z) _confirm = false;
                return;
            }
            if (esc || z || accept && _row == 0)
            {
                _paused = false;
                _score.Play("Chime");
                PlayerPrefs.Save();
                return;
            }
            _row = (_row + vertical + 6)%6;
            if (vertical != 0 || horizontal != 0) _score.Play("Chime",.36f);
            if (horizontal != 0)
            {
                if (_row == 1) _score.Music = Clamp01(_score.Music+.05f*horizontal);
                if (_row == 2) _score.Sound = Clamp01(_score.Sound+.05f*horizontal);
                if (_row == 3) _stage.Intensity = _motion = Clamp01(_motion+.25f*horizontal);
                PlayerPrefs.SetFloat("Music",_score.Music);
                PlayerPrefs.SetFloat("Sound",_score.Sound);
                PlayerPrefs.SetFloat("Impact",_motion);
            }
            if (accept && _row == 4) OpenGuide();
            if (accept && _row == 5) _confirm = true;
            return;
        }
        var r = Journey;
        if (r == null)
        {
            if (accept) StartRun();
            else if (z) OpenGuide();
            else if (horizontal != 0 && Unlocked > 0)
            {
                _oath = (_oath+horizontal+Unlocked+1)%(Unlocked+1);
                _score.Play("Chime",.51f);
            }
            else if (esc) Application.Quit();
            return;
        }
        if (r.Phase == Phase.End)
        {
            r.Tick(dt,default);
            if (accept && _freeze <= 0) StartRun();
            else if (z || esc) Title();
            return;
        }
        if (esc && r.Phase != Phase.Death)
        {
            _paused = true;
            _row = 0;
            _score.Play("Chime",.7f);
            return;
        }
        if (r.Phase == Phase.Reward)
        {
            if (horizontal != 0 || vertical != 0)
            {
                _selected = (_selected + (horizontal == 0 ? vertical : horizontal)+r.ChoiceCount)%r.ChoiceCount;
                _score.Play("Chime",.44f);
            }
            if (accept && _rewardTime > .32f) { r.Learn(_selected); _selected = 0; }
            return;
        }
        var keys = new Controls
        {
            AttackDown = x && _freeze <= 0, Attack = kb.xKey.isPressed && _freeze <= 0,
            GuardDown = z, Guard = kb.zKey.isPressed,
            Move = new((kb.rightArrowKey.isPressed ? 1 : 0) - (kb.leftArrowKey.isPressed ? 1 : 0),
                       (kb.upArrowKey.isPressed ? 1 : 0) - (kb.downArrowKey.isPressed ? 1 : 0))
        };
        r.Tick(dt,keys);
    }

    void React(Cue cue)
    {
        _stage.React(cue,Journey);
        _score.React(cue);
        if (cue.What == Signal.Clear)
        {
            var previous = Unlocked;
            SaveRecord();
            _newOath = Unlocked > previous ? Unlocked : 0;
        }
        if (cue.What == Signal.Level) _rewardTime = 0;
        Notify(cue);
    }
}

} // namespace Cryptbound
