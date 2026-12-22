using UnityEngine;
using ChessRealms.Core;
using ChessRealms.Board;
using ChessRealms.Data;

namespace ChessRealms.Camera
{
    /// <summary>
    /// Controls the gameplay camera rig.
    ///
    /// Supports three modes:
    ///   Gameplay  — fixed overhead angle facing the board, appropriate FOV.
    ///   Orbit     — player can drag/pinch to inspect the board (preview scenes).
    ///   Transition— smooth lerp between any two poses.
    ///
    /// Uses a pivot-arm model: the camera sits at an offset from a pivot point
    /// (board centre). Rotating the pivot rotates the whole view.
    ///
    /// Phase 03: gameplay and orbit modes implemented.
    /// Phase 07+: may flip to Black's perspective on colour assignment.
    /// </summary>
    public class GameplayCamera : MonoBehaviour
    {
        // ------------------------------------------------------------------ //
        //  Inspector
        // ------------------------------------------------------------------ //
        [Header("Pivot")]
        [SerializeField] private Transform _pivot;

        [Header("Gameplay Pose")]
        [SerializeField] private float _gameplayDistance  = 10f;
        [SerializeField] private float _gameplayPitch     = 55f;   // degrees above horizontal
        [SerializeField] private float _gameplayYaw       = 0f;    // 0 = white from bottom
        [SerializeField] private float _gameplayFOV       = 40f;

        [Header("Orbit Limits")]
        [SerializeField] private float _orbitMinPitch     = 15f;
        [SerializeField] private float _orbitMaxPitch     = 85f;
        [SerializeField] private float _orbitMinDistance  = 4f;
        [SerializeField] private float _orbitMaxDistance  = 20f;
        [SerializeField] private float _orbitFOV          = 50f;

        [Header("Transition")]
        [SerializeField] private float _transitionSpeed   = 4f;

        [Header("Orbit Input Sensitivity")]
        [SerializeField] private float _dragSensitivity   = 0.3f;
        [SerializeField] private float _pinchSensitivity  = 0.05f;

        // ------------------------------------------------------------------ //
        //  State
        // ------------------------------------------------------------------ //
        public CameraMode Mode { get; private set; } = CameraMode.Gameplay;

        private UnityEngine.Camera _cam;
        private Vector3  _targetPosition;
        private Quaternion _targetRotation;
        private float    _targetFOV;

        // Orbit runtime values
        private float _orbitYaw;
        private float _orbitPitch;
        private float _orbitDistance;

        // Touch/drag tracking
        private Vector2 _lastTouchPos;
        private bool    _isDragging;

        // ------------------------------------------------------------------ //
        //  Unity lifecycle
        // ------------------------------------------------------------------ //
        private void Awake()
        {
            _cam = GetComponent<UnityEngine.Camera>();
            if (_cam == null) _cam = GetComponentInChildren<UnityEngine.Camera>();

            _orbitYaw      = _gameplayYaw;
            _orbitPitch    = _gameplayPitch;
            _orbitDistance = _gameplayDistance;
        }

        private void Start() => SetMode(CameraMode.Gameplay);

        private void Update()
        {
            if (Mode == CameraMode.Orbit) HandleOrbitInput();
            SmoothToTarget();
        }

        // ------------------------------------------------------------------ //
        //  Public API
        // ------------------------------------------------------------------ //

        public void SetMode(CameraMode mode)
        {
            Mode = mode;
            if (mode == CameraMode.Gameplay)
                ComputeGameplayTarget();
            else
                ComputeOrbitTarget();
        }

        public void FocusOn(Vector3 worldPoint)
        {
            if (_pivot != null) _pivot.position = worldPoint;
            ComputeCurrentModeTarget();
        }

        public void FlipForBlack(bool flip)
        {
            _gameplayYaw = flip ? 180f : 0f;
            if (Mode == CameraMode.Gameplay) ComputeGameplayTarget();
        }

        // ------------------------------------------------------------------ //
        //  Target computation
        // ------------------------------------------------------------------ //

