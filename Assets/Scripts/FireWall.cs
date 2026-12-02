using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;
using System.Collections;

public class FireWall : AbilityObject
{
    private ulong shooterId;
    private int damage;
    private float tickInterval;
    private float lifetime;
    private Dictionary<ulong, float> lastTickTimes = new Dictionary<ulong, float>();

    public override void Initialize(ulong shooterId, AbilityData abilityData)
    {
        this.shooterId = shooterId;
        this.damage = abilityData.damage;
        this.lifetime = abilityData.lifetime;
        this.tickInterval = abilityData.tickInterval;
    }

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            StartCoroutine(DestroyAfterLifetime(lifetime));
        }
    }

    private IEnumerator DestroyAfterLifetime(float lifetime)
    {
        yield return new WaitForSeconds(lifetime);
        if (IsServer)
        {
            NetworkObject.Despawn();
        }
    }

    private void OnTriggerStay(Collider other)
    {
        if (!IsServer) return;
        
        PlayerHealth playerHealth = other.gameObject.GetComponent<PlayerHealth>();
        if (playerHealth == null) return;

        ulong targetClientId = playerHealth.OwnerClientId;
        if(targetClientId == shooterId) return; // Don't damage the shooter

        if (lastTickTimes.TryGetValue(targetClientId, out float nextHitTime) && Time.time < nextHitTime)
        {
            return; // Not enough time has passed since the last hit
        }

        playerHealth.ApplyDamage(damage);
        lastTickTimes[targetClientId] = Time.time + tickInterval;
    }
}
