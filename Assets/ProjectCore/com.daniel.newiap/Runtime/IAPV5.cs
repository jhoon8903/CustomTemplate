using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

#if UNITY_PURCHASING_V5
using UnityEngine.Purchasing;
using UnityEngine.Purchasing.Extension;
using UnityEngine.Purchasing.Security;
#endif

namespace com.daniel.newiap
{
    /// <summary>
    /// Unity IAP v5.x 어댑터 구현
    /// v5.0.0 이상 버전 지원
    /// </summary>
    public class IAPV5 : IIAPAdapter
    {
        #region Fields & Properties

        public bool IsInitialized { get; private set; }

#if UNITY_PURCHASING_V5
        private StoreController _storeController;
        private IStoreService _storeService;
        private IProductService _productService;
        private IPurchaseService _purchaseService;
        private CrossPlatformValidator _validator;
        private CatalogProvider _catalogProvider;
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
#if UNITY_PURCHASING_V5
            if (IsInitialized)
            {
                Debug.LogWarning("[IAPV5] 이미 초기화되었습니다.");
                onComplete?.Invoke();
                return;
            }

            _settings = iapSetting;
            _onInitializeComplete = onComplete;
            _onInitializeFailure = onFailure;

            try
            {
                // 서비스 생성
                CreateIAPServices();
                
                // 카탈로그 등록
                RegisterCatalogs();
                
                // 콜백 설정
                ConfigureCallbacks();
                
                // 로컬 검증기 초기화
                InitializeValidator();
                
                // 스토어 연결
                ConnectToStore();
                
                Debug.Log("[IAPV5] IAP 초기화 시작");
            }
            catch (Exception e)
            {
                Debug.LogError($"[IAPV5] 초기화 실패: {e.Message}");
                onFailure?.Invoke(e.Message);
            }
#else
            Debug.LogError("[IAPV5] UNITY_PURCHASING_V5 심볼이 정의되지 않았습니다.");
            onFailure?.Invoke("V5 패키지가 설치되지 않았습니다.");
#endif
        }

#if UNITY_PURCHASING_V5
        private void CreateIAPServices()
        {
            _storeController = UnityIAPServices.StoreController();
            _storeService = UnityIAPServices.DefaultStore();
            _productService = UnityIAPServices.DefaultProduct();
            _purchaseService = UnityIAPServices.DefaultPurchase();
            _catalogProvider = new CatalogProvider();
            
            Debug.Log("[IAPV5] IAP 서비스 생성 완료");
        }

        private void RegisterCatalogs()
        {
            _catalogs.Clear();
            
            if (_settings?.IapCatalogs == null)
            {
                Debug.LogWarning("[IAPV5] IAP 카탈로그가 비어있습니다.");
                return;
            }

            var productDefinitions = new List<ProductDefinition>();
            var storeSpecificIds = new Dictionary<string, StoreSpecificIds>();

            foreach (var catalog in _settings.IapCatalogs)
            {
                if (!_catalogs.ContainsKey(catalog.Sku))
                {
                    _catalogs.Add(catalog.Sku, catalog);
                    
                    // ProductDefinition 추가
                    productDefinitions.Add(new ProductDefinition(catalog.RegisterID, catalog.ProductType));
                    
                    Debug.Log($"[IAPV5] 카탈로그 등록: {catalog.Sku} ({catalog.ProductType})");
                }
            }

            // CatalogProvider에 상품 추가
            _catalogProvider.AddProducts(productDefinitions, storeSpecificIds);
        }

        private void ConfigureCallbacks()
        {
            // 스토어 연결 이벤트
            _storeController.OnStoreDisconnected += OnStoreDisconnected;
            
            // 상품 조회 이벤트
            _storeController.OnProductsFetched += OnProductsFetched;
            _storeController.OnProductsFetchFailed += OnProductsFetchFailed;
            
            // 구매 이벤트
            _storeController.OnPurchasePending += OnPurchasePending;
            _storeController.OnPurchaseConfirmed += OnPurchaseConfirmed;
            _storeController.OnPurchaseFailed += OnPurchaseFailed;
            _storeController.OnPurchaseDeferred += OnPurchaseDeferred;
            
            Debug.Log("[IAPV5] 콜백 설정 완료");
        }

