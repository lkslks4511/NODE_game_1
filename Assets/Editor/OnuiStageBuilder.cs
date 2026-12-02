using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class OnuiStageBuilder
{
    [MenuItem("UP Project/Build Onui Stage 1")]
    private static void Build()
    {
        if (Application.isPlaying)
        {
            EditorUtility.DisplayDialog("1스테이지", "Play를 끄고 실행해 주세요.", "확인");
            return;
        }

        var scene = EditorSceneManager.GetActiveScene();
        foreach (var existing in scene.GetRootGameObjects())
        {
            if (existing.name != "Onui_Stage1") continue;
            Selection.activeGameObject = existing;
            EditorUtility.DisplayDialog("1스테이지",
                "이미 만든 맵을 선택했어요. 기존 배치는 그대로 유지합니다.", "확인");
            return;
        }

        var cam = Camera.main;
        var ground = Selection.activeGameObject;
        var source = ground ? ground.GetComponent<SpriteRenderer>() : null;
        if (!cam || !cam.orthographic || cam.gameObject.scene != scene)
        {
            EditorUtility.DisplayDialog("1스테이지",
                "현재 씬의 Main Camera를 Orthographic으로 설정하고 MainCamera 태그를 확인해 주세요.", "확인");
            return;
        }
        if (!source || !source.sprite || ground.scene != scene)
        {
            EditorUtility.DisplayDialog("1스테이지",
                "Hierarchy에서 Sprite Renderer가 붙은 사각 바닥을 선택한 뒤 다시 실행해 주세요.", "확인");
            return;
        }

        var sourceCollider = ground.GetComponent<BoxCollider2D>();
        var size = source.sprite.bounds.size;
        var pivotOffset = source.sprite.bounds.center;

        // 카메라의 현재 위치가 첫 화면 중심. 한 화면의 설계 비율은 16:9.
        float h = cam.orthographicSize * 2f;
        float w = h * 16f / 9f;
        var center = cam.transform.position;
        var root = new GameObject("Onui_Stage1");
        var groups = new Transform[5];

        for (int i = 0; i < groups.Length; i++)
        {
            var group = new GameObject("Screen_" + (char)('A' + i));
            group.transform.SetParent(root.transform, false);
            groups[i] = group.transform;
        }

        Color stone = new Color(0.36f, 0.57f, 0.54f);
        Color wood = new Color(0.72f, 0.48f, 0.27f);
        Color wall = new Color(0.98f, 0.69f, 0.23f);
        Color ceiling = new Color(0.90f, 0.38f, 0.31f);

        // x: 발판 중심 가로%, y: 발판 윗면 높이%(0~500)
        // width: 한 화면 폭 대비 %, depth: 한 화면 높이 대비 %
        void Block(string id, float x, float y, float width, float depth, Color color)
        {
            int screen = Mathf.Clamp(Mathf.FloorToInt(y / 100f), 0, 4);
            var obj = new GameObject(id);
            obj.transform.SetParent(groups[screen], false);
            obj.layer = ground.layer;
            obj.tag = ground.tag;

            float sx = w * width / (100f * size.x);
            float sy = h * depth / (100f * size.y);
            obj.transform.localScale = new Vector3(sx, sy, 1f);
            obj.transform.position = new Vector3(
                center.x + (x / 100f - 0.5f) * w - pivotOffset.x * sx,
                center.y + ((y - depth * 0.5f) / 100f - 0.5f) * h - pivotOffset.y * sy,
                ground.transform.position.z
            );

            var renderer = obj.AddComponent<SpriteRenderer>();
            renderer.sprite = source.sprite;
            renderer.sharedMaterial = source.sharedMaterial;
            renderer.sortingLayerID = source.sortingLayerID;
            renderer.sortingOrder = source.sortingOrder;
            renderer.color = color;

            var box = obj.AddComponent<BoxCollider2D>();
            box.size = new Vector2(size.x, size.y);
            box.offset = new Vector2(pivotOffset.x, pivotOffset.y);
            if (sourceCollider) box.sharedMaterial = sourceCollider.sharedMaterial;
        }

        // A: 시작 바닥, 짧은 점프와 긴 점프
        Block("A0", 50, 7, 100, 7, stone);
        Block("A1", 66, 28, 20, 5, wood);
        Block("A2", 17, 41, 32, 7, stone);
        Block("A3", 52, 57, 24, 5, wood);
        Block("A4", 85, 74, 30, 7, stone);
        Block("A5", 44, 89, 22, 6, stone);

        // B: B2 오른쪽에서 벽을 맞고 B3 방향으로 복귀
        Block("B0", 75, 112, 28, 7, stone);
        Block("B1", 42, 128, 23, 6, wood);
        Block("B2", 73, 141, 25, 6, wood);
        Block("B3", 63, 160, 27, 8, stone);
        Block("B4", 26, 176, 22, 6, wood);
        Block("B5", 56, 190, 24, 7, stone);
        Block("B_RightWall", 96, 177, 8, 64, wall);

        // C: C1과 C2 사이의 낮은 천장, 좁은 C3 착지면
        Block("C0", 25, 210, 21, 8, stone);
        Block("C1", 51, 227, 25, 6, wood);
        Block("C2", 84, 230, 18, 7, stone);
        Block("K1_LowCeiling", 70, 252, 27, 6, ceiling);
        Block("C3", 48, 259, 13, 5, stone);
        Block("C4", 21, 278, 25, 7, wood);
        Block("C5", 49, 290, 23, 7, stone);

        // D: 오른쪽 벽 반사
        Block("D0", 76, 310, 24, 7, stone);
        Block("D1", 45, 324, 23, 6, wood);
        Block("D2", 76, 340, 19, 6, wood);
        Block("D3", 63, 360, 28, 8, stone);
        Block("D4", 28, 376, 13, 6, stone);
        Block("D5", 55, 391, 26, 7, stone);
        Block("D_RightWall", 96, 379, 8, 67, wall);

        // E: 왼쪽 벽 반사 후 정상까지
        Block("E0", 33, 412, 25, 7, stone);
        Block("E1", 63, 433, 20, 6, wood);
        Block("E2", 21, 439, 17, 6, stone);
        Block("E3", 37, 462, 32, 7, wood);
        Block("E4", 71, 480, 23, 6, wood);
        Block("E5", 40, 491, 25, 6, stone);
        Block("E_LeftWall", 4, 483, 8, 69, wall);

        Undo.RegisterCreatedObjectUndo(root, "오누이의 산길 생성");
        Selection.activeGameObject = root;
        EditorSceneManager.MarkSceneDirty(scene);
    }
}