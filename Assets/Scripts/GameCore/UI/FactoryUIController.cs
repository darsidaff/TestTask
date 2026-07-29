using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Zenject;
using R3;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;

namespace FactorySimulator.UI
{
    public class GameUIController : MonoBehaviour
    {
        [SerializeField] private Transform _inventoryContentRoot;
        [SerializeField] private ResourceRowView _resourceRowPrefab;

        [SerializeField] private TMP_Dropdown _targetDropdown;
        [SerializeField] private TMP_InputField _amountInputField;
        [SerializeField] private Button _calculateButton;

        [SerializeField] private TextMeshProUGUI _resultDetailsText;
        [SerializeField] private Button _startProductionButton;

        [SerializeField] private TextMeshProUGUI _currentTaskText;
        [SerializeField] private Slider _progressBar;
        [SerializeField] private Button _pauseButton;
        [SerializeField] private TextMeshProUGUI _pauseButtonText;

        private Inventory _inventory;
        private ProductionPlanner _planner;
        private PlanExecutor _executor;
        private ResourceCatalog _resourceCatalog;
        private RecipeCatalog _recipeCatalog;

        private readonly List<ResourceRowView> _spawnedRows = new();
        private readonly List<string> _dropdownResourceIds = new();
        private SuccessProductionPlan _currentCalculatedPlan;

        private readonly CompositeDisposable _disposables = new();

        [Inject]
        public void Construct(
            Inventory inventory,
            ProductionPlanner planner,
            PlanExecutor executor,
            ResourceCatalog resourceCatalog,
            RecipeCatalog recipeCatalog)
        {
            _inventory = inventory;
            _planner = planner;
            _executor = executor;
            _resourceCatalog = resourceCatalog;
            _recipeCatalog = recipeCatalog;
        }

        private void Start()
        {
            InitializeDropdown();
            SpawnInventoryRows();

            _startProductionButton.interactable = false;
            _resultDetailsText.text = "Выставите стартовые ресурсы, выберите цель крафта и нажмите кнопку <b>«Рассчитать план»</b>.";

            SetupButtonListeners();
            SetupValidationRules();
            BindExecutorToUI();
        }

        private void InitializeDropdown()
        {
            _targetDropdown.ClearOptions();
            var options = new List<string>();

            foreach (var recipe in _recipeCatalog.Recipes)
            {
                var resource = _resourceCatalog.GetResource(recipe.ResultResourceId);
                if (resource != null)
                {
                    options.Add(resource.DisplayName);
                    _dropdownResourceIds.Add(resource.Id);
                }
            }

            _targetDropdown.AddOptions(options);
        }

        private void SpawnInventoryRows()
        {
            foreach (var resource in _resourceCatalog.Resources)
            {
                var rowInstance = Instantiate(_resourceRowPrefab, _inventoryContentRoot);
                rowInstance.Initialize(resource, _inventory);
                _spawnedRows.Add(rowInstance);
            }
        }

        private void SetupValidationRules()
        {
            _amountInputField.onValueChanged.AddListener(text =>
            {
                if (_executor.IsProcessing.Value) return;

                bool hasValidNumber = int.TryParse(text, out int value) && value > 0;
                _calculateButton.interactable = hasValidNumber;
            });

            _executor.IsProcessing
                .Subscribe(isProcessing =>
                {
                    if (isProcessing)
                    {
                        _calculateButton.interactable = false;
                    }
                    else
                    {
                        bool hasValidNumber = int.TryParse(_amountInputField.text, out int value) && value > 0;
                        _calculateButton.interactable = hasValidNumber;
                    }
                })
                .AddTo(_disposables);
            CheckPlanActualityLoopAsync().Forget();
        }

        private async Cysharp.Threading.Tasks.UniTaskVoid CheckPlanActualityLoopAsync()
        {
            var token = this.GetCancellationTokenOnDestroy();

            while (!token.IsCancellationRequested)
            {
                await Cysharp.Threading.Tasks.UniTask.Delay(100, cancellationToken: token);

                if (_executor.IsProcessing.Value || _currentCalculatedPlan == null) continue;

                bool isPlanStillValid = _inventory.IsPlanStillValid(_currentCalculatedPlan);

                if (!isPlanStillValid)
                {
                    _currentCalculatedPlan = null;
                    _startProductionButton.interactable = false;
                    _resultDetailsText.text = "<color=orange><b>Инвентарь на складе изменился!</b>\nПредыдущий расчёт плана устарел. Выполните повторный расчёт плана.</color>";
                }
            }
        }

