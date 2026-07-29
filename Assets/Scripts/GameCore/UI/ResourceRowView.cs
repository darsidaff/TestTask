using UnityEngine;
using UnityEngine.UI;
using TMPro;
using R3;

namespace FactorySimulator.UI
{
    public class ResourceRowView : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _nameText;
        [SerializeField] private Button _plusButton;
        [SerializeField] private Button _minusButton;

        private ResourceData _resourceData;
        private Inventory _inventory;
        private readonly CompositeDisposable _disposables = new();

        public void Initialize(ResourceData resourceData, Inventory inventory)
        {
            _resourceData = resourceData;
            _inventory = inventory;

            _plusButton.gameObject.SetActive(_resourceData.IsBaseResource);
            _minusButton.gameObject.SetActive(_resourceData.IsBaseResource);

            if (_resourceData.IsBaseResource)
            {
                _plusButton.onClick.AddListener(() => _inventory.Add(_resourceData.Id, 1));
                _minusButton.onClick.AddListener(() => _inventory.TryRemove(_resourceData.Id, 1));
            }

            _inventory.GetAmountProperty(_resourceData.Id)
                .Subscribe(amount =>
                {
                    _nameText.text = $"{_resourceData.DisplayName}: {amount} רע.";
                })
                .AddTo(_disposables);
        }

        public void SetInteractivity(bool isInteractable)
        {
            if (_resourceData.IsBaseResource)
            {
                _plusButton.interactable = isInteractable;
                _minusButton.interactable = isInteractable;
            }
        }

        private void OnDestroy()
        {
            _disposables.Dispose();
        }
    }
}
