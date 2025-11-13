using System;
using UnityEngine;

#if UNITY_PURCHASING_V4 || UNITY_PURCHASING_V5
using UnityEngine.Purchasing;
#endif

namespace com.daniel.newiap
{
    /// <summary>
    /// IAP 카탈로그 정보
    /// 플랫폼별 상품 ID와 타입 관리
    /// </summary>
    [Serializable]
    public struct IAPCatalog
    {
        #region Fields

        [SerializeField] private string sku;
        [SerializeField] private string androidRegisterId;
        [SerializeField] private string iosRegisterId;
        
#if UNITY_PURCHASING_V4 || UNITY_PURCHASING_V5
        [SerializeField] private ProductType productType;
#else
        [SerializeField] private int productType;
#endif

        #endregion

        #region Properties

        /// <summary>
        /// 플랫폼별 등록 ID
        /// </summary>
        public string RegisterID
        {
            get
            {
#if UNITY_ANDROID
                return androidRegisterId;
#elif UNITY_IOS
                return iosRegisterId;
#else
                return $"{sku}_platform_not_supported";
#endif
            }
        }

        public string Sku
        {
            get => sku;
            set => sku = value;
        }

#if UNITY_PURCHASING_V4 || UNITY_PURCHASING_V5
        public ProductType ProductType
        {
            get => productType;
            set => productType = value;
        }
#else
        public int ProductType
        {
            get => productType;
            set => productType = value;
        }
#endif

        public string AndroidRegisterId => androidRegisterId;
        public string IosRegisterId => iosRegisterId;

        #endregion

        #region Constructors

        /// <summary>
        /// 동일한 ID를 모든 플랫폼에 사용
        /// </summary>
#if UNITY_PURCHASING_V4 || UNITY_PURCHASING_V5
        public IAPCatalog(string registerId, string sku, ProductType productType)
#else
        public IAPCatalog(string registerId, string sku, int productType)
#endif
        {
            androidRegisterId = registerId;
            iosRegisterId = registerId;
            this.sku = sku;
            this.productType = productType;
        }

        /// <summary>
        /// 플랫폼별로 다른 ID 사용
        /// </summary>
#if UNITY_PURCHASING_V4 || UNITY_PURCHASING_V5
        public IAPCatalog(string androidRegisterId, string iosRegisterId, string sku, ProductType productType)
#else
        public IAPCatalog(string androidRegisterId, string iosRegisterId, string sku, int productType)
#endif
        {
            this.androidRegisterId = androidRegisterId;
            this.iosRegisterId = iosRegisterId;
            this.sku = sku;
            this.productType = productType;
        }

        #endregion

        #region Validation

        /// <summary>
        /// 카탈로그 유효성 검사
        /// </summary>
        public bool IsValid()
        {
            if (string.IsNullOrEmpty(sku))
                return false;
            
            if (string.IsNullOrEmpty(androidRegisterId) && string.IsNullOrEmpty(iosRegisterId))
                return false;
            
            return true;
        }

        public override string ToString()
        {
            return $"IAPCatalog[{sku}] Android:{androidRegisterId}, iOS:{iosRegisterId}, Type:{productType}";
        }

        #endregion
    }
}