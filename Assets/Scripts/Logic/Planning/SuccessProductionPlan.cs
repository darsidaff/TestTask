using System.Collections.Generic;

public class SuccessProductionPlan : IProductionPlan
{
    public IReadOnlyList<ExecutionStep> Steps { get; private set; }
    public IReadOnlyDictionary<string, int> MissingResources => _emptyDictionary;
    public string ErrorMessage => string.Empty;

    private static readonly Dictionary<string, int> _emptyDictionary = new();

    public SuccessProductionPlan(IReadOnlyList<ExecutionStep> steps) => Steps = steps;
}
