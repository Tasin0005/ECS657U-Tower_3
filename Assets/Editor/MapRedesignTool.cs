#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// Rebuilds only the Map object in the open scene so UI and manager scripts stay untouched
public static class MapRedesignTool
{
    [MenuItem("Tools/Tower Defence/Rebuild Spiral Map In Open Scene")]
    public static void RebuildMapInOpenScene()
    {
        bool confirmed = EditorUtility.DisplayDialog(
            "Rebuild map?",
            "This replaces ONLY the Map object in the open scene and updates WaveManager routes. Save the scene first.",
            "Rebuild", "Cancel");

        if (!confirmed)
            return;

        MakeFolder("Materials");

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Rebuild Spiral Map");
        int undoGroup = Undo.GetCurrentGroup();

        GameObject oldMap = GameObject.Find("Map");
        if (oldMap != null)
            Undo.DestroyObjectImmediate(oldMap);
        else
            Debug.LogWarning("MapRedesignTool: no active Map object found in the open scene.");

        // Built in Unity materials
        Material grass = MakeMaterial("GrassBoard", new Color(0.28f, 0.47f, 0.25f), 0.06f);
        Material frame = MakeMaterial("MapFrame", new Color(0.27f, 0.24f, 0.21f), 0.10f);
        Material pathBorder = MakeMaterial("PathBorder", new Color(0.55f, 0.41f, 0.26f), 0.08f);
        Material path = MakeMaterial("PathSurface", new Color(0.80f, 0.66f, 0.46f), 0.08f);
        Material padBase = MakeMaterial("PadBase", new Color(0.42f, 0.47f, 0.54f), 0.15f);
        Material padTop = MakeEmissiveMaterial("PadGlow", new Color(0.16f, 0.78f, 0.96f), 0.25f, new Color(0.08f, 0.45f, 0.65f));
        Material stone = MakeMaterial("FortressStone", new Color(0.47f, 0.52f, 0.60f), 0.12f);
        Material darkStone = MakeMaterial("FortressTrim", new Color(0.30f, 0.34f, 0.41f), 0.15f);
        Material gold = MakeEmissiveMaterial("CrystalGold", new Color(1.00f, 0.78f, 0.20f), 0.60f, new Color(0.55f, 0.38f, 0.05f));
        Material portalStone = MakeMaterial("PortalStone", new Color(0.25f, 0.23f, 0.30f), 0.15f);
        Material portalGlow = MakeEmissiveMaterial("PortalGlow", new Color(0.62f, 0.26f, 0.88f), 0.30f, new Color(0.40f, 0.10f, 0.65f));

        GameObject map = new GameObject("Map");
        Undo.RegisterCreatedObjectUndo(map, "Create Map");

        // Flat ground and map border
        MakeCube("GrassBoard", new Vector3(0f, -0.10f, 0f), new Vector3(40f, 0.2f, 40f), grass, map.transform, false, false);

        GameObject frameGroup = new GameObject("MapFrame");
        frameGroup.transform.SetParent(map.transform);
        MakeCube("BorderNorth", new Vector3(0f, 0.04f, 20.3f), new Vector3(41.2f, 0.28f, 0.6f), frame, frameGroup.transform, false, true);
        MakeCube("BorderSouth", new Vector3(0f, 0.04f, -20.3f), new Vector3(41.2f, 0.28f, 0.6f), frame, frameGroup.transform, false, true);
        MakeCube("BorderWest", new Vector3(-20.3f, 0.04f, 0f), new Vector3(0.6f, 0.28f, 40.0f), frame, frameGroup.transform, false, true);
        MakeCube("BorderEast", new Vector3(20.3f, 0.04f, 0f), new Vector3(0.6f, 0.28f, 40.0f), frame, frameGroup.transform, false, true);

        // Symmetrical double spiral coordinates from spawn to fortress
        int[,] leftCorners = {
            { 0,  5 }, { 34,  5 }, { 34, 28 }, { 11, 28 }, { 11, 19 }, { 17, 19 }
        };
        int[,] rightCorners = {
            { 39, 34 }, { 5, 34 }, { 5, 11 }, { 28, 11 }, { 28, 20 }, { 22, 20 }
        };

        GameObject pathGroup = new GameObject("PathSegments");
        pathGroup.transform.SetParent(map.transform);
        MakeRoad("LeftRoad", leftCorners, path, pathBorder, pathGroup.transform, 0);
        MakeRoad("RightRoad", rightCorners, path, pathBorder, pathGroup.transform, 10);

        MakeFortress(map.transform, stone, darkStone, gold);

        // Spawn archs and placement pads
        GameObject markers = new GameObject("Markers");
        markers.transform.SetParent(map.transform);

        GameObject spawnGroup = new GameObject("SpawnPoints");
        spawnGroup.transform.SetParent(markers.transform);
        MakeSpawnArch("SpawnA", TilePosition(0, 5, 0f), portalStone, portalGlow, spawnGroup.transform);
        MakeSpawnArch("SpawnB", TilePosition(39, 34, 0f), portalStone, portalGlow, spawnGroup.transform);

        GameObject padGroup = new GameObject("WizardPlacementPads");
        padGroup.transform.SetParent(markers.transform);
        int[,] padPositions = {
            {  3,  8 }, { 14,  8 }, { 25,  8 },
            { 31, 15 }, { 14, 15 }, { 14, 24 },
            { 36, 31 }, { 25, 31 }, { 14, 31 },
            {  8, 24 }, { 25, 24 }, { 25, 15 }
        };

        for (int i = 0; i < padPositions.GetLength(0); i++)
        {
            Vector3 padPos = TilePosition(padPositions[i, 0], padPositions[i, 1], 0.11f);
            GameObject padRoot = MakeCube(
                "Pad_" + (i + 1),
                padPos,
                new Vector3(1.15f, 0.22f, 1.15f),
                padBase,
                padGroup.transform,
                true,
                true);

            // Add a glowing plate on top of the pad to indicate placement area
            GameObject glowPlate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            glowPlate.name = "GlowPlate";
            glowPlate.transform.SetParent(padRoot.transform, false);
            glowPlate.transform.localPosition = new Vector3(0f, 0.48f, 0f);
            glowPlate.transform.localScale = new Vector3(0.68f, 0.12f, 0.68f);
            Renderer glowRenderer = glowPlate.GetComponent<Renderer>();
            glowRenderer.sharedMaterial = padTop;
            glowRenderer.shadowCastingMode = ShadowCastingMode.Off;
            Object.DestroyImmediate(glowPlate.GetComponent<Collider>());
        }

        // Waypoints for WaveManager
        GameObject routes = new GameObject("Routes");
        routes.transform.SetParent(map.transform);
        Transform leftRoute = MakeWaypoints("LeftRoute", leftCorners, routes.transform);
        Transform rightRoute = MakeWaypoints("RightRoute", rightCorners, routes.transform);

        WaveManager wm = Object.FindFirstObjectByType<WaveManager>(FindObjectsInactive.Include);
        if (wm != null)
        {
            Undo.RecordObject(wm, "Update WaveManager Routes");
            wm.leftRoute = leftRoute;
            wm.rightRoute = rightRoute;
            EditorUtility.SetDirty(wm);
        }
        else
        {
            Debug.LogWarning("MapRedesignTool: WaveManager not found. Assign LeftRoute and RightRoute manually.");
        }

        UpdateLight();

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();

        EditorUtility.DisplayDialog(
            "Done",
            "Map rebuilt and WaveManager routes updated. Press Play to test, Ctrl+Z to undo, or Ctrl+S to save.",
            "OK");
    }

