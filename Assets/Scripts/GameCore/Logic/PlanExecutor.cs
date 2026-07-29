using Cysharp.Threading.Tasks;
using R3;
using System;
using System.Threading;

public class PlanExecutor : IDisposable
{
    private readonly Inventory _inventory;
    private CancellationTokenSource _cts = new();
    private bool _isDisposed = false;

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

        if (!_inventory.IsPlanStillValid(plan))
        {
            CurrentTaskName.Value = "Ошибка: Инвентарь изменился, план устарел!";
            return;
        }

        IsProcessing.Value = true;
        IsPaused.Value = false;
        CurrentProgress.Value = 0f;

        _cts?.Dispose();
        _cts = new CancellationTokenSource();

        try
        {
            foreach (var pair in plan.Delta)
            {
                if (pair.Value < 0)
                {
                    int amountToRemove = Math.Abs(pair.Value);
                    _inventory.TryRemove(pair.Key, amountToRemove);
                }
            }

            foreach (var step in plan.Steps)
            {
                CurrentTaskName.Value = $"Производство: {step.DisplayName} (x{step.CraftCount})";
                await ExecuteStepAsync(step, _cts.Token);
            }

            foreach (var pair in plan.Delta)
            {
                if (pair.Value > 0)
                {
                    _inventory.Add(pair.Key, pair.Value);
                }
            }

            CurrentTaskName.Value = "Все процессы успешно завершены!";
        }
        catch (OperationCanceledException)
        {
            if (!_isDisposed)
            {
                CurrentTaskName.Value = "Производство отменено.";
            }
        }
        finally
        {
            if (!_isDisposed)
            {
                IsProcessing.Value = false;
                CurrentProgress.Value = 0f;
            }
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

        if (!_isDisposed)
        {
            _inventory.Add(step.ResourceId, step.CraftCount);
        }
    }

    public void Dispose()
    {
        _isDisposed = true;
        _cts.Cancel();
        _cts.Dispose();
        IsPaused.Dispose();
        IsProcessing.Dispose();
        CurrentTaskName.Dispose();
        CurrentProgress.Dispose();
    }
}
