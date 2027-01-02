using System.Collections.Generic;
using CodeBase.Enemy;
using CodeBase.Logic.Arena;
using CodeBase.StaticData.Arena;
using UnityEngine;

namespace Duskward
{
    // Shared scenery only. The study owns its controls and pursuit simulation.
    public class ForestScenery : MonoBehaviour
    {
        public Sprite shade;
        protected float _clock;
        private bool _combat;
        private Transform _follow;
        private ForestProp[] _siteProps;
        private ForestProp _treeProp, _thicketProp;
        // The thicket prefab is authored for this radius and scaled up for bigger obstacles.
        private const float ThicketRadius=1.7f;
        private const float ScanInterval=.2f, TallProp=6;
        private static readonly Collider2D[] Overlaps=new Collider2D[64];
        private static readonly ContactFilter2D EveryLayer=new ContactFilter2D{useTriggers=true};
        private readonly List<bool> _hides=new();
        private float _scanTimer;
        public void Follow(Transform actor) => _follow = actor;

        public void BuildCombat(DuskwardStyle style, ArenaLayout layout, int mapSeed)
        {
            _combat = true;
            atlas = style.landmarks;
            soil = style.soil;
            shade = style.shadow;
            dressing = layout.Dressing;
            _siteProps = style.forestSites;
            _treeProp = style.forestTree;
            _thicketProp = style.forestThicket;
            PrepareArt();
            BuildTerrain(mapSeed);
            Physics2D.SyncTransforms();
        }

        protected void LateUpdate()
        {
            if (!_combat || !_follow || Time.deltaTime <= 0) return;
            _clock += Time.deltaTime;
            Wind(_follow.position);
        }

        public Texture2D atlas, soil;
        public ArenaDressingStaticData dressing;
        public int seed = 421;
        public const float Width=324, Height=180;
        private static readonly Rect Bounds=new Rect(-162,-90,Width,Height);
        protected static readonly string[] Labels={"Lantern Oak","Graveyard","Moon Shrine","Lost Camp","Glowcap Grove","Old Ruins","Rune Circle","Wild Oak","Thicket"};
        protected readonly List<Prop> _props=new();
        private readonly List<SpriteRenderer> _lights=new();
        private readonly List<Object> _owned=new();
        private readonly Sprite[] _art=new Sprite[9];
        protected readonly Vector2[] _sites=new Vector2[7];
        private readonly int[] _cycles=new int[30];
        private readonly Transform[] _leaves=new Transform[30];
        private readonly Transform[] _fog=new Transform[32];
        private readonly Vector2[] _mistOrigins=new Vector2[32];
        private Sprite _tile,_glow,_leaf,_mist,_stone;
        private Transform _terrain;
        private System.Random _rng;
        protected bool _map;
        protected struct Prop
        {
            public Vector2 p;
            public float radius;
            public SpriteRenderer view;
        }

        protected static int Order(Vector2 p)=>-Mathf.RoundToInt(p.y*32);
        protected float Roll(float a,float b)=>Mathf.Lerp(a,b,(float)_rng.NextDouble());
        private T Keep<T>(T obj) where T:Object { _owned.Add(obj); return obj; }
        protected void OnDestroy(){ foreach(var asset in _owned) if(asset) Destroy(asset); }

        protected SpriteRenderer Draw(Sprite sprite,string label,Transform parent,Vector2 pos,float w,int order)
        {
            var sr=new GameObject(label).AddComponent<SpriteRenderer>();
            sr.transform.SetParent(parent,false);
            sr.transform.position=pos;
            sr.sprite=sprite;
            sr.transform.localScale=Vector3.one*(w/sprite.bounds.size.x);
            sr.sortingOrder=_combat && order>3000 ? 1 : order;
            return sr;
        }

