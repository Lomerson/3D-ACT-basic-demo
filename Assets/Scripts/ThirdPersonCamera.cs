using UnityEngine;

namespace ActionDemo
{
    /// <summary>
    /// Genshin / Neverness to Everness style third-person orbit camera.
    /// Cursor controls yaw & pitch, scroll wheel controls distance, Left Alt temporarily unlocks cursor.
    /// </summary>
    public class ThirdPersonCamera : MonoBehaviour
    {
        [Header("Target")]
        public Transform target;
        public Vector3 pivotOffset = new Vector3(0f, 1.4f, 0f);

        [Header("Rotation")]
        public float mouseSensitivityX = 3.2f;
        public float mouseSensitivityY = 2.6f;
        public float minPitch = -35f;
        public float maxPitch = 72f;
        public float rotationSmoothTime = 0.03f;

        [Header("Distance & Zoom")]
        public float defaultDistance = 4.8f;
        public float minDistance = 2.0f;
        public float maxDistance = 8.5f;
        public float zoomSensitivity = 2.5f;
        public float zoomSmoothTime = 0.12f;

        [Header("Follow & Collision")]
        public float followSmoothTime = 0.045f;
        public float collisionRadius = 0.22f;
        public LayerMask collisionMask = ~0;

        private float _targetYaw;
        private float _targetPitch = 15f;
        private float _currentYaw;
        private float _currentPitch = 15f;
        private float _yawVelocity;
        private float _pitchVelocity;

        private float _targetDistance;
        private float _currentDistance;
        private float _distanceVelocity;

        private Vector3 _currentPivotPos;
        private Vector3 _pivotVelocity;
        private bool _cursorLocked = true;
        private int _cursorRelockFrame = -1;

        private Camera _cam;
        private ActionCharacterController _playerController;
        private float _baseFov = 58f;
        private float _closeupWeight;

        public bool IsCursorLocked => _cursorLocked;
        public bool ConsumedLeftClickThisFrame => _cursorRelockFrame == Time.frameCount;

        private void Start()
        {
            _cam = GetComponent<Camera>();
            if (_cam != null)
            {
                _baseFov = _cam.fieldOfView;
            }

            _targetDistance = defaultDistance;
            _currentDistance = defaultDistance;

            if (target != null)
            {
                _playerController = target.GetComponent<ActionCharacterController>();
                _targetYaw = target.eulerAngles.y;
                _currentYaw = _targetYaw;
                _currentPivotPos = target.position + pivotOffset;
            }

            SetCursorLocked(true);
        }

        private void Update()
        {
            HandleCursorLockInput();

            if (_cursorLocked)
            {
                float mouseX = Input.GetAxisRaw("Mouse X");
                float mouseY = Input.GetAxisRaw("Mouse Y");

                _targetYaw += mouseX * mouseSensitivityX;
                _targetPitch -= mouseY * mouseSensitivityY;
                _targetPitch = Mathf.Clamp(_targetPitch, minPitch, maxPitch);

                float scroll = Input.GetAxis("Mouse ScrollWheel");
                if (Mathf.Abs(scroll) > 0.0001f)
                {
                    _targetDistance = Mathf.Clamp(_targetDistance - scroll * zoomSensitivity, minDistance, maxDistance);
                }
            }
        }

        private void LateUpdate()
        {
            if (target == null) return;
            if (_playerController == null) _playerController = target.GetComponent<ActionCharacterController>();

            _currentYaw = Mathf.SmoothDampAngle(_currentYaw, _targetYaw, ref _yawVelocity, rotationSmoothTime);
            _currentPitch = Mathf.SmoothDampAngle(_currentPitch, _targetPitch, ref _pitchVelocity, rotationSmoothTime);
            _currentDistance = Mathf.SmoothDamp(_currentDistance, _targetDistance, ref _distanceVelocity, zoomSmoothTime);

            // Cinematic close-up framing ("慢动作特写") during 1.0s Perfect Dodge while keeping world & camera orbit real-time
            float targetCloseup = (_playerController != null && _playerController.IsPerfectDodging) ? 1f : 0f;
            float closeupSpeed = targetCloseup > _closeupWeight ? 10f : 6f;
            _closeupWeight = Mathf.MoveTowards(_closeupWeight, targetCloseup, closeupSpeed * Time.deltaTime);

            if (_cam != null)
            {
                _cam.fieldOfView = Mathf.Lerp(_baseFov, _baseFov - 10f, _closeupWeight);
            }

            Vector3 desiredPivot = target.position + pivotOffset;
            _currentPivotPos = Vector3.SmoothDamp(_currentPivotPos, desiredPivot, ref _pivotVelocity, followSmoothTime);

            Quaternion camRotation = Quaternion.Euler(_currentPitch, _currentYaw, 0f);
            Vector3 backwardDir = camRotation * Vector3.back;

            float desiredDistWithCloseup = _currentDistance * Mathf.Lerp(1f, 0.78f, _closeupWeight);
            float finalDistance = ResolveCameraCollision(_currentPivotPos, backwardDir, desiredDistWithCloseup);

            transform.position = _currentPivotPos + backwardDir * finalDistance;
            transform.rotation = camRotation;
        }

        private float ResolveCameraCollision(Vector3 origin, Vector3 direction, float maxDist)
        {
            RaycastHit[] hits = Physics.SphereCastAll(origin, collisionRadius, direction, maxDist, collisionMask, QueryTriggerInteraction.Ignore);
            float closest = maxDist;

            for (int i = 0; i < hits.Length; i++)
            {
                RaycastHit hit = hits[i];
                if (target != null && (hit.transform == target || hit.transform.IsChildOf(target)))
                {
                    continue;
                }
                if (hit.collider != null && hit.collider.gameObject.name.StartsWith("AirWall"))
                {
                    continue;
                }
                if (hit.distance < closest)
                {
                    closest = Mathf.Max(0.5f, hit.distance - 0.08f);
                }
            }
            return closest;
        }

        private void HandleCursorLockInput()
        {
            // Hold Left Alt (Genshin / NTE style) to temporarily show cursor, or press Escape to toggle
            if (Input.GetKeyDown(KeyCode.LeftAlt) || Input.GetKeyDown(KeyCode.RightAlt))
            {
                SetCursorLocked(false);
            }
            else if (Input.GetKeyUp(KeyCode.LeftAlt) || Input.GetKeyUp(KeyCode.RightAlt))
            {
                SetCursorLocked(true);
            }
            else if (Input.GetKeyDown(KeyCode.Escape))
            {
                SetCursorLocked(!_cursorLocked);
            }
            else if (!_cursorLocked && Input.GetMouseButtonDown(0))
            {
                _cursorRelockFrame = Time.frameCount;
                SetCursorLocked(true);
            }
        }

        public void SetCursorLocked(bool locked)
        {
            _cursorLocked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        /// <summary>
        /// Flattened horizontal forward direction of the camera on the XZ plane.
        /// </summary>
        public Vector3 GetPlanarForward()
        {
            Vector3 fwd = transform.forward;
            fwd.y = 0f;
            return fwd.sqrMagnitude > 0.0001f ? fwd.normalized : Vector3.forward;
        }

        /// <summary>
        /// Flattened horizontal right direction of the camera on the XZ plane.
        /// </summary>
        public Vector3 GetPlanarRight()
        {
            Vector3 right = transform.right;
            right.y = 0f;
            return right.sqrMagnitude > 0.0001f ? right.normalized : Vector3.right;
        }
    }
}
