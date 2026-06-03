using UnityEngine;

/// <summary>
/// Moves a single unit toward a target point on the ground.
///
/// For this first prototype we use SIMPLE movement: we slide the unit's
/// transform toward the target and rotate it to face the way it is going.
/// This works great on a flat desert plane and needs NO NavMesh baking,
/// which keeps things beginner-friendly. We can upgrade to NavMeshAgent later.
///
/// HOW TO USE THIS SCRIPT:
///   1. Attach it to every unit GameObject (the same ones that have Unit.cs).
///   2. Tune Move Speed / Rotation Speed in the Inspector if you like.
///   3. The UnitSelectionManager calls MoveTo(...) when you right-click the ground.
/// </summary>
public class UnitMovement : MonoBehaviour
{
    [Header("Movement settings")]
    [Tooltip("How fast the unit walks, in units per second.")]
    public float moveSpeed = 5f;

    [Tooltip("How fast the unit turns to face its destination.")]
    public float rotationSpeed = 10f;

    [Tooltip("How close is 'close enough' to stop at the destination.")]
    public float stoppingDistance = 0.2f;

    // Where we are trying to go right now.
    private Vector3 targetPosition;

    // Are we currently walking somewhere?
    private bool isMoving = false;

    private void Start()
    {
        // Start standing still at our current spot.
        targetPosition = transform.position;
    }

    private void Update()
    {
        if (!isMoving) return;

        // Work out the flat (ignore height) direction to the target.
        Vector3 toTarget = targetPosition - transform.position;
        toTarget.y = 0f;

        // Stop once we are basically there.
        if (toTarget.magnitude <= stoppingDistance)
        {
            isMoving = false;
            return;
        }

        // Rotate smoothly to face the direction of travel.
        Vector3 direction = toTarget.normalized;
        Quaternion targetRotation = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRotation,
            rotationSpeed * Time.deltaTime);

        // Step toward the target.
        transform.position += direction * moveSpeed * Time.deltaTime;
    }

    /// <summary>
    /// Public command: walk to this world position.
    /// Called by the selection manager when the player right-clicks.
    /// </summary>
    public void MoveTo(Vector3 destination)
    {
        // Keep the unit on the ground; ignore the clicked height.
        destination.y = transform.position.y;
        targetPosition = destination;
        isMoving = true;
    }

    /// <summary>
    /// Stops the unit where it currently stands.
    /// </summary>
    public void Stop()
    {
        isMoving = false;
        targetPosition = transform.position;
    }
}
