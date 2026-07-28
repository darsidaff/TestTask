using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public struct IngredientRequirement
{
    [SerializeField] private string _resourceId;
    [SerializeField] [Min(1)] private int _amount;
    public IngredientRequirement(string resourceId, int amount)
    {
        _resourceId = resourceId;
        _amount = amount;
    }

    public string ResourceId => _resourceId;
    public int Amount => _amount;
}
