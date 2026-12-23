using System.Collections.Generic;
using CodeBase.Logic.Arena;
using CodeBase.StaticData.Arena;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.InputSystem;

namespace Duskward
{
    // Self-contained playable art test. Distances are in the same units as Arena_Default.
    [DefaultExecutionOrder(-500)]
    public sealed class ForestRun : ForestScenery
    {
        public Camera stage;
        public Sprite arc;
        public Animator knight, vermin;
        public bool randomOnPlay = true;
        [Range(1,40)] public int packSize=16;
        private Actor _hero;
        private Actor[] _mice;
        private SpriteRenderer _slash;
        private int _tour=-1;
        private float _strike=-2, _dash, _ready;
        private Vector2 _direction=Vector2.left;
        private bool _hit;
        private static readonly int Attack=Animator.StringToHash("Attack"), Running=Animator.StringToHash("Running");
        private class Actor
        {
            public Transform root;
            public Animator anim;
            public SortingGroup layer;
            public Vector2 push;
            public float bite,stun;
            public int side=-1;
            public Vector2 Pos => root.position;
            public void Move(Vector2 p)
            {
                root.position=p;
                layer.sortingOrder=Order(p)+1;
                root.localScale=new Vector3(-side,1,1);
            }
        }
        private void Start()
        {
            // Preserve unsaved study edits when both scenes are open in the editor.
            var previous = UnityEngine.SceneManagement.SceneManager.GetSceneByName("MoonlitClearing");
            if(previous.IsValid() && previous.isLoaded && previous!=gameObject.scene)
                foreach(var item in previous.GetRootGameObjects()) item.SetActive(false);
            PrepareArt();
            _hero=Spawn(knight,1.33f);
            _mice=new Actor[packSize];
            for(int i=0;i<_mice.Length;i++) _mice[i]=Spawn(vermin,1.16f);
            _slash=Draw(arc,"Crescent",transform,Vector2.zero,6.6f,5000);
            _slash.enabled=false;
            if(randomOnPlay) seed=System.Environment.TickCount & 0x7fffffff;
            Generate(seed);
        }

        private Actor Spawn(Animator prefab,float scale)
        {
            var root=new GameObject(prefab.name).transform;
            root.SetParent(transform,false);
            var a=Instantiate(prefab,root);
            a.transform.localPosition=Vector3.zero;
            a.transform.localScale=Vector3.one*scale;
            var shadow=Draw(shade,"Shadow",root,Vector2.zero,scale*3.7f,-4000);
            shadow.color=new Color(.045f,.01f,.064f,.78f);
            shadow.transform.localScale=Vector3.Scale(shadow.transform.localScale,new Vector3(1,.2f,1));
            return new Actor {root=root,anim=a,layer=a.GetComponent<SortingGroup>()};
        }

        public void Generate(int value)
        {
            BuildTerrain(value);
            _tour=-1;
            _hero.Move(Vector2.zero);
            _clock=0; _strike=-2; _ready=_dash=0;
            for(int i=0;i<_mice.Length;i++)
            {
                var m=_mice[i];
                m.Move(Around(Vector2.zero,12,29));
                m.stun=0; m.bite=0; m.push=Vector2.zero;
                m.anim.speed=Roll(.86f,1.12f);
                m.anim.Play("Run",0,Roll(0,1));
            }
            RebuildRoutes();
            CameraView();
        }

        private Vector2 Around(Vector2 p,float min,float max)
        {
            for(int i=0;i<100;i++)
            {
                float angle=Roll(0,6.2832f);
                Vector2 q=p+new Vector2(Mathf.Sin(angle),Mathf.Cos(angle))*Roll(min,max);
                if(Free(q,2))return q;
            }
            return Vector2.zero;
        }

        private Vector2 Slide(Vector2 p,Vector2 step)
        {
            Vector2 next=p+step;
            foreach(var ob in _props)
            {
                Vector2 d=next-ob.p;
                float limit=ob.radius+1.1f;
                if(d.sqrMagnitude<limit*limit)next=ob.p+d.normalized*limit;
            }
            return new Vector2(Mathf.Clamp(next.x,-160.8f,160.8f),Mathf.Clamp(next.y,-88.8f,88.8f));
        }