        protected void PrepareArt()
        {
            // Pixel rectangles in the illustrated sheet, with pivots at the solid footprint.
            int[,] rects={{18,49,419,415,366},{438,79,817,399,339},{826,90,1241,402,335},
                {22,470,421,796,707},{428,476,820,802,716},{827,457,1243,802,714},
                {8,886,434,1198,1115},{435,850,831,1200,1145},{838,877,1234,1194,1129}};
            for(int i=0;i<9;i++)
            {
                int x=rects[i,0], y=rects[i,1], bottom=rects[i,3];
                _art[i]=Keep(Sprite.Create(atlas,new Rect(x,atlas.height-bottom,rects[i,2]-x,bottom-y),
                    new Vector2(.5f,(bottom-rects[i,4])/(float)(bottom-y)),100,0,SpriteMeshType.FullRect));
            }
            _tile=Keep(Sprite.Create(soil,new Rect(0,0,soil.width,soil.height),Vector2.one*.5f,100,0,SpriteMeshType.FullRect));
            _glow=Paint(128,(x,y)=>new Color(1,1,1,Mathf.Pow(Mathf.Clamp01(1-x*x-y*y),4)));
            _mist=Paint(256,(x,y)=>new Color(1,1,1,Mathf.Pow(Mathf.Clamp01(1-x*x-y*y),2)
                *Mathf.Clamp01(1.7f*Mathf.PerlinNoise(7+x*3,9+y*4)-.4f)));
            _leaf=Paint(48,(x,y)=>{
                float d=1-x*x-Mathf.Abs(y+.18f*x*x)*1.95f;
                return d<0?Color.clear:d<.18f?new Color(.13f,.02f,.08f):new Color(.96f,.23f,.24f);
            });
            _stone=Paint(64,(x,y)=>{
                float edge=Mathf.Max(Mathf.Abs(x+.17f*y),Mathf.Abs(y*1.8f))+.16f*Mathf.Abs(x*y);
                return edge>.97f?Color.clear:edge>.85f?new Color(.13f,.04f,.105f):
                    y<-.29f?new Color(.29f,.13f,.22f):new Color(.52f,.27f,.37f);
            });
        }

        private Sprite Paint(int n,System.Func<float,float,Color> sample)
        {
            var t=Keep(new Texture2D(n,n,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Clamp});
            for(int y=0;y<n;y++) for(int x=0;x<n;x++) t.SetPixel(x,y,sample(2f*x/n-1,2f*y/n-1));
            t.Apply(true,true);
            return Keep(Sprite.Create(t,new Rect(0,0,n,n),Vector2.one*.5f,100,0,SpriteMeshType.FullRect));
        }

        protected void BuildTerrain(int value)
        {
            seed=value;
            _rng=new System.Random(seed);
            if(_terrain){ _terrain.gameObject.SetActive(false); Destroy(_terrain.gameObject); }
            _terrain=new GameObject("Forest "+seed).transform;
            _terrain.SetParent(transform,false);
            _props.Clear();
            _lights.Clear();
            for(int y=-3;y<=3;y++) for(int x=-4;x<=4;x++)
            {
                var tile=Draw(_tile,"Soil",_terrain,new Vector2(46*x,46*y),46.04f,-9000);
                tile.flipX=(x&1)==1;
                tile.flipY=(y&1)==1;
            }
            // A shuffled set of sectors guarantees seven distinct destinations and clear routes.
            Vector2[] slots={new(-111,52),new(-15,55),new(106,54),new(-116,-3),new(115,-6),new(-72,-56),new(69,-56)};
            for(int i=slots.Length-1;i>0;i--){ int j=_rng.Next(i+1); (slots[i],slots[j])=(slots[j],slots[i]); }
            float[] widths={29,21,22,20,23,20,21};
            for(int i=0;i<7;i++)
            {
                Vector2 p=i==0 ? new Vector2(_rng.Next(2)==0?-21:21,Roll(3,8)) :
                    slots[i]+new Vector2(Roll(-13,13),Roll(-6,6));
                _sites[i]=p;
                if(_combat) Spawn(_siteProps[i],p,Measure(_siteProps[i]),1,false);
                else Place(i,p,widths[i],i==0?6:7.5f);
                for(int k=0;k<4;k++) Paving(p+new Vector2(Roll(-3,3),-6-2.1f*k));
            }
            float treeRadius=_combat?Measure(_treeProp):3.1f;
            float thicketRadius=_combat?Measure(_thicketProp):ThicketRadius;
            foreach(var entry in ArenaDressingGenerator.Generate(dressing,Bounds,Vector2.zero,seed))
            {
                bool tree=entry.Radius>=2.15f && _rng.NextDouble()<.55;
                float scale=tree?1:Mathf.Max(1,entry.Radius/ThicketRadius);
                float r=(tree?treeRadius:thicketRadius)*scale;
                if(!Free(entry.Position,r+6) || (entry.Position-_sites[0]).magnitude<=19) continue;
                if(_combat) Spawn(tree?_treeProp:_thicketProp,entry.Position,r,scale,Roll(0,1)>.5f);
                else Place(tree?7:8,entry.Position,r*(tree?3.7f:2.7f),r);
            }
            for(int k=0;k<104;k++)
            {
                Vector2 p=new Vector2(Roll(-154,154),Roll(-82,82));
                if(Free(p,2.5f)) Paving(p);
            }
            Border();
            Atmosphere();
        }

