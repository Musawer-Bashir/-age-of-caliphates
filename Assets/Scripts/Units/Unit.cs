using UnityEngine;

/// <summary>
/// The two factions in the battle prototype.
/// </summary>
public enum Faction
{
    Abbasid,
    Umayyad
}

/// <summary>
/// The starting unit types.
/// </summary>
public enum UnitType
{
    Spearmen,
    Archers,
    LightCavalry
}

/// <summary>
/// The core "identity card" for every soldier/unit on the battlefield.
///
/// This script holds the basic data that other systems read:
///   - Which faction the unit belongs to (so we know friend vs. enemy).
///   - What type of unit it is.
///   - Its health (used later by the combat system).
///   - Whether it is currently selected (so we can show a selection ring).
///
/// We keep this script SMALL on purpose. Movement and combat live in their
/// own scripts so each piece stays easy to understand.
///
/// HOW TO USE THIS SCRIPT:
///   1. Attach it to every unit GameObject (e.g. your "Spearman" prefab).
///   2. Set the Faction and Unit Type in the Inspector.
///   3. (Optional) Drag a child object (like a flat ring under the unit's feet)
///      into the "Selection Indicator" slot. It will turn on when selected.
/// </summary>
public class Unit : MonoBehaviour
{
    [Header("Identity")]
    [Tooltip("Which army does this unit fight for?")]
    public Faction faction = Faction.Abbasid;

    [Tooltip("What kind of unit is this?")]
    public UnitType unitType = UnitType.Spearmen;

    [Header("Health")]
    [Tooltip("Starting and maximum health.")]
    public float maxHealth = 100f;

    // Current health. Starts equal to maxHealth in Awake().
    // [HideInInspector] keeps the Inspector tidy; it is still public for other scripts.
    [HideInInspector] public float currentHealth;

    [Header("Selection")]
    [Tooltip("Optional child object shown when this unit is selected (e.g. a ring).")]
    public GameObject selectionIndicator;

    // Read-only flag other scripts can check.
    public bool IsSelected { get; private set; }

    // True while the unit still has health.
    public bool IsAlive => currentHealth > 0f;

    private void Awake()
    {
        // Always start at full health.
        currentHealth = maxHealth;

        // Make sure the selection ring starts hidden.
        SetSelected(false);
    }

    /// <summary>
    /// Turns the selection visual on or off. Called by the selection manager.
    /// </summary>
    public void SetSelected(bool selected)
    {
        IsSelected = selected;

        if (selectionIndicator != null)
        {
            selectionIndicator.SetActive(selected);
        }
    }

    /// <summary>
    /// Reduces health. The combat system (added later) will call this.
    /// Returns true if this hit killed the unit.
    /// </summary>
    public bool TakeDamage(float amount)
    {
        if (!IsAlive) return false;

        currentHealth -= amount;

        if (currentHealth <= 0f)
        {
            currentHealth = 0f;
            Die();
            return true;
        }
        return false;
    }

    /// <summary>
    /// Very basic death handling for the prototype: just remove the unit.
    /// We will expand this later (death animations, routing, etc.).
    /// </summary>
    private void Die()
    {
        Destroy(gameObject);
    }

    /// <summary>
    /// Helper so other scripts can quickly ask "is this an enemy of mine?".
    /// </summary>
    public bool IsEnemyOf(Unit other)
    {
        return other != null && other.faction != faction;
    }
}
