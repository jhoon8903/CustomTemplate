using System;

namespace com.daniel.newiap
{
    public interface IIAPAdapter
    {
        bool IsInitialized { get; }
        void Initialize(IAPSettingSO iapSetting, Action onComplete, Action<string> onFailure);
        void PurchaseProduct(string sku, Action onShowLoading);
        void RestoreProduct(Action onShowLoading);
    }
}