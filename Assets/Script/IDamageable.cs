// Anything the player can hurt with the grapple dash or the ground slam
// (EnemyWander, BossHand, ...). TakeDamage returns true when the target died.
public interface IDamageable
{
    bool TakeDamage(int amount);
}
