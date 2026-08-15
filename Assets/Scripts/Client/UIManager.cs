using UnityEngine;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    public SkillManager playerSkillManager; // Can be found at runtime
    
    [System.Serializable]
    public class SkillSlotUI
    {
        public Image iconImage;
        public Image cooldownOverlay;
    }

    public SkillSlotUI[] skillSlots = new SkillSlotUI[10];

    void Update()
    {
        if (playerSkillManager == null)
        {
            FindLocalPlayer();
            return;
        }

        for (int i = 0; i < skillSlots.Length; i++)
        {
            if (i < playerSkillManager.equippedSkills.Count && playerSkillManager.equippedSkills[i] != null)
            {
                var skill = playerSkillManager.equippedSkills[i];
                float cd = playerSkillManager.GetCooldown(i);
                
                // Set the slot color to match the skill
                skillSlots[i].iconImage.color = skill.skillColor;

                if (cd > 0)
                {
                    skillSlots[i].cooldownOverlay.fillAmount = cd / skill.cooldown;
                }
                else
                {
                    skillSlots[i].cooldownOverlay.fillAmount = 0;
                }
            }
            else
            {
                skillSlots[i].iconImage.color = Color.gray;
                skillSlots[i].cooldownOverlay.fillAmount = 0;
            }
        }
    }

    void FindLocalPlayer()
    {
        if (Unity.Netcode.NetworkManager.Singleton != null && Unity.Netcode.NetworkManager.Singleton.IsClient)
        {
            var localClient = Unity.Netcode.NetworkManager.Singleton.LocalClient;
            if (localClient != null && localClient.PlayerObject != null)
            {
                playerSkillManager = localClient.PlayerObject.GetComponent<SkillManager>();
            }
        }
    }
}
