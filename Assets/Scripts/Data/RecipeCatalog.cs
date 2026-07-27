using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "RecipeCatalog", menuName = "Factory/Recipe Catalog")]
public class RecipeCatalog : ScriptableObject
{
    [SerializeField] private List<RecipeData> _recipes = new();

    public IReadOnlyList<RecipeData> Recipes => _recipes;

    public RecipeData GetRecipeForProduct(string resourceId) => _recipes.Find(r => r.ResultResourceId == resourceId);
}
