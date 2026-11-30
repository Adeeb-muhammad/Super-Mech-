/// <summary>
/// A participant in combat. Only the values that change during a fight are writable:
/// maximum HP, attack, defense and the energy reserve come from the assembled mech or
/// from the enemy's exported stats, so a setter on them would be silently discarded.
/// </summary>
public interface ICombatant
{
    int CurrentHP { get; set; }
    int MaxHP { get; }
    int AttackPower { get; }
    int Defense { get; }
    int CurrentEnergy { get; set; }
    int MaxEnergy { get; }
}
