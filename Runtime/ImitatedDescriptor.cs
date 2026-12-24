using System.Collections.Generic;
using UnityEngine;
using Control = ImitatedExpressionsMenu.Control;
using Parameter = ImitatedExpressionParameters.Parameter;

[DisallowMultipleComponent]
[RequireComponent(typeof(Animator))]
[AddComponentMenu("Imitated Descriptor/Imitated Descriptor")]
public sealed partial class ImitatedDescriptor : MonoBehaviour, IImitatedContactOutput
{
    public enum FxMode { Overlay, ReplaceAnimator, External }
    public RuntimeAnimatorController fx;
    [Tooltip("Overlay uses Locomotion when assigned. External leaves body animation to the host. Replace Animator installs FX directly.")]
    public FxMode fxMode;
    public RuntimeAnimatorController locomotion, additive, gesture, action;
    public ImitatedExpressionsMenu expressionsMenu;
    public ImitatedExpressionParameters expressionParameters;
    [Tooltip("Stable key for local Saved values. Empty uses the avatar and parameters asset names.")]
    public string saveId;

    private sealed class State
    {
        public Parameter definition;
        public string key;
        public float value;
    }

    private struct Page
    {
        public ImitatedExpressionsMenu parent;
        public Control control;
    }

    private struct Pulse
    {
        public string name;
        public float until;
    }

    private readonly ImitatedFxLayer layer = new ImitatedFxLayer();
    private readonly ImitatedFxLayer body = new ImitatedFxLayer();
    private readonly List<(State state, int id, AnimatorControllerParameterType type, bool fromBody)> observed =
        new List<(State, int, AnimatorControllerParameterType, bool)>();
    private readonly Dictionary<string, State> states = new Dictionary<string, State>();
    private readonly List<Page> pages = new List<Page>();
    private readonly List<Pulse> pulses = new List<Pulse>();
    private bool initialized, dirty;
    private float flushAt;
    public ImitatedExpressionsMenu CurrentMenu { get; private set; }
    public Control ActivePuppet { get; private set; }

    private void OnEnable() => Initialize();
    private void OnDisable() => Shutdown();

    public int BindingVersion { get; private set; }
    public bool IsInitialized => initialized;

    public bool TryGetParameterType(string key, out AnimatorControllerParameterType type)
    {
        type = default;
        if (string.IsNullOrEmpty(key)) return false;
        Parameter definition;
        if (initialized)
        {
            if (body.TryGetParameterType(key, out type) || layer.TryGetParameterType(key, out type)) return true;
            if (!states.TryGetValue(key, out var state)) return false;
            definition = state.definition;
        }
        else
        {
#if UNITY_EDITOR
            // The receiver inspector can validate parameters before the PlayableGraph exists.
            if (Application.isPlaying) return false;
            var controller = fx;
            while (controller is AnimatorOverrideController over) controller = over.runtimeAnimatorController;
            if (controller is UnityEditor.Animations.AnimatorController asset)
                foreach (var p in asset.parameters)
                    if (p.name == key)
                    {
                        type = p.type;
                        return true;
                    }
            definition = expressionParameters ? expressionParameters.FindParameter(key) : null;
            if (definition == null) return false;
#else
            return false;
#endif
        }
        switch (definition.valueType)
        {
            case ImitatedExpressionParameters.ValueType.Float: type = AnimatorControllerParameterType.Float; break;
            case ImitatedExpressionParameters.ValueType.Int: type = AnimatorControllerParameterType.Int; break;
            default: type = AnimatorControllerParameterType.Bool; break;
        }
        return true;
    }

