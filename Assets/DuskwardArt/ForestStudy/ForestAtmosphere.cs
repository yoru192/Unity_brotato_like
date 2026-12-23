using UnityEngine;

namespace Duskward
{
    // Local to the illustration study. The original scene and material stay untouched.
    public sealed class ForestAtmosphere : MonoBehaviour
    {
        private SpriteRenderer _ground;
        private Material _original, _evening;
        private Texture2D _mist, _leafTexture;
        private Sprite _leaf;
        private float _clock;
        private readonly Transform[] _leaves = new Transform[10];

        // Branch tips in the 1672 x 941 background, measured from the upper left.
        private static readonly Vector2[] Branches =
        {
            new(176,61), new(526,38), new(1043,67), new(1509,51), new(258,108),
            new(1398,680), new(401,60), new(88,215), new(1160,63), new(221,689)
        };

        private void Start()
        {
            _ground = GetComponent<SpriteRenderer>();
            _original = _ground.sharedMaterial;
            _mist = MakeMist();
            _evening = new Material(Resources.Load<Shader>("Duskward/ForestEvening"));
            _evening.SetTexture("_Mist", _mist);
            _ground.sharedMaterial = _evening;

            _leafTexture = MakeLeaf();
            _leaf = Sprite.Create(_leafTexture, new Rect(0,0,64,40), new Vector2(.5f,.5f), 100);
            for (int i=0; i<_leaves.Length; i++)
            {
                var leaf = new GameObject("Drifting leaf").AddComponent<SpriteRenderer>();
                leaf.transform.SetParent(transform, false);
                leaf.sprite = _leaf;
                leaf.sortingOrder = _ground.sortingOrder+1;
                leaf.color = i%3==0 ? new Color(1,.69f,.49f) : new Color(.87f,.44f,.49f);
                _leaves[i] = leaf.transform;
            }
        }

        private void Update()
        {
            _clock += Time.deltaTime;
            for (int i=0; i<_leaves.Length; i++)
            {
                float cycle = _clock/(7.5f+i*.24f)+i*.618034f;
                float age = Mathf.Repeat(cycle,1f);
                float phase = i*2.4f+Mathf.Floor(cycle)*3.8f;
                float u = Mathf.Clamp01(age/.53f);
                float flutter = 11*u+phase;
                var leaf = _leaves[i];
                float direction = Branches[i].x<836 ? 1 : -1;
                float x = Branches[i].x + direction*(u*122+42*Mathf.Sin(flutter)+16*Mathf.Sin(phase));
                float y = Branches[i].y + u*(i==5 || i==9 ? 170 : 320) + 10*Mathf.Sin(flutter*2);
                leaf.localPosition = new Vector3((x-836)/100,(470.5f-y)/100,0);
                leaf.localRotation = Quaternion.Euler(0,0,phase*45+direction*62*Mathf.Sin(flutter));
                float size = (.30f+.045f*(i%4))*Mathf.SmoothStep(0,1,age*18)
                             *(1-Mathf.SmoothStep(0,1,(age-.56f)*9));
                leaf.localScale = new Vector3(size,size*(.2f+.8f*Mathf.Abs(Mathf.Cos(flutter*1.4f))),1);
            }
        }

        private static Texture2D MakeMist()
        {
            const int n=256;
            var tex=new Texture2D(n,n,TextureFormat.RGBA32,true,true) { wrapMode=TextureWrapMode.Repeat };
            var pixels=new Color32[n*n];
            for(int y=0;y<n;y++)
            for(int x=0;x<n;x++)
            {
                float u=x/(float)n, v=y/(float)n;
                float sum=0;
                for(int k=0;k<3;k++)
                {
                    float f=5<<k;
                    float a=u*f+31, b=v*f+42;
                    float row=Mathf.Lerp(Mathf.PerlinNoise(a,b),Mathf.PerlinNoise(a-f,b),u);
                    float next=Mathf.Lerp(Mathf.PerlinNoise(a,b-f),Mathf.PerlinNoise(a-f,b-f),u);
                    sum+=Mathf.Lerp(row,next,v)/(1<<k);
                }
                byte value=(byte)(255*Mathf.Clamp01(.5f+(sum-.875f)*1.15f));
                pixels[y*n+x]=new Color32(value,value,value,255);
            }
            tex.SetPixels32(pixels);
            tex.Apply(true,true);
            return tex;
        }

        private static Texture2D MakeLeaf()
        {
            var tex=new Texture2D(64,40,TextureFormat.RGBA32,true) { wrapMode=TextureWrapMode.Clamp };
            for(int y=0;y<40;y++)
            for(int x=0;x<64;x++)
            {
                float u=(x-4)/57f;
                float v=y-14-8*Mathf.Sin(u*Mathf.PI);
                float edge=15*Mathf.Sin(Mathf.Clamp01(u)*Mathf.PI)-Mathf.Abs(v);
                bool stem=x<14 && Mathf.Abs(v)<1.8f;
                Color col=edge<3 || (Mathf.Abs(v)<1.5f && x<43)
                    ? new Color(.13f,.035f,.1f) : v>0 ? new Color(1,.75f,.57f) : new Color(.78f,.44f,.44f);
                col.a=stem?1:Mathf.Clamp01(edge);
                tex.SetPixel(x,y,col);
            }
            tex.Apply(true,true);
            return tex;
        }

        private void OnDestroy()
        {
            if (_ground) _ground.sharedMaterial=_original;
            foreach(var leaf in _leaves) if(leaf) Destroy(leaf.gameObject);
            Destroy(_evening);
            Destroy(_mist);
            Destroy(_leaf);
            Destroy(_leafTexture);
        }
    }
}
