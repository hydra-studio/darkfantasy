using UnityEngine;
using Unity.Netcode;
using System.Collections.Generic;

public class SkillManager : NetworkBehaviour
{
    public List<SkillData> equippedSkills = new List<SkillData>(10);
    
    // Indicators
    public Transform areaIndicatorPrefab;
    public Transform arrowIndicatorPrefab;
    
    private Transform activeAreaIndicator;
    private Transform activeArrowIndicator;
    
    private int targetingSkillIndex = -1;
    private PlayerMovement playerMovement;
    private Camera mainCamera;
    private Animator animator;
    
    private Dictionary<int, float> cooldowns = new Dictionary<int, float>();

    private KeyCode[] skillKeys = {
        KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.Alpha4, KeyCode.Alpha5,
        KeyCode.Alpha6, KeyCode.Alpha7, KeyCode.Alpha8, KeyCode.Alpha9, KeyCode.Alpha0
    };

    void Start()
    {
        playerMovement = GetComponent<PlayerMovement>();
        mainCamera = Camera.main;
        animator = GetComponentInChildren<Animator>();

        if (IsOwner)
        {
            if (areaIndicatorPrefab != null)
            {
                activeAreaIndicator = Instantiate(areaIndicatorPrefab);
                activeAreaIndicator.gameObject.SetActive(false);
            }
            if (arrowIndicatorPrefab != null)
            {
                activeArrowIndicator = Instantiate(arrowIndicatorPrefab);
                activeArrowIndicator.gameObject.SetActive(false);
            }
        }
    }

    void Update()
    {
        if (!IsOwner) return;

        UpdateCooldowns();
        HandleSkillInput();

        if (targetingSkillIndex != -1)
        {
            HandleTargeting();
        }
    }

    void UpdateCooldowns()
    {
        List<int> keys = new List<int>(cooldowns.Keys);
        foreach (int key in keys)
        {
            if (cooldowns[key] > 0)
            {
                cooldowns[key] -= Time.deltaTime;
            }
        }
    }

    void HandleSkillInput()
    {
        for (int i = 0; i < 10; i++)
        {
            if (Input.GetKeyDown(skillKeys[i]))
            {
                if (i < equippedSkills.Count && equippedSkills[i] != null)
                {
                    if (GetCooldown(i) <= 0)
                    {
                        StartTargeting(i);
                    }
                    else
                    {
                        Debug.Log($"Skill {i + 1} is on cooldown!");
                    }
                }
            }
        }
        
        if (Input.GetMouseButtonDown(1) && targetingSkillIndex != -1)
        {
            CancelTargeting();
        }
    }

    void StartTargeting(int skillIndex)
    {
        targetingSkillIndex = skillIndex;
        playerMovement.isCasting = true; // Stop moving while targeting
        
        SkillData skill = equippedSkills[skillIndex];
        
        if (skill.skillType == SkillType.TargetArea && activeAreaIndicator != null)
        {
            activeAreaIndicator.gameObject.SetActive(true);
            activeAreaIndicator.localScale = new Vector3(skill.aoeRadius * 2, 1, skill.aoeRadius * 2);
            SetIndicatorColor(activeAreaIndicator, skill.skillColor);
        }
        else if (skill.skillType == SkillType.Directional && activeArrowIndicator != null)
        {
            activeArrowIndicator.gameObject.SetActive(true);
            SetIndicatorColor(activeArrowIndicator, skill.skillColor);
        }
    }
    
    void SetIndicatorColor(Transform indicator, Color color)
    {
        var renderer = indicator.GetComponentInChildren<Renderer>();
        if (renderer != null)
        {
            renderer.material.color = new Color(color.r, color.g, color.b, 0.5f);
        }
    }

    void CancelTargeting()
    {
        targetingSkillIndex = -1;
        playerMovement.isCasting = false;
        if (activeAreaIndicator != null) activeAreaIndicator.gameObject.SetActive(false);
        if (activeArrowIndicator != null) activeArrowIndicator.gameObject.SetActive(false);
    }

