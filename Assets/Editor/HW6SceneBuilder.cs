using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

// 選單 Tools > Build HW6 Scene：自動建立場景、Prefab、Tag 與 UI
public static class HW6SceneBuilder
{
    [MenuItem("Tools/Build HW6 Scene")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        foreach (string folder in new[] { "Materials", "Prefabs", "Scenes" })
            if (!AssetDatabase.IsValidFolder("Assets/" + folder))
                AssetDatabase.CreateFolder("Assets", folder);
        InternalEditorUtility.AddTag("Apple");
        InternalEditorUtility.AddTag("Bomb");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);

        Material light = Mat("TileLight", new Color(0.55f, 0.8f, 0.45f));
        Material dark = Mat("TileDark", new Color(0.3f, 0.6f, 0.3f));
        Material wood = Mat("Wood", new Color(0.6f, 0.4f, 0.2f));
        Material red = Mat("Red", new Color(0.85f, 0.1f, 0.1f));
        Material black = Mat("Black", new Color(0.08f, 0.08f, 0.08f));
        Material yellow = Mat("Yellow", new Color(1f, 0.75f, 0.1f));

        // 3x3 舞台
        Transform stage = new GameObject("Stage").transform;
        for (int x = -1; x <= 1; x++)
            for (int z = -1; z <= 1; z++)
                Part(PrimitiveType.Cube, "Tile", stage, new Vector3(x, -0.1f, z),
                     new Vector3(0.96f, 0.2f, 0.96f), (x + z) % 2 == 0 ? light : dark);

        // 相機
        var camObj = new GameObject("Main Camera") { tag = "MainCamera" };
        var cam = camObj.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.6f, 0.8f, 1f);
        camObj.AddComponent<AudioListener>();
        camObj.transform.SetPositionAndRotation(new Vector3(0, 8, -7), Quaternion.Euler(42, 0, 0));

        // Directional Light + 陰影
        var sun = new GameObject("Directional Light").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(60, -30, 0);

        // 導演與產生器
        var director = new GameObject("GameDirector").AddComponent<GameDirector>();
        var factory = new GameObject("ItemFactory").AddComponent<ItemFactory>();

        // 籃子
        var basket = new GameObject("Basket");
        Transform b = basket.transform;
        Part(PrimitiveType.Cube, "Bottom", b, new Vector3(0, 0.05f, 0), new Vector3(0.8f, 0.1f, 0.8f), wood);
        Part(PrimitiveType.Cube, "Front", b, new Vector3(0, 0.25f, -0.37f), new Vector3(0.8f, 0.4f, 0.06f), wood);
        Part(PrimitiveType.Cube, "Back", b, new Vector3(0, 0.25f, 0.37f), new Vector3(0.8f, 0.4f, 0.06f), wood);
        Part(PrimitiveType.Cube, "Left", b, new Vector3(-0.37f, 0.25f, 0), new Vector3(0.06f, 0.4f, 0.8f), wood);
        Part(PrimitiveType.Cube, "Right", b, new Vector3(0.37f, 0.25f, 0), new Vector3(0.06f, 0.4f, 0.8f), wood);
        var box = basket.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.center = new Vector3(0, 0.3f, 0);
        box.size = new Vector3(0.8f, 0.4f, 0.8f);
        Kinematic(basket);
        basket.AddComponent<BasketController>().director = director;

        // 掉落物 Prefab
        var apple = Item("Apple", red);
        Part(PrimitiveType.Cylinder, "Stem", apple.transform, new Vector3(0, 0.3f, 0), new Vector3(0.06f, 0.08f, 0.06f), wood);
        factory.applePrefab = SavePrefab(apple);

        var bomb = Item("Bomb", black);
        Part(PrimitiveType.Cylinder, "Cap", bomb.transform, new Vector3(0, 0.27f, 0), new Vector3(0.18f, 0.05f, 0.18f), black);
        Part(PrimitiveType.Sphere, "Spark", bomb.transform, new Vector3(0, 0.38f, 0), Vector3.one * 0.12f, yellow);
        factory.bombPrefab = SavePrefab(bomb);

        // UI
        var canvasObj = new GameObject("Canvas");
        canvasObj.AddComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        director.factory = factory;
        director.scoreText = Label(canvasObj.transform, "ScoreText", new Vector2(0, 1), new Vector2(40, -30), TextAnchor.UpperLeft, 60);
        director.timerText = Label(canvasObj.transform, "TimerText", new Vector2(1, 1), new Vector2(-40, -30), TextAnchor.UpperRight, 60);
        director.messageText = Label(canvasObj.transform, "MessageText", new Vector2(0.5f, 0.5f), Vector2.zero, TextAnchor.MiddleCenter, 90);

        const string path = "Assets/Scenes/HW6.unity";
        EditorSceneManager.SaveScene(scene, path);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(path, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("HW6 場景建立完成，按 Play 開始遊戲");
    }

    static Material Mat(string name, Color color)
    {
        string path = "Assets/Materials/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) return mat;
        var pipeline = GraphicsSettings.currentRenderPipeline;
        mat = new Material(pipeline != null ? pipeline.defaultShader : Shader.Find("Standard"));
        mat.color = color;
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    // 只負責外觀的零件（移除 Collider）
    static GameObject Part(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static void Kinematic(GameObject go)
    {
        var body = go.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
    }

    static GameObject Item(string name, Material mat)
    {
        var root = new GameObject(name) { tag = name };
        Part(PrimitiveType.Sphere, "Body", root.transform, Vector3.zero, Vector3.one * 0.5f, mat);
        root.AddComponent<SphereCollider>().radius = 0.25f;
        Kinematic(root);
        root.AddComponent<FallingItem>();
        return root;
    }

    static GameObject SavePrefab(GameObject go)
    {
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, "Assets/Prefabs/" + go.name + ".prefab");
        Object.DestroyImmediate(go);
        return prefab;
    }

    static Text Label(Transform parent, string name, Vector2 anchor, Vector2 pos, TextAnchor align, int size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var text = go.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = size;
        text.alignment = align;
        text.color = Color.black;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        var rect = text.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        rect.anchoredPosition = pos;
        rect.sizeDelta = new Vector2(600, 120);
        return text;
    }
}