    public void Initialize()
    {
        Shutdown();
        BindingVersion++;
        initialized = true;
        animator = GetComponent<Animator>();
        if (fxMode == FxMode.Overlay && locomotion && locomotion != fx)
        {
            body.Bind(animator, locomotion, true);
            body.Write("Grounded", 1);
            // Desktop preview has no tracking host to advance AvatarSelecting.
            body.Write("TrackingType", 3);
        }
        layer.Bind(animator, fx, fxMode == FxMode.ReplaceAnimator, fxMode == FxMode.External);
        WriteControllers("IsLocal", IsLocal ? 1 : 0);
        reportEnabled = TryGetParameterType("IsAnimatorEnabled", out var kind) &&
            kind == AnimatorControllerParameterType.Bool;
        SyncAnimatorEnabled();
        CurrentMenu = expressionsMenu;
        if (!expressionParameters) return;
        var scope = string.IsNullOrEmpty(saveId)
            ? gameObject.name.Replace("(Clone)", "").Trim() + "/" + expressionParameters.name : saveId;
        foreach (var p in expressionParameters.parameters)
        {
            if (p == null || string.IsNullOrWhiteSpace(p.name) || states.ContainsKey(p.name)) continue;
            string key = "ImitatedDescriptor/" + scope + "/" + p.name;
            float value = p.Normalize(p.saved ? PlayerPrefs.GetFloat(key, p.defaultValue) : p.defaultValue);
            var state = new State { definition = p, key = key, value = value };
            states.Add(p.name, state);
            bool fromBody = body.TryBindRead(p.name, out int id, out var type);
            if (fromBody || layer.TryBindRead(p.name, out id, out type))
                observed.Add((state, id, type, fromBody));
            WriteControllers(p.name, value);
        }
    }

    private void Shutdown()
    {
        if (!initialized) return;
        CloseMenu();
        foreach (var pulse in pulses) SetParameter(pulse.name, 0);
        pulses.Clear();
        Flush();
        ResetControls();
        layer.Unbind();
        body.Unbind();
        animator = null;
        reportEnabled = false;
        lastEnabled = null;
        observed.Clear();
        states.Clear();
        CurrentMenu = null;
        initialized = false;
    }

    // Drivers and expression controls can target either or both controllers.
    private bool WriteControllers(string key, float value)
        => body.Write(key, value) | layer.Write(key, value);

    public bool SetParameter(string key, float value)
    {
        if (!initialized || string.IsNullOrEmpty(key) || float.IsNaN(value) || float.IsInfinity(value)) return false;
        if (!states.TryGetValue(key, out var state)) return WriteControllers(key, value);
        value = state.definition.Normalize(value);
        WriteControllers(key, value);
        Store(state, value);
        return true;
    }

    private void Store(State state, float value)
    {
        if (state.value == value) return;
        state.value = value;
        if (!state.definition.saved) return;
        if (!dirty) flushAt = Time.unscaledTime + 1;
        dirty = true;
    }

    public float GetParameter(string key)
    {
        if (string.IsNullOrEmpty(key)) return 0;
        if (states.TryGetValue(key, out var state)) return state.value;
        return body.TryRead(key, out float value) || layer.TryRead(key, out value) ? value : 0;
    }

    private void Flush()
    {
        if (!dirty) return;
        foreach (var pair in states)
        {
            var state = pair.Value;
            if (!state.definition.saved || IsMomentary(pair.Key)) continue;
            PlayerPrefs.SetFloat(state.key, state.value);
        }
        PlayerPrefs.Save();
        dirty = false;
    }

    private bool IsMomentary(string key)
    {
        foreach (var pulse in pulses) if (pulse.name == key) return true;
        foreach (var page in pages) if (page.control.parameter?.name == key) return true;
        return false;
    }

    public void ResetParameters()
    {
        CloseMenu();
        foreach (var pulse in pulses) SetParameter(pulse.name, 0);
        pulses.Clear();
        foreach (var pair in states)
        {
            SetParameter(pair.Key, pair.Value.definition.defaultValue);
            if (pair.Value.definition.saved) PlayerPrefs.DeleteKey(pair.Value.key);
        }
        dirty = false;
        PlayerPrefs.Save();
    }

    private Animator animator;
    private bool reportEnabled;
    private bool? lastEnabled;

    private void SyncAnimatorEnabled()
    {
        if (!reportEnabled || !animator) return;
        bool active = animator.isActiveAndEnabled;
        if (lastEnabled != active && WriteControllers("IsAnimatorEnabled", active ? 1f : 0f))
            lastEnabled = active;
    }