    void HandleTargeting()
    {
        Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(ray, out RaycastHit hit))
        {
            SkillData skill = equippedSkills[targetingSkillIndex];
            
            // Clamp Range
            Vector3 dir = hit.point - transform.position;
            dir.y = 0;
            float distance = dir.magnitude;
            
            Vector3 targetPos = hit.point;
            if (distance > skill.range)
            {
                targetPos = transform.position + dir.normalized * skill.range;
            }
            targetPos.y = hit.point.y; // Keep ground height

            // Update Indicator
            if (skill.skillType == SkillType.TargetArea && activeAreaIndicator != null)
            {
                activeAreaIndicator.position = targetPos + Vector3.up * 0.1f;
            }
            else if (skill.skillType == SkillType.Directional && activeArrowIndicator != null)
            {
                activeArrowIndicator.position = transform.position + Vector3.up * 0.1f;
                // Look at the target
                activeArrowIndicator.rotation = Quaternion.LookRotation(dir);
            }

            if (Input.GetMouseButtonDown(0))
            {
                // Execute Cast
                CastSkill(targetingSkillIndex, targetPos);
                CancelTargeting();
            }
        }
    }

    void CastSkill(int skillIndex, Vector3 targetPosition)
    {
        SkillData skill = equippedSkills[skillIndex];
        cooldowns[skillIndex] = skill.cooldown;
        
        // Face the target
        Vector3 lookDir = targetPosition - transform.position;
        lookDir.y = 0;
        if (lookDir != Vector3.zero)
        {
            transform.rotation = Quaternion.LookRotation(lookDir);
        }
        
        // Trigger Animation locally
        if (animator != null && !string.IsNullOrEmpty(skill.animationTrigger)) 
        {
            animator.SetTrigger(skill.animationTrigger);
        }

        // Request server to cast
        CastSkillServerRpc(skillIndex, targetPosition);
    }

    [ServerRpc]
    void CastDirectionalSkillServerRpc(int skillIndex, Vector3 targetPosition)
    {
        var skill = equippedSkills[skillIndex];
        Vector3 spawnPos = transform.position + Vector3.up * 0.15f; 
        Vector3 dir = (targetPosition - spawnPos).normalized;
        dir.y = 0; // Keep horizontal

        GameObject go = Instantiate(skill.effectPrefab, spawnPos, Quaternion.LookRotation(dir));
        if (skill.isProjectile)
        {
            var proj = go.AddComponent<Projectile>();
            proj.speed = 15f;
            proj.maxRange = skill.range;
        }
        go.GetComponent<NetworkObject>().Spawn();
    }

    [ServerRpc]
    void CastAreaSkillServerRpc(int skillIndex, Vector3 targetPosition)
    {
        var skill = equippedSkills[skillIndex];
        // Adicionar um pequeno offset no Y para evitar que as partículas clipem no chão e morram na hora
        Vector3 spawnPos = targetPosition + Vector3.up * 0.15f;
        GameObject go = Instantiate(skill.effectPrefab, spawnPos, Quaternion.identity);
        go.GetComponent<NetworkObject>().Spawn();
    }

    [ServerRpc]
    void CastSkillServerRpc(int skillIndex, Vector3 targetPosition)
    {
        if (skillIndex >= equippedSkills.Count) return;
        
        SkillData skill = equippedSkills[skillIndex];
        
        if (skill.skillType == SkillType.Directional)
        {
            CastDirectionalSkillServerRpc(skillIndex, targetPosition);
        }
        else
        {
            CastAreaSkillServerRpc(skillIndex, targetPosition);
        }
        
        CastAnimationClientRpc(skill.animationTrigger);
    }

    [ClientRpc]
    void CastAnimationClientRpc(string triggerName)
    {
        if (IsOwner) return; // Owner already played it locally
        if (animator != null && !string.IsNullOrEmpty(triggerName))
        {
            animator.SetTrigger(triggerName);
        }
    }

    public float GetCooldown(int skillIndex)
    {
        if (cooldowns.ContainsKey(skillIndex)) return cooldowns[skillIndex];
        return 0;
    }
}
