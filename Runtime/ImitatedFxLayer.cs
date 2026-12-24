using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Experimental.Animations;
using UnityEngine.Playables;

// An empty Animator can host FX directly.
// For an existing controller a second output consumes the animation stream after the base pose.
internal sealed class ImitatedFxLayer
{
    private Animator target;
    private RuntimeAnimatorController original, installed;
    private PlayableGraph graph;
    private AnimatorControllerPlayable overlay;
    private readonly Dictionary<string, AnimatorControllerParameter> bindings =
        new Dictionary<string, AnimatorControllerParameter>();

    public void Bind(Animator animator, RuntimeAnimatorController fx, bool replace, bool external = false)
    {
        target = animator;
        if (!target || !fx) return;
        original = target.runtimeAnimatorController;
        if ((!external && !original) || original == fx || replace)
        {
            if (original != fx)
            {
                installed = fx;
                target.runtimeAnimatorController = fx;
            }
            foreach (var p in target.parameters) bindings[p.name] = p;
        }
        else
        {
            graph = PlayableGraph.Create("Imitated Descriptor FX");
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            overlay = AnimatorControllerPlayable.Create(graph, fx);
            var output = AnimationPlayableOutput.Create(graph, "FX", target);
            output.SetSourcePlayable(overlay);
            output.SetAnimationStreamSource(AnimationStreamSource.PreviousInputs);
            output.SetSortingOrder(100);
            for (int i = 0; i < overlay.GetParameterCount(); i++)
            {
                var p = overlay.GetParameter(i);
                bindings[p.name] = p;
            }
            graph.Play();
        }
    }

    private PlayableOutput nativeOutput;
    private float originalWeight;

    public bool TryReadWeight(int index, out float value)
    {
        value = 0;
        if (!target || !installed && !original && !graph.IsValid()) return false;
        bool layered = graph.IsValid();
        if (index < 0 || index >= (layered ? overlay.GetLayerCount() : target.layerCount)) return false;
        value = layered ? overlay.GetLayerWeight(index) : target.GetLayerWeight(index);
        return true;
    }

    public void SetWeight(int index, float value)
    {
        if (!target) return;
        if (index >= 0)
        {
            if (!TryReadWeight(index, out _)) return;
            if (graph.IsValid()) overlay.SetLayerWeight(index, value);
            else target.SetLayerWeight(index, value);
        }
        else if (graph.IsValid()) graph.GetOutput(0).SetWeight(value);
        else if (installed || original)
        {
            var native = target.playableGraph;
            if (!native.IsValid() || native.GetOutputCount() == 0) return;
            if (!nativeOutput.IsOutputValid())
            {
                nativeOutput = native.GetOutput(0);
                originalWeight = nativeOutput.GetWeight();
            }
            nativeOutput.SetWeight(value);
        }
    }

    public void Unbind()
    {
        if (nativeOutput.IsOutputValid()) nativeOutput.SetWeight(originalWeight);
        nativeOutput = default;
        if (graph.IsValid()) graph.Destroy();
        if (target && installed && target.runtimeAnimatorController == installed)
            target.runtimeAnimatorController = original;
        bindings.Clear();
        original = installed = null;
        target = null;
    }

    public bool TryGetParameterType(string key, out AnimatorControllerParameterType type)
    {
        if (bindings.TryGetValue(key, out var p))
        {
            type = p.type;
            return true;
        }
        type = default;
        return false;
    }

    public bool TryBeginRead(out bool layered)
    {
        layered = graph.IsValid();
        return target && (layered || target.runtimeAnimatorController == (installed ? installed : original));
    }

    public bool TryBindRead(string name, out int id, out AnimatorControllerParameterType type)
    {
        if (bindings.TryGetValue(name, out var p))
        {
            id = p.nameHash;
            type = p.type;
            return type != AnimatorControllerParameterType.Trigger;
        }
        id = 0;
        type = default;
        return false;
    }

    public bool TryRead(string name, out float value)
    {
        value = 0;
        return TryBeginRead(out bool layered) && TryBindRead(name, out int id, out var type)
            && TryReadBound(id, type, layered, out value);
    }

    public bool TryReadBound(int id, AnimatorControllerParameterType type, bool layered, out float value)
    {
        value = 0;
        switch (type)
        {
            case AnimatorControllerParameterType.Bool:
                value = (layered ? overlay.GetBool(id) : target.GetBool(id)) ? 1 : 0;
                return true;
            case AnimatorControllerParameterType.Int:
                value = layered ? overlay.GetInteger(id) : target.GetInteger(id);
                return true;
            case AnimatorControllerParameterType.Float:
                value = layered ? overlay.GetFloat(id) : target.GetFloat(id);
                return true;
            default: return false;
        }
    }

    public bool Write(string name, float value)
    {
        if (!target || (!graph.IsValid() && target.runtimeAnimatorController != (installed ? installed : original)) ||
            !bindings.TryGetValue(name, out var p)) return false;
        int id = p.nameHash;
        bool layered = graph.IsValid();
        switch (p.type)
        {
            case AnimatorControllerParameterType.Trigger:
                if (value != 0)
                {
                    if (layered) overlay.SetTrigger(id); else target.SetTrigger(id);
                }
                else if (layered) overlay.ResetTrigger(id); else target.ResetTrigger(id);
                break;
            case AnimatorControllerParameterType.Bool:
                if (layered) overlay.SetBool(id, value != 0); else target.SetBool(id, value != 0);
                break;
            case AnimatorControllerParameterType.Int:
                if (layered) overlay.SetInteger(id, Mathf.RoundToInt(value)); else target.SetInteger(id, Mathf.RoundToInt(value));
                break;
            case AnimatorControllerParameterType.Float:
                if (layered) overlay.SetFloat(id, value); else target.SetFloat(id, value);
                break;
            default: return false;
        }
        return true;
    }
}
