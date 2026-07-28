using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "ResourceCatalog", menuName = "Factory/Resource Catalog")]
public class ResourceCatalog : ScriptableObject
{
    [SerializeField] private List<ResourceData> _resources = new();
    public IReadOnlyList<ResourceData> Resources => _resources;
    public ResourceData GetResource(string id) => _resources.Find(r => r.Id == id);


#if UNITY_EDITOR
    public static ResourceCatalog CreateForTest(List<ResourceData> testResources)
    {
        var catalog = CreateInstance<ResourceCatalog>();
        catalog._resources = testResources;
        return catalog;
    }
#endif
}
