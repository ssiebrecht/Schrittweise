using Schrittweise.Domain.Common;

namespace Schrittweise.Domain.Routines;

/// <summary>What happened with a routine on one calendar day.</summary>
public sealed class RoutineDay
{
    private readonly Dictionary<StepId, StepState> _stepStates;

    internal RoutineDay(DateOnly date, bool isSkipped, Dictionary<StepId, StepState> stepStates)
    {
        Date = date;
        IsSkipped = isSkipped;
        _stepStates = stepStates;
    }

    public DateOnly Date { get; }

    public bool IsSkipped { get; internal set; }

    public IReadOnlyDictionary<StepId, StepState> StepStates => _stepStates;

    public StepState GetState(StepId stepId) =>
        _stepStates.TryGetValue(stepId, out var state) ? state : StepState.Open;

    internal void SetState(StepId stepId, StepState state)
    {
        if (state == StepState.Open)
        {
            _stepStates.Remove(stepId);
        }
        else
        {
            _stepStates[stepId] = state;
        }
    }

    internal void RemoveStepsExcept(IReadOnlySet<StepId> keep)
    {
        foreach (var stepId in _stepStates.Keys.Where(id => !keep.Contains(id)).ToList())
        {
            _stepStates.Remove(stepId);
        }
    }

    internal bool IsEmpty => !IsSkipped && _stepStates.Count == 0;
}
