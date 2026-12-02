using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class RightTriangleMesh : MonoBehaviour
{
    public float width = 1f;  // 밑변 길이
    public float height = 1f; // 높이

    void Start()
    {
        Mesh mesh = new Mesh();
        GetComponent<MeshFilter>().mesh = mesh;

        // 1. 꼭짓점(Vertices) 정의 (직각이 원점(0,0,0)에 위치)
        Vector3[] vertices = new Vector3[]
        {
            new Vector3(0, 0, 0),       // 0: 왼쪽 아래 (직각)
            new Vector3(0, height, 0),  // 1: 왼쪽 위
            new Vector3(width, 0, 0)    // 2: 오른쪽 아래
        };

        // 2. 삼각형 면(Triangles) 정의 - 시계 방향(Clockwise) 순서여야 앞면이 보임
        int[] triangles = new int[]
        {
            0, 1, 2
        };

        // 3. UV 매핑 (텍스처 입히기용)
        Vector2[] uv = new Vector2[]
        {
            new Vector2(0, 0),
            new Vector2(0, 1),
            new Vector2(1, 0)
        };

        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.uv = uv;

        // 조명(Lighting) 계산을 위해 노멀 벡터 재계산
        mesh.RecalculateNormals();
    }
}
