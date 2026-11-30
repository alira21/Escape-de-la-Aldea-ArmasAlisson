using UnityEngine;
using UnityEngine.AI;

public enum HunterState { Patrol, Investigate, Chase, Search, Caught }

[RequireComponent(typeof(NavMeshAgent))]
public class HunterAI : MonoBehaviour
{
    [Header("Referencias")]
    public FoxController fox;
    public Transform[] patrolPoints;
    public Transform eyes;
    public float eyeHeight = 1.6f;
    public Animator animator;

    [Header("Velocidades")]
    public float patrolSpeed = 2f;
    public float investigateSpeed = 3.2f;
    public float chaseSpeed = 5.5f;

    [Header("Visión")]
    public float viewDistance = 25f;
    [Range(0, 360)] public float viewAngle = 120f;
    public LayerMask obstacleMask = ~0;
    [Tooltip("Si el zorro está así de cerca, lo detecta aunque esté a su espalda")]
    public float closeDetectRadius = 2.5f;          // NUEVO
    [Tooltip("Dibuja líneas verdes/rojas de la vista y avisa qué bloquea")]
    public bool debugVision = false;                 // NUEVO

    [Header("Oído")]
    public float hearingRadius = 8f;

    [Header("Persecución / búsqueda")]
    public float loseSightTime = 2f;
    public float searchDuration = 8f;
    public float searchRadius = 6f;
    public float repathInterval = 0.2f;
    public float catchDistance = 1.3f;

    [Header("Patrulla")]
    public float waitAtPoint = 1.5f;
    public bool randomPatrol = false;

    public HunterState State { get; private set; }

    NavMeshAgent agent;
    Collider foxCollider;                            // NUEVO
    int patrolIndex = -1;
    bool waiting;
    float waitTimer, stateTimer, repathTimer, timeSinceSeen;
    Vector3 lastKnownPosition;
    bool animHasSpeed, animHasCatch;

