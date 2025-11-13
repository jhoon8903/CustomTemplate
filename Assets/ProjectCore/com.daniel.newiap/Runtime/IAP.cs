using System;
using System.Collections.Generic;
using UnityEngine;

namespace com.daniel.newiap
{
    /// <summary>
    /// Unity IAP 통합 관리 클래스
    /// v4와 v5를 자동으로 감지하여 사용
    /// </summary>
    public static class IAP
    {
        #region Fields & Properties

        private static bool _isInitialized;
        public static bool IsInitialized => _isInitialized && _adapter?.IsInitialized == true;
        
        private static IIAPAdapter _adapter;
        private static IAPSettingSO _settings;
        private static Dictionary<string, IAPCatalog> _catalogs = new Dictionary<string, IAPCatalog>();

        /// <summary>
        /// 현재 사용 중인 IAP 버전
        /// </summary>
        public enum IAPVersion
        {
            None,
            V4,
            V5
        }

        private static IAPVersion _currentVersion = IAPVersion.None;
        public static IAPVersion CurrentVersion => _currentVersion;

        #endregion

        #region Events

        public static event Action OnInitializeSuccess;
        public static event Action<string> OnInitializeFailure;
        public static event Action<string, ProductData> OnPurchaseSuccess;
        public static event Action<string, string> OnPurchaseFailure;

        #endregion

        #region Initialize

        /// <summary>
        /// IAP 시스템 초기화
        /// 패키지 버전을 자동으로 감지하여 적절한 어댑터 사용
        /// </summary>
        public static void Initialize(IAPSettingSO settings)
        {
            if (_isInitialized)
            {
                Debug.LogWarning("[IAP] 이미 초기화되었습니다.");
                return;
            }

            _settings = settings;
            
            // 패키지 버전 감지 및 어댑터 생성
            DetectAndCreateAdapter();
            
            if (_adapter == null)
            {
                Debug.LogError("[IAP] 사용 가능한 IAP 패키지를 찾을 수 없습니다.");
                OnInitializeFailure?.Invoke("IAP 패키지를 찾을 수 없습니다.");
                return;
            }

            // 카탈로그 등록
            RegisterCatalogs();
            
            // 어댑터 초기화
            _adapter.Initialize(
                settings,
                OnAdapterInitializeSuccess,
                OnAdapterInitializeFailure
            );
        }

        /// <summary>
        /// IAP 패키지 버전 자동 감지 및 어댑터 생성
        /// </summary>
        private static void DetectAndCreateAdapter()
        {
#if UNITY_PURCHASING_V5
            _currentVersion = IAPVersion.V5;
            _adapter = new IAPV5();
            Debug.Log("[IAP] Unity Purchasing v5 감지됨");
#elif UNITY_PURCHASING_V4
            _currentVersion = IAPVersion.V4;
            _adapter = new IAPV4();
            Debug.Log("[IAP] Unity Purchasing v4 감지됨");
#else
            _currentVersion = IAPVersion.None;
            _adapter = null;
            Debug.LogError("[IAP] Unity Purchasing 패키지가 설치되지 않았거나 심볼이 정의되지 않았습니다.");
#endif
        }

        private static void RegisterCatalogs()
        {
            _catalogs.Clear();
            
            if (_settings?.IapCatalogs == null)
            {
                Debug.LogWarning("[IAP] IAP 카탈로그가 비어있습니다.");
                return;
            }

            foreach (var catalog in _settings.IapCatalogs)
            {
                if (!_catalogs.ContainsKey(catalog.Sku))
                {
                    _catalogs.Add(catalog.Sku, catalog);
                }
            }
            
            Debug.Log($"[IAP] {_catalogs.Count}개 카탈로그 등록 완료");
        }

        private static void OnAdapterInitializeSuccess()
        {
            _isInitialized = true;
            Debug.Log($"[IAP] 초기화 성공 (Version: {_currentVersion})");
            OnInitializeSuccess?.Invoke();
        }

        private static void OnAdapterInitializeFailure(string error)
        {
            _isInitialized = false;
            Debug.LogError($"[IAP] 초기화 실패: {error}");
            OnInitializeFailure?.Invoke(error);
        }

        #endregion

        #region Purchase

        /// <summary>
        /// 상품 구매
        /// </summary>
        public static void PurchaseProduct(string sku, Action onShowLoading = null)
        {
            if (!IsInitialized)
            {
                Debug.LogError("[IAP] IAP가 초기화되지 않았습니다.");
                return;
            }

            if (!_catalogs.ContainsKey(sku))
            {
                Debug.LogError($"[IAP] 등록되지 않은 상품입니다: {sku}");
                return;
            }

            Debug.Log($"[IAP] 구매 요청: {sku}");
            _adapter.PurchaseProduct(sku, onShowLoading);
        }

        /// <summary>
        /// 구매 복원 (iOS)
        /// </summary>
        public static void RestorePurchases(Action onShowLoading = null)
        {
            if (!IsInitialized)
            {
                Debug.LogError("[IAP] IAP가 초기화되지 않았습니다.");
                return;
            }

            Debug.Log("[IAP] 구매 복원 요청");
            _adapter.RestoreProduct(onShowLoading);
        }

        #endregion

        #region Product Info

        /// <summary>
        /// 상품 정보 조회
        /// </summary>
        public static ProductData GetProductData(string sku)
        {
            if (!IsInitialized)
            {
                Debug.LogWarning("[IAP] IAP가 초기화되지 않았습니다.");
                return new ProductData();
            }

            if (!_catalogs.ContainsKey(sku))
            {
                Debug.LogWarning($"[IAP] 등록되지 않은 상품입니다: {sku}");
                return new ProductData();
            }

#if UNITY_PURCHASING_V4
            return (_adapter as IAPV4)?.GetProductData(sku) ?? new ProductData();
#elif UNITY_PURCHASING_V5
            return (_adapter as IAPV5)?.GetProductData(sku) ?? new ProductData();
#else
            return new ProductData();
#endif
        }

        /// <summary>
        /// 카탈로그 정보 조회
        /// </summary>
        public static IAPCatalog? GetCatalog(string sku)
        {
            if (_catalogs.TryGetValue(sku, out var catalog))
                return catalog;
            return null;
        }

        /// <summary>
        /// 등록된 모든 SKU 목록
        /// </summary>
        public static List<string> GetAllSkus()
        {
            return new List<string>(_catalogs.Keys);
        }

        #endregion

        #region Utility

        /// <summary>
        /// IAP 시스템 정보 출력
        /// </summary>
        public static void PrintSystemInfo()
        {
            Debug.Log("=== IAP System Info ===");
            Debug.Log($"Initialized: {IsInitialized}");
            Debug.Log($"Version: {CurrentVersion}");
            Debug.Log($"Adapter: {_adapter?.GetType().Name ?? "None"}");
            Debug.Log($"Catalogs: {_catalogs.Count}");
            Debug.Log($"Local Validation: {IAPSettingSO.IsLocalValidate}");
            Debug.Log("======================");
        }

        #endregion
    }
}