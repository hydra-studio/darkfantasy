using UnityEngine;
using UnityEngine.AI;
using Unity.Netcode;
using UnityEngine.EventSystems;

[RequireComponent(typeof(NavMeshAgent))]
public class PlayerMovement : NetworkBehaviour
{
    private NavMeshAgent agent;
    private Camera mainCamera;
    
    // To block movement when casting
    public bool isCasting = false;

    // Animation components
    private Animator animator;
    private Transform visuals;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        mainCamera = Camera.main;
        
        // Caches for animation
        visuals = transform.Find("Visuals");
        if (visuals != null)
        {
            animator = visuals.GetComponent<Animator>();
        }
    }

    void Update()
    {
        if (!IsOwner) return;
        if (isCasting) 
        {
            agent.ResetPath();
            return;
        }

        if (Input.GetMouseButtonDown(0))
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit))
            {
                MoveServerRpc(hit.point);
            }
        }
    }

    [ServerRpc(RequireOwnership = false)]
    void MoveServerRpc(Vector3 targetPosition)
    {
        if (agent != null && agent.isOnNavMesh)
        {
            agent.SetDestination(targetPosition);
        }
    }

    void LateUpdate()
    {
        float speed = agent.velocity.magnitude;
        
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            animator.SetFloat("Speed", speed);
        }
        else if (visuals != null)
        {
            // Procedural Wobble Fallback
            if (speed > 0.1f)
            {
                float wobble = Mathf.Sin(Time.time * 15f) * 0.15f;
                visuals.localPosition = new Vector3(0, Mathf.Abs(wobble), 0);
                
                Quaternion targetLean = Quaternion.Euler(15f, 0, wobble * 50f);
                visuals.localRotation = Quaternion.Slerp(visuals.localRotation, targetLean, Time.deltaTime * 10f);
            }
            else
            {
                visuals.localPosition = Vector3.Lerp(visuals.localPosition, Vector3.zero, Time.deltaTime * 10f);
                visuals.localRotation = Quaternion.Slerp(visuals.localRotation, Quaternion.identity, Time.deltaTime * 10f);
            }
        }
    }
}
