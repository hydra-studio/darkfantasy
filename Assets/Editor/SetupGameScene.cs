using UnityEngine;
using UnityEditor;
using Unity.Netcode;
using UnityEngine.AI;
using UnityEditor.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Unity.Netcode.Components;

public static class SetupGameScene
{
    [MenuItem("DarkFantasy/Setup Game Scene")]
    public static void Execute()
    {
        if (Application.isPlaying)
        {
            Debug.LogError("⚠️ O Jogo está rodando (Play Mode)! Por favor, PARE o jogo antes de clicar em Setup Game Scene.");
            EditorUtility.DisplayDialog("Erro", "Você não pode recriar a cena e os scripts enquanto o jogo está no Play. Pare o Play Mode e tente novamente.", "OK");
            return;
        }

        Debug.Log(">>> SetupGameScene.Execute STARTED! <<<");
        // 1. Create a new Scene
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        string scenePath = "Assets/Scenes/MainScene.unity";
        EditorSceneManager.SaveScene(scene, scenePath);

        // 2. Light & Camera
        var dirLight = new GameObject("Directional Light");
        var lightComp = dirLight.AddComponent<Light>();
        lightComp.type = LightType.Directional;
        lightComp.intensity = 0.5f;
        lightComp.color = new Color(0.6f, 0.7f, 0.9f); // Luar
        dirLight.transform.rotation = Quaternion.Euler(50, -30, 0);

        var cameraObj = new GameObject("Main Camera");
        var camComp = cameraObj.AddComponent<Camera>();
        cameraObj.tag = "MainCamera";
        camComp.clearFlags = CameraClearFlags.SolidColor;
        camComp.backgroundColor = new Color(0.02f, 0.04f, 0.08f); // Céu noturno
        cameraObj.AddComponent<IsometricCameraFollow>();

        // 3. Environment & NavMesh
        var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.name = "Floor";
        floor.transform.localScale = new Vector3(10, 1, 10);
        
        // Carregar ou Criar material Dark Fantasy para o chão
        if (!AssetDatabase.IsValidFolder("Assets/Materials"))
        {
            AssetDatabase.CreateFolder("Assets", "Materials");
        }
        
        Material floorMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/DarkFloorMat.mat");
        if (floorMat == null)
        {
            floorMat = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(floorMat, "Assets/Materials/DarkFloorMat.mat");
        }
        
        // O projeto está rodando na Built-in Pipeline (Standard)! 
        floorMat.shader = Shader.Find("Standard");
        floorMat.SetColor("_Color", new Color(0.05f, 0.1f, 0.15f));
        floorMat.SetFloat("_Glossiness", 0.1f);
        EditorUtility.SetDirty(floorMat); // Salvar alterações
        
        floor.GetComponent<Renderer>().sharedMaterial = floorMat;

        // Make floor static for NavMesh baking
        GameObjectUtility.SetStaticEditorFlags(floor, StaticEditorFlags.NavigationStatic);

        // Bake NavMesh (The scene is saved now, so this won't show a popup)
        UnityEditor.AI.NavMeshBuilder.BuildNavMesh();

        // 4. Create Skill Prefabs (usando 100% Kevin Iglesias)
        string kiPath = "Assets/Kevin Iglesias/Human Animations/Unity Demo Scenes/Human Spellcasting Animations/Prefabs/Spells/";
        GameObject firePrefab = CreateSkillPrefab("MeteorEffect", kiPath + "Human_Spell_Fireball_Large.prefab");
        GameObject icePrefab = CreateSkillPrefab("BlizzardEffect", kiPath + "Human_Spell_Ice.prefab");
        GameObject thunderPrefab = CreateSkillPrefab("LightningEffect", kiPath + "Human_Spell_LightningStrike.prefab");
        GameObject healPrefab = CreateSkillPrefab("HealEffect", kiPath + "Human_SpellAura_Heal.prefab");
        GameObject shockwavePrefab = CreateSkillPrefab("ShockwaveEffect", kiPath + "Human_Spell_Shockwave_Explosion.prefab");
        
        // Novos 5:
        GameObject smallFirePrefab = CreateSkillPrefab("SmallFireEffect", kiPath + "Human_Spell_Fireball.prefab");
        GameObject fireWallPrefab = CreateSkillPrefab("FireWallEffect", kiPath + "Human_SpellAura_Fire.prefab");
        GameObject shieldPrefab = CreateSkillPrefab("ShieldEffect", kiPath + "Human_Spell_Shield.prefab");
        GameObject groundSlamPrefab = CreateSkillPrefab("GroundSlamEffect", kiPath + "Human_SpellAura_Shockwave_Ground.prefab");
        GameObject iceAuraPrefab = CreateSkillPrefab("IceAuraEffect", kiPath + "Human_SpellAura_Ice.prefab");

        // 5. Create SkillData ScriptableObjects
        SkillData fireData = CreateSkillData("Fireball", 0, SkillType.Directional, true, 15f, 3f, 5f, Color.red, "CastDirect", firePrefab);
        SkillData iceData = CreateSkillData("IceSpike", 1, SkillType.Directional, false, 15f, 0f, 5f, Color.cyan, "CastOmni", icePrefab);
        SkillData thunderData = CreateSkillData("Lightning", 2, SkillType.TargetArea, true, 15f, 2f, 4f, Color.yellow, "CastCall", thunderPrefab);
        SkillData healData = CreateSkillData("Heal", 3, SkillType.TargetArea, true, 0f, 5f, 10f, Color.green, "CastCall", healPrefab);
        SkillData shockwaveData = CreateSkillData("Shockwave", 4, SkillType.TargetArea, true, 10f, 6f, 12f, Color.magenta, "CastOmni", shockwavePrefab);
        
        SkillData smallFireData = CreateSkillData("SmallFire", 5, SkillType.Directional, true, 15f, 1f, 2f, new Color(1f, 0.5f, 0f), "CastDirect", smallFirePrefab);
        SkillData fireWallData = CreateSkillData("FireWall", 6, SkillType.TargetArea, true, 12f, 3f, 7f, new Color(1f, 0.2f, 0f), "CastOmni", fireWallPrefab);
        SkillData shieldData = CreateSkillData("Shield", 7, SkillType.TargetArea, true, 0f, 3f, 15f, Color.blue, "CastCall", shieldPrefab);
        SkillData groundSlamData = CreateSkillData("GroundSlam", 8, SkillType.TargetArea, true, 8f, 5f, 10f, new Color(0.6f, 0.3f, 0.1f), "CastOmni", groundSlamPrefab);
        SkillData iceAuraData = CreateSkillData("IceAura", 9, SkillType.TargetArea, true, 10f, 4f, 8f, new Color(0f, 0.8f, 1f), "CastOmni", iceAuraPrefab);

        // 6. Indicators Prefab
        var indMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        if (indMat.shader == null) indMat = new Material(Shader.Find("Standard"));
        indMat.SetFloat("_Mode", 3); // Transparent
        indMat.color = new Color(1f, 0f, 0f, 0.5f);
        
        GameObject areaIndicator = new GameObject("AreaIndicator");
        
        // Outer Ring
        GameObject ringObj = new GameObject("Ring");
        ringObj.transform.SetParent(areaIndicator.transform, false);
        var lrRing = ringObj.AddComponent<LineRenderer>();
        lrRing.useWorldSpace = false;
        lrRing.loop = true;
        lrRing.positionCount = 36;
        lrRing.startWidth = 0.1f;
        lrRing.endWidth = 0.1f;
        lrRing.sharedMaterial = indMat;
        for (int i = 0; i < 36; i++) {
            float angle = i * Mathf.PI * 2f / 36f;
            lrRing.SetPosition(i, new Vector3(Mathf.Cos(angle), 0.05f, Mathf.Sin(angle)));
        }

        // Inner Pentagram
        GameObject starObj = new GameObject("Star");
        starObj.transform.SetParent(areaIndicator.transform, false);
        var lrStar = starObj.AddComponent<LineRenderer>();
        lrStar.useWorldSpace = false;
        lrStar.loop = true;
        lrStar.positionCount = 5;
        lrStar.startWidth = 0.05f;
        lrStar.endWidth = 0.05f;
        lrStar.sharedMaterial = indMat;
        for (int i = 0; i < 5; i++) {
            // Pular vértices para formar a estrela (Pentagrama)
            float angle = (i * 2 * Mathf.PI * 2f / 5f) + (Mathf.PI / 2f);
            lrStar.SetPosition(i, new Vector3(Mathf.Cos(angle), 0.05f, Mathf.Sin(angle)));
        }

        GameObject areaIndicatorPrefab = PrefabUtility.SaveAsPrefabAsset(areaIndicator, "Assets/Prefabs/AreaIndicator.prefab");
        Object.DestroyImmediate(areaIndicator);
        
        // Arrow Indicator (using LineRenderer)
        GameObject arrowIndicator = new GameObject("ArrowIndicator");
        var lr = arrowIndicator.AddComponent<LineRenderer>();
        lr.startWidth = 0.5f;
        lr.endWidth = 0.5f;
        lr.widthCurve = new AnimationCurve(new Keyframe(0, 0.5f), new Keyframe(0.8f, 0.5f), new Keyframe(0.8f, 1.5f), new Keyframe(1, 0));
        lr.positionCount = 2;
        lr.SetPosition(0, Vector3.zero);
        lr.SetPosition(1, new Vector3(0, 0, 15f)); // Max Range
        lr.useWorldSpace = false;
        lr.sharedMaterial = indMat;
        GameObject arrowIndicatorPrefab = PrefabUtility.SaveAsPrefabAsset(arrowIndicator, "Assets/Prefabs/ArrowIndicator.prefab");
        Object.DestroyImmediate(arrowIndicator);

        // 7. Setup Player Prefab
        GameObject playerObj = ProceduralBuilder.CreateMagePrefab();
        playerObj.name = "Player";
        playerObj.AddComponent<NavMeshAgent>();
        
        var netObj = playerObj.AddComponent<NetworkObject>();
        var netTransform = playerObj.AddComponent<NetworkTransform>(); 
        
        var movement = playerObj.AddComponent<PlayerMovement>();
        var skillManager = playerObj.AddComponent<SkillManager>();
        
        skillManager.equippedSkills.Add(fireData);
        skillManager.equippedSkills.Add(iceData);
        skillManager.equippedSkills.Add(thunderData);
        skillManager.equippedSkills.Add(healData);
        skillManager.equippedSkills.Add(shockwaveData);
        skillManager.equippedSkills.Add(smallFireData);
        skillManager.equippedSkills.Add(fireWallData);
        skillManager.equippedSkills.Add(shieldData);
        skillManager.equippedSkills.Add(groundSlamData);
        skillManager.equippedSkills.Add(iceAuraData);
        skillManager.areaIndicatorPrefab = areaIndicatorPrefab.transform;
        skillManager.arrowIndicatorPrefab = arrowIndicatorPrefab.transform;

        GameObject playerPrefab = PrefabUtility.SaveAsPrefabAsset(playerObj, "Assets/Prefabs/Player.prefab");
        Object.DestroyImmediate(playerObj);

        // 8. Setup NetworkManager
        GameObject netManagerObj = new GameObject("NetworkManager");
        var netManager = netManagerObj.AddComponent<NetworkManager>();
        
        // We need a transport
        var transport = netManagerObj.AddComponent<Unity.Netcode.Transports.UTP.UnityTransport>();
        if (netManager.NetworkConfig == null) netManager.NetworkConfig = new NetworkConfig();
        netManager.NetworkConfig.NetworkTransport = transport;

        // Auto start Host for testing
        netManagerObj.AddComponent<AutoStartHost>();
        
        // Add prefabs to NetworkManager
        netManager.NetworkConfig.PlayerPrefab = playerPrefab;
        netManager.NetworkConfig.Prefabs.Add(new NetworkPrefab() { Prefab = firePrefab });
        netManager.NetworkConfig.Prefabs.Add(new NetworkPrefab() { Prefab = icePrefab });
        netManager.NetworkConfig.Prefabs.Add(new NetworkPrefab() { Prefab = thunderPrefab });
        netManager.NetworkConfig.Prefabs.Add(new NetworkPrefab() { Prefab = healPrefab });
        netManager.NetworkConfig.Prefabs.Add(new NetworkPrefab() { Prefab = shockwavePrefab });
        netManager.NetworkConfig.Prefabs.Add(new NetworkPrefab() { Prefab = smallFirePrefab });
        netManager.NetworkConfig.Prefabs.Add(new NetworkPrefab() { Prefab = fireWallPrefab });
        netManager.NetworkConfig.Prefabs.Add(new NetworkPrefab() { Prefab = shieldPrefab });
        netManager.NetworkConfig.Prefabs.Add(new NetworkPrefab() { Prefab = groundSlamPrefab });
        netManager.NetworkConfig.Prefabs.Add(new NetworkPrefab() { Prefab = iceAuraPrefab });

        // 9. Create UI Action Bar
        CreateUI(skillManager);

        // 10. Save Build Settings and Scene
        EditorSceneManager.SaveScene(scene, scenePath);
        var original = EditorBuildSettings.scenes;
        var newScenes = new EditorBuildSettingsScene[1];
        newScenes[0] = new EditorBuildSettingsScene(scenePath, true);
        EditorBuildSettings.scenes = newScenes;

        Debug.Log("DarkFantasy Environment Setup Complete!");
    }

