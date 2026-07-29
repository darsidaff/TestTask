using System;
using System.Collections.Generic;

public class ProductionPlanner
{
    private readonly ResourceCatalog _resourceCatalog;
    private readonly RecipeCatalog _recipeCatalog;

    public ProductionPlanner(ResourceCatalog resourceCatalog, RecipeCatalog recipeCatalog)
    {
        _resourceCatalog = resourceCatalog;
        _recipeCatalog = recipeCatalog;
    }

    public IProductionPlan Plan(string targetResourceId, int targetAmount, Inventory inventory)
    {
        var originalSnapshot = inventory.CreateSnapshot();
        var virtualInventory = new Dictionary<string, int>(originalSnapshot);
        var currentPath = new HashSet<string>();
        var rawSteps = new List<ExecutionStep>();
        var missingResources = new Dictionary<string, int>();

        try
        {
            CalculateRequirements(targetResourceId, targetAmount, virtualInventory, currentPath, rawSteps, missingResources, true);
        }
        catch (InvalidOperationException ex)
        {
            return new LoopDetectedProductionPlan(ex.Message);
        }

        if (missingResources.Count > 0)
        {
            return new MissingResourcesProductionPlan(missingResources);
        }

        virtualInventory[targetResourceId] = virtualInventory.GetValueOrDefault(targetResourceId, 0) + targetAmount;

        var delta = new Dictionary<string, int>();
        foreach (var resource in _resourceCatalog.Resources)
        {
            string resourceId = resource.Id;

            int startAmount = originalSnapshot.GetValueOrDefault(resourceId, 0);
            int endAmount = virtualInventory.GetValueOrDefault(resourceId, 0);
            int diff = endAmount - startAmount;

            if (diff != 0)
            {
                delta[resourceId] = diff;
            }
        }

        var optimizedSteps = CollapseSteps(rawSteps);
        return new SuccessProductionPlan(optimizedSteps, delta, originalSnapshot);
    }

    private void CalculateRequirements(
        string resourceId,
        int requiredAmount,
        Dictionary<string, int> virtualInventory,
        HashSet<string> currentPath,
        List<ExecutionStep> rawSteps,
        Dictionary<string, int> missingResources,
        bool isRootCall = false)
    {
        if (requiredAmount <= 0) return;

        if (!isRootCall)
        {
            if (virtualInventory.TryGetValue(resourceId, out int available))
            {
                int taken = Math.Min(available, requiredAmount);
                virtualInventory[resourceId] -= taken;
                requiredAmount -= taken;
            }
        }
            
        if (requiredAmount == 0) return;

        var resourceData = _resourceCatalog.GetResource(resourceId);
        if (resourceData != null && resourceData.IsBaseResource)
        {
            if (!missingResources.ContainsKey(resourceId))
                missingResources[resourceId] = 0;

            missingResources[resourceId] += requiredAmount;
            return;
        }

        var recipe = _recipeCatalog.GetRecipeForProduct(resourceId);
        if (recipe == null)
        {
            if (!missingResources.ContainsKey(resourceId))
                missingResources[resourceId] = 0;
            missingResources[resourceId] += requiredAmount;
            return;
        }

        if (currentPath.Contains(resourceId))
        {
            throw new InvalidOperationException($"ќбнаружена циклическа€ зависимость дл€ ресурса: {resourceId}");
        }

        currentPath.Add(resourceId);

        int craftsNeeded = (int)Math.Ceiling((double)requiredAmount / recipe.ResultAmount);

        foreach (var ingredient in recipe.Ingredients)
        {
            int totalIngredientRequired = ingredient.Amount * craftsNeeded;
            CalculateRequirements(ingredient.ResourceId, totalIngredientRequired, virtualInventory, currentPath, rawSteps, missingResources);
        }

        currentPath.Remove(resourceId);

        string displayName = resourceData != null ? resourceData.DisplayName : resourceId;

        rawSteps.Add(new ExecutionStep(resourceId, displayName, craftsNeeded, recipe.CraftTimeSeconds * craftsNeeded));

        int totalProduced = craftsNeeded * recipe.ResultAmount;
        int surplus = totalProduced - requiredAmount;
        if (surplus > 0)
        {
            virtualInventory[resourceId] = virtualInventory.GetValueOrDefault(resourceId) + surplus;
        }
    }

    private List<ExecutionStep> CollapseSteps(List<ExecutionStep> rawSteps)
    {
        var collapsed = new List<ExecutionStep>();
        var indexMap = new Dictionary<string, int>();

        foreach (var step in rawSteps)
        {
            if (indexMap.TryGetValue(step.ResourceId, out int existingIndex))
            {
                collapsed[existingIndex].AddCrafts(step.CraftCount, step.TotalDuration);
            }
            else
            {
                collapsed.Add(new ExecutionStep(step.ResourceId, step.DisplayName, step.CraftCount, step.TotalDuration));
                indexMap[step.ResourceId] = collapsed.Count - 1;
            }
        }

        return collapsed;
    }
}