    private void Update()
    {
        SyncAnimatorEnabled();
        UpdateFades(Time.deltaTime);
        for (int i = pulses.Count - 1; i >= 0; i--)
        {
            if (Time.unscaledTime < pulses[i].until) continue;
            SetParameter(pulses[i].name, 0);
            pulses.RemoveAt(i);
        }
        if (dirty && Time.unscaledTime >= flushAt) Flush();
    }

    private void LateUpdate()
    {
        UpdatePose();
        // Observe changes from animations and other components without replacing their values each frame.
        if (observed.Count != 0)
        {
            bool readFx = layer.TryBeginRead(out bool layered);
            bool readBody = body.TryBeginRead(out _);
            foreach (var item in observed)
            {
                if (item.fromBody ? !readBody : !readFx) continue;
                var source = item.fromBody ? body : layer;
                if (source.TryReadBound(item.id, item.type, !item.fromBody && layered, out float value))
                    Store(item.state, item.state.definition.Normalize(value));
            }
        }

        for (int i = 0; i < pages.Count; i++)
        {
            var c = pages[i].control;
            if (string.IsNullOrEmpty(c.parameter?.name) || Matches(c)) continue;
            while (pages.Count > i) Back();
            break;
        }
    }

    private bool Matches(Control c)
    {
        string key = c.parameter?.name;
        if (string.IsNullOrEmpty(key)) return false;
        float expected = states.TryGetValue(key, out var state) ? state.definition.Normalize(c.value) : c.value;
        return Mathf.Approximately(GetParameter(key), expected);
    }

    public bool Activate(int index)
    {
        if (!initialized || !CurrentMenu || ActivePuppet != null || index < 0 ||
            index >= CurrentMenu.controls.Count || index >= ImitatedExpressionsMenu.MaxControls) return false;
        var c = CurrentMenu.controls[index];
        if (c == null) return false;
        string key = c.parameter?.name;
        switch (c.type)
        {
            case Control.ControlType.Button:
                foreach (var pulse in pulses) if (pulse.name == key) return false;
                if (!SetParameter(key, c.value)) return false;
                pulses.Add(new Pulse { name = key, until = Time.unscaledTime + 1 });
                return true;
            case Control.ControlType.Toggle:
                return SetParameter(key, Matches(c) ? 0 : c.value);
            case Control.ControlType.SubMenu:
                if (!c.subMenu || c.subMenu == CurrentMenu) return false;
                foreach (var page in pages) if (page.parent == c.subMenu) return false;
                break;
            default:
                if (c.subParameters == null || c.subParameters.Length < c.AxisCount) return false;
                break;
        }
        if (!string.IsNullOrEmpty(key) && !SetParameter(key, c.value)) return false;
        pages.Add(new Page { parent = CurrentMenu, control = c });
        if (c.type == Control.ControlType.SubMenu) CurrentMenu = c.subMenu;
        else ActivePuppet = c;
        return true;
    }

    public bool SetPuppet(Vector2 input)
    {
        var c = ActivePuppet;
        if (c == null) return false;
        if (c.AxisCount == 1) return SetParameter(c.subParameters[0]?.name, Mathf.Clamp01(input.x));
        input = Vector2.ClampMagnitude(input, 1);
        if (c.AxisCount == 2)
            return SetParameter(c.subParameters[0]?.name, input.x) | SetParameter(c.subParameters[1]?.name, input.y);
        bool changed = false;
        for (int i = 0; i < 4; i++)
            changed |= SetParameter(c.subParameters[i]?.name,
                Mathf.Max(0, i == 0 ? input.y : i == 1 ? input.x : i == 2 ? -input.y : -input.x));
        return changed;
    }

    public bool Back()
    {
        if (pages.Count == 0) return false;
        var page = pages[pages.Count - 1];
        pages.RemoveAt(pages.Count - 1);
        if (Matches(page.control)) SetParameter(page.control.parameter.name, 0);
        CurrentMenu = page.parent;
        ActivePuppet = null;
        return true;
    }

    public void CloseMenu()
    {
        while (Back()) { }
    }
}
