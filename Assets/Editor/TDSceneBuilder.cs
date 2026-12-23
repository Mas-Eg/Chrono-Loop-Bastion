using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Creates a clean starter scene. Use menu: Tools > Tower Defense > Create Starter Scene.
public static class TDSceneBuilder
{
    [MenuItem("Tools/Tower Defense/Create Starter Scene")]
    public static void CreateScene()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var cameraGO = new GameObject("Main Camera");
        var cam = cameraGO.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 6.5f;
        cameraGO.transform.position = new Vector3(0, 0, -10);
        cameraGO.tag = "MainCamera";
        cameraGO.AddComponent<AudioListener>();

        var manager = new GameObject("GameManager");
        manager.AddComponent<GameManager>();

        var pathRoot = new GameObject("Path_Waypoints");
        Vector2[] positions = {
            new Vector2(-8, 3), new Vector2(-4, 3), new Vector2(-4, -1),
            new Vector2(1, -1), new Vector2(1, 3), new Vector2(6, 3), new Vector2(6, -3)
        };
        Transform[] points = new Transform[positions.Length];
        for (int i = 0; i < positions.Length; i++)
        {
            var point = new GameObject("Waypoint_" + i);
            point.transform.SetParent(pathRoot.transform);
            point.transform.position = positions[i];
            points[i] = point.transform;
        }

        var spawner = new GameObject("EnemySpawner");
        var spawnerComponent = spawner.AddComponent<EnemySpawner>();
        var so = new SerializedObject(spawnerComponent);
        so.FindProperty("waypoints").arraySize = points.Length;
        for (int i = 0; i < points.Length; i++)
            so.FindProperty("waypoints").GetArrayElementAtIndex(i).objectReferenceValue = points[i];
        so.ApplyModifiedPropertiesWithoutUndo();

        var buildManager = new GameObject("BuildManager");
        buildManager.AddComponent<BuildManager>();

        // Visual path markers and build pads are intentionally simple placeholders.
        for (int i = 0; i < positions.Length; i++)
        {
            var marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            marker.name = "WaypointMarker_" + i;
            marker.transform.position = positions[i];
            marker.transform.localScale = new Vector3(0.35f, 0.35f, 0.1f);
            Object.DestroyImmediate(marker.GetComponent<BoxCollider>());
        }

        for (int i = 0; i < 10; i++)
        {
            Vector3 pos = new Vector3(-7 + (i % 5) * 3.2f, (i < 5) ? 5f : -5f, 0);
            var pad = new GameObject("BuildSpot_" + (i + 1));
            pad.transform.position = pos;
            var sr = pad.AddComponent<SpriteRenderer>();
            sr.color = new Color(0.2f, 0.65f, 0.35f);
            var collider = pad.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(1.2f, 1.2f);
            pad.AddComponent<BuildSpot>();
        }

        EditorSceneManager.SaveScene(scene, "Assets/TowerDefense_Starter.unity");
        Debug.Log("Starter scene created. Assign prefabs and UI references in the Inspector; see README.");
    }
}