        private void InitializeValidator()
        {
            if (!IAPSettingSO.IsLocalValidate)
                return;

            try
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                _validator = new CrossPlatformValidator(GooglePlayTangle.Data(), 
                    Application.identifier);
                Debug.Log("[IAPV5] Google Play 영수증 검증기 초기화됨");
#elif (UNITY_IOS || UNITY_TVOS) && !UNITY_EDITOR
                _validator = new CrossPlatformValidator(AppleTangle.Data(), 
                    Application.identifier);
                Debug.Log("[IAPV5] Apple 영수증 검증기 초기화됨");
#endif
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[IAPV5] 영수증 검증기 초기화 실패: {e.Message}");
            }
        }

        private async void ConnectToStore()
        {
            try
            {
                Debug.Log("[IAPV5] 스토어 연결 중...");
                await _storeController.Connect();
                
                Debug.Log("[IAPV5] 스토어 연결 성공");
                FetchProducts();
            }
            catch (Exception e)
            {
                Debug.LogError($"[IAPV5] 스토어 연결 실패: {e.Message}");
                _onInitializeFailure?.Invoke(e.Message);
            }
        }

        private void FetchProducts()
        {
            var productDefinitions = _catalogs.Values
                .Select(c => new ProductDefinition(c.RegisterID, c.ProductType))
                .ToList();

            Debug.Log($"[IAPV5] {productDefinitions.Count}개 상품 정보 요청");
            _storeController.FetchProducts(productDefinitions);
        }
#endif

        #endregion

        #region Store Callbacks

#if UNITY_PURCHASING_V5
        private void OnStoreDisconnected(StoreConnectionFailureDescription description)
        {
            Debug.LogError($"[IAPV5] 스토어 연결 해제: {description.message}");
        }

        private void OnProductsFetched(List<Product> products)
        {
            Debug.Log($"[IAPV5] 상품 정보 조회 성공: {products.Count}개");
            
            IsInitialized = true;
            _onInitializeComplete?.Invoke();
        }

        private void OnProductsFetchFailed(ProductFetchFailed failure)
        {
            Debug.LogError($"[IAPV5] 상품 정보 조회 실패: {failure.FailureReason}");
            Debug.LogError($"실패한 상품 수: {failure.FailedFetchProducts.Count}");
            
            _onInitializeFailure?.Invoke(failure.FailureReason.ToString());
        }
#endif

        #endregion

        #region Purchase Callbacks

#if UNITY_PURCHASING_V5
        private void OnPurchasePending(PendingOrder order)
        {
            var product = GetFirstProductInOrder(order);
            if (product == null)
            {
                Debug.LogError("[IAPV5] 주문에서 상품을 찾을 수 없습니다.");
                _storeController.ConfirmPurchase(order);
                return;
            }

            Debug.Log($"[IAPV5] 구매 대기 중: {product.definition.id}");

            // 영수증 검증
            if (!ValidateReceipt(order))
            {
                Debug.LogError($"[IAPV5] 영수증 검증 실패: {product.definition.id}");
                _storeController.ConfirmPurchase(order);
                _onShowLoading?.Invoke();
                return;
            }

            // 구매 성공 처리
            OnPurchaseSuccess(product);

            // 구매 확인
            _storeController.ConfirmPurchase(order);
        }

        private void OnPurchaseConfirmed(Order order)
        {
            switch (order)
            {
                case ConfirmedOrder confirmedOrder:
                    var product = GetFirstProductInOrder(confirmedOrder);
                    Debug.Log($"[IAPV5] 구매 확인됨: {product?.definition.id}");
                    break;
                    
                case FailedOrder failedOrder:
                    var failedProduct = GetFirstProductInOrder(failedOrder);
                    Debug.LogError($"[IAPV5] 구매 확인 실패: {failedProduct?.definition.id} " +
                                   $"- {failedOrder.FailureReason}");
                    _onShowLoading?.Invoke();
                    break;
                    
                default:
                    Debug.LogError("[IAPV5] 알 수 없는 구매 확인 결과");
                    _onShowLoading?.Invoke();
                    break;
            }
        }

        private void OnPurchaseFailed(FailedOrder order)
        {
            var product = GetFirstProductInOrder(order);
            Debug.LogError($"[IAPV5] 구매 실패: {product?.definition.id} " +
                           $"- {order.FailureReason}: {order.Details}");
            
            _onShowLoading?.Invoke();
        }

        private void OnPurchaseDeferred(DeferredOrder order)
        {
            var product = GetFirstProductInOrder(order);
            Debug.Log($"[IAPV5] 구매 지연됨 (승인 대기): {product?.definition.id}");
            
            _onShowLoading?.Invoke();
        }