        // One shared distance field for all pursuers. Recompute only when the target cell changes.
        private const int Cols=162, Rows=90;
        private readonly bool[] _blocked=new bool[Cols*Rows];
        private readonly int[] _parent=new int[Cols*Rows], _queue=new int[Cols*Rows];
        private static readonly int[] Adjacent={-1,1,-Cols,Cols};
        private int _goal=-1;
        private static int Cell(Vector2 p)=>Mathf.Clamp((int)((p.x+162)/2),0,Cols-1)+Cols*Mathf.Clamp((int)((p.y+90)/2),0,Rows-1);
        private static Vector2 Center(int n)=>new Vector2(n%Cols*2-161,n/Cols*2-89);
        private void RebuildRoutes()
        {
            _goal=-1;
            for(int i=0;i<_blocked.Length;i++) _blocked[i]=!Free(Center(i),1.65f);
            Route(Vector2.zero);
        }

        private void Route(Vector2 p)
        {
            int target=Cell(p);
            if(_goal==target)return;
            if(_blocked[target])
            {
                float best=float.PositiveInfinity;
                for(int i=0;i<_blocked.Length;i++)
                {
                    if(_blocked[i])continue;
                    float d=(Center(i)-p).sqrMagnitude;
                    if(d<best){best=d;target=i;}
                }
            }
            if(_goal==target)return;
            _goal=target;
            System.Array.Fill(_parent,-1);
            _parent[target]=target;
            int head=0,tail=1;
            _queue[0]=target;
            while(head<tail)
            {
                int n=_queue[head++];
                foreach(int step in Adjacent)
                {
                    int j=n+step;
                    if(j<0||j>=_parent.Length||_blocked[j]||_parent[j]>=0||Mathf.Abs(n%Cols-j%Cols)>1) continue;
                    _parent[j]=n;
                    _queue[tail++]=j;
                }
            }
        }

        private bool Clear(Vector2 from,Vector2 to,float margin)
        {
            Vector2 diff=to-from;
            float inverse=1/Mathf.Max(diff.sqrMagnitude,.001f);
            foreach(var ob in _props)
            {
                Vector2 delta=ob.p-from;
                Vector2 closest=diff*Mathf.Clamp01(Vector2.Dot(delta,diff)*inverse);
                if((delta-closest).sqrMagnitude<Mathf.Pow(ob.radius+margin,2))return false;
            }
            return true;
        }

        private Vector2 Seek(Vector2 pos,Vector2 p)
        {
            if(Clear(pos,p,1.07f))return (p-pos).normalized;
            int cell=Cell(pos);
            if(_parent[cell]<0)
            {
                float best=float.PositiveInfinity;
                for(int i=0;i<_parent.Length;i++)
                {
                    if(_parent[i]<0)continue;
                    float d=(Center(i)-pos).sqrMagnitude;
                    if(d<best){cell=i;best=d;}
                }
            }
            for(int i=0;i<5;i++)
            {
                int next=_parent[cell];
                if(next<0||next==cell||!Clear(pos,Center(next),1.06f))break;
                cell=next;
            }
            return (Center(cell)-pos).normalized;
        }

        private void CameraView()
        {
            float ratio=stage.aspect;
            stage.orthographicSize=_map?Mathf.Max(103,177/ratio):20;
            Vector2 p=_hero.Pos;
            float x=Mathf.Max(0,170-20*ratio);
            stage.transform.position=_map?new Vector3(0,0,-10):new Vector3(Mathf.Clamp(p.x,-x,x),Mathf.Clamp(p.y+2,-78,78),-10);
        }

