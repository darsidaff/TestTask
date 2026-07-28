using System.Collections.Generic;

public class SuccessProductionPlan : IProductionPlan
{
    public IReadOnlyList<ExecutionStep> Steps { get; private set; }
    public IReadOnlyDictionary<string, int> MissingResources => _emptyDictionary;
    private static readonly Dictionary<string, int> _emptyDictionary = new();
    public string ErrorMessage => string.Empty;
    public IReadOnlyDictionary<string, int> Delta { get; }
    public IReadOnlyDictionary<string, int> SnapshotAtCalculationTime { get; }

    public SuccessProductionPlan(
           IReadOnlyList<ExecutionStep> steps,
           IReadOnlyDictionary<string, int> delta,
           IReadOnlyDictionary<string, int> snapshot)
    {
        Steps = steps;
        Delta = delta;
        SnapshotAtCalculationTime = snapshot;
    }
}
