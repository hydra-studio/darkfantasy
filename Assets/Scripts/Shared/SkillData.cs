using UnityEngine;

public enum SkillType
{
    TargetArea,
    Directional
}

[CreateAssetMenu(fileName = "NewSkill", menuName = "DarkFantasy/SkillData")]
public class SkillData : ScriptableObject
{
    public int skillID;
    public string skillName;
    public SkillType skillType = SkillType.TargetArea;
    public bool isProjectile = true; // Se verdadeiro, anexa o Projectile.cs
    public float range = 15f; // Alcance da magia
    public float aoeRadius;
    public float castTime;
    public float cooldown;
    public string animationTrigger = "Cast"; // Ex: CastDirect, CastOmni
    public Color skillColor = Color.red; // Temporary visual feedback
    public GameObject effectPrefab; // The prefab to spawn
}
