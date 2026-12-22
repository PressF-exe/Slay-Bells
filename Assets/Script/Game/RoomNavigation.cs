using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class RoomNavigation : MonoBehaviour
{
    [SerializeField] private LayerMask geometry = 1;
    [SerializeField, Min(.05f)] private float navigationRadius = .35f;

    private NavMeshData data;
    private NavMeshDataInstance instance;

    private void OnEnable()
    {
        var sources = new List<NavMeshBuildSource>();
        var markups = new List<NavMeshBuildMarkup>();
        var colliders = new List<Collider>();
        Bounds bounds = default;
        bool hasBounds = false;
        Physics.SyncTransforms();

        foreach (GameObject root in gameObject.scene.GetRootGameObjects())
        {
            root.GetComponentsInChildren(false, colliders);
            foreach (Collider collider in colliders)
            {
                if (!collider.enabled || collider.isTrigger || (geometry.value & (1 << collider.gameObject.layer)) == 0)
                    continue;

                if (hasBounds)
                    bounds.Encapsulate(collider.bounds);
                else
                {
                    bounds = collider.bounds;
                    hasBounds = true;
                }
            }
        }

        if (!hasBounds)
        {
            Debug.LogWarning("Нет коллайдеров уровня для построения NavMesh.", this);
            return;
        }

        bounds.Expand(2f);
        NavMeshBuilder.CollectSources(bounds, geometry, NavMeshCollectGeometry.PhysicsColliders, 0, markups, sources);
        sources.RemoveAll(source => source.component != null && source.component.gameObject.scene != gameObject.scene);
        var settings = NavMesh.GetSettingsByIndex(0);
        settings.agentRadius = navigationRadius;
        // agentHeight не трогаем — оставляем стандартный (2.0), чтобы стены были непроходимы
        data = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
        if (data != null)
            instance = NavMesh.AddNavMeshData(data);
    }

    private void OnDisable()
    {
        if (instance.valid)
            instance.Remove();
        if (data != null)
            Destroy(data);
    }
}