    Vector3 EyePosition => eyes ? eyes.position : transform.position + Vector3.up * eyeHeight;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        if (!animator) animator = GetComponentInChildren<Animator>();
        if (!fox) fox = FindAnyObjectByType<FoxController>();
        if (fox) foxCollider = fox.GetComponent<Collider>();   // NUEVO
        animHasSpeed = HasParam("Speed");
        animHasCatch = HasParam("Catch");
    }

    void Start() => EnterState(HunterState.Patrol);

    void Update()
    {
        if (State == HunterState.Caught || fox == null) { SetAnimSpeed(0f); return; }
        if (GameManager.Instance && GameManager.Instance.State != GameManager.GameState.Playing)
        {
            agent.isStopped = true;
            SetAnimSpeed(0f);                        // NUEVO: deja de correr
            return;
        }

        // PERCEPCIÓN
        bool seesFox = CanSeeFox();
        bool hearsFox = !seesFox && CanHearFox();

        if (seesFox)
        {
            lastKnownPosition = fox.transform.position;
            timeSinceSeen = 0f;
            if (State != HunterState.Chase) EnterState(HunterState.Chase);
        }
        else if (hearsFox && State != HunterState.Chase)
        {
            lastKnownPosition = fox.transform.position;
            if (State != HunterState.Investigate) EnterState(HunterState.Investigate);
        }

        // DECISIÓN
        switch (State)
        {
            case HunterState.Patrol: UpdatePatrol(); break;
            case HunterState.Investigate: UpdateInvestigate(); break;
            case HunterState.Chase: UpdateChase(seesFox); break;
            case HunterState.Search: UpdateSearch(); break;
        }

        SetAnimSpeed(agent.velocity.magnitude);
    }

    void EnterState(HunterState newState)
    {
        State = newState;
        stateTimer = 0f;
        agent.isStopped = false;

        switch (newState)
        {
            case HunterState.Patrol:
                agent.speed = patrolSpeed;
                waiting = false;
                GoToNextPatrolPoint();
                break;
            case HunterState.Investigate:
                agent.speed = investigateSpeed;
                agent.SetDestination(lastKnownPosition);
                break;
            case HunterState.Chase:
                agent.speed = chaseSpeed;
                repathTimer = 0f;
                break;
            case HunterState.Search:
                agent.speed = investigateSpeed;
                agent.SetDestination(lastKnownPosition);
                break;
            case HunterState.Caught:
                agent.isStopped = true;
                agent.ResetPath();
                agent.velocity = Vector3.zero;       // NUEVO: frena en seco
                SetAnimSpeed(0f);                    // NUEVO: animación de quieto
                break;
        }
    }

    void UpdatePatrol()
    {
        if (waiting)
        {
            waitTimer -= Time.deltaTime;
            if (waitTimer <= 0f) { waiting = false; GoToNextPatrolPoint(); }
            return;
        }
        if (ReachedDestination()) { waiting = true; waitTimer = waitAtPoint; }
    }

    void UpdateInvestigate()
    {
        if ((agent.destination - lastKnownPosition).sqrMagnitude > 1f)
            agent.SetDestination(lastKnownPosition);

        if (ReachedDestination()) EnterState(HunterState.Search);
    }

    void UpdateChase(bool seesFox)
    {
        float dist = Vector3.Distance(transform.position, fox.transform.position);
        if (dist <= catchDistance && !fox.IsHidden) { CatchFox(); return; }

        if (!seesFox)
        {
            timeSinceSeen += Time.deltaTime;
            if (timeSinceSeen >= loseSightTime) { EnterState(HunterState.Search); return; }
            lastKnownPosition = fox.transform.position;
        }

        repathTimer -= Time.deltaTime;
        if (repathTimer <= 0f)
        {
            agent.SetDestination(lastKnownPosition);   // A* recalcula la ruta
            repathTimer = repathInterval;
        }
    }

    void UpdateSearch()
    {
        stateTimer += Time.deltaTime;
        if (stateTimer >= searchDuration) { EnterState(HunterState.Patrol); return; }

        if (ReachedDestination() && RandomNavMeshPoint(lastKnownPosition, searchRadius, out Vector3 p))
            agent.SetDestination(p);
    }

    void CatchFox()
    {
        EnterState(HunterState.Caught);
        Vector3 look = fox.transform.position; look.y = transform.position.y;
        transform.LookAt(look);
        if (animHasCatch) animator.SetTrigger("Catch");
        if (GameManager.Instance) GameManager.Instance.FoxCaught();
    }

    // ================= VISIÓN MEJORADA (NUEVO) =================
    bool CanSeeFox()
    {
        if (fox.IsHidden) return false;

        Vector3 origin = EyePosition;

        // Dos puntos del zorro: centro del cuerpo y parte alta (cabeza/lomo)
        Vector3 center = foxCollider ? foxCollider.bounds.center
                                     : fox.transform.position + Vector3.up * 0.5f;
        Vector3 top = foxCollider ? center + Vector3.up * foxCollider.bounds.extents.y * 0.8f
                                     : center + Vector3.up * 0.4f;

        float dist = Vector3.Distance(origin, center);
        if (dist > viewDistance) return false;

        // Muy cerca: lo "siente" aunque esté a su espalda
        bool veryClose = Vector3.Distance(transform.position, fox.transform.position) <= closeDetectRadius;

        if (!veryClose)
        {
            Vector3 flat = center - origin; flat.y = 0f;
            if (Vector3.Angle(transform.forward, flat) > viewAngle * 0.5f) return false;
        }

        // Basta con que UNO de los dos puntos sea visible
        return HasLineOfSight(origin, center) || HasLineOfSight(origin, top);
    }

    bool HasLineOfSight(Vector3 from, Vector3 to)
    {
        Vector3 dir = to - from;
        float dist = dir.magnitude;
        if (Physics.Raycast(from, dir / dist, out RaycastHit hit, dist, obstacleMask, QueryTriggerInteraction.Ignore))
        {
            if (debugVision)
            {
                Debug.DrawLine(from, hit.point, Color.red);
                Debug.Log($"[HunterAI] Vista bloqueada por: {hit.collider.name} (capa {LayerMask.LayerToName(hit.collider.gameObject.layer)})");
            }
            return false;
        }
        if (debugVision) Debug.DrawLine(from, to, Color.green);
        return true;
    }

    bool CanHearFox()
    {
        return fox.IsRunning &&
               Vector3.Distance(transform.position, fox.transform.position) <= hearingRadius;
    }

    // ================= UTILIDADES =================
    void SetAnimSpeed(float value)
    {
        if (!animator) return;
        if (!animHasSpeed) animHasSpeed = HasParam("Speed");   // vuelve a comprobar por si acaso
        if (animHasSpeed) animator.SetFloat("Speed", value);
    }

    void GoToNextPatrolPoint()
    {
        if (patrolPoints == null || patrolPoints.Length == 0)
        {
            if (RandomNavMeshPoint(transform.position, searchRadius * 2f, out Vector3 p))
                agent.SetDestination(p);
            return;
        }
        patrolIndex = randomPatrol ? Random.Range(0, patrolPoints.Length)
                                   : (patrolIndex + 1) % patrolPoints.Length;
        agent.SetDestination(patrolPoints[patrolIndex].position);
    }

    bool ReachedDestination()
    {
        return !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.25f;
    }

    static bool RandomNavMeshPoint(Vector3 center, float radius, out Vector3 result)
    {
        for (int i = 0; i < 10; i++)
        {
            Vector3 random = center + Random.insideUnitSphere * radius;
            if (NavMesh.SamplePosition(random, out NavMeshHit hit, 2f, NavMesh.AllAreas))
            {
                result = hit.position;
                return true;
            }
        }
        result = center;
        return false;
    }

    bool HasParam(string name)
    {
        if (!animator || animator.runtimeAnimatorController == null) return false;
        foreach (var p in animator.parameters) if (p.name == name) return true;
        return false;
    }

    void OnDrawGizmosSelected()
    {
        Vector3 o = EyePosition;

        Gizmos.color = new Color(1f, 1f, 0f, 0.4f);           // oído
        Gizmos.DrawWireSphere(transform.position, hearingRadius);

        Gizmos.color = new Color(1f, 0.5f, 0f, 0.6f);         // detección cercana (NUEVO)
        Gizmos.DrawWireSphere(transform.position, closeDetectRadius);

        Gizmos.color = Color.red;                              // cono de visión
        Vector3 left = Quaternion.Euler(0, -viewAngle * 0.5f, 0) * transform.forward;
        Vector3 right = Quaternion.Euler(0, viewAngle * 0.5f, 0) * transform.forward;
        Gizmos.DrawLine(o, o + left * viewDistance);
        Gizmos.DrawLine(o, o + right * viewDistance);

        if (Application.isPlaying && agent && agent.hasPath)  // ruta A*
        {
            Gizmos.color = Color.cyan;
            Vector3[] c = agent.path.corners;
            for (int i = 0; i < c.Length - 1; i++) Gizmos.DrawLine(c[i], c[i + 1]);
        }
    }
}