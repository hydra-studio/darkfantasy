using UnityEngine;
using UnityEditor;

public static class ProceduralBuilder
{
    public static GameObject CreateMagePrefab()
    {
        // Base Body (used for collision and NavMeshAgent)
        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.name = "MagePlayer";
        body.transform.position = new Vector3(0, 1, 0);

        // Remove the default capsule renderer so only the FBX is visible
        Object.DestroyImmediate(body.GetComponent<MeshRenderer>());
        Object.DestroyImmediate(body.GetComponent<MeshFilter>());

        // Load FBX
        GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Wizard/FBX/Characters/Wizard.fbx");
        if (fbxAsset == null)
        {
            // O usuário deletou a pasta Wizard. Vamos usar o Dummy fornecido pelo pacote do Kevin Iglesias!
            fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Kevin Iglesias/Human Animations/Unity Demo Scenes/Human Spellcasting Animations/Prefabs/HumanM_Dummy_Purple.prefab");
            
            if (fbxAsset == null) 
            {
                Debug.LogError("Nem o Wizard nem o Dummy foram encontrados. Certifique-se de que o pacote do Kevin Iglesias está importado.");
                return body;
            }
        }

        GameObject visual = GameObject.Instantiate(fbxAsset, body.transform);
        visual.name = "Visuals";
        
        // Ajustar Escala e Posição: 
        // Como o NavMeshAgent alinha o root (y=0) com o chão, o visual deve ficar em y=0 para os pés tocarem o chão.
        visual.transform.localScale = new Vector3(1.6f, 1.6f, 1.6f);
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localRotation = Quaternion.identity;

        // Ajustar o colisor para não afundar junto! (O centro da cápsula deve ser 1)
        CapsuleCollider col = body.GetComponent<CapsuleCollider>();
        if (col != null) col.center = new Vector3(0, 1, 0);

        // Create URP Material para corrigir o Magenta
        if (!AssetDatabase.IsValidFolder("Assets/Materials"))
        {
            AssetDatabase.CreateFolder("Assets", "Materials");
        }

        Material mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/DarkMageMat.mat");
        if (mat == null)
        {
            mat = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(mat, "Assets/Materials/DarkMageMat.mat");
        }

        mat.shader = Shader.Find("Standard");
        mat.SetColor("_Color", new Color(0.15f, 0.1f, 0.25f));
        mat.SetFloat("_Glossiness", 0.2f);
        EditorUtility.SetDirty(mat);

        // Apply material to all renderers in the FBX
        Renderer[] renderers = visual.GetComponentsInChildren<Renderer>();
        foreach (var r in renderers)
        {
            r.sharedMaterial = mat;
        }

        // We can add the procedural wobble animation components if needed,
        // but that is handled by PlayerMovement.cs which searches for "Visuals".
        // Since we named this "Visuals", the existing wobble logic will automatically apply to this 3D model!
        
        // Setup Animator
        Animator animator = visual.GetComponent<Animator>();
        if (animator != null)
        {
            var controller = CreateWizardAnimatorController();
            animator.runtimeAnimatorController = controller;
        }

        return body;
    }

    private static UnityEditor.Animations.AnimatorController CreateWizardAnimatorController()
    {
        string path = "Assets/WizardAnimator.controller";
        var controller = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(path);
        if (controller != null) 
        {
            AssetDatabase.DeleteAsset(path);
        }

        controller = UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPath(path);
        var rootStateMachine = controller.layers[0].stateMachine;

        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("CastDirect", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("CastOmni", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("CastCall", AnimatorControllerParameterType.Trigger);

        var idleClip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Kevin Iglesias/Human Animations/Animations/Male/Idles/HumanM@Idle01.fbx");
        var runClip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Kevin Iglesias/Human Animations/Animations/Male/Movement/Run/HumanM@Run01_Forward.fbx");
        var castDirectClip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Kevin Iglesias/Human Animations/Animations/Male/Combat/Spellcasting/MagicAttacks/Directional/HumanM@MagicAttackDirect1H01_R.fbx");
        var castOmniClip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Kevin Iglesias/Human Animations/Animations/Male/Combat/Spellcasting/MagicAttacks/Omnidirectional/HumanM@MagicAttackOmni01.fbx");
        var castCallClip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Kevin Iglesias/Human Animations/Animations/Male/Combat/Spellcasting/MagicAttacks/Call/HumanM@MagicAttackCall1H01_L.fbx");

        var idleState = rootStateMachine.AddState("Idle");
        idleState.motion = idleClip;

        var runState = rootStateMachine.AddState("Run");
        runState.motion = runClip;

        var castDirectState = rootStateMachine.AddState("CastDirect");
        castDirectState.motion = castDirectClip;

        var castOmniState = rootStateMachine.AddState("CastOmni");
        castOmniState.motion = castOmniClip;

        var castCallState = rootStateMachine.AddState("CastCall");
        castCallState.motion = castCallClip;

        // Transitions
        var idleToRun = idleState.AddTransition(runState);
        idleToRun.AddCondition(UnityEditor.Animations.AnimatorConditionMode.Greater, 0.1f, "Speed");
        idleToRun.duration = 0.1f;

        var runToIdle = runState.AddTransition(idleState);
        runToIdle.AddCondition(UnityEditor.Animations.AnimatorConditionMode.Less, 0.1f, "Speed");
        runToIdle.duration = 0.1f;

        // Any -> Direct
        var anyToDirect = rootStateMachine.AddAnyStateTransition(castDirectState);
        anyToDirect.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0, "CastDirect");
        anyToDirect.duration = 0.1f;
        var directToIdle = castDirectState.AddTransition(idleState);
        directToIdle.hasExitTime = true; directToIdle.exitTime = 0.9f; directToIdle.duration = 0.1f;

        // Any -> Omni
        var anyToOmni = rootStateMachine.AddAnyStateTransition(castOmniState);
        anyToOmni.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0, "CastOmni");
        anyToOmni.duration = 0.1f;
        var omniToIdle = castOmniState.AddTransition(idleState);
        omniToIdle.hasExitTime = true; omniToIdle.exitTime = 0.9f; omniToIdle.duration = 0.1f;

        // Any -> Call
        var anyToCall = rootStateMachine.AddAnyStateTransition(castCallState);
        anyToCall.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0, "CastCall");
        anyToCall.duration = 0.1f;
        var callToIdle = castCallState.AddTransition(idleState);
        callToIdle.hasExitTime = true; callToIdle.exitTime = 0.9f; callToIdle.duration = 0.1f;

        return controller;
    }

}
