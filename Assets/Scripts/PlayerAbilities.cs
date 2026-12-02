using UnityEngine;
using Unity.Netcode;

public class PlayerAbilities : NetworkBehaviour
{
    // Abilities available to this player, configured in the Inspector.
    [SerializeField] private AbilityData[] abilities;

    // Transform that determines where and in which direction projectiles are spawned.
    [SerializeField] private Transform firePoint;

    [SerializeField] private Transform wallSpawnPoint;

    // Stores the next valid cast time for each ability on the server.
    private float[] nextFireTime;

    public override void OnNetworkSpawn()
    {
        // Cooldowns are managed by the server to prevent client-side cheating.
        if (IsServer)
        {
            nextFireTime = new float[abilities.Length];
        }
    }

    private void Update()
    {
        // Only the owning client can provide input, and input is accepted
        // while the cursor is locked for gameplay.
        if (!IsOwner || Cursor.lockState != CursorLockMode.Locked)
        {
            return;
        }

        // Cast the first configured ability when the primary mouse button is pressed.
        if (Input.GetMouseButtonDown(0))
        {
            CastAbilityServerRpc(0);
        }

        if (Input.GetKeyDown(KeyCode.Q))
        {
            CastAbilityServerRpc(1);
        }
    }

    [ServerRpc]
    private void CastAbilityServerRpc(int index)
    {
        // Bounds check
        if (index < 0 || index >= abilities.Length)
            return;

        // Cooldown check
        if (Time.time < nextFireTime[index])
            return;

        AbilityData ability = abilities[index];
        if (ability == null || ability.prefab == null)
            return;

        // Update cooldown timestamp
        nextFireTime[index] = Time.time + ability.cooldown;

        // Pick the spawn point (index 1 = wallSpawnPoint, otherwise firePoint)
        Transform spawnPoint = (index == 1) ? wallSpawnPoint : firePoint;

        // Create the prefab at that point
        GameObject instance = Instantiate(ability.prefab, spawnPoint.position, spawnPoint.rotation);

        if (!instance.TryGetComponent<AbilityObject>(out AbilityObject abilityObject))
        {
            Debug.LogWarning($"Spawned prefab '{ability.prefab.name}' has no AbilityObject component! Destroying instance.", this);
            Destroy(instance);
            return; // Stop execution so we don't initialize a broken object
        }

        // Get its AbilityObject script and initialize
        if (instance.TryGetComponent<AbilityObject>(out AbilityObject abilityObj))
        {
            abilityObj.Initialize(OwnerClientId, ability);
        }

        // Spawn it across the network
        if (instance.TryGetComponent<NetworkObject>(out NetworkObject netObj))
        {
            netObj.Spawn();
        }
    }

}