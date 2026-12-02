using UnityEditor;
using UnityEngine;
using System.Linq;
public class UPRevisedBuilder : EditorWindow {
    int stage,layer; float height=10; Vector2 start;
    readonly int[] ids={1,4,5};
    [MenuItem("UP Project/Revised Maps")]
    static void Open(){GetWindow<UPRevisedBuilder>("Revised Maps");}
    void OnEnable(){layer=Mathf.Max(0,LayerMask.NameToLayer("Ground")); if(Camera.main && Camera.main.orthographic) height=2*Camera.main.orthographicSize;}
    void OnGUI(){
        stage=EditorGUILayout.Popup("Stage",stage,new[]{"1 - 산길","4 - 도깨비","5 - 얼음"});
        start=EditorGUILayout.Vector2Field("첫 발판 상단 중심",start);
        height=EditorGUILayout.FloatField("한 화면 높이",height);
        layer=EditorGUILayout.LayerField("착지 레이어",layer);
        using(new EditorGUI.DisabledScope(height<=0 || EditorApplication.isPlayingOrWillChangePlaymode))
            if(GUILayout.Button("현재 씬에 맵 추가")) Build();
    }
    void Build(){
        int id=ids[stage];
        var rootName="UP_Revised_"+id;
        if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().Any(g=>g.name==rootName)){Debug.LogWarning("이미 같은 맵이 있습니다.");return;}
        var tex=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/UPRevisedMaps/Block.png");
        var sprite=AssetDatabase.LoadAllAssetsAtPath("Assets/UPRevisedMaps/Block.png").OfType<Sprite>().FirstOrDefault();
        if(!sprite && tex){var imp=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(tex));imp.textureType=TextureImporterType.Sprite;imp.spriteImportMode=SpriteImportMode.Single;imp.SaveAndReimport();sprite=AssetDatabase.LoadAllAssetsAtPath(imp.assetPath).OfType<Sprite>().FirstOrDefault();}
        if(!sprite){Debug.LogError("Assets/UPRevisedMaps/Block.png 경로를 확인하세요.");return;}
        var ice=TypeCache.GetTypesDerivedFrom<MonoBehaviour>().FirstOrDefault(t=>t.Name=="IcePlatform" && !t.IsAbstract);
        if(id==5 && ice==null){Debug.LogError("먼저 기존 IcePlatform.cs를 설치하세요.");return;}
        var root=new GameObject(rootName);
        float s=height/360f; Vector2 origin=start; Transform page=null; int prev=-1;
        void Block(string name,float x,float y,float w,float h,int kind,int index){
            var go=new GameObject(name);go.transform.SetParent(page,false);go.layer=layer;
            go.transform.position=new Vector3(origin.x+x*s,origin.y+y*s,0);
            go.transform.localScale=new Vector3(w*s/sprite.bounds.size.x,h*s/sprite.bounds.size.y,1);
            var sr=go.AddComponent<SpriteRenderer>();sr.sprite=sprite;sr.color=kind==1?new Color(.94f,.48f,.19f):kind==2?new Color(.22f,.72f,.94f):new Color(.32f,.48f,.42f);
            go.AddComponent<BoxCollider2D>().size=sprite.bounds.size;
            if(kind==2)go.AddComponent(ice);
            if(kind==1)go.AddComponent<UPRevisedPulse>().offset=index*.42f;
        }
        foreach(var p in data){if(p.stage!=id)continue;
            if(prev==-1)origin-=new Vector2(p.x,p.y+p.h*.5f)*s;
            if(prev!=p.page){page=new GameObject(p.title).transform;page.SetParent(root.transform,false);prev=p.page;}
            Block(p.name,p.x,p.y+p.page*360,p.w,p.h,p.kind,p.index);
            if(id==1 && p.index==1 && (prev==1 || prev==3 || prev==4))
                Block("반사벽",prev==3?644:-4,prev*360+180,8,360,0,0);
        }
        Undo.RegisterCreatedObjectUndo(root,"Add revised map");Selection.activeGameObject=root;
    }
    struct P{public int stage,page,x,y,w,h,kind,index;public string title,name;
        public P(int st,int pg,string t,string n,int i,int xx,int yy,int ww,int hh,int k){stage=st;page=pg;title=t;name=n;index=i;x=xx;y=yy;w=ww;h=hh;kind=k;}}
    static readonly P[] data={
new P(1,0,"1-A 떡집 뒤뜰","A1 마당",1,320,8,640,16,0),
new P(1,0,"1-A 떡집 뒤뜰","A2 절구",2,214,42,52,52,0),
new P(1,0,"1-A 떡집 뒤뜰","A3 장독대",3,382,72,100,112,0),
new P(1,0,"1-A 떡집 뒤뜰","A4 헛간 처마",4,190,202,140,28,0),
new P(1,0,"1-A 떡집 뒤뜰","A5 대문 가로보",5,406,286,148,28,0),
new P(1,1,"1-B 속 빈 당산나무","B1 밑동",1,280,16,128,32,0),
new P(1,1,"1-B 속 빈 당산나무","B2 왼쪽 뿌리",2,76,88,120,32,0),
new P(1,1,"1-B 속 빈 당산나무","B3 부러진 가지",3,244,156,136,32,0),
new P(1,1,"1-B 속 빈 당산나무","B4 아래 나무옹이",4,388,212,56,48,0),
new P(1,1,"1-B 속 빈 당산나무","B5 위 나무옹이",5,254,292,76,48,0),
new P(1,2,"1-C 무너진 섶다리","C1 개울돌",1,164,14,104,28,0),
new P(1,2,"1-C 무너진 섶다리","C2 교대 발치",2,298,74,68,36,0),
new P(1,2,"1-C 무너진 섶다리","C3 징검돌",3,438,94,68,44,0),
new P(1,2,"1-C 무너진 섶다리","C4 오른쪽 교대",4,576,154,128,108,0),
new P(1,2,"1-C 무너진 섶다리","C5 끊긴 다리",5,270,238,220,28,0),
new P(1,2,"1-C 무너진 섶다리","C6 위 둔덕",6,464,302,88,36,0),
new P(1,3,"1-D 장승문 바깥","D1 진입 바위",1,354,16,124,32,0),
new P(1,3,"1-D 장승문 바깥","D2 장승 발치",2,548,78,144,36,0),
new P(1,3,"1-D 장승문 바깥","D3 오른쪽 가로대",3,482,162,148,28,0),
new P(1,3,"1-D 장승문 바깥","D4 왼쪽 장승 머리",4,286,204,44,80,0),
new P(1,3,"1-D 장승문 바깥","D5 문 위 돌턱",5,404,302,96,36,0),
new P(1,4,"1-E 동아줄을 맨 바위","E1 진입 가지",1,274,16,108,32,0),
new P(1,4,"1-E 동아줄을 맨 바위","E2 왼쪽 발치",2,74,82,116,28,0),
new P(1,4,"1-E 동아줄을 맨 바위","E3 돌출 바위턱",3,134,156,108,32,0),
new P(1,4,"1-E 동아줄을 맨 바위","E4 바위 어깨",4,328,204,112,64,0),
new P(1,4,"1-E 동아줄을 맨 바위","E5 동아줄 바위",5,180,288,96,56,0),
new P(4,0,"4-A 뒤집힌 잔칫상","A1 잔칫상 상판",1,210,22,236,28,0),
new P(4,0,"4-A 뒤집힌 잔칫상","A2 첫 턱",2,320,102,64,12,1),
new P(4,0,"4-A 뒤집힌 잔칫상","A3 돌담",3,496,122,168,100,0),
new P(4,0,"4-A 뒤집힌 잔칫상","A4 두 번째 턱",4,292,226,56,12,1),
new P(4,0,"4-A 뒤집힌 잔칫상","A5 대들보",5,176,296,96,32,0),
new P(4,1,"4-B 깨진 두 짝 대문","B1 돌계단",1,296,16,104,32,0),
new P(4,1,"4-B 깨진 두 짝 대문","B2 왼쪽 문짝",2,168,74,128,92,0),
new P(4,1,"4-B 깨진 두 짝 대문","B3 문틈 턱",3,314,170,52,12,1),
new P(4,1,"4-B 깨진 두 짝 대문","B4 오른쪽 문짝",4,426,176,52,128,0),
new P(4,1,"4-B 깨진 두 짝 대문","B5 문 위 가로보",5,252,306,120,28,0),
new P(4,2,"4-C 끊어진 회랑","C1 아래 디딤돌",1,358,16,100,32,0),
new P(4,2,"4-C 끊어진 회랑","C2 왼쪽 돌계단",2,212,80,88,56,0),
new P(4,2,"4-C 끊어진 회랑","C3 오른쪽 마루",3,454,182,220,28,0),
new P(4,2,"4-C 끊어진 회랑","C4 회랑 턱",4,292,190,56,12,1),
new P(4,2,"4-C 끊어진 회랑","C5 왼쪽 처마",5,160,256,104,32,0),
new P(4,2,"4-C 끊어진 회랑","C6 회랑 출구",6,298,316,92,24,0),
new P(4,3,"4-D 방망이 종각","D1 진입 석단",1,392,16,96,32,0),
new P(4,3,"4-D 방망이 종각","D2 종틀 받침",2,502,64,188,48,0),
new P(4,3,"4-D 방망이 종각","D3 첫 턱",3,424,150,56,12,1),
new P(4,3,"4-D 방망이 종각","D4 두 번째 턱",4,306,206,52,12,1),
new P(4,3,"4-D 방망이 종각","D5 종틀 어깨",5,198,234,68,44,0),
new P(4,3,"4-D 방망이 종각","D6 종루 마루",6,368,308,128,32,0),
new P(5,0,"5-A 눈에 묻힌 떡집","A1 진입 둔덕",1,86,26,92,44,0),
new P(5,0,"5-A 눈에 묻힌 떡집","A2 얼음 처마",2,306,110,220,28,2),
new P(5,0,"5-A 눈에 묻힌 떡집","A3 굴뚝",3,504,146,72,124,0),
new P(5,0,"5-A 눈에 묻힌 떡집","A4 위 지붕",4,340,276,88,32,0),
new P(5,0,"5-A 눈에 묻힌 떡집","A5 장독대",5,432,40,56,48,0),
new P(5,0,"5-A 눈에 묻힌 떡집","A6 낮은 들보",6,250,186,116,20,0),
new P(5,1,"5-B 갈라진 우물테","B1 진입 석단",1,294,18,100,28,0),
new P(5,1,"5-B 갈라진 우물테","B2 마른 우물테",2,174,82,124,60,0),
new P(5,1,"5-B 갈라진 우물테","B3 얼음 우물테",3,406,152,188,40,2),
new P(5,1,"5-B 갈라진 우물테","B4 두레박 받침",4,234,230,84,28,0),
new P(5,1,"5-B 갈라진 우물테","B5 우물 지붕",5,384,304,104,32,0),
new P(5,1,"5-B 갈라진 우물테","B6 낮은 우물돌",6,290,58,52,20,0),
new P(5,2,"5-C 얼어붙은 섶다리","C1 오른쪽 교대",1,536,22,152,44,0),
new P(5,2,"5-C 얼어붙은 섶다리","C2 긴 얼음 상판",2,338,114,148,28,2),
new P(5,2,"5-C 얼어붙은 섶다리","C3 짧은 얼음",3,186,176,68,24,2),
new P(5,2,"5-C 얼어붙은 섶다리","C4 마른 교대",4,72,212,72,72,0),
new P(5,2,"5-C 얼어붙은 섶다리","C5 위 산길",5,232,300,120,32,0),
new P(5,2,"5-C 얼어붙은 섶다리","C6 징검돌",6,248,44,64,24,0),
new P(5,3,"5-D 달이 걸린 망루","D1 진입 턱",1,336,26,96,28,0),
new P(5,3,"5-D 달이 걸린 망루","D2 오른쪽 기둥머리",2,514,58,108,76,0),
new P(5,3,"5-D 달이 걸린 망루","D3 얼음 처마",3,322,174,156,28,2),
new P(5,3,"5-D 달이 걸린 망루","D4 마른 창턱",4,160,234,80,36,0),
new P(5,3,"5-D 달이 걸린 망루","D5 구출 마루",5,332,304,152,32,0),
};}
