using Godot;

/// <summary>
/// Adapts the player's assembled mech stats to the combatant interface.
/// </summary>
public partial class MechCombatant : Node, ICombatant
{
    private MechStatManager _statManager;

    public int CurrentHP { get; set; }
    public int CurrentEnergy { get; set; }

    /// <summary>
    /// Derived from the assembled parts. Kept read-only so a caller cannot appear to change
    /// stats the mech does not own; rebuild the loadout to change them.
    /// </summary>
    public int MaxHP => _statManager?.CurrentStats.TotalHP ?? 0;

    /// <summary>
    /// The battle reserve comes from EnergyCapacity, not the build-budget
    /// EnergyCost consumed by equipping components.
    /// </summary>
    public int MaxEnergy => _statManager?.CurrentStats.TotalEnergyCapacity ?? 0;

    public int AttackPower => _statManager?.CurrentStats.TotalAttackPower ?? 0;

    public int Defense => _statManager?.CurrentStats.TotalDefense ?? 0;

    public override void _Ready()
    {
        _statManager = GetNodeOrNull<MechStatManager>("/root/MechStatManager");
        if (_statManager == null)
            GD.PushError("MechCombatant: MechStatManager autoload was not found.");
    }

    public void InitializeForCombat()
    {
        if (_statManager == null)
        {
            GD.PushError("MechCombatant: Cannot initialize without MechStatManager.");
            CurrentHP = 0;
            CurrentEnergy = 0;
            return;
        }

        CurrentHP = System.Math.Max(0, MaxHP);
        CurrentEnergy = System.Math.Max(0, MaxEnergy);

        if (MaxHP <= 0)
            GD.PushWarning("MechCombatant: The assembled mech has no HP; assign valid component resources before combat.");

        GD.Print($"Mech ready: HP {CurrentHP}/{MaxHP}, Energy {CurrentEnergy}/{MaxEnergy}.");
    }
}
