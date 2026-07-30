using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "ResourceCatalog", menuName = "Factory/Resource Catalog")]
public class ResourceCatalog : ScriptableObject
{
    [SerializeField] private List<ResourceData> _resources = new();
    public IReadOnlyList<ResourceData> Resources => _resources;
    public ResourceData GetResource(string id) => _resources.Find(r => r.Id == id);

#if UNITY_EDITOR
    private void OnValidate()
    {
        var uniqueIds = new HashSet<string>();
        foreach (var resource in _resources)
        {
            if (string.IsNullOrEmpty(resource.Id)) continue;

            if (uniqueIds.Contains(resource.Id))
            {
                UnityEngine.Debug.LogError($"[ResourceCatalog] ID '{resource.Id}' дублируется у ресурса '{resource.DisplayName}'. Измените ID!");
            }
            uniqueIds.Add(resource.Id);
        }
    }
#endif

#if UNITY_EDITOR
    public static ResourceCatalog CreateForTest(List<ResourceData> testResources)
    {
        var catalog = CreateInstance<ResourceCatalog>();
        catalog._resources = testResources;
        return catalog;
    }
#endif
}
