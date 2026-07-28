using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class RecipeData
{
    [SerializeField] private string _resultResourceId;
    [SerializeField] [Min(1)] private int _resultAmount = 1;
    [SerializeField] [Min(0.1f)] private float _craftTimeSeconds = 1.0f;
    [SerializeField] private List<IngredientRequirement> _ingredients = new();

    public RecipeData(string resultResourceId, int resultAmount, float craftTimeSeconds, List<IngredientRequirement> ingredients)
    {
        _resultResourceId = resultResourceId;
        _resultAmount = resultAmount;
        _craftTimeSeconds = craftTimeSeconds;
        _ingredients = ingredients;
    }

    public string ResultResourceId => _resultResourceId;
    public int ResultAmount => _resultAmount;
    public float CraftTimeSeconds => _craftTimeSeconds;
    public IReadOnlyList<IngredientRequirement> Ingredients => _ingredients;
}
