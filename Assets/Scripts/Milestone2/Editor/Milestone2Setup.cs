using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// One-click setup for Milestone 2. Menu: Milestone 2 > Set Up Hero Mechanic.
/// Creates the ScriptableObject assets, adds the SpellCaster to the player, places practice
/// dummies in front of the player, and builds the HUD. Safe to run again: it rebuilds its own objects.
/// </summary>
public static class Milestone2Setup
{
    private const string Root = "Assets/Milestone2";
    private const string DataDir = Root + "/Data";
    private const string MatDir = Root + "/Materials";

    [MenuItem("Milestone 2/Set Up Hero Mechanic")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("[Milestone2] Stop Play mode first, then run the setup again.");
            return;
        }

        PlayerMotor motor = Object.FindAnyObjectByType<PlayerMotor>();
        if (motor == null)
        {
            Debug.LogError("[Milestone2] Could not find the player (PlayerMotor). Open Assets/Scenes/Milestone1_Gym first.");
            return;
        }

        int targetLayer = LayerMask.NameToLayer("Target");
        if (targetLayer < 0)
        {
            Debug.LogError("[Milestone2] Add a layer called 'Target' (Project Settings > Tags and Layers), then run again.");
            return;
        }

        EnsureFolder("Assets", "Milestone2");
        EnsureFolder(Root, "Data");
        EnsureFolder(Root, "Materials");

        // ---- ScriptableObject assets ----
        SpellSO spell = GetOrCreate<SpellSO>(DataDir + "/ArcaneBurst.asset");
        FloatVariableSO energy = MakeFloat("PlayerEnergy", 100f);
        FloatVariableSO maxEnergy = MakeFloat("MaxEnergy", 100f);
        FloatVariableSO cooldownFill = MakeFloat("CooldownFill", 1f);
        FloatVariableSO comboCount = MakeFloat("ComboCount", 0f);
        FloatVariableSO defeatedCount = MakeFloat("DefeatedCount", 0f);
        GameEventSO onEnergy = GetOrCreate<GameEventSO>(DataDir + "/OnEnergyChanged.asset");
        GameEventSO onCooldown = GetOrCreate<GameEventSO>(DataDir + "/OnCooldownChanged.asset");
        GameEventSO onCombo = GetOrCreate<GameEventSO>(DataDir + "/OnComboChanged.asset");
        GameEventSO onCast = GetOrCreate<GameEventSO>(DataDir + "/OnSpellCast.asset");
        GameEventSO onDefeated = GetOrCreate<GameEventSO>(DataDir + "/OnDefeated.asset");

        // ---- Materials ----
        Material dummyMat = GetOrCreateDummyMaterial();
        Material burstMat = GetOrCreateBurstMaterial();

        // ---- Remove anything this setup made last time ----
        DestroyIfExists("Milestone2_Dummies");
        DestroyIfExists("Milestone2_HUD");

        // ---- Spell caster on the player ----
        SpellCaster caster = motor.GetComponent<SpellCaster>();
        if (caster == null) caster = motor.gameObject.AddComponent<SpellCaster>();
        caster.spell = spell;
        caster.energy = energy; caster.maxEnergy = maxEnergy; caster.cooldownFill = cooldownFill;
        caster.comboCount = comboCount; caster.defeatedCount = defeatedCount;
        caster.onEnergyChanged = onEnergy; caster.onCooldownChanged = onCooldown;
        caster.onComboChanged = onCombo; caster.onSpellCast = onCast;
        caster.targetLayer = 1 << targetLayer;
        caster.burstMaterial = burstMat;
        EditorUtility.SetDirty(caster);

        // ---- Practice dummies ----
        GameObject dummies = new GameObject("Milestone2_Dummies");
        Transform p = motor.transform;
        Vector3 basePos = p.position + p.forward * 7f;
        for (int i = 0; i < 5; i++)
        {
            GameObject d = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            d.name = "SpellDummy_" + i;
            d.transform.SetParent(dummies.transform, true);
            Vector3 pos = basePos + p.right * ((i - 2) * 1.8f);
            pos.y = p.position.y + 1f;
            d.transform.position = pos;
            d.layer = targetLayer;
            d.GetComponent<Renderer>().sharedMaterial = dummyMat;
            TargetDummy td = d.AddComponent<TargetDummy>();
            td.defeatedCount = defeatedCount;
            td.onDefeated = onDefeated;
        }

        // ---- HUD ----
        BuildHud(spell, energy, maxEnergy, cooldownFill, comboCount, defeatedCount, onEnergy, onCooldown, onCombo, onDefeated);