#endif

        #endregion

        #region Purchase

        public void PurchaseProduct(string sku, Action onShowLoading)
        {
#if UNITY_PURCHASING_V5
            if (!IsInitialized)
            {
                Debug.LogError("[IAPV5] IAP가 초기화되지 않았습니다.");
                return;
            }

            if (!_catalogs.TryGetValue(sku, out var catalog))
            {
                Debug.LogError($"[IAPV5] 등록되지 않은 상품입니다: {sku}");
                return;
            }

            _onShowLoading = onShowLoading;

            Debug.Log($"[IAPV5] 구매 시작: {sku} ({catalog.RegisterID})");
            _storeController.PurchaseProduct(catalog.RegisterID);
#else
            Debug.LogError("[IAPV5] UNITY_PURCHASING_V5 심볼이 정의되지 않았습니다.");
#endif
        }

        public void RestoreProduct(Action onShowLoading)
        {
#if UNITY_PURCHASING_V5
            if (!IsInitialized)
            {
                Debug.LogError("[IAPV5] IAP가 초기화되지 않았습니다.");
                return;
            }

            _onShowLoading = onShowLoading;

#if UNITY_IOS || UNITY_TVOS
            Debug.Log("[IAPV5] 구매 복원 시작 (Apple)");
            _purchaseService.RestoreTransactions(OnRestoreComplete);
#elif UNITY_ANDROID
            Debug.Log("[IAPV5] 구매 복원은 Android에서 자동으로 처리됩니다.");
            _onShowLoading?.Invoke();
#endif
#else
            Debug.LogError("[IAPV5] UNITY_PURCHASING_V5 심볼이 정의되지 않았습니다.");
#endif
        }

#if UNITY_PURCHASING_V5 && (UNITY_IOS || UNITY_TVOS)
        private void OnRestoreComplete(bool success, string error)
        {
            if (success)
            {
                Debug.Log("[IAPV5] 구매 복원 성공");
            }
            else
            {
                Debug.LogError($"[IAPV5] 구매 복원 실패: {error}");
            }
            
            _onShowLoading?.Invoke();
        }
#endif

        #endregion

        #region Receipt Validation

#if UNITY_PURCHASING_V5
        private bool ValidateReceipt(Order order)
        {
            // 로컬 검증이 비활성화된 경우
            if (!IAPSettingSO.IsLocalValidate || _validator == null)
            {
                Debug.Log("[IAPV5] 영수증 검증 생략");
                return true;
            }

            try
            {
                var result = _validator.Validate(order.Info.Receipt);
                Debug.Log("[IAPV5] 영수증 검증 성공");
                
                foreach (IPurchaseReceipt receipt in result)
                {
                    Debug.Log($"[IAPV5] Product: {receipt.productID}, " +
                              $"Date: {receipt.purchaseDate}, " +
                              $"TransactionID: {receipt.transactionID}");
                }
                
                return true;
            }
            catch (IAPSecurityException ex)
            {
                Debug.LogError($"[IAPV5] 영수증 검증 실패: {ex.Message}");
                return false;
            }
        }
#endif

        #endregion

        #region Helpers

#if UNITY_PURCHASING_V5
        private void OnPurchaseSuccess(Product product)
        {
            Debug.Log($"[IAPV5] 구매 성공: {product.definition.id}");
            
            // SKU 찾기
            string sku = GetSkuFromRegisterId(product.definition.id);
            
            // 로딩 종료
            _onShowLoading?.Invoke();
            
            // TODO: 구매 성공 이벤트 발생 (실제 보상 지급)
            Debug.Log($"[IAPV5] 보상 지급 필요: {sku}");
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

        private Product GetFirstProductInOrder(Order order)
        {
            return order?.CartOrdered.Items().FirstOrDefault()?.Product;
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

            var products = _storeController.GetProducts();
            var product = products?.FirstOrDefault(p => p.definition.id == catalog.RegisterID);
            
            if (product != null)
            {
                return new ProductData
                {
                    Product = product,
                    ProductType = product.definition.type,
                    Price = product.metadata.localizedPrice,
                    ISOCurrencyCode = product.metadata.isoCurrencyCode,
                    IsPurchased = product.hasReceipt
                };
            }

            return new ProductData();
        }
#endif

        #endregion
    }
}