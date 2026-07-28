using System;
using UnityEngine;

[Serializable]
public class ResourceData
{
    [SerializeField] private string _id;
    [SerializeField] private string _displayName;
    [SerializeField] private bool _isBaseResource;

    public ResourceData(string id, string displayName, bool isBaseResource)
    {
        _id = id;
        _displayName = displayName;
        _isBaseResource = isBaseResource;
    }

    public string Id => _id;
    public string DisplayName => _displayName;
    public bool IsBaseResource => _isBaseResource;
}
