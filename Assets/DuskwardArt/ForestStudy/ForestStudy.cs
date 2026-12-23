using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace Duskward
{
    // Standalone visual study. No gameplay services, save files or level progression.
    public sealed class ForestStudy : MonoBehaviour
    {
        public Camera stage;
        public Animator hero;
        public Animator[] mice;
        public SpriteRenderer crescent;
        private static readonly int Running = Animator.StringToHash("Running");
        private static readonly int Attack = Animator.StringToHash("Attack");
        private readonly Vector2 _bounds = new Vector2(6.47f,3.22f);
        private float _time, _strike = -1, _dash, _ready;
        private Vector2 _heading = Vector2.left;
        private bool _manual;
        private int _side = -1;
        private bool _connected;
        private Critter[] _pack;
        private SortingGroup _playerLayer;

        private class Critter
        {
            public Animator anim;
            public SortingGroup layer;
            public Vector2 push;
            public float bite, stun;
            public int facing;
        }

        private void Start()
        {
            var ground = GameObject.Find("Lantern forest");
            if (ground && !ground.TryGetComponent<ForestAtmosphere>(out _))
                ground.AddComponent<ForestAtmosphere>();
            _playerLayer=hero.GetComponent<SortingGroup>();
            _pack=new Critter[mice.Length];
            for(int i=0;i<mice.Length;i++)
            {
                var a=mice[i];
                _pack[i]=new Critter { anim=a,layer=a.GetComponent<SortingGroup>(),facing=-1 };
                a.speed=.91f+.045f*(i%5);
                a.Play("Run",0,Mathf.Repeat(i*.37f,1));
            }
        }

        private static void Face(Transform t,int side)
        {
            Vector3 s=t.localScale;
            s.x=-side*Mathf.Abs(s.x);
            t.localScale=s;
        }

        private Vector2 Limit(Vector2 p)
        {
            p.y=Mathf.Clamp(p.y,-_bounds.y,_bounds.y);
            float width=_bounds.x-Mathf.Max(0,Mathf.Abs(p.y)-1.65f)*.82f;
            p.x=Mathf.Clamp(p.x,-width,width);
            return p;
        }

        private void Update()
        {
            float dt=Mathf.Min(Time.deltaTime,.05f);
            _time+=dt;
            stage.orthographicSize=Mathf.Max(4.7f,8.36f/stage.aspect);
            var kb=Keyboard.current;
            Vector2 input=Vector2.zero;
            if(kb!=null)
            {
                if(kb.aKey.isPressed||kb.leftArrowKey.isPressed) input.x--;
                if(kb.dKey.isPressed||kb.rightArrowKey.isPressed) input.x++;
                if(kb.sKey.isPressed||kb.downArrowKey.isPressed) input.y--;
                if(kb.wKey.isPressed||kb.upArrowKey.isPressed) input.y++;
                if(input.sqrMagnitude>0) _manual=true;
                if(kb.tabKey.wasPressedThisFrame) _manual=!_manual;
                if(kb.spaceKey.wasPressedThisFrame && _time>=_ready)
                {
                    _manual=true;
                    _dash=_time+.14f;
                    _ready=_time+1;
                }
            }
            Transform player=hero.transform;
            Vector2 p=player.position;
            if(!_manual)
            {
                Vector2 goal=new Vector2(-3.6f*Mathf.Sin(_time*.88f),1.83f*Mathf.Sin(_time*1.76f)-.38f);
                input=Vector2.ClampMagnitude((goal-p)*3,1);
            }
            if(input.sqrMagnitude>.01f) _heading=input.normalized;
            p=Limit(p+(_time<_dash?_heading*10:input.normalized*3.55f)*dt);
            player.position=p;
            hero.SetBool(Running,input.sqrMagnitude>.01f);
            _playerLayer.sortingOrder=1000-Mathf.RoundToInt(p.y*100);
            float nearest=1.95f;
            Vector2 target=Vector2.zero;
            foreach(var m in _pack)
            {
                Vector2 delta=(Vector2)m.anim.transform.position-p;
                if(delta.magnitude<nearest && m.stun<_time)
                {
                    nearest=delta.magnitude;
                    target=delta;
                }
            }
            if(_time-_strike>.70f && nearest<1.95f)
            {
                _strike=_time;
                _connected=false;
                _side=target.x<0?-1:1;
                hero.SetTrigger(Attack);
            }
            float age=_time-_strike;
            if(age>.59f && Mathf.Abs(input.x)>.1f) _side=input.x<0?-1:1;
            Face(player,_side);
            float swing=(age-.19f)/.27f;
            crescent.enabled=swing>0 && swing<1;
            if(crescent.enabled)
            {
                crescent.transform.position=(Vector3)(p+new Vector2(_side*.12f,.55f));
                Face(crescent.transform,_side);
                crescent.transform.rotation=Quaternion.Euler(0,0,-_side*Mathf.Lerp(-50,48,swing));
                crescent.color=new Color(1,.86f,.55f,Mathf.Sin(swing*Mathf.PI));
            }
            bool impact=age>=.31f && !_connected;
            if(impact) _connected=true;
            for(int i=0;i<_pack.Length;i++)
            {
                var m=_pack[i];
                var t=m.anim.transform;
                Vector2 pos=t.position, offset=p-pos;
                float distance=offset.magnitude;
                Vector2 toward=offset.normalized;
                if(impact && distance<2.24f && (-toward.x*_side>-.12f || distance<.82f))
                {
                    m.push=(-toward+Vector2.right*_side*.42f).normalized*10;
                    m.stun=_time+.42f;
                    m.bite=0;
                }
                Vector2 separation=Vector2.zero;
                foreach(var other in _pack)
                {
                    if(other==m) continue;
                    Vector2 d=pos-(Vector2)other.anim.transform.position;
                    if(d.sqrMagnitude<1.12f) separation+=d.normalized*(1.06f-d.magnitude)*5;
                }
                if(distance<.99f && _time>m.bite+.55f && _time>m.stun)
                {
                    m.bite=_time+.60f;
                    m.anim.SetTrigger(Attack);
                }
                bool chase=_time>m.bite && _time>m.stun;
                if(chase && Mathf.Abs(offset.x)>.12f) m.facing=offset.x<0?-1:1;
                Face(t,m.facing);
                Vector2 drift=new Vector2(-toward.y,toward.x)*(.43f*Mathf.Sin(_time*2+i*3.7f));
                Vector2 v=chase && distance>.79f?toward*(1.31f+.14f*(i%6))+drift:Vector2.zero;
                if(distance<.78f) v-=toward*(.78f-distance)*8;
                m.anim.SetBool(Running,chase && v.sqrMagnitude>.1f);
                pos=Limit(pos+(v+separation+m.push)*dt);
                m.push*=Mathf.Exp(-5*dt);
                t.position=pos;
                m.layer.sortingOrder=1000-Mathf.RoundToInt(pos.y*100);
            }
        }
    }
}