    private static Vector3 TilePosition(int col, int row, float height)
    {
        return new Vector3(col - 19.5f, height, 19.5f - row);
    }

    private static void MakeRoad(string prefix, int[,] corners, Material surfaceMat, Material borderMat, Transform parent, int offsetIndex)
    {
        for (int i = 0; i < corners.GetLength(0) - 1; i++)
        {
            int minCol = Mathf.Min(corners[i, 0], corners[i + 1, 0]);
            int maxCol = Mathf.Max(corners[i, 0], corners[i + 1, 0]);
            int minRow = Mathf.Min(corners[i, 1], corners[i + 1, 1]);
            int maxRow = Mathf.Max(corners[i, 1], corners[i + 1, 1]);

            float widthX = (maxCol - minCol) + 1f;
            float lengthZ = (maxRow - minRow) + 1f;
            float centerX = ((minCol + maxCol) * 0.5f) - 19.5f;
            float centerZ = 19.5f - ((minRow + maxRow) * 0.5f);
            float heightStep = (offsetIndex + i) * 0.0004f;

            MakeCube(
                prefix + "_Border_" + i,
                new Vector3(centerX, 0.01f + heightStep, centerZ),
                new Vector3(widthX + 0.34f, 0.04f, lengthZ + 0.34f),
                borderMat,
                parent,
                false,
                false);

            MakeCube(
                prefix + "_Surface_" + i,
                new Vector3(centerX, 0.03f + heightStep, centerZ),
                new Vector3(widthX, 0.06f, lengthZ),
                surfaceMat,
                parent,
                false,
                false);
        }
    }

