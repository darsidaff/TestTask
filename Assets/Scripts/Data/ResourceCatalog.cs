using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "ResourceCatalog", menuName = "Factory/Resource Catalog")]
public class ResourceCatalog : ScriptableObject
{
    [SerializeField] private List<ResourceData> _resources = new();
    public IReadOnlyList<ResourceData> Resources => _resources;
    public ResourceData GetResource(string id) => _resources.Find(r => r.Id == id);
}
