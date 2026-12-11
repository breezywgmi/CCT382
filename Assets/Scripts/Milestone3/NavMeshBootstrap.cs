using UnityEngine;
using Unity.AI.Navigation;

/// <summary>
/// Safety net: if the baked NavMesh data is missing at runtime, build it before the guards start.
/// Runs before every other script.
/// </summary>
[DefaultExecutionOrder(-100)]
public class NavMeshBootstrap : MonoBehaviour
{
    public NavMeshSurface surface;

    private void Awake()
    {
        if (surface == null) surface = FindAnyObjectByType<NavMeshSurface>();
        if (surface != null && surface.navMeshData == null)
        {
            Debug.Log("[NavMeshBootstrap] No baked data found, building NavMesh at runtime");
            surface.BuildNavMesh();
        }
    }
}