    static GameObject CreateSkillPrefab(string name, string kiPath)
    {
        GameObject obj = null;
        if (!string.IsNullOrEmpty(kiPath))
        {
            GameObject kiPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(kiPath);
            if (kiPrefab != null)
            {
                obj = GameObject.Instantiate(kiPrefab);
            }
        }
        
        if (obj == null)
        {
            Debug.LogError($"FALHA AO CARREGAR PREFAB DO KEVIN IGLESIAS: {kiPath}");
            return null;
        }
        
        obj.AddComponent<NetworkObject>();
        if (obj.GetComponent<SkillEffect>() == null)
        {
            obj.AddComponent<SkillEffect>().lifetime = 5f; // Aumentar tempo de vida para magias maiores
        }

        string path = $"Assets/Prefabs/{name}.prefab";
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(obj, path);
        Object.DestroyImmediate(obj);
        return prefab;
    }

    static SkillData CreateSkillData(string name, int id, SkillType type, bool isProjectile, float range, float aoe, float cooldown, Color c, string animTrigger, GameObject prefab)
    {
        SkillData data = ScriptableObject.CreateInstance<SkillData>();
        data.skillID = id;
        data.skillName = name;
        data.skillType = type;
        data.isProjectile = isProjectile;
        data.range = range;
        data.aoeRadius = aoe;
        data.castTime = 0.5f;
        data.cooldown = cooldown;
        data.animationTrigger = animTrigger;
        data.skillColor = c;
        data.effectPrefab = prefab;

        if (!AssetDatabase.IsValidFolder("Assets/ScriptableObjects"))
        {
            AssetDatabase.CreateFolder("Assets", "ScriptableObjects");
        }
        
        string path = $"Assets/ScriptableObjects/{name}Data.asset";
        AssetDatabase.CreateAsset(data, path);
        return data;
    }