        private void ComputeGameplayTarget()
        {
            var pivotPos = _pivot != null ? _pivot.position : Vector3.zero;
            var rotation = Quaternion.Euler(_gameplayPitch, _gameplayYaw, 0f);
            _targetPosition = pivotPos - rotation * Vector3.forward * _gameplayDistance;
            _targetRotation = rotation;
            _targetFOV      = _gameplayFOV;
        }

        private void ComputeOrbitTarget()
        {
            var pivotPos    = _pivot != null ? _pivot.position : Vector3.zero;
            var rotation    = Quaternion.Euler(_orbitPitch, _orbitYaw, 0f);
            _targetPosition = pivotPos - rotation * Vector3.forward * _orbitDistance;
            _targetRotation = rotation;
            _targetFOV      = _orbitFOV;
        }

        private void ComputeCurrentModeTarget()
        {
            if (Mode == CameraMode.Gameplay) ComputeGameplayTarget();
            else ComputeOrbitTarget();
        }

        // ------------------------------------------------------------------ //
        //  Smooth lerp to target
        // ------------------------------------------------------------------ //

        private void SmoothToTarget()
        {
            float t = Time.deltaTime * _transitionSpeed;
            transform.position = Vector3.Lerp(transform.position, _targetPosition, t);
            transform.rotation = Quaternion.Slerp(transform.rotation, _targetRotation, t);
            if (_cam != null)
                _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, _targetFOV, t);
        }

        // ------------------------------------------------------------------ //
        //  Orbit input (touch + mouse)
        // ------------------------------------------------------------------ //

        private void HandleOrbitInput()
        {
            // Touch
            if (Input.touchCount == 1)
            {
                var touch = Input.GetTouch(0);
                if (touch.phase == TouchPhase.Began)
                {
                    _isDragging  = true;
                    _lastTouchPos = touch.position;
                }
                else if (touch.phase == TouchPhase.Moved && _isDragging)
                {
                    var delta = touch.position - _lastTouchPos;
                    _orbitYaw   += delta.x * _dragSensitivity;
                    _orbitPitch -= delta.y * _dragSensitivity;
                    _orbitPitch  = Mathf.Clamp(_orbitPitch, _orbitMinPitch, _orbitMaxPitch);
                    _lastTouchPos = touch.position;
                    ComputeOrbitTarget();
                }
                else if (touch.phase == TouchPhase.Ended)
                    _isDragging = false;
            }
            else if (Input.touchCount == 2)
            {
                // Pinch to zoom
                var t0 = Input.GetTouch(0);
                var t1 = Input.GetTouch(1);
                float prev = (t0.position - t0.deltaPosition -
                              (t1.position - t1.deltaPosition)).magnitude;
                float curr = (t0.position - t1.position).magnitude;
                float diff = prev - curr;
                _orbitDistance = Mathf.Clamp(
                    _orbitDistance + diff * _pinchSensitivity,
                    _orbitMinDistance, _orbitMaxDistance);
                ComputeOrbitTarget();
            }

            // Editor / desktop mouse orbit
#if UNITY_EDITOR || UNITY_STANDALONE
            if (Input.GetMouseButtonDown(1)) { _isDragging = true;  _lastTouchPos = Input.mousePosition; }
            if (Input.GetMouseButtonUp(1))     _isDragging = false;
            if (_isDragging && Input.GetMouseButton(1))
            {
                Vector2 delta = (Vector2)Input.mousePosition - _lastTouchPos;
                _orbitYaw    += delta.x * _dragSensitivity;
                _orbitPitch  -= delta.y * _dragSensitivity;
                _orbitPitch   = Mathf.Clamp(_orbitPitch, _orbitMinPitch, _orbitMaxPitch);
                _lastTouchPos = Input.mousePosition;
                ComputeOrbitTarget();
            }
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (!Mathf.Approximately(scroll, 0f))
            {
                _orbitDistance = Mathf.Clamp(
                    _orbitDistance - scroll * 5f,
                    _orbitMinDistance, _orbitMaxDistance);
                ComputeOrbitTarget();
            }
#endif
        }
    }

    public enum CameraMode { Gameplay, Orbit, Transition }
}
