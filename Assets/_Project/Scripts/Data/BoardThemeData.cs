using UnityEngine;

namespace ChessRealms.Data
{
    /// <summary>
    /// ScriptableObject descriptor for a board theme.
    /// Create via Assets > Create > ChessRealms > Board Theme.
    /// </summary>
    [CreateAssetMenu(menuName = "ChessRealms/Board Theme", fileName = "BoardTheme_New")]
    public class BoardThemeData : ScriptableObject
    {
        [Header("Identity")]
        public string ThemeId;         // Unique key used for ownership/unlock tracking
        public string DisplayName;
        [TextArea] public string Description;
        public Sprite PreviewImage;

        [Header("Unlock")]
        public bool IsFreeDefault;
        public int PurchasePriceCoins;      // 0 = not purchasable with coins
        public string StoreProductId;       // Google Play product ID, empty if coin-only

        [Header("Board Materials")]
        public Material LightSquareMaterial;
        public Material DarkSquareMaterial;
        public Material BorderMaterial;

        [Header("Environment")]
        public GameObject EnvironmentPrefab;
        public Material SkyboxMaterial;
        public Color AmbientLightColor = Color.white;
        public float AmbientLightIntensity = 1f;

        [Header("Piece Material Override")]
        [Tooltip("Leave null to use default piece materials")]
        public Material WhitePieceMaterial;
        public Material BlackPieceMaterial;

        [Header("Audio")]
        public AudioClip AmbientLoop;
        public AudioClip MoveSFX;
        public AudioClip CaptureSFX;
    }
}