        private void BindExecutorToUI()
        {
            _executor.CurrentTaskName.Subscribe(task => _currentTaskText.text = task).AddTo(_disposables);
            _executor.CurrentProgress.Subscribe(progress => _progressBar.value = progress).AddTo(_disposables);
            _executor.IsPaused.Subscribe(paused => _pauseButtonText.text = paused ? "Продолжить" : "Пауза").AddTo(_disposables);

            _executor.IsProcessing
                .Subscribe(isProcessing =>
                {
                    _targetDropdown.interactable = !isProcessing;
                    _amountInputField.interactable = !isProcessing;
                    _pauseButton.interactable = isProcessing;

                    if (!isProcessing) _progressBar.value = 0f;

                    foreach (var row in _spawnedRows)
                    {
                        row.SetInteractivity(!isProcessing);
                    }
                })
                .AddTo(_disposables);
        }

        private void SetupButtonListeners()
        {
            _calculateButton.onClick.AddListener(OnCalculatePlanClicked);
            _startProductionButton.onClick.AddListener(OnStartProductionClicked);
            _pauseButton.onClick.AddListener(() => _executor.TogglePause());
        }

        private void OnCalculatePlanClicked()
        {
            if (_targetDropdown.value < 0 || _targetDropdown.value >= _dropdownResourceIds.Count) return;
            if (!int.TryParse(_amountInputField.text, out int targetAmount) || targetAmount <= 0) return;

            string targetResourceId = _dropdownResourceIds[_targetDropdown.value];

            IProductionPlan plan = _planner.Plan(targetResourceId, targetAmount, _inventory);

            if (plan is SuccessProductionPlan successPlan)
            {
                _currentCalculatedPlan = successPlan;
                _startProductionButton.interactable = true;

                string uiText = "<b><color=green>ПЛАН УСПЕШНО РАССЧИТАН</color></b>\n\n";
                uiText += "<b>ПОСЛЕДОВАТЕЛЬНОСТЬ ОПЕРАЦИЙ:</b>\n";
                int index = 1;
                foreach (var step in successPlan.Steps)
                {
                    var res = _resourceCatalog.GetResource(step.ResourceId);
                    uiText += $"{index++}. {res?.DisplayName} — запусков: {step.CraftCount} (Время: {step.TotalDuration:F1} сек)\n";
                }

                string spentText = "";
                string receivedText = "";
                string surplusText = "";

                foreach (var pair in successPlan.Delta)
                {
                    var res = _resourceCatalog.GetResource(pair.Key);
                    string name = res?.DisplayName ?? pair.Key;

                    if (pair.Value < 0)
                    {
                        spentText += $"- {name}: {pair.Value} шт.\n";
                    }
                    else if (pair.Value > 0)
                    {
                        if (pair.Key == targetResourceId)
                        {
                            receivedText += $"- {name}: +{pair.Value} шт.\n";
                        }
                        else
                        {
                            surplusText += $"- {name}: +{pair.Value} шт.\n";
                        }
                    }
                }

                uiText += "\n-------------------------------------------\n";
                uiText += "<b>ИТОГОВОЕ ИЗМЕНЕНИЕ ИНВЕНТАРЯ (ДЕЛЬТА):</b>\n";
                if (!string.IsNullOrEmpty(spentText)) uiText += $"<color=red>Будет потрачено со склада:</color>\n{spentText}\n";
                if (!string.IsNullOrEmpty(receivedText)) uiText += $"<color=green>Будет получено (Целевой результат):</color>\n{receivedText}\n";
                if (!string.IsNullOrEmpty(surplusText)) uiText += $"<color=yellow>Останется в дополнительных излишках:</color>\n{surplusText}";

                _resultDetailsText.text = uiText;
            }
            else if (plan is MissingResourcesProductionPlan missingPlan)
            {
                _currentCalculatedPlan = null;
                _startProductionButton.interactable = false;

                string uiText = "<b><color=red>ОШИБКА: НЕДОСТАТОЧНО БАЗОВЫХ РЕСУРСОВ</color></b>\n\n";
                uiText += "Для создания цепочки производства на складе не хватает:\n";
                foreach (var pair in missingPlan.MissingResources)
                {
                    var res = _resourceCatalog.GetResource(pair.Key);
                    uiText += $"- {res?.DisplayName}: нужно еще {pair.Value} шт.\n";
                }

                _resultDetailsText.text = uiText;
            }
            else if (plan is LoopDetectedProductionPlan loopPlan)
            {
                _currentCalculatedPlan = null;
                _startProductionButton.interactable = false;

                _resultDetailsText.text = $"<b><color=red>КРИТИЧЕСКАЯ ОШИБКА В ЦЕПОЧКЕ РЕЦЕПТОВ</color></b>\n\n{loopPlan.ErrorMessage}";
            }
        }

        private async void OnStartProductionClicked()
        {
            if (_currentCalculatedPlan == null) return;

            _startProductionButton.interactable = false;

            await _executor.ExecutePlanAsync(_currentCalculatedPlan);

            _currentCalculatedPlan = null;
        }

        private void OnDestroy()
        {
            _disposables.Dispose();
        }
    }
}
