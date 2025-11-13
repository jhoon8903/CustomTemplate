using UnityEngine;
using UnityEngine.UI;

namespace com.daniel.newiap.Example
{
    /// <summary>
    /// IAP 시스템 사용 예제
    /// </summary>
    public class IAPExample : MonoBehaviour
    {
        [Header("Settings")]
        [SerializeField] private IAPSettingSO iapSettings;
        
        [Header("UI")]
        [SerializeField] private Button initButton;
        [SerializeField] private Button purchaseButton;
        [SerializeField] private Button restoreButton;
        [SerializeField] private Text statusText;
        [SerializeField] private Text productInfoText;
        
        [Header("Product")]
        [SerializeField] private string testProductSku = "com.mycompany.mygame.gold1";

        private void Start()
        {
            SetupUI();
            
            // 자동 초기화가 활성화된 경우
            if (iapSettings.AutoInitialize)
            {
                InitializeIAP();
            }
        }

        private void SetupUI()
        {
            initButton?.onClick.AddListener(InitializeIAP);
            purchaseButton?.onClick.AddListener(PurchaseTestProduct);
            restoreButton?.onClick.AddListener(RestorePurchases);
            
            UpdateUI("IAP 초기화 대기 중...");
        }

        private void OnEnable()
        {
            IAP.OnInitializeSuccess += OnInitializeSuccess;
            IAP.OnInitializeFailure += OnInitializeFailure;
        }

        private void OnDisable()
        {
            IAP.OnInitializeSuccess -= OnInitializeSuccess;
            IAP.OnInitializeFailure -= OnInitializeFailure;
        }

        #region Initialize

        private void InitializeIAP()
        {
            UpdateUI("IAP 초기화 중...");
            IAP.Initialize(iapSettings);
        }

        private void OnInitializeSuccess()
        {
            UpdateUI($"초기화 성공 (Version: {IAP.CurrentVersion})");
            IAP.PrintSystemInfo();
            UpdateProductInfo();
        }

        private void OnInitializeFailure(string error)
        {
            UpdateUI($"초기화 실패: {error}");
        }

        #endregion

        #region Purchase

        private void PurchaseTestProduct()
        {
            if (!IAP.IsInitialized)
            {
                UpdateUI("IAP가 초기화되지 않았습니다.");
                return;
            }

            UpdateUI($"구매 시작: {testProductSku}");
            IAP.PurchaseProduct(testProductSku, OnShowLoading);
        }

        private void RestorePurchases()
        {
            if (!IAP.IsInitialized)
            {
                UpdateUI("IAP가 초기화되지 않았습니다.");
                return;
            }

            UpdateUI("구매 복원 중...");
            IAP.RestorePurchases(OnShowLoading);
        }

        private void OnShowLoading()
        {
            UpdateUI("처리 완료");
        }

        #endregion

        #region UI Update

        private void UpdateUI(string message)
        {
            if (statusText != null)
                statusText.text = message;
            
            Debug.Log($"[Example] {message}");
        }

        private void UpdateProductInfo()
        {
            if (productInfoText == null)
                return;

            var productData = IAP.GetProductData(testProductSku);
            
            productInfoText.text = $"상품 정보\n" +
                                   $"ID: {productData.ProductId}\n" +
                                   $"타입: {productData.ProductType}\n" +
                                   $"가격: {productData.GetPriceString()}\n" +
                                   $"구매 가능: {productData.IsAvailableToPurchase()}\n" +
                                   $"구매됨: {productData.IsPurchased}";
        }

        #endregion

        #region Debug

        [ContextMenu("Print System Info")]
        private void PrintSystemInfo()
        {
            IAP.PrintSystemInfo();
        }

        [ContextMenu("Print All Products")]
        private void PrintAllProducts()
        {
            var skus = IAP.GetAllSkus();
            Debug.Log($"등록된 상품 수: {skus.Count}");
            
            foreach (var sku in skus)
            {
                var data = IAP.GetProductData(sku);
                Debug.Log(data.ToString());
            }
        }

        #endregion
    }
}