        private void Paving(Vector2 p)
        {
            for(int i=0;i<3;i++)
            {
                var s=Draw(_stone,"Flagstone",_terrain,p+new Vector2(i*1.66f,i*.7f+Roll(-.45f,.45f)),Roll(1.35f,2.2f),-8100);
                s.transform.rotation=Quaternion.Euler(0,0,Roll(-14,14));
                s.color=new Color(1,1,1,.74f);
            }
        }

        // Spacing follows the colliders, so they can be edited in the prefabs alone.
        private float Measure(ForestProp prefab)
        {
            var probe=Instantiate(prefab,_terrain);
            Physics2D.SyncTransforms();
            float radius=probe.FootprintRadius();
            DestroyImmediate(probe.gameObject);
            return radius;
        }

        private void Spawn(ForestProp prefab,Vector2 p,float radius,float scale,bool flip)
        {
            var prop=Instantiate(prefab,p,Quaternion.identity,_terrain);
            prop.transform.localScale=Vector3.Scale(prop.transform.localScale,new Vector3(flip?-scale:scale,scale,1));
            _props.Add(new Prop{p=p,radius=radius,view=prop.View});
            _lights.AddRange(prop.Lights);
        }

        // The study scene draws the props itself; the combat arena uses prefabs (Spawn).
        private void Place(int id,Vector2 p,float w,float radius)
        {
            var sr=Draw(_art[id],Labels[id],_terrain,p,w,Order(p));
            sr.flipX=id>=7 && Roll(0,1)>.5f;
            _props.Add(new Prop{p=p,radius=radius,view=sr});
            var shadow=Draw(shade,"Shade",_terrain,p,w*.93f,-5100);
            shadow.transform.localScale=Vector3.Scale(shadow.transform.localScale,new Vector3(1,.24f,1));
            shadow.color=new Color(.12f,.015f,.1f,.57f);
            if(id==0)
            {
                LightAt(p+new Vector2(-7.6f,6.6f),false);
                LightAt(p+new Vector2(5.2f,7.4f),false);
                LightAt(p+new Vector2(9.4f,10.1f),false);
            }
            if(id==4||id==1||id==2||id==6)
                LightAt(p+Vector2.up*(id==1?9:4),id==4||id==1);
        }

        private void LightAt(Vector2 pos,bool cool)
        {
            var s=Draw(_glow,"Radiance",_terrain,pos,cool?16:11,3600);
            s.color=cool?new Color(.28f,1,.87f,.32f):new Color(1,.62f,.14f,.38f);
            _lights.Add(s);
        }

        private void Border()
        {
            for(int side=0;side<4;side++)
            {
                bool vertical=side<2;
                float end=vertical?102:174;
                float sign=side%2==0?1:-1;
                for(int row=0;row<2;row++)
                for(float a=-end;a<end+8;a+=Roll(7,10))
                {
                    float depth=Roll(1,4)+row*9+(side==3?10:0);
                    Vector2 p=vertical?new Vector2((162+depth)*sign,a):new Vector2(a,(90+depth)*sign);
                    var sr=Draw(_art[7],"Woodline",_terrain,p,Roll(14,21),-3550-Mathf.RoundToInt(p.y)-row*300);
                    sr.flipX=Roll(0,1)>.5f;
                    sr.color=row==1?new Color(.33f,.24f,.43f):new Color(.6f,.48f,.64f);
                }
            }
        }

