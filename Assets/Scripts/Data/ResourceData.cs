using System;
using UnityEngine;

[Serializable]
public class ResourceData
{
    [SerializeField] private string _id;
    [SerializeField] private string _displayName;
    [SerializeField] private bool _isBaseResource;

    public string Id => _id;
    public string DisplayName => _displayName;
    public bool IsBaseResource => _isBaseResource;
}
