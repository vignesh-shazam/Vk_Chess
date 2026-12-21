using UnityEngine;
using ChessRealms.Chess;

namespace ChessRealms.Characters
{
    /// <summary>
    /// Drives the character preview scene (BoardPreview / CharacterPreview).
    /// Displays one piece at a time, supports rotate-to-inspect and cycling
    /// through all piece types. Used in Phase 02 QA and later in the
    /// board marketplace preview.
    /// </summary>
    public class CharacterPreviewController : MonoBehaviour
    {
        // ------------------------------------------------------------------ //
        //  Inspector
        // ------------------------------------------------------------------ //
        [Header("Dependencies")]
        [SerializeField] private PieceRegistry _registry;

        [Header("Preview Stage")]
        [SerializeField] private Transform _spawnPoint;
        [Tooltip("Degrees per second when auto-rotating")]
        [SerializeField] private float _autoRotateSpeed = 30f;
        [SerializeField] private bool  _autoRotate = true;

        [Header("Camera")]
        [SerializeField] private Transform _cameraTransform;
        [SerializeField] private Vector3   _cameraOffset = new(0f, 1.2f, -2.5f);

        // ------------------------------------------------------------------ //
        //  State
        // ------------------------------------------------------------------ //
        private GameObject    _currentInstance;
        private ChessPieceType _currentType  = ChessPieceType.King;
        private ChessColor     _currentColor = ChessColor.White;

        private static readonly ChessPieceType[] _typeOrder =
        {
            ChessPieceType.King, ChessPieceType.Queen, ChessPieceType.Rook,
            ChessPieceType.Bishop, ChessPieceType.Knight, ChessPieceType.Pawn
        };
        private int _typeIndex;

        // ------------------------------------------------------------------ //
        //  Unity lifecycle
        // ------------------------------------------------------------------ //

        private void Start() => ShowPiece(_currentType, _currentColor);

        private void Update()
        {
            if (_autoRotate && _currentInstance != null)
                _currentInstance.transform.Rotate(Vector3.up, _autoRotateSpeed * Time.deltaTime);
        }

        // ------------------------------------------------------------------ //
        //  Public API (wired to UI buttons in Phase 03)
        // ------------------------------------------------------------------ //

        public void ShowPiece(ChessPieceType type, ChessColor color)
        {
            _currentType  = type;
            _currentColor = color;

            if (_currentInstance != null)
                Destroy(_currentInstance);

            var data = _registry?.Get(type, color);
            if (data == null)
            {
                Debug.LogWarning($"[CharacterPreviewController] No data for {color} {type}");
                return;
            }

            var prefab = data.GetActivePrefab();
            if (prefab == null)
            {
                Debug.LogWarning($"[CharacterPreviewController] No prefab for {color} {type}");
                return;
            }

            var pos = _spawnPoint != null ? _spawnPoint.position : Vector3.zero;
            _currentInstance = Instantiate(prefab, pos, Quaternion.identity);

            if (_cameraTransform != null)
                _cameraTransform.position = pos + _cameraOffset;
        }

        public void NextType()
        {
            _typeIndex = (_typeIndex + 1) % _typeOrder.Length;
            ShowPiece(_typeOrder[_typeIndex], _currentColor);
        }

        public void PrevType()
        {
            _typeIndex = (_typeIndex - 1 + _typeOrder.Length) % _typeOrder.Length;
            ShowPiece(_typeOrder[_typeIndex], _currentColor);
        }

        public void ToggleColor()
        {
            _currentColor = _currentColor == ChessColor.White
                ? ChessColor.Black
                : ChessColor.White;
            ShowPiece(_currentType, _currentColor);
        }

        public void SetAutoRotate(bool enabled) => _autoRotate = enabled;

        public string CurrentPieceLabel =>
            $"{_currentColor} {_currentType}" +
            (_registry?.Get(_currentType, _currentColor)?.HasRealAsset == true
                ? "" : " [proxy]");
    }
}