    static void CreateUI(SkillManager sm)
    {
        GameObject canvasObj = new GameObject("Canvas");
        var canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasObj.AddComponent<CanvasScaler>();
        canvasObj.AddComponent<GraphicRaycaster>();

        GameObject eventSystem = new GameObject("EventSystem");
        eventSystem.AddComponent<EventSystem>();
        eventSystem.AddComponent<StandaloneInputModule>();

        GameObject actionBar = new GameObject("ActionBar");
        actionBar.transform.SetParent(canvasObj.transform, false);
        var rect = actionBar.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0);
        rect.anchorMax = new Vector2(0.5f, 0);
        rect.pivot = new Vector2(0.5f, 0);
        rect.anchoredPosition = new Vector2(0, 20);
        rect.sizeDelta = new Vector2(600, 60);

        var layout = actionBar.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 10;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlHeight = true;
        layout.childControlWidth = true;

        var uiManager = canvasObj.AddComponent<UIManager>();

        for (int i = 0; i < 10; i++)
        {
            string keyName = (i == 9) ? "0" : (i + 1).ToString();
            GameObject slotObj = new GameObject($"Slot_{keyName}");
            slotObj.transform.SetParent(actionBar.transform, false);
            
            var bgImage = slotObj.AddComponent<Image>();
            bgImage.color = Color.gray;
            
            var slotRect = slotObj.GetComponent<RectTransform>();
            slotRect.sizeDelta = new Vector2(50, 50);

            GameObject overlayObj = new GameObject("CooldownOverlay");
            overlayObj.transform.SetParent(slotObj.transform, false);
            var overlayImage = overlayObj.AddComponent<Image>();
            overlayImage.color = new Color(0, 0, 0, 0.7f);
            overlayImage.type = Image.Type.Filled;
            overlayImage.fillMethod = Image.FillMethod.Radial360;
            overlayImage.fillOrigin = (int)Image.Origin360.Top;
            overlayImage.fillAmount = 0;

            var overlayRect = overlayObj.GetComponent<RectTransform>();
            overlayRect.anchorMin = Vector2.zero;
            overlayRect.anchorMax = Vector2.one;
            overlayRect.sizeDelta = Vector2.zero;
            
            GameObject textObj = new GameObject("KeyText");
            textObj.transform.SetParent(slotObj.transform, false);
            var text = textObj.AddComponent<Text>();
            text.text = keyName;
            text.alignment = TextAnchor.UpperLeft;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.color = Color.white;
            var textRect = textObj.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.sizeDelta = Vector2.zero;

            uiManager.skillSlots[i] = new UIManager.SkillSlotUI()
            {
                iconImage = bgImage,
                cooldownOverlay = overlayImage
            };
        }
    }
}
