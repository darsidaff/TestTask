using System.Collections.Generic;

public class LoopDetectedProductionPlan : IProductionPlan
{
    public IReadOnlyList<ExecutionStep> Steps => _emptyList;
    public IReadOnlyDictionary<string, int> MissingResources => _emptyDictionary;
    public string ErrorMessage { get; private set; }

    private static readonly List<ExecutionStep> _emptyList = new();
    private static readonly Dictionary<string, int> _emptyDictionary = new();

    public LoopDetectedProductionPlan(string errorMessage) => ErrorMessage = errorMessage;
}
