using UnityEngine;

public class WindBoundary : MonoBehaviour
{
    public BoxCollider2D[] windBoundaries;

    public bool IsInside(Collider2D playerCollider)
    {
        // 자기 자신의 Collider 검사
        BoxCollider2D ownCollider = GetComponent<BoxCollider2D>();

        if (ownCollider != null &&
            ownCollider.bounds.Intersects(playerCollider.bounds))
            return true;

        // 배열에 등록된 다른 경계 검사
        foreach (BoxCollider2D boundary in windBoundaries)
        {
            if (boundary != null &&
                boundary.bounds.Intersects(playerCollider.bounds))
                return true;
        }

        return false;
    }
}