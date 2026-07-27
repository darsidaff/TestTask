using System;
using UnityEngine;

[Serializable]
public struct IngredientRequirement
{
    [SerializeField] private string _resourceId;
    [SerializeField] [Min(1)] private int _amount;
    public string ResourceId => _resourceId;
    public int Amount => _amount;
}