        private void Atmosphere()
        {
            for(int i=0;i<_fog.Length;i++)
            {
                float t=i%8/7f;
                var p=i<16?new Vector2(Mathf.Lerp(-158,158,t),i<8?86:-86):new Vector2(i<24?-158:158,Mathf.Lerp(-89,89,t));
                _mistOrigins[i]=p;
                var sr=Draw(_mist,"Violet mist",_terrain,p,Roll(54,80),3800);
                sr.color=new Color(.63f,.34f,.79f,.37f);
                sr.transform.localScale=Vector3.Scale(sr.transform.localScale,new Vector3(1,.32f,1));
                if(i>=16) sr.transform.rotation=Quaternion.Euler(0,0,90);
                _fog[i]=sr.transform;
            }
            for(int i=0;i<_leaves.Length;i++) _leaves[i]=Draw(_leaf,"Leaf",_terrain,Vector2.zero,.8f,3300).transform;
        }

        protected void Wind(Vector2 p)
        {
            for(int i=0;i<_lights.Count;i++)
            {
                var l=_lights[i];
                Color c=l.color;
                c.a=.27f+.115f*Mathf.Sin(_clock*4+i*2)+.07f*Mathf.Sin(_clock*9+i);
                l.color=c;
            }
            for(int i=0;i<_fog.Length;i++)
                _fog[i].position=_mistOrigins[i]+new Vector2(7*Mathf.Sin(_clock*.27f+i),3*Mathf.Cos(_clock*.39f+2*i));
            for(int i=0;i<_leaves.Length;i++)
            {
                float cycle=_clock/(4+i%4)+i*.618f;
                float u=Mathf.Repeat(cycle,1);
                float phase=i*3.41f+Mathf.Floor(cycle)*1.4f;
                var leaf=_leaves[i];
                if(_cycles[i]!=Mathf.FloorToInt(cycle)+1 || leaf.position==Vector3.zero)
                {
                    _cycles[i]=Mathf.FloorToInt(cycle)+1;
                    leaf.position=p+new Vector2(34*Mathf.Sin(phase),18*Mathf.Cos(phase*2)+8);
                }
                float wind=9*u+phase;
                float size=1.7f*Mathf.Sin(u*Mathf.PI);
                leaf.localScale=new Vector3(size,size*(.2f+.8f*Mathf.Abs(Mathf.Sin(wind))),1);
                leaf.rotation=Quaternion.Euler(0,0,60*Mathf.Sin(wind));
                leaf.position+=new Vector3(1+3*Mathf.Sin(wind),-3.2f,0)*Time.deltaTime;
            }
            FindHiddenEnemies();
            for(int i=0;i<_props.Count;i++)
            {
                var prop=_props[i];
                if(!prop.view.isVisible) continue;
                var b=prop.view.bounds;
                bool cover=!_map && p.y>prop.p.y && p.y<b.max.y && Mathf.Abs(p.x-prop.p.x)<b.extents.x+1;
                var c=prop.view.color;
                c.a=Mathf.MoveTowards(c.a,cover?.26f:_hides[i]?.5f:1,Time.deltaTime*6);
                prop.view.color=c;
            }
        }

        // Tall scenery also fades a little while an enemy stands behind it. Checked a few times a second.
        private void FindHiddenEnemies()
        {
            while(_hides.Count<_props.Count) _hides.Add(false);
            if(!_combat || (_scanTimer-=Time.deltaTime)>0) return;
            _scanTimer=ScanInterval;
            for(int i=0;i<_props.Count;i++)
            {
                var prop=_props[i];
                var b=prop.view.bounds;
                _hides[i]=prop.view.isVisible && b.size.y>=TallProp && EnemyBehind(prop.p,b);
            }
        }

        private static bool EnemyBehind(Vector2 foot,Bounds b)
        {
            var min=new Vector2(b.min.x+b.size.x*.1f,foot.y);
            var max=new Vector2(b.max.x-b.size.x*.1f,b.max.y);
            int count=Physics2D.OverlapArea(min,max,EveryLayer,Overlaps);
            for(int i=0;i<count;i++)
            {
                var enemy=Overlaps[i].GetComponentInParent<EnemyHealth>();
                if(enemy && enemy.Current>0 && enemy.transform.position.y>foot.y) return true;
            }
            return false;
        }

        protected bool Free(Vector2 p,float margin)
        {
            if(Mathf.Abs(p.x)>162-margin||Mathf.Abs(p.y)>90-margin)return false;
            foreach(var ob in _props) if((p-ob.p).sqrMagnitude<(ob.radius+margin)*(ob.radius+margin))return false;
            return true;
        }

    }
}
