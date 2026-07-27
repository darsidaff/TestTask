using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ExecutionStep
{
    public string ResourceId { get; private set; }
    public int CraftCount { get; private set; }
    public float TotalDuration { get; private set; }

    public ExecutionStep(string resourceId, int craftCount, float totalDuration)
    {
        ResourceId = resourceId;
        CraftCount = craftCount;
        TotalDuration = totalDuration;
    }

    public void AddCrafts(int count, float duration)
    {
        CraftCount += count;
        TotalDuration += duration;
    }
}
