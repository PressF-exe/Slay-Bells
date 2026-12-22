using UnityEngine;

public class VentPassage : MonoBehaviour
{
    [SerializeField, Min(.2f)] private float halfLength = 1.1f;
    [SerializeField, Min(.2f)] private float halfWidth = 6f;

    public bool TryObserveEntry(Vector3 observer, Vector3 feet, Vector3 movement,
        out Vector3 entrance, out Vector3 exit)
    {
        float side = transform.InverseTransformPoint(observer).z < 0f ? -1f : 1f;
        Vector3 local = transform.InverseTransformPoint(feet);
        entrance = exit = default;
        if (Mathf.Abs(local.y) > .5f || Mathf.Abs(local.x) > halfWidth
            || local.z * side > halfLength * .55f || local.z * side < -halfLength
            || Vector3.Dot(movement, transform.forward) * side >= -.001f)
            return false;

        entrance = transform.TransformPoint(local.x, 0f, side * halfLength);
        exit = transform.TransformPoint(local.x, 0f, -side * halfLength);
        return true;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(Vector3.up * .5f, new Vector3(halfWidth * 2f, 1f, halfLength * 2f));
    }
}
