using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Unity.AI.Navigation;

/// <summary>
/// One-click builder for Milestone 3. Menu: Milestone 3 > Build Encounter Scene.
/// Copies the Milestone 1 scene, removes the gym, builds a tactical level, bakes the NavMesh,
/// and places three guards, a jump link, a sliding barrier and the encounter rules.
/// </summary>
public static class Milestone3Setup
{
    private const string Root = "Assets/Milestone3";
    private const string MatDir = Root + "/Materials";
    private const string ScenePath = "Assets/Scenes/Milestone3_Encounter.unity";

    [MenuItem("Milestone 3/Build Encounter Scene")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("[Milestone3] Stop Play mode first."); return; }

        EditorSceneManager.SaveOpenScenes();
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null) AssetDatabase.DeleteAsset(ScenePath);
        if (!AssetDatabase.CopyAsset("Assets/Scenes/Milestone1_Gym.unity", ScenePath)) { Debug.LogError("[Milestone3] Could not copy the scene."); return; }
        EditorSceneManager.OpenScene(ScenePath);

        EnsureFolder("Assets", "Milestone3");
        EnsureFolder(Root, "Materials");

        // ---- remove the gym and things that would hurt or distract ----
        foreach (string n in new[] { "Gym", "Hit Targets", "Milestone2_Dummies", "DamageZone" })
        {
            GameObject g = GameObject.Find(n);
            if (g != null) Object.DestroyImmediate(g);
        }
        foreach (var d in Object.FindObjectsByType<DamageTrigger>()) Object.DestroyImmediate(d.gameObject);
        foreach (string n in new[] { "Level", "Barrier", "Waypoints", "PlayerStart", "Goal", "Guards", "EncounterManager" })
        {
            GameObject g = GameObject.Find(n);
            if (g != null) Object.DestroyImmediate(g);
        }

        // ---- materials ----
        Material floor = AssetDatabase.LoadAssetAtPath<Material>("Assets/Milestone1/Materials/Course_Default.mat");
        Material wall = Mat("Wall", new Color(0.30f, 0.31f, 0.34f));
        Material low = Mat("LowCover", new Color(0.25f, 0.45f, 0.85f));
        Material tall = Mat("TallCover", new Color(0.18f, 0.18f, 0.24f));
        Material goalMat = Mat("Goal", new Color(0.1f, 0.95f, 0.35f));
        Material barrierMat = Mat("Barrier", new Color(0.65f, 0.1f, 0.1f));
        Material pitMat = Mat("Pit", new Color(0.05f, 0.05f, 0.05f));
        Material guardMat = Mat("Guard", Color.white);
        Material coneMat = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/ConeLine.mat");
        if (coneMat == null)
        {
            coneMat = new Material(Shader.Find("Sprites/Default"));
            AssetDatabase.CreateAsset(coneMat, MatDir + "/ConeLine.mat");
        }
        if (floor == null) floor = wall;

        // ---- level geometry (everything under "Level" is baked into the NavMesh) ----
        GameObject level = new GameObject("Level");
        // floors (top surface at y = 0)
        Box("Floor_South", level, new Vector3(0f, -0.5f, -4.875f), new Vector3(40f, 1f, 20.25f), floor);
        Box("Floor_North", level, new Vector3(0f, -0.5f, 10.875f), new Vector3(40f, 1f, 8.25f), floor);
        Box("Floor_StripWest", level, new Vector3(-14.75f, -0.5f, 6f), new Vector3(10.5f, 1f, 1.5f), floor);
        Box("Floor_StripEast", level, new Vector3(6.75f, -0.5f, 6f), new Vector3(26.5f, 1f, 1.5f), floor);
        GameObject pit = Box("Pit_Floor", level, new Vector3(-8f, -4f, 6f), new Vector3(8f, 1f, 6f), pitMat);
        var mod = pit.AddComponent<NavMeshModifier>(); mod.ignoreFromBuild = true;

        // outer walls (4 m)
        Box("Wall_N", level, new Vector3(0f, 2f, 15.3f), new Vector3(41.2f, 4f, 0.6f), wall);
        Box("Wall_S", level, new Vector3(0f, 2f, -15.3f), new Vector3(41.2f, 4f, 0.6f), wall);
        Box("Wall_E", level, new Vector3(20.3f, 2f, 0f), new Vector3(0.6f, 4f, 30f), wall);
        Box("Wall_W", level, new Vector3(-20.3f, 2f, 0f), new Vector3(0.6f, 4f, 30f), wall);

        // start room wall at z = -8 with two doorways (x -12..-8 and 8..12)
        Box("StartWall_A", level, new Vector3(-16f, 2f, -8f), new Vector3(8f, 4f, 0.6f), wall);
        Box("StartWall_B", level, new Vector3(0f, 2f, -8f), new Vector3(16f, 4f, 0.6f), wall);
        Box("StartWall_C", level, new Vector3(16f, 2f, -8f), new Vector3(8f, 4f, 0.6f), wall);

        // strip wall at z 5.25..6.75: doorways at x -9.5..-6.5 (trench) and 6..10 (barrier)
        Box("StripWall_A", level, new Vector3(-14.75f, 2f, 6f), new Vector3(10.5f, 4f, 1.5f), wall);
        Box("StripWall_B", level, new Vector3(-0.25f, 2f, 6f), new Vector3(12.5f, 4f, 1.5f), wall);
        Box("StripWall_C", level, new Vector3(15f, 2f, 6f), new Vector3(10f, 4f, 1.5f), wall);

        // low cover (1 m): hide behind it by crouching
        Box("Low_1", level, new Vector3(-14f, 0.5f, -3f), new Vector3(3f, 1f, 0.4f), low);
        Box("Low_2", level, new Vector3(-5f, 0.5f, -1.5f), new Vector3(4f, 1f, 0.4f), low);
        Box("Low_3", level, new Vector3(5f, 0.5f, -4f), new Vector3(4f, 1f, 0.4f), low);
        Box("Low_4", level, new Vector3(14f, 0.5f, 1f), new Vector3(0.4f, 1f, 4f), low);
        Box("Low_5", level, new Vector3(-12f, 0.5f, 10f), new Vector3(4f, 1f, 0.4f), low);
        Box("Low_6", level, new Vector3(12f, 0.5f, 10f), new Vector3(4f, 1f, 0.4f), low);
        // tall blockers (3 m): break line of sight fully
        Box("Tall_1", level, new Vector3(0f, 1.5f, 1.5f), new Vector3(0.6f, 3f, 5f), tall);
        Box("Tall_2", level, new Vector3(-10f, 1.5f, 2f), new Vector3(4f, 3f, 0.6f), tall);
        Box("Tall_3", level, new Vector3(10f, 1.5f, -2f), new Vector3(4f, 3f, 0.6f), tall);
        Box("Pillar", level, new Vector3(0f, 1.5f, 11f), new Vector3(1.4f, 3f, 1.4f), tall);

        // goal plate (no collider, the manager checks distance)
        GameObject goal = Box("Goal", null, new Vector3(0f, 0.05f, 13.5f), new Vector3(3f, 0.1f, 3f), goalMat);
        Object.DestroyImmediate(goal.GetComponent<Collider>());

        // sliding barrier in the east doorway
        GameObject barrier = Box("Barrier", null, new Vector3(8f, 2f, 6f), new Vector3(4f, 4f, 1.4f), barrierMat);
        var obstacle = barrier.AddComponent<NavMeshObstacle>();
        obstacle.shape = NavMeshObstacleShape.Box;
        obstacle.center = Vector3.zero;
        obstacle.size = Vector3.one;
        obstacle.carving = true;
        var sb = barrier.AddComponent<SlidingBarrier>();
        sb.openOffset = new Vector3(0f, 3.8f, 0f);

        // ---- NavMesh surface + jump link ----
        var surface = level.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.Children;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.BuildNavMesh();
        if (surface.navMeshData != null && !AssetDatabase.Contains(surface.navMeshData))
            AssetDatabase.CreateAsset(surface.navMeshData, Root + "/EncounterNavMesh.asset");

        GameObject linkGo = new GameObject("JumpLink_Trench");
        linkGo.transform.position = new Vector3(-8f, 0f, 6f);
        var link = linkGo.AddComponent<NavMeshLink>();
        link.startPoint = new Vector3(0f, 0f, -1.25f);
        link.endPoint = new Vector3(0f, 0f, 1.25f);
        link.width = 2.5f;
        link.bidirectional = true;
        link.autoUpdate = true;
        linkGo.transform.SetParent(level.transform, true);

        GameObject boot = new GameObject("NavMeshBootstrap");
        boot.AddComponent<NavMeshBootstrap>().surface = surface;
        boot.transform.SetParent(level.transform, true);

        // ---- start point, waypoints, guards ----
        GameObject start = new GameObject("PlayerStart");
        start.transform.position = new Vector3(0f, 0f, -10.5f);
        start.transform.rotation = Quaternion.identity;

        HealthSO health = AssetDatabase.LoadAssetAtPath<HealthSO>("Assets/Scripts/Lab3/PlayerHealth.asset");
        FloatVariableSO defeated = AssetDatabase.LoadAssetAtPath<FloatVariableSO>("Assets/Milestone2/Data/DefeatedCount.asset");
        GameEventSO onDefeated = AssetDatabase.LoadAssetAtPath<GameEventSO>("Assets/Milestone2/Data/OnDefeated.asset");

        GameObject wpRoot = new GameObject("Waypoints");
        GameObject guardsRoot = new GameObject("Guards");
        GuardAI g1 = MakeGuard("Guard_1", guardsRoot, wpRoot, new[] { P(-17, -6), P(-17, 3), P(-6, 3), P(-6, -6) }, guardMat, coneMat, health, defeated, onDefeated);
        GuardAI g2 = MakeGuard("Guard_2", guardsRoot, wpRoot, new[] { P(17, -6), P(17, 3), P(7, 3), P(7, -6) }, guardMat, coneMat, health, defeated, onDefeated);
        GuardAI g3 = MakeGuard("Guard_3_DoorRunner", guardsRoot, wpRoot, new[] { P(8, 2), P(8, 11) }, guardMat, coneMat, health, defeated, onDefeated);
        g3.viewDistance = 12f;

        // ---- player placement + manager + HUD message ----
        PlayerMotor motor = Object.FindAnyObjectByType<PlayerMotor>();
        if (motor != null)
        {
            var cc = motor.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            motor.transform.SetPositionAndRotation(start.transform.position, start.transform.rotation);
            if (cc != null) cc.enabled = true;
        }

        if (Camera.main != null && Camera.main.GetComponent<CameraObstructionFix>() == null)
            Camera.main.gameObject.AddComponent<CameraObstructionFix>();

        Text msg = MakeMessage();
        GameObject mgrGo = new GameObject("EncounterManager");
        var mgr = mgrGo.AddComponent<EncounterManager>();
        mgr.player = motor;
        mgr.playerHealth = health;
        mgr.startPoint = start.transform;
        mgr.goalPoint = goal.transform;
        mgr.guards = new[] { g1, g2, g3 };
        mgr.messageText = msg;

        // ---- build settings ----
        var scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        EditorBuildSettings.scenes = scenes;

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Debug.Log("[Milestone3] Encounter scene built and saved: " + ScenePath);
    }

    // ------------------------------------------------------------------ helpers
    private static Vector3 P(float x, float z) { return new Vector3(x, 0f, z); }

    private static GameObject Box(string name, GameObject parent, Vector3 pos, Vector3 scale, Material mat)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = name;
        g.transform.position = pos;
        g.transform.localScale = scale;
        if (parent != null) g.transform.SetParent(parent.transform, true);
        if (mat != null) g.GetComponent<Renderer>().sharedMaterial = mat;
        return g;
    }

    private static Material Mat(string name, Color c)
    {
        string path = MatDir + "/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.color = c;
        EditorUtility.SetDirty(m);
        return m;
    }

    private static GuardAI MakeGuard(string name, GameObject parent, GameObject wpRoot, Vector3[] pts, Material mat, Material coneMat,
        HealthSO health, FloatVariableSO defeated, GameEventSO onDefeated)
    {
        GameObject root = new GameObject(name);
        root.transform.SetParent(parent.transform, false);
        root.transform.position = pts[0];
        Vector3 look = pts[1] - pts[0]; look.y = 0f;
        root.transform.rotation = Quaternion.LookRotation(look);

        var agent = root.AddComponent<NavMeshAgent>();
        agent.radius = 0.4f; agent.height = 1.8f; agent.baseOffset = 0f;
        agent.acceleration = 14f; agent.angularSpeed = 360f; agent.stoppingDistance = 0.3f;

        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.name = "Body";
        body.transform.SetParent(root.transform, false);
        body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
        body.transform.localScale = new Vector3(0.8f, 0.9f, 0.8f);
        body.GetComponent<Renderer>().sharedMaterial = mat;
        int targetLayer = LayerMask.NameToLayer("Target");
        if (targetLayer >= 0) body.layer = targetLayer;

        GameObject visor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        visor.name = "Visor";
        visor.transform.SetParent(root.transform, false);
        visor.transform.localPosition = new Vector3(0f, 1.45f, 0.32f);
        visor.transform.localScale = new Vector3(0.55f, 0.18f, 0.2f);
        Object.DestroyImmediate(visor.GetComponent<Collider>());
        visor.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/TallCover.mat");

        // world-space label + detection meter
        GameObject cv = new GameObject("StateLabel", typeof(RectTransform));
        cv.transform.SetParent(root.transform, false);
        cv.transform.localPosition = new Vector3(0f, 2.35f, 0f);
        var canvas = cv.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        RectTransform crt = cv.GetComponent<RectTransform>();
        crt.sizeDelta = new Vector2(240f, 70f);
        crt.localScale = Vector3.one * 0.01f;

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        GameObject tgo = new GameObject("Text", typeof(RectTransform));
        tgo.transform.SetParent(cv.transform, false);
        var txt = tgo.AddComponent<Text>();
        txt.font = font; txt.fontSize = 34; txt.fontStyle = FontStyle.Bold;
        txt.alignment = TextAnchor.MiddleCenter; txt.text = "PATROL";
        txt.horizontalOverflow = HorizontalWrapMode.Overflow;
        RectTransform trt = tgo.GetComponent<RectTransform>();
        trt.anchorMin = new Vector2(0f, 0.4f); trt.anchorMax = new Vector2(1f, 1f); trt.offsetMin = trt.offsetMax = Vector2.zero;
        var outline = tgo.AddComponent<Outline>(); outline.effectColor = Color.black;

        GameObject sgo = new GameObject("Meter", typeof(RectTransform));
        sgo.transform.SetParent(cv.transform, false);
        RectTransform srt = sgo.GetComponent<RectTransform>();
        srt.anchorMin = new Vector2(0.1f, 0.1f); srt.anchorMax = new Vector2(0.9f, 0.32f); srt.offsetMin = srt.offsetMax = Vector2.zero;
        GameObject bg = new GameObject("Background", typeof(RectTransform));
        bg.transform.SetParent(sgo.transform, false);
        var bgImg = bg.AddComponent<Image>(); bgImg.color = new Color(0f, 0f, 0f, 0.7f);
        Stretch(bg.GetComponent<RectTransform>());
        GameObject fa = new GameObject("Fill Area", typeof(RectTransform));
        fa.transform.SetParent(sgo.transform, false);
        Stretch(fa.GetComponent<RectTransform>());
        GameObject fill = new GameObject("Fill", typeof(RectTransform));
        fill.transform.SetParent(fa.transform, false);
        var fillImg = fill.AddComponent<Image>(); fillImg.color = Color.yellow;
        RectTransform frt = fill.GetComponent<RectTransform>();
        frt.anchorMin = Vector2.zero; frt.anchorMax = new Vector2(0f, 1f); frt.offsetMin = frt.offsetMax = Vector2.zero;
        var slider = sgo.AddComponent<Slider>();
        slider.fillRect = frt; slider.targetGraphic = fillImg;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f; slider.maxValue = 1f; slider.value = 0f; slider.interactable = false;

        // vision cone line
        GameObject coneGo = new GameObject("VisionCone");
        coneGo.transform.SetParent(root.transform, false);
        var line = coneGo.AddComponent<LineRenderer>();
        line.sharedMaterial = coneMat;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;

        // waypoints
        GameObject wps = new GameObject(name + "_Waypoints");
        wps.transform.SetParent(wpRoot.transform, false);
        var wp = new Transform[pts.Length];
        for (int i = 0; i < pts.Length; i++)
        {
            GameObject w = new GameObject("WP_" + i);
            w.transform.SetParent(wps.transform, false);
            w.transform.position = pts[i];
            wp[i] = w.transform;
        }

        var ai = root.AddComponent<GuardAI>();
        ai.waypoints = wp;
        ai.playerHealth = health;
        ai.defeatedCount = defeated;
        ai.onDefeated = onDefeated;
        ai.bodyRenderer = body.GetComponent<Renderer>();
        ai.stateLabel = txt;
        ai.detectionMeter = slider;
        ai.labelRoot = cv.transform;
        ai.coneLine = line;
        ai.coneMaterial = coneMat;
        // sight is blocked by everything except triggers; the player is handled in code
        ai.sightBlockers = ~0;
        return ai;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    private static Text MakeMessage()
    {
        GameObject hud = GameObject.Find("HUD Canvas");
        if (hud == null)
        {
            hud = new GameObject("HUD Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            hud.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        }
        GameObject go = new GameObject("EncounterMessage", typeof(RectTransform));
        go.transform.SetParent(hud.transform, false);
        var t = go.AddComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = 34; t.fontStyle = FontStyle.Bold; t.alignment = TextAnchor.UpperCenter; t.color = Color.white;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        var o = go.AddComponent<Outline>(); o.effectColor = Color.black;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.15f, 0.8f); rt.anchorMax = new Vector2(0.85f, 0.98f); rt.offsetMin = rt.offsetMax = Vector2.zero;
        t.text = "";
        return t;
    }

    private static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
    }
}
