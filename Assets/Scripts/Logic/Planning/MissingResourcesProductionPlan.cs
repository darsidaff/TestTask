using System.Collections.Generic;

public class MissingResourcesProductionPlan : IProductionPlan
{
    public IReadOnlyList<ExecutionStep> Steps => _emptyList;
    public IReadOnlyDictionary<string, int> MissingResources { get; private set; }
    public string ErrorMessage => "Ќедостаточно базовых ресурсов дл€ производства.";

    private static readonly List<ExecutionStep> _emptyList = new();

    public MissingResourcesProductionPlan(IReadOnlyDictionary<string, int> missingResources) => MissingResources = missingResources;
}
