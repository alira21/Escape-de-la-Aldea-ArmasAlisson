using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(LineRenderer))]
public class PathVisualizer : MonoBehaviour
{
    public NavMeshAgent agent;
    public float heightOffset = 0.15f;

    LineRenderer line;

    void Awake()
    {
        line = GetComponent<LineRenderer>();
        line.useWorldSpace = true;
        if (line.startWidth > 0.5f) line.startWidth = line.endWidth = 0.1f;
        if (!agent) agent = GetComponentInParent<NavMeshAgent>();
    }

    void LateUpdate()
    {
        if (!agent || !agent.hasPath) { line.positionCount = 0; return; }

        Vector3[] corners = agent.path.corners;
        line.positionCount = corners.Length;
        for (int i = 0; i < corners.Length; i++)
            line.SetPosition(i, corners[i] + Vector3.up * heightOffset);
    }

    void OnDisable()
    {
        if (line) line.positionCount = 0;
    }
}