using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Handles ALL player input for picking units and ordering them around:
///   - Left click            -> select a single unit.
///   - Left click + drag      -> draw a selection box and select everything inside it.
///   - Right click on ground  -> move the selected units there (in a simple formation).
///
/// It only lets the player select units from THEIR OWN faction (playerFaction),
/// so you cannot command the enemy.
///
/// HOW TO USE THIS SCRIPT:
///   1. Create an empty GameObject in the scene named "SelectionManager".
///   2. Attach this script to it.
///   3. In the Inspector:
///        - Drag your Main Camera into the "Cam" slot (or it auto-finds Camera.main).
///        - Set "Ground Layer" to the layer your battlefield/floor uses.
///        - Set "Unit Layer" to the layer your units use.
///        - (Optional) Assign a thin white UI sprite/texture for the drag box,
///          or leave it and the box still works using Unity's built-in box.
///
/// TIP: Put your ground plane on a layer called "Ground" and your units on a
/// layer called "Units" (Inspector top-right -> Layer -> Add Layer...).
/// </summary>
public class UnitSelectionManager : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The camera used to shoot rays into the world. Leave empty to use Camera.main.")]
    public Camera cam;

    [Header("Layers")]
    [Tooltip("Layer(s) that count as the ground for move orders.")]
    public LayerMask groundLayer;

    [Tooltip("Layer(s) that your units live on.")]
    public LayerMask unitLayer;

    [Header("Selection rules")]
    [Tooltip("Only units from this faction can be selected by the player.")]
    public Faction playerFaction = Faction.Abbasid;

    [Header("Formation")]
    [Tooltip("Spacing between units when they move as a group.")]
    public float formationSpacing = 2f;

    // The units currently selected by the player.
    private readonly List<Unit> selectedUnits = new List<Unit>();

    // Drag-box tracking. We record where the mouse was pressed down.
    private Vector2 dragStartPosition;
    private bool isDragging = false;

    // How many pixels the mouse must move before we treat it as a box-drag
    // (instead of a single click).
    private const float DragThreshold = 8f;

    private void Awake()
    {
        // Auto-find the main camera if none was assigned.
        if (cam == null) cam = Camera.main;
    }

    private void Update()
    {
        HandleLeftMouse();
        HandleRightMouse();
    }

    // ----------------------------------------------------------------------
    //  LEFT MOUSE: selecting units
    // ----------------------------------------------------------------------

    private void HandleLeftMouse()
    {
        // Mouse button pressed DOWN this frame: remember where we started.
        if (Input.GetMouseButtonDown(0))
        {
            dragStartPosition = Input.mousePosition;
            isDragging = false;
        }

        // Mouse held down: decide if we've moved far enough to be "dragging".
        if (Input.GetMouseButton(0))
        {
            float distance = Vector2.Distance(dragStartPosition, Input.mousePosition);
            if (distance > DragThreshold) isDragging = true;
        }

        // Mouse released this frame: finish the action.
        if (Input.GetMouseButtonUp(0))
        {
            if (isDragging)
            {
                SelectUnitsInBox();
            }
            else
            {
                SelectSingleUnit();
            }
            isDragging = false;
        }
    }

    /// <summary>
    /// Fires a ray under the mouse and selects one unit if we hit one.
    /// </summary>
    private void SelectSingleUnit()
    {
        // Holding Shift lets you add to the current selection instead of replacing it.
        bool addToSelection = Input.GetKey(KeyCode.LeftShift);
        if (!addToSelection) ClearSelection();

        Ray ray = cam.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(ray, out RaycastHit hit, 1000f, unitLayer))
        {
            Unit unit = hit.collider.GetComponentInParent<Unit>();
            if (unit != null && unit.faction == playerFaction)
            {
                AddToSelection(unit);
            }
        }
    }

    /// <summary>
    /// Selects every player unit whose screen position falls inside the drag box.
    /// </summary>
    private void SelectUnitsInBox()
    {
        ClearSelection();

        // Build a screen-space rectangle from the start point to the current mouse.
        Rect selectionRect = GetScreenRect(dragStartPosition, Input.mousePosition);

        // Check every unit in the scene.
        // (Fine for a prototype. For big battles we'd optimise this later.)
        Unit[] allUnits = FindObjectsByType<Unit>(FindObjectsSortMode.None);
        foreach (Unit unit in allUnits)
        {
            if (unit.faction != playerFaction) continue;

            Vector3 screenPos = cam.WorldToScreenPoint(unit.transform.position);

            // Ignore units behind the camera.
            if (screenPos.z < 0f) continue;

            if (selectionRect.Contains(screenPos))
            {
                AddToSelection(unit);
            }
        }
    }

    // ----------------------------------------------------------------------
    //  RIGHT MOUSE: move orders
    // ----------------------------------------------------------------------

    private void HandleRightMouse()
    {
        if (!Input.GetMouseButtonDown(1)) return;
        if (selectedUnits.Count == 0) return;

        Ray ray = cam.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(ray, out RaycastHit hit, 1000f, groundLayer))
        {
            MoveSelectedUnits(hit.point);
        }
    }

    /// <summary>
    /// Sends all selected units toward the clicked point, spread out in a
    /// simple square grid so they don't pile onto one spot.
    /// </summary>
    private void MoveSelectedUnits(Vector3 destination)
    {
        int count = selectedUnits.Count;

        // Work out a roughly square grid (e.g. 9 units -> 3x3).
        int unitsPerRow = Mathf.CeilToInt(Mathf.Sqrt(count));

        for (int i = 0; i < count; i++)
        {
            int row = i / unitsPerRow;
            int col = i % unitsPerRow;

            // Center the grid on the clicked point.
            float offsetX = (col - (unitsPerRow - 1) * 0.5f) * formationSpacing;
            float offsetZ = (row - (unitsPerRow - 1) * 0.5f) * formationSpacing;

            Vector3 spot = destination + new Vector3(offsetX, 0f, offsetZ);

            UnitMovement movement = selectedUnits[i].GetComponent<UnitMovement>();
            if (movement != null)
            {
                movement.MoveTo(spot);
            }
        }
    }

    // ----------------------------------------------------------------------
    //  Selection list helpers
    // ----------------------------------------------------------------------

    private void AddToSelection(Unit unit)
    {
        if (selectedUnits.Contains(unit)) return;
        selectedUnits.Add(unit);
        unit.SetSelected(true);
    }

    private void ClearSelection()
    {
        foreach (Unit unit in selectedUnits)
        {
            if (unit != null) unit.SetSelected(false);
        }
        selectedUnits.Clear();
    }

    // ----------------------------------------------------------------------
    //  Drag-box drawing (the white rectangle on screen)
    // ----------------------------------------------------------------------

    /// <summary>
    /// Draws the selection rectangle using Unity's old (but simple) GUI system.
    /// Good enough for a prototype and needs zero setup.
    /// </summary>
    private void OnGUI()
    {
        if (!isDragging) return;

        Rect rect = GetScreenRect(dragStartPosition, Input.mousePosition);
        DrawScreenRect(rect, new Color(0.3f, 0.7f, 1f, 0.2f));   // translucent fill
        DrawScreenRectBorder(rect, 2f, new Color(0.3f, 0.7f, 1f, 1f)); // solid border
    }

    /// <summary>
    /// Turns two screen points into a Rect, handling dragging in any direction.
    /// Note: GUI's Y axis is flipped compared to Input.mousePosition, so we flip it.
    /// </summary>
    private Rect GetScreenRect(Vector2 screenPoint1, Vector2 screenPoint2)
    {
        // Convert from mouse coords (origin bottom-left) to GUI coords (origin top-left).
        Vector2 p1 = new Vector2(screenPoint1.x, Screen.height - screenPoint1.y);
        Vector2 p2 = new Vector2(screenPoint2.x, Screen.height - screenPoint2.y);

        Vector2 topLeft = Vector2.Min(p1, p2);
        Vector2 bottomRight = Vector2.Max(p1, p2);

        return new Rect(topLeft, bottomRight - topLeft);
    }

    private static Texture2D whiteTexture = Texture2D.whiteTexture;

    private void DrawScreenRect(Rect rect, Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(rect, whiteTexture);
        GUI.color = Color.white;
    }

    private void DrawScreenRectBorder(Rect rect, float thickness, Color color)
    {
        DrawScreenRect(new Rect(rect.xMin, rect.yMin, rect.width, thickness), color);            // top
        DrawScreenRect(new Rect(rect.xMin, rect.yMin, thickness, rect.height), color);           // left
        DrawScreenRect(new Rect(rect.xMax - thickness, rect.yMin, thickness, rect.height), color); // right
        DrawScreenRect(new Rect(rect.xMin, rect.yMax - thickness, rect.width, thickness), color);  // bottom
    }
}
