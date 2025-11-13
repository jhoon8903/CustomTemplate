using UnityEngine;

namespace com.daniel.newiap
{
    /// <summary>
    /// IAP 시스템 설정 ScriptableObject
    /// </summary>
    [CreateAssetMenu(fileName = "IAPSettings", menuName = "IAP/IAP Settings", order = 0)]
    public class IAPSettingSO : ScriptableObject
    {
        [Header("초기화 설정")]
        [Tooltip("게임 시작 시 자동으로 IAP 초기화")]
        [SerializeField] private bool autoInitialize = true;
        public bool AutoInitialize => autoInitialize;
        
        [Header("영수증 검증 설정")]
        [Tooltip("로컬에서 영수증 검증 수행 (Tangle 클래스 필요)")]
        [SerializeField] private bool isLocalValidate = true;
        public static bool IsLocalValidate { get; private set; }

        [Header("카탈로그 등록")]
        [Tooltip("앱에서 사용할 IAP 상품 목록")]
        [SerializeField] private IAPCatalog[] iapCatalogs;
        public IAPCatalog[] IapCatalogs => iapCatalogs;

        [Header("디버그 설정")]
        [SerializeField] private bool enableDebugLogs = true;
        public bool EnableDebugLogs => enableDebugLogs;

        private void OnEnable()
        {
            IsLocalValidate = isLocalValidate;
        }

        private void OnValidate()
        {
            // 카탈로그 유효성 검사
            if (iapCatalogs != null)
            {
                foreach (var catalog in iapCatalogs)
                {
                    if (!catalog.IsValid())
                    {
                        Debug.LogWarning($"[IAPSettings] 유효하지 않은 카탈로그: {catalog}");
                    }
                }
            }
        }
    }
}