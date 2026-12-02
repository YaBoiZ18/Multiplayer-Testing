using UnityEngine;
using Unity.Netcode;

public class Fireball : AbilityObject
{
    // Movement and lifetime settings assigned when the fireball is created.
    private float speed;
    private float lifetime;
    private Rigidbody rb;

    // Damage data used by the server when the fireball hits a player.
    private int damage;
    private ulong shooterId;

    public override void Initialize(ulong shooterId, AbilityData abilityData)
    {
        this.shooterId = shooterId;
        this.damage = abilityData.damage;
        this.speed = abilityData.speed;
        this.lifetime = abilityData.lifetime;
    }

    private void OnTriggerEnter(Collider other)
    {
        // Only the server should process collisions and apply damage.
        if (!IsServer) return;

        // Ignore collision events that occur before the fireball is network-spawned.
        if (!IsSpawned) return;

        if (other.TryGetComponent<AbilityObject>(out var abilityObject))
        {
            // Ignore collisions with other ability objects.
            return;
        }

        var playerHealth = other.gameObject.GetComponent<PlayerHealth>();

        // Despawn the fireball when it hits an object that is not a player.
        if (playerHealth == null)
        {
            NetworkObject.Despawn();
            return;
        }

        // Prevent the fireball from damaging the player who fired it.
        if (other.gameObject.GetComponent<NetworkObject>().OwnerClientId == shooterId)
        {
            return;
        }

        // Apply damage on the server, then remove the fireball.
        playerHealth.ApplyDamage(damage);
        NetworkObject.Despawn();
    }

    public override void OnNetworkSpawn()
    {
        rb = GetComponent<Rigidbody>();

        if (IsServer)
        {
            // Launch the fireball in the direction it is facing.
            rb.linearVelocity = transform.forward * speed;

            // Automatically remove the fireball after its configured lifetime.
            Destroy(gameObject, lifetime);
        }
    }
}