        AssetDatabase.SaveAssets();
        Scene scene = SceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!string.IsNullOrEmpty(scene.path)) EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = motor.gameObject;
        Debug.Log("[Milestone2] Setup done. Press Play, then Right Mouse / E / gamepad West to cast Arcane Burst at the dummies.");
    }

    // ---------------------------------------------------------------- HUD
    private static void BuildHud(SpellSO spell, FloatVariableSO energy, FloatVariableSO maxEnergy,
        FloatVariableSO cooldownFill, FloatVariableSO comboCount, FloatVariableSO defeatedCount,
        GameEventSO onEnergy, GameEventSO onCooldown, GameEventSO onCombo, GameEventSO onDefeated)
    {
        GameObject root = new GameObject("Milestone2_HUD", typeof(Canvas), typeof(CanvasScaler), typeof(SpellHUD));
        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        DefaultControls.Resources res = new DefaultControls.Resources();
        res.standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        res.background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
        res.knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

        Slider energySlider = MakeSlider(root.transform, res, "EnergyBar", new Vector2(40f, 90f), new Color(0.3f, 0.7f, 1f));
        Slider cooldownSlider = MakeSlider(root.transform, res, "CooldownBar", new Vector2(40f, 55f), new Color(1f, 0.75f, 0.2f));
        MakeText(root.transform, "EnergyLabel", new Vector2(0f, 0f), new Vector2(415f, 90f), TextAnchor.MiddleLeft, 22).text = "Energy";
        MakeText(root.transform, "CooldownLabel", new Vector2(0f, 0f), new Vector2(415f, 55f), TextAnchor.MiddleLeft, 22).text = spell.spellName;
        Text combo = MakeText(root.transform, "ComboText", new Vector2(1f, 1f), new Vector2(-40f, -40f), TextAnchor.UpperRight, 44);
        Text defeated = MakeText(root.transform, "DefeatedText", new Vector2(1f, 1f), new Vector2(-40f, -100f), TextAnchor.UpperRight, 28);

        SpellHUD hud = root.GetComponent<SpellHUD>();
        hud.energy = energy; hud.maxEnergy = maxEnergy; hud.cooldownFill = cooldownFill;
        hud.comboCount = comboCount; hud.defeatedCount = defeatedCount;
        hud.onEnergyChanged = onEnergy; hud.onCooldownChanged = onCooldown;
        hud.onComboChanged = onCombo; hud.onDefeated = onDefeated;
        hud.energySlider = energySlider; hud.cooldownSlider = cooldownSlider;
        hud.comboText = combo; hud.defeatedText = defeated;
        EditorUtility.SetDirty(hud);
    }

    private static Slider MakeSlider(Transform parent, DefaultControls.Resources res, string name, Vector2 pos, Color fill)
    {
        GameObject go = DefaultControls.CreateSlider(res);
        go.name = name;
        go.transform.SetParent(parent, false);
        Slider s = go.GetComponent<Slider>();
        s.handleRect = null;
        Transform handleArea = go.transform.Find("Handle Slide Area");
        if (handleArea != null) Object.DestroyImmediate(handleArea.gameObject);
        s.interactable = false;      // read-only output, the player never drags it
        s.minValue = 0f;
        s.maxValue = 1f;
        s.value = 1f;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 0f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(360f, 22f);
        if (s.fillRect != null) s.fillRect.GetComponent<Image>().color = fill;
        return s;
    }

    private static Text MakeText(Transform parent, string name, Vector2 anchor, Vector2 pos, TextAnchor align, int size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        Text t = go.GetComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = size;
        t.alignment = align;
        t.color = Color.white;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        go.AddComponent<Shadow>();
        RectTransform rt = t.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(300f, 40f);
        return t;
    }

    // ---------------------------------------------------------------- helpers
    private static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
    }

    private static T GetOrCreate<T>(string path) where T : ScriptableObject
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset != null) return asset;
        asset = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }

    private static FloatVariableSO MakeFloat(string name, float initial)
    {
        string path = DataDir + "/" + name + ".asset";
        FloatVariableSO existing = AssetDatabase.LoadAssetAtPath<FloatVariableSO>(path);
        if (existing != null) return existing;
        FloatVariableSO v = ScriptableObject.CreateInstance<FloatVariableSO>();
        v.initialValue = initial;
        v.value = initial;
        AssetDatabase.CreateAsset(v, path);
        return v;
    }

    private static Material GetOrCreateDummyMaterial()
    {
        string path = MatDir + "/SpellDummy.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        Shader sh = Shader.Find("Universal Render Pipeline/Lit");
        m = new Material(sh);
        m.SetColor("_BaseColor", new Color(0.9f, 0.4f, 0.2f, 1f));
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    private static Material GetOrCreateBurstMaterial()
    {
        string path = MatDir + "/SpellBurst.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;

        Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        m = new Material(sh);
        SetFloat(m, "_Surface", 1f);                 // transparent
        SetFloat(m, "_Blend", 2f);                   // additive
        SetFloat(m, "_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        SetFloat(m, "_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
        SetFloat(m, "_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
        SetFloat(m, "_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
        SetFloat(m, "_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.SetOverrideTag("RenderType", "Transparent");
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
        Texture2D soft = AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd");
        if (soft != null && m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", soft);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    private static void SetFloat(Material m, string prop, float v)
    {
        if (m.HasProperty(prop)) m.SetFloat(prop, v);
    }

    private static void DestroyIfExists(string objectName)
    {
        GameObject go = GameObject.Find(objectName);
        while (go != null)
        {
            Object.DestroyImmediate(go);
            go = GameObject.Find(objectName);
        }
    }
}
