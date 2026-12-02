using UnityEngine;
using Unity.Netcode;

public abstract class AbilityObject : NetworkBehaviour
{
    public abstract void Initialize(ulong shooterId, AbilityData abilityData);
}
