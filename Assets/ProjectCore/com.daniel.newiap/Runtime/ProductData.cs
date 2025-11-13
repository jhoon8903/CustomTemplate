using System;
using System.Linq;

#if UNITY_PURCHASING_V4 || UNITY_PURCHASING_V5
using UnityEngine.Purchasing;
#endif

#if UNITY_PURCHASING_V5
using UnityEngine.Purchasing.Security;
#endif

namespace com.daniel.newiap
{
    /// <summary>
    /// IAP 상품 데이터 통합 클래스
    /// v4와 v5 양쪽을 지원
    /// </summary>
    public class ProductData
    {
        #region Properties

        public ProductType ProductType { get; set; }
        public bool IsPurchased { get; set; }
        public bool IsSubscribed { get; set; }
        public decimal Price { get; set; }
        public string ISOCurrencyCode { get; set; }
        public string LocalizedTitle { get; set; }
        public string LocalizedDescription { get; set; }
        public string ProductId { get; set; }

#if UNITY_PURCHASING_V4 || UNITY_PURCHASING_V5
        public Product Product { get; set; }
#endif

        #endregion

        #region Constructors

        /// <summary>
        /// 기본 생성자 (데이터 없음)
        /// </summary>
        public ProductData()
        {
            Price = 0.00m;
            ISOCurrencyCode = "USD";
            IsPurchased = false;
            IsSubscribed = false;
            LocalizedTitle = string.Empty;
            LocalizedDescription = string.Empty;
            ProductId = string.Empty;
            ProductType = ProductType.Unknown;
        }
        
#if UNITY_PURCHASING_V4
        /// <summary>
        /// v4 Product로부터 생성
        /// </summary>
        public ProductData(Product product)
        {
            if (product == null)
            {
                InitializeDefault();
                return;
            }

            Product = product;
            ProductId = product.definition.id;
            ProductType = product.definition.type;
            IsPurchased = product.hasReceipt;
            Price = product.metadata.localizedPrice;
            ISOCurrencyCode = product.metadata.isoCurrencyCode;
            LocalizedTitle = product.metadata.localizedTitle;
            LocalizedDescription = product.metadata.localizedDescription;
            
            // 구독 상품 체크
            IsSubscribed = ProductType == ProductType.Subscription && IsPurchased;
        }
#endif

#if UNITY_PURCHASING_V5
        /// <summary>
        /// v5 Order로부터 생성
        /// </summary>
        public ProductData(Order order)
        {
            if (order == null)
            {
                InitializeDefault();
                return;
            }

            CartItem cartItem = order.CartOrdered.Items().FirstOrDefault();
            Product = cartItem?.Product;
            
            if (Product != null)
            {
                ProductId = Product.definition.id;
                ProductType = Product.definition.type;
                Price = Product.metadata.localizedPrice;
                ISOCurrencyCode = Product.metadata.isoCurrencyCode;
                LocalizedTitle = Product.metadata.localizedTitle;
                LocalizedDescription = Product.metadata.localizedDescription;
            }
            else
            {
                ProductType = ProductType.Unknown;
            }
            
            IsPurchased = !string.IsNullOrEmpty(order.Info.Receipt);
            IsSubscribed = ProductType == ProductType.Subscription && IsPurchased;
        }
#endif

        private void InitializeDefault()
        {
            Price = 0.00m;
            ISOCurrencyCode = "USD";
            IsPurchased = false;
            IsSubscribed = false;
            LocalizedTitle = string.Empty;
            LocalizedDescription = string.Empty;
            ProductId = string.Empty;
            ProductType = ProductType.Unknown;
        }

        #endregion

        #region Helper Methods

        /// <summary>
        /// 지역화된 가격 문자열 반환
        /// </summary>
        public string LocalPrice(bool showCode = false)
        {
            if (showCode)
                return $"{ISOCurrencyCode} {Price:N2}";
            return $"{Price:N2}";
        }

        /// <summary>
        /// 가격 문자열 (통화 기호 포함)
        /// </summary>
        public string GetPriceString()
        {
#if UNITY_PURCHASING_V4 || UNITY_PURCHASING_V5
            return Product?.metadata.localizedPriceString ?? $"{Price:N2}";
#else
            return $"{Price:N2}";
#endif
        }

        /// <summary>
        /// 상품이 구매 가능한지 확인
        /// </summary>
        public bool IsAvailableToPurchase()
        {
#if UNITY_PURCHASING_V4 || UNITY_PURCHASING_V5
            return Product?.availableToPurchase ?? false;
#else
            return false;
#endif
        }

        /// <summary>
        /// 디버그 정보 출력
        /// </summary>
        public override string ToString()
        {
            return $"ProductData[{ProductId}] " +
                   $"Type:{ProductType}, " +
                   $"Price:{GetPriceString()}, " +
                   $"Purchased:{IsPurchased}, " +
                   $"Available:{IsAvailableToPurchase()}";
        }

        #endregion
    }
}