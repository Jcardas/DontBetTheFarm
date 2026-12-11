using UnityEngine;

/// <summary>
/// Keeps the scene's audio listener near the center of the isometric camera's ground view.
/// Place it on the listener object and set the ground mask to terrain layers so zooming changes listener height without ray hits on props.
/// </summary>
public class IsometricAudioListener : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Camera controller used to read the view camera and its zoom limits; falls back to Camera.main when absent.")]
    [SerializeField] private CameraController cameraController;
    [Tooltip("Layers treated as ground by the center-screen raycast; exclude characters and foreground props.")]
    [SerializeField] private LayerMask groundMask;

    [Header("Listener Height Range")]
    [Tooltip("Listener height above ground when fully zoomed in.")]
    [SerializeField] private float minHeightAboveGround = 1.5f;
    [Tooltip("Listener height above ground when fully zoomed out.")]
    [SerializeField] private float maxHeightAboveGround = 12f;

    [Header("Smoothing")]
    [Tooltip("Time in seconds used to smooth listener movement toward the camera's ground focus point.")]
    [SerializeField] private float followSmoothTime = 0.05f;

    private Camera _targetCamera;
    private Vector3 _velocity;
    private float _lastValidGroundY;

    private void Awake()
    {
        if (cameraController == null)
            cameraController = FindAnyObjectByType<CameraController>();

        _targetCamera = cameraController != null && cameraController.Camera != null
            ? cameraController.Camera
            : Camera.main;
    }

    private void LateUpdate()
    {
        if (_targetCamera == null)
        {
            _targetCamera = cameraController != null && cameraController.Camera != null
                ? cameraController.Camera
                : Camera.main;
            if (_targetCamera == null) return;
        }

        // Find the world point on the ground at the center of the screen
        Ray centerRay = _targetCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        Vector3 groundFocusPoint;

        if (Physics.Raycast(centerRay, out RaycastHit hit, 500f, groundMask))
        {
            groundFocusPoint = hit.point;
            _lastValidGroundY = hit.point.y;
        }
        else
        {
            Plane fallbackPlane = new Plane(Vector3.up, new Vector3(0f, _lastValidGroundY, 0f));
            if (fallbackPlane.Raycast(centerRay, out float enter))
                groundFocusPoint = centerRay.GetPoint(enter);
            else
                groundFocusPoint = new Vector3(_targetCamera.transform.position.x, _lastValidGroundY, _targetCamera.transform.position.z);
        }

        // Pull min/max ortho size dynamically from CameraController
        float minOrtho = cameraController != null ? cameraController.MinOrthoSize : 4f;
        float maxOrtho = cameraController != null ? cameraController.MaxOrthoSize : 25f;

        float zoomT = Mathf.InverseLerp(minOrtho, maxOrtho, _targetCamera.orthographicSize);
        float heightOffset = Mathf.Lerp(minHeightAboveGround, maxHeightAboveGround, zoomT);

        Vector3 desiredPos = groundFocusPoint + Vector3.up * heightOffset;

        // Smoothly position and align stereo panning yaw with the camera
        transform.position = Vector3.SmoothDamp(transform.position, desiredPos, ref _velocity, followSmoothTime, Mathf.Infinity, Time.unscaledDeltaTime);

        Vector3 flatForward = Vector3.ProjectOnPlane(_targetCamera.transform.forward, Vector3.up);
        if (flatForward.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(flatForward.normalized, Vector3.up);
    }
}
