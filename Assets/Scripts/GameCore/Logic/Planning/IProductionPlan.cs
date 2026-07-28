using System.Collections.Generic;

public interface IProductionPlan
{
    IReadOnlyList<ExecutionStep> Steps { get; }
    IReadOnlyDictionary<string, int> MissingResources { get; }
    string ErrorMessage { get; }
}