    private static void MakeFortress(Transform parent, Material stone, Material trim, Material gold)
    {
        GameObject fortress = new GameObject("Fortress");
        fortress.transform.SetParent(parent);

        MakeCube("FortressPlinth", new Vector3(0f, 0.25f, 0f), new Vector3(4.5f, 0.5f, 4.5f), trim, fortress.transform, false, true);
        MakeCube("FortressBase", new Vector3(0f, 1.35f, 0f), new Vector3(4.0f, 2.2f, 4.0f), stone, fortress.transform, false, true);
        MakeCube("FortressCrown", new Vector3(0f, 2.55f, 0f), new Vector3(3.4f, 0.35f, 3.4f), trim, fortress.transform, false, true);

        MakeCube("GateLeft", new Vector3(-2.02f, 0.85f, 0.5f), new Vector3(0.18f, 1.4f, 1.1f), trim, fortress.transform, false, false);
        MakeCube("GateRight", new Vector3(2.02f, 0.85f, -0.5f), new Vector3(0.18f, 1.4f, 1.1f), trim, fortress.transform, false, false);

        for (int x = -1; x <= 1; x += 2)
        {
            for (int z = -1; z <= 1; z += 2)
            {
                MakeCube("Tower", new Vector3(x * 1.75f, 2.1f, z * 1.75f), new Vector3(0.95f, 4.2f, 0.95f), stone, fortress.transform, false, true);
                MakeCube("TowerCap", new Vector3(x * 1.75f, 4.35f, z * 1.75f), new Vector3(1.15f, 0.32f, 1.15f), trim, fortress.transform, false, true);
            }
        }

        MakeCube("CrystalPedestal", new Vector3(0f, 2.85f, 0f), new Vector3(1.4f, 0.35f, 1.4f), stone, fortress.transform, false, true);
        GameObject crystal = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        crystal.name = "GoldenCrystal";
        crystal.transform.SetParent(fortress.transform);
        crystal.transform.position = new Vector3(0f, 3.55f, 0f);
        crystal.transform.localScale = new Vector3(1.15f, 1.35f, 1.15f);
        crystal.GetComponent<Renderer>().sharedMaterial = gold;
        Object.DestroyImmediate(crystal.GetComponent<Collider>());
    }

    private static void MakeSpawnArch(string name, Vector3 basePos, Material stone, Material glow, Transform parent)
    {
        GameObject portal = new GameObject(name);
        portal.transform.SetParent(parent);
        portal.transform.position = basePos;

        MakeCube("PortalBase", basePos + new Vector3(0f, 0.08f, 0f), new Vector3(1.0f, 0.16f, 1.5f), stone, portal.transform, false, true);
        MakeCube("PillarNorth", basePos + new Vector3(0f, 0.85f, 0.62f), new Vector3(0.45f, 1.5f, 0.35f), stone, portal.transform, false, true);
        MakeCube("PillarSouth", basePos + new Vector3(0f, 0.85f, -0.62f), new Vector3(0.45f, 1.5f, 0.35f), stone, portal.transform, false, true);
        MakeCube("PortalTop", basePos + new Vector3(0f, 1.72f, 0f), new Vector3(0.55f, 0.35f, 1.7f), stone, portal.transform, false, true);
        MakeCube("PortalEnergy", basePos + new Vector3(0f, 0.85f, 0f), new Vector3(0.22f, 1.35f, 0.95f), glow, portal.transform, false, false);
    }

    private static Transform MakeWaypoints(string routeName, int[,] corners, Transform parent)
    {
        GameObject route = new GameObject(routeName);
        route.transform.SetParent(parent);

        for (int i = 0; i < corners.GetLength(0); i++)
        {
            GameObject point = new GameObject("WP_" + i.ToString("00"));
            point.transform.SetParent(route.transform);
            point.transform.position = TilePosition(corners[i, 0], corners[i, 1], 0f);
        }

        return route.transform;
    }

    private static GameObject MakeCube(string name, Vector3 position, Vector3 size, Material material, Transform parent, bool keepCollider, bool castShadows)
    {
        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = name;
        cube.transform.SetParent(parent);
        cube.transform.position = position;
        cube.transform.localScale = size;

        Renderer renderer = cube.GetComponent<Renderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;

        if (!keepCollider)
            Object.DestroyImmediate(cube.GetComponent<Collider>());

        return cube;
    }

    private static Material MakeMaterial(string name, Color colour, float smoothness)
    {
        string file = "Assets/Materials/" + name + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(file);

        if (mat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                shader = Shader.Find("Standard");

            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, file);
        }

        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", colour);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", colour);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);

        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material MakeEmissiveMaterial(string name, Color colour, float smoothness, Color emission)
    {
        Material mat = MakeMaterial(name, colour, smoothness);

        if (mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emission);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(mat);
        }

        return mat;
    }

    private static void UpdateLight()
    {
        Light[] lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < lights.Length; i++)
        {
            if (lights[i].type == LightType.Directional)
            {
                Undo.RecordObject(lights[i].transform, "Update Directional Light");
                Undo.RecordObject(lights[i], "Update Directional Light");
                lights[i].transform.rotation = Quaternion.Euler(50f, -35f, 0f);
                lights[i].color = new Color(1f, 0.96f, 0.90f);
                lights[i].intensity = 1.15f;
                lights[i].shadows = LightShadows.Soft;
                lights[i].shadowStrength = 0.45f;
                EditorUtility.SetDirty(lights[i]);
                break;
            }
        }
    }

    private static void MakeFolder(string name)
    {
        if (!AssetDatabase.IsValidFolder("Assets/" + name))
            AssetDatabase.CreateFolder("Assets", name);
    }
}
#endif