        private void Update()
        {
            var k=Keyboard.current;
            if(k!=null && k.rKey.wasPressedThisFrame) Generate(unchecked(seed+1));
            if(k!=null && k.mKey.wasPressedThisFrame)_map=!_map;
            CameraView();
            float dt=Mathf.Min(Time.deltaTime,.05f);
            _clock+=dt;
            Vector2 input=Vector2.zero;
            if(k!=null)
            {
                if(k.aKey.isPressed||k.leftArrowKey.isPressed) input.x--;
                if(k.dKey.isPressed||k.rightArrowKey.isPressed) input.x++;
                if(k.sKey.isPressed||k.downArrowKey.isPressed) input.y--;
                if(k.wKey.isPressed||k.upArrowKey.isPressed) input.y++;
                if(k.tabKey.wasPressedThisFrame) _tour=_tour<0?1:-1;
                if(input.sqrMagnitude>0){_tour=-1; _direction=input.normalized;}
                if((k.qKey.wasPressedThisFrame||k.spaceKey.wasPressedThisFrame)&&_clock>=_ready)
                {
                    _dash=_clock+.16f;
                    _ready=_clock+1.1f;
                }
            }
            float speed=k!=null&&k.leftShiftKey.isPressed?17:10;
            if(_tour>=0)
            {
                // Run the route in reverse: use the hero's distance field from the far end.
                int cell=Cell(_sites[_tour]+Vector2.down*12);
                if(_parent[cell]<0||Vector2.Distance(_hero.Pos,_sites[_tour])<16) _tour=(_tour+1)%7;
                else
                {
                    int waypoint=cell;
                    while(_parent[waypoint]!=waypoint && !Clear(_hero.Pos,Center(waypoint),1.12f))
                        waypoint=_parent[waypoint];
                    input=(Center(waypoint)-_hero.Pos).normalized;
                    _direction=input;
                }
            }
            var motion=_clock<_dash?_direction*38:input.normalized*speed;
            Vector2 p=Slide(_hero.Pos,motion*dt);
            _hero.anim.SetBool(Running,motion.sqrMagnitude>.1f);
            Route(p);
            float nearest=7.1f;
            var aim=Vector2.zero;
            foreach(var m in _mice)
            {
                Vector2 delta=m.Pos-p;
                if(delta.magnitude<nearest && _clock>m.stun && Clear(p,m.Pos,0))
                {
                    nearest=delta.magnitude;
                    aim=delta;
                }
            }
            if(_clock-_strike>.72f && nearest<7.1f)
            {
                _strike=_clock;
                _hit=false;
                _hero.side=aim.x<0?-1:1;
                _hero.anim.SetTrigger(Attack);
            }
            float age=_clock-_strike;
            if(age>.59f && Mathf.Abs(input.x)>.1f) _hero.side=input.x<0?-1:1;
            _hero.Move(p);
            float swing=(age-.19f)/.27f;
            _slash.enabled=swing>0&&swing<1;
            if(_slash.enabled)
            {
                _slash.transform.position=p+new Vector2(_hero.side*.48f,2.3f);
                _slash.transform.localScale=new Vector3(-_hero.side*3.45f,2.78f,1);
                _slash.transform.rotation=Quaternion.Euler(0,0,-_hero.side*Mathf.Lerp(-50,48,swing));
                _slash.color=new Color(1,.86f,.55f,Mathf.Sin(swing*Mathf.PI));
            }
            bool impact=age>=.31f&&!_hit;
            if(impact)_hit=true;
            for(int i=0;i<_mice.Length;i++)
            {
                var m=_mice[i];
                Vector2 pos=m.Pos;
                if((pos-p).sqrMagnitude>60*60)
                {
                    pos=Around(p,40,48);
                    m.push=Vector2.zero;
                }
                Vector2 off=p-pos;
                float dist=off.magnitude;
                Vector2 dir=off.normalized;
                if(impact && dist<8.5f && (-dir.x*_hero.side>-.15f||dist<3.35f) && Clear(p,pos,0))
                {
                    m.push=(-dir+Vector2.right*_hero.side*.4f).normalized*52;
                    m.stun=_clock+.5f;
                    m.bite=0;
                }
                if(dist<3.65f && _clock>m.bite+.48f && _clock>m.stun)
                {
                    m.bite=_clock+.6f;
                    m.anim.SetTrigger(Attack);
                }
                Vector2 v=Vector2.zero;
                bool chase=_clock>m.bite && _clock>m.stun;
                if(chase && dist>3.1f)
                {
                    v=Seek(pos,p)*(5.6f+(i%6)*.62f);
                    if(Mathf.Abs(v.x)>.25f)m.side=v.x<0?-1:1;
                }
                foreach(var other in _mice)
                {
                    if(other==m)continue;
                    var gap=pos-other.Pos;
                    if(gap.sqrMagnitude<14.44f)v+=gap.normalized*(3.8f-gap.magnitude)*4;
                }
                if(dist<2.97f)v-=dir*(2.97f-dist)*9;
                m.anim.SetBool(Running,chase&&v.sqrMagnitude>1);
                m.Move(Slide(pos,(v+m.push)*dt));
                m.push*=Mathf.Exp(-4.5f*dt);
            }
            Wind(p);
            CameraView();
        }

        private void OnGUI()
        {
            if(_map)
            {
                for(int i=0;i<7;i++)
                {
                    var q=stage.WorldToScreenPoint(_sites[i]);
                    GUI.Box(new Rect(q.x-54,Screen.height-q.y+2,108,22),Labels[i]);
                }
                var dot=stage.WorldToScreenPoint(_hero.Pos);
                GUI.color=new Color(1,.84f,.28f);
                GUI.DrawTexture(new Rect(dot.x-4,Screen.height-dot.y-4,9,9),Texture2D.whiteTexture);
                GUI.color=Color.white;
            }
            GUI.Box(new Rect(12,12,Mathf.Min(Screen.width-24,470),25),
                "FOREST   "+seed+"     |     M  Map   R  Reroll   Tab  Tour   Shift  Sprint   Q  Dash");
        }
    }
}
