using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

#if UNITY_PURCHASING_V4
using UnityEngine.Purchasing;
using UnityEngine.Purchasing.Security;
#endif

namespace com.daniel.newiap
{
    /// <summary>
    /// Unity IAP v4.x 어댑터 구현
    /// v4.13.2 이하 버전 지원
    /// </summary>
    public class IAPV4 : IIAPAdapter
#if UNITY_PURCHASING_V4
        , IStoreListener
#endif
    {
        #region Fields & Properties

        public bool IsInitialized { get; private set; }

#if UNITY_PURCHASING_V4
        private IStoreController _storeController;
        private IExtensionProvider _extensionProvider;
        private CrossPlatformValidator _validator;
#endif

        private IAPSettingSO _settings;
        private Action _onInitializeComplete;
        private Action<string> _onInitializeFailure;
        private Action _onShowLoading;
        
        private Dictionary<string, IAPCatalog> _catalogs = new Dictionary<string, IAPCatalog>();

        #endregion

        #region Initialize

        public void Initialize(IAPSettingSO iapSetting, Action onComplete, Action<string> onFailure)
        {
#if UNITY_PURCHASING_V4
            if (IsInitialized)
            {
                Debug.LogWarning("[IAPV4] 이미 초기화되었습니다.");
                onComplete?.Invoke();
                return;
            }

            _settings = iapSetting;
            _onInitializeComplete = onComplete;
            _onInitializeFailure = onFailure;

            try
            {
                // 카탈로그 등록
                RegisterCatalogs();

                // ConfigurationBuilder 생성
                var builder = ConfigurationBuilder.Instance(StandardPurchasingModule.Instance());

                // 상품 추가
                foreach (var catalog in _catalogs.Values)
                {
                    builder.AddProduct(catalog.RegisterID, catalog.ProductType);
                }

                // 초기화 시작
                UnityPurchasing.Initialize(this, builder);
                
                Debug.Log("[IAPV4] IAP 초기화 시작");
            }
            catch (Exception e)
            {
                Debug.LogError($"[IAPV4] 초기화 실패: {e.Message}");
                onFailure?.Invoke(e.Message);
            }
#else
            Debug.LogError("[IAPV4] UNITY_PURCHASING_V4 심볼이 정의되지 않았습니다.");
            onFailure?.Invoke("V4 패키지가 설치되지 않았습니다.");
#endif
        }

        private void RegisterCatalogs()
        {
            _catalogs.Clear();
            
            if (_settings?.IapCatalogs == null)
            {
                Debug.LogWarning("[IAPV4] IAP 카탈로그가 비어있습니다.");
                return;
            }

            foreach (var catalog in _settings.IapCatalogs)
            {
                if (!_catalogs.ContainsKey(catalog.Sku))
                {
                    _catalogs.Add(catalog.Sku, catalog);
                    Debug.Log($"[IAPV4] 카탈로그 등록: {catalog.Sku} ({catalog.ProductType})");
                }
            }
        }

#if UNITY_PURCHASING_V4
        private void InitializeValidator()
        {
            if (!IAPSettingSO.IsLocalValidate)
                return;

            try
            {
#if UNITY_ANDROID
                _validator = new CrossPlatformValidator(GooglePlayTangle.Data(), 
                    Application.identifier);
                Debug.Log("[IAPV4] Google Play 영수증 검증기 초기화됨");
#elif UNITY_IOS
                _validator = new CrossPlatformValidator(AppleTangle.Data(), 
                    Application.identifier);
                Debug.Log("[IAPV4] Apple 영수증 검증기 초기화됨");
#endif
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[IAPV4] 영수증 검증기 초기화 실패: {e.Message}");
            }
        }
#endif

        #endregion

        #region IStoreListener Implementation (V4)

#if UNITY_PURCHASING_V4
        public void OnInitialized(IStoreController controller, IExtensionProvider extensions)
        {
            Debug.Log("[IAPV4] IAP 초기화 성공");
            
            _storeController = controller;
            _extensionProvider = extensions;
            IsInitialized = true;

            // 로컬 영수증 검증 초기화
            InitializeValidator();

            _onInitializeComplete?.Invoke();
        }

        public void OnInitializeFailed(InitializationFailureReason error)
        {
            Debug.LogError($"[IAPV4] IAP 초기화 실패: {error}");
            IsInitialized = false;
            _onInitializeFailure?.Invoke(error.ToString());
        }

        public void OnInitializeFailed(InitializationFailureReason error, string message)
        {
            Debug.LogError($"[IAPV4] IAP 초기화 실패: {error} - {message}");
            IsInitialized = false;
            _onInitializeFailure?.Invoke($"{error}: {message}");
        }

        public PurchaseProcessingResult ProcessPurchase(PurchaseEventArgs args)
        {
            var product = args.purchasedProduct;
            Debug.Log($"[IAPV4] 구매 처리 중: {product.definition.id}");

            // 영수증 검증
            if (!ValidateReceipt(product))
            {
                Debug.LogError($"[IAPV4] 영수증 검증 실패: {product.definition.id}");
                _onShowLoading?.Invoke(); // 로딩 종료
                return PurchaseProcessingResult.Complete;
            }

            // 구매 성공 처리
            OnPurchaseSuccess(product);

            return PurchaseProcessingResult.Complete;
        }

        public void OnPurchaseFailed(Product product, PurchaseFailureReason failureReason)
        {
            Debug.LogError($"[IAPV4] 구매 실패: {product.definition.id} - {failureReason}");
            _onShowLoading?.Invoke(); // 로딩 종료
            
            // TODO: 실패 처리 이벤트 발생
        }
#endif

        #endregion

        #region Purchase

        public void PurchaseProduct(string sku, Action onShowLoading)
        {
#if UNITY_PURCHASING_V4
            if (!IsInitialized)
            {
                Debug.LogError("[IAPV4] IAP가 초기화되지 않았습니다.");
                return;
            }

            if (!_catalogs.TryGetValue(sku, out var catalog))
            {
                Debug.LogError($"[IAPV4] 등록되지 않은 상품입니다: {sku}");
                return;
            }

            _onShowLoading = onShowLoading;

            var product = _storeController.products.WithID(catalog.RegisterID);
            if (product == null || !product.availableToPurchase)
            {
                Debug.LogError($"[IAPV4] 구매할 수 없는 상품입니다: {catalog.RegisterID}");
                return;
            }

            Debug.Log($"[IAPV4] 구매 시작: {sku} ({catalog.RegisterID})");
            _storeController.InitiatePurchase(product);
#else
            Debug.LogError("[IAPV4] UNITY_PURCHASING_V4 심볼이 정의되지 않았습니다.");
#endif
        }

        public void RestoreProduct(Action onShowLoading)
        {
#if UNITY_PURCHASING_V4
            if (!IsInitialized)
            {
                Debug.LogError("[IAPV4] IAP가 초기화되지 않았습니다.");
                return;
            }

            _onShowLoading = onShowLoading;

#if UNITY_IOS || UNITY_TVOS
            Debug.Log("[IAPV4] 구매 복원 시작 (Apple)");
            var apple = _extensionProvider.GetExtension<IAppleExtensions>();
            apple.RestoreTransactions(OnRestoreComplete);
#elif UNITY_ANDROID
            Debug.Log("[IAPV4] 구매 복원은 Android에서 자동으로 처리됩니다.");
            _onShowLoading?.Invoke();
#endif
#else
            Debug.LogError("[IAPV4] UNITY_PURCHASING_V4 심볼이 정의되지 않았습니다.");
#endif
        }

#if UNITY_PURCHASING_V4 && (UNITY_IOS || UNITY_TVOS)
        private void OnRestoreComplete(bool success, string error)
        {
            if (success)
            {
                Debug.Log("[IAPV4] 구매 복원 성공");
            }
            else
            {
                Debug.LogError($"[IAPV4] 구매 복원 실패: {error}");
            }
            
            _onShowLoading?.Invoke();
        }
#endif

        #endregion

        #region Receipt Validation

#if UNITY_PURCHASING_V4
        private bool ValidateReceipt(Product product)
        {
            // 로컬 검증이 비활성화된 경우
            if (!IAPSettingSO.IsLocalValidate || _validator == null)
            {
                Debug.Log("[IAPV4] 영수증 검증 생략");
                return true;
            }

            try
            {
                var result = _validator.Validate(product.receipt);
                Debug.Log("[IAPV4] 영수증 검증 성공");
                
                foreach (IPurchaseReceipt receipt in result)
                {
                    Debug.Log($"[IAPV4] Product: {receipt.productID}, " +
                              $"Date: {receipt.purchaseDate}, " +
                              $"TransactionID: {receipt.transactionID}");
                }
                
                return true;
            }
            catch (IAPSecurityException ex)
            {
                Debug.LogError($"[IAPV4] 영수증 검증 실패: {ex.Message}");
                return false;
            }
        }
#endif

        #endregion

        #region Helpers

#if UNITY_PURCHASING_V4
        private void OnPurchaseSuccess(Product product)
        {
            Debug.Log($"[IAPV4] 구매 성공: {product.definition.id}");
            
            // SKU 찾기
            string sku = GetSkuFromRegisterId(product.definition.id);
            
            // 로딩 종료
            _onShowLoading?.Invoke();
            
            // TODO: 구매 성공 이벤트 발생 (실제 보상 지급)
            Debug.Log($"[IAPV4] 보상 지급 필요: {sku}");
        }

        private string GetSkuFromRegisterId(string registerId)
        {
            foreach (var catalog in _catalogs)
            {
                if (catalog.Value.RegisterID == registerId)
                    return catalog.Key;
            }
            return registerId;
        }

        /// <summary>
        /// 상품 정보 조회
        /// </summary>
        public ProductData GetProductData(string sku)
        {
            if (!IsInitialized)
                return new ProductData();

            if (!_catalogs.TryGetValue(sku, out var catalog))
                return new ProductData();

            var product = _storeController.products.WithID(catalog.RegisterID);
            return product != null ? new ProductData(product) : new ProductData();
        }
#endif

        #endregion
    }
}