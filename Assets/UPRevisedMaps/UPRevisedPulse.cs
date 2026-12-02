using UnityEngine;
[RequireComponent(typeof(SpriteRenderer),typeof(BoxCollider2D))]
public class UPRevisedPulse : MonoBehaviour{
    [Min(.05f)] public float solid=2.2f,warning=.65f,hidden=1.1f;
    public float offset;
    SpriteRenderer view;BoxCollider2D box;Color color;
    void Awake(){view=GetComponent<SpriteRenderer>();box=GetComponent<BoxCollider2D>();color=view.color;}
    void FixedUpdate(){float t=Mathf.Repeat(Time.fixedTime+offset,Mathf.Max(.05f,solid+warning+hidden));
        box.enabled=t<solid+warning;view.enabled=box.enabled;
        view.color=t>=solid && Mathf.FloorToInt((t-solid)*12)%2==0?Color.white:color;}
}
