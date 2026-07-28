using R3;
using System;
using System.Collections.Generic;

public class Inventory : IDisposable
{
    private readonly Dictionary<string, ReactiveProperty<int>> _storage = new();
    private readonly ResourceCatalog _catalog;

    public Inventory(ResourceCatalog catalog)
    {
        _catalog = catalog;

        foreach (var resource in _catalog.Resources)
        {
            _storage[resource.Id] = new ReactiveProperty<int>(0);
        }
    }

    public ReadOnlyReactiveProperty<int> GetAmountProperty(string resourceId)
    {
        if (_storage.TryGetValue(resourceId, out var property))
        {
            return property;
        }
        throw new ArgumentException($"–есурс с ID '{resourceId}' не найден в каталоге!");
    }

    public int GetAmount(string resourceId)
    {
        return _storage.TryGetValue(resourceId, out var property) ? property.Value : 0;
    }

    public void Add(string resourceId, int amount)
    {
        if (amount <= 0) return;

        if (_storage.TryGetValue(resourceId, out var property))
        {
            property.Value += amount;
        }
    }

    public bool TryRemove(string resourceId, int amount)
    {
        if (amount <= 0) return true;

        if (_storage.TryGetValue(resourceId, out var property))
        {
            if (property.Value >= amount)
            {
                property.Value -= amount;
                return true;
            }
        }
        return false;
    }

    public Dictionary<string, int> CreateSnapshot()
    {
        var snapshot = new Dictionary<string, int>();
        foreach (var pair in _storage)
        {
            snapshot[pair.Key] = pair.Value.Value;
        }
        return snapshot;
    }

    public bool IsPlanStillValid(SuccessProductionPlan plan)
    {
        if (plan == null || plan.SnapshotAtCalculationTime == null) return false;

        foreach (var pair in plan.SnapshotAtCalculationTime)
        {
            if (GetAmount(pair.Key) != pair.Value)
            {
                return false;
            }
        }
        return true;
    }

    public void Dispose()
    {
        foreach (var property in _storage.Values)
        {
            property.Dispose();
        }
        _storage.Clear();
    }
}
