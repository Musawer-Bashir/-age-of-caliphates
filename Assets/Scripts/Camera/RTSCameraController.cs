using UnityEngine;

/// <summary>
/// A simple RTS / Total War style camera.
///
/// What it does:
///   - Pan with WASD / arrow keys (and optionally by pushing the mouse to the screen edges).
///   - Zoom in and out with the mouse scroll wheel.
///   - Rotate the view with Q and E.
///
/// HOW TO USE THIS SCRIPT:
///   1. Create an empty GameObject in the scene and name it "CameraRig".
///   2. Make your Main Camera a CHILD of "CameraRig".
///   3. Tilt the Main Camera down (e.g. rotation X = 45) and pull it back/up
///      (e.g. local position 0, 15, -15) so it looks down at the battlefield.
///   4. Attach THIS script to the "CameraRig" object (NOT the camera itself).
///
/// We move the rig, not the camera, so panning/rotating stays simple and clean.
/// </summary>
public class RTSCameraController : MonoBehaviour
{
    [Header("Pan (movement) settings")]
    [Tooltip("How fast the camera slides across the map.")]
    public float panSpeed = 25f;

    [Tooltip("Move the camera when the mouse touches the edges of the screen?")]
    public bool enableEdgeScrolling = true;

    [Tooltip("How many pixels from the edge count as 'the edge'.")]
    public float edgeScrollBorder = 10f;

    [Header("Zoom settings")]
    [Tooltip("How fast the scroll wheel zooms.")]
    public float zoomSpeed = 200f;

    [Tooltip("Closest the camera can zoom in (height above the rig).")]
    public float minZoom = 8f;

    [Tooltip("Farthest the camera can zoom out.")]
    public float maxZoom = 40f;

    [Header("Rotation settings")]
    [Tooltip("How fast Q and E spin the camera.")]
    public float rotationSpeed = 100f;

    // The camera that is a child of this rig. We move it up/down for zoom.
    private Transform childCamera;

    private void Start()
    {
        // Grab the first child camera so we can zoom it.
        if (transform.childCount > 0)
        {
            childCamera = transform.GetChild(0);
        }
        else
        {
            Debug.LogWarning("RTSCameraController: No child camera found. " +
                             "Make your Main Camera a child of this object.");
        }
    }

    private void Update()
    {
        HandlePan();
        HandleRotation();
        HandleZoom();
    }

    /// <summary>
    /// Moves the rig forward/back/left/right based on keyboard and screen edges.
    /// Movement is relative to where the rig is facing, so it feels natural after rotating.
    /// </summary>
    private void HandlePan()
    {
        // Read keyboard input. Horizontal = A/D + arrows, Vertical = W/S + arrows.
        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");

        // Optionally add edge scrolling using the mouse position.
        if (enableEdgeScrolling)
        {
            Vector3 mouse = Input.mousePosition;
            if (mouse.x >= Screen.width - edgeScrollBorder) horizontal = 1f;
            else if (mouse.x <= edgeScrollBorder) horizontal = -1f;

            if (mouse.y >= Screen.height - edgeScrollBorder) vertical = 1f;
            else if (mouse.y <= edgeScrollBorder) vertical = -1f;
        }

        // Build a movement direction that ignores any up/down tilt.
        Vector3 forward = transform.forward;
        forward.y = 0f;
        forward.Normalize();

        Vector3 right = transform.right;
        right.y = 0f;
        right.Normalize();

        Vector3 move = (forward * vertical) + (right * horizontal);

        // Time.deltaTime keeps movement smooth and frame-rate independent.
        transform.position += move * panSpeed * Time.deltaTime;
    }

    /// <summary>
    /// Spins the rig left/right with Q and E.
    /// </summary>
    private void HandleRotation()
    {
        if (Input.GetKey(KeyCode.Q))
        {
            transform.Rotate(Vector3.up, -rotationSpeed * Time.deltaTime, Space.World);
        }
        if (Input.GetKey(KeyCode.E))
        {
            transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime, Space.World);
        }
    }

    /// <summary>
    /// Moves the child camera up/down along its local axis to zoom.
    /// </summary>
    private void HandleZoom()
    {
        if (childCamera == null) return;

        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (Mathf.Approximately(scroll, 0f)) return;

        // Current height of the camera above the rig.
        Vector3 localPos = childCamera.localPosition;

        // Scrolling up (positive) should zoom in (lower height).
        localPos.y -= scroll * zoomSpeed * Time.deltaTime;

        // Keep zoom within the allowed range.
        localPos.y = Mathf.Clamp(localPos.y, minZoom, maxZoom);

        childCamera.localPosition = localPos;
    }
}
