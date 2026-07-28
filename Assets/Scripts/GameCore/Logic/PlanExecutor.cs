using Cysharp.Threading.Tasks;
using R3;
using System;
using System.Threading;

public class PlanExecutor : IDisposable
{
    private readonly Inventory _inventory;
    private readonly CancellationTokenSource _cts = new();

    public ReactiveProperty<bool> IsPaused { get; } = new(false);
    public ReactiveProperty<bool> IsProcessing { get; } = new(false);
    public ReactiveProperty<string> CurrentTaskName { get; } = new(string.Empty);
    public ReactiveProperty<float> CurrentProgress { get; } = new(0f);

    public PlanExecutor(Inventory inventory)
    {
        _inventory = inventory;
    }

    public void TogglePause()
    {
        if (IsProcessing.Value)
        {
            IsPaused.Value = !IsPaused.Value;
        }
    }

    public async UniTask ExecutePlanAsync(SuccessProductionPlan plan)
    {
        if (IsProcessing.Value) return;

        IsProcessing.Value = true;
        IsPaused.Value = false;
        CurrentProgress.Value = 0f;

        try
        {
            foreach (var step in plan.Steps)
            {
                CurrentTaskName.Value = $"Производство: {step.ResourceId} (x{step.CraftCount})";

                await ExecuteStepAsync(step, _cts.Token);
            }

            CurrentTaskName.Value = "Все процессы успешно завершены!";
        }
        catch (OperationCanceledException)
        {
            CurrentTaskName.Value = "Производство отменено.";
        }
        finally
        {
            IsProcessing.Value = false;
            CurrentProgress.Value = 0f;
        }
    }

    private async UniTask ExecuteStepAsync(ExecutionStep step, CancellationToken token)
    {
        float elapsed = 0f;
        float duration = step.TotalDuration;

        while (elapsed < duration)
        {
            token.ThrowIfCancellationRequested();

            if (IsPaused.Value)
            {
                await UniTask.Yield(PlayerLoopTiming.Update, token);
                continue;
            }

            elapsed += UnityEngine.Time.deltaTime;

            CurrentProgress.Value = Math.Clamp(elapsed / duration, 0f, 1f);
            await UniTask.Yield(PlayerLoopTiming.Update, token);
        }

        _inventory.Add(step.ResourceId, step.CraftCount);
    }

    public void Dispose()
    {
        _cts.Cancel();
        _cts.Dispose();
        IsPaused.Dispose();
        IsProcessing.Dispose();
        CurrentTaskName.Dispose();
        CurrentProgress.Dispose();
    }
}
