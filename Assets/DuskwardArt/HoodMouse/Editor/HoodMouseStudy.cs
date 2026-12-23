using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Duskward.Editor
{
    public static class HoodMouseStudy
    {
        const string Dir = "Assets/DuskwardArt/HoodMouse/";
        const string Sheet = Dir + "Parts.png";
        const string Prefab = Dir + "HoodMouse.prefab";
        static readonly string[] Names = { "Idle", "Run", "Bite" };

        static SpriteRect Cell(string name, int x, int y, int w, int h, int px, int py)
        {
            return new SpriteRect { name = name, rect = new Rect(x,1024-y-h,w,h),
                alignment = SpriteAlignment.Custom, pivot = new Vector2((px-x)/(float)w,1-(py-y)/(float)h),
                spriteID = GUID.Generate() };
        }

        public static string Build()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(Prefab)) return "Already built";
            var imp = (TextureImporter)AssetImporter.GetAtPath(Sheet);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Multiple;
            imp.spritePixelsPerUnit = 100;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var dp = factory.GetSpriteEditorDataProviderFromObject(imp);
            dp.InitSpriteEditorDataProvider();
            var cells = new[] {
                Cell("Hood",38,62,456,436,305,340), Cell("Coat",545,126,444,349,750,340),
                Cell("Tail",1057,104,447,375,1112,414), Cell("Fore",130,650,245,276,300,715),
                Cell("Rear",620,620,274,329,785,686), Cell("Jaw",1131,675,300,220,1360,755)
            };
            dp.SetSpriteRects(cells);
            dp.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(
                cells.Select(s=>new SpriteNameFileIdPair(s.name,s.spriteID)).ToList());
            dp.Apply();
            imp.SaveAndReimport();
            var art = AssetDatabase.LoadAllAssetsAtPath(Sheet).OfType<Sprite>().ToDictionary(x=>x.name);
            var scene=EditorSceneManager.NewPreviewScene();
            try
            {
                var root = new GameObject("HoodMouse");
                SceneManager.MoveGameObjectToScene(root,scene);
                var animator=root.AddComponent<Animator>();
                Transform Add(Transform parent,string name,string key,float x,float y,float scale,int order)
                {
                    var go = new GameObject(name);
                    SceneManager.MoveGameObjectToScene(go,scene);
                    var tr=go.transform;
                    tr.SetParent(parent,false);
                    tr.localPosition=new Vector3(x,y,0);
                    tr.localScale=Vector3.one*scale;
                    if(key!=null)
                    {
                        var sr=go.AddComponent<SpriteRenderer>();
                        sr.sprite=art[key];
                        sr.sortingOrder=order;
                    }
                    return tr;
                }
                var body=Add(root.transform,"Body",null,0,1,1,0);
                Add(body,"Coat","Coat",0,0,.53f,4);
                Add(body,"Tail","Tail",.72f,.02f,.43f,0);
                var neck=Add(body,"Neck",null,-.45f,.42f,1,0);
                Add(neck,"Hood","Hood",0,0,.55f,8);
                Add(neck,"Jaw","Jaw",-.16f,-.28f,.46f,7);
                for(int i=0;i<4;i++)
                {
                    bool fore=i<2, far=i%2==1;
                    var paw=Add(body,"Paw"+i,fore?"Fore":"Rear",0,0,fore?.51f:.43f,far?1:3);
                    if(far) paw.GetComponent<SpriteRenderer>().color=new Color(.68f,.55f,.65f);
                }
                var ctrl=AnimatorController.CreateAnimatorControllerAtPath(Dir+"HoodMouse.controller");
                ctrl.AddParameter("Running",AnimatorControllerParameterType.Bool);
                ctrl.AddParameter("Attack",AnimatorControllerParameterType.Trigger);
                var sm=ctrl.layers[0].stateMachine;
                var states=new AnimatorState[3];
                for(int i=0;i<3;i++)
                {
                    var clip=MakeClip(i);
                    AssetDatabase.CreateAsset(clip,Dir+Names[i]+".anim");
                    states[i]=sm.AddState(Names[i],new Vector3(320,70+100*i));
                    states[i].motion=clip;
                }
                sm.defaultState=states[0];
                for(int i=0;i<2;i++)
                {
                    var change=states[i].AddTransition(states[1-i]);
                    change.hasExitTime=false;
                    change.duration=.09f;
                    change.AddCondition(i==0?AnimatorConditionMode.If:AnimatorConditionMode.IfNot,0,"Running");
                    var back=states[2].AddTransition(states[i]);
                    back.hasExitTime=true;
                    back.exitTime=.93f;
                    back.duration=.06f;
                    back.AddCondition(i==1?AnimatorConditionMode.If:AnimatorConditionMode.IfNot,0,"Running");
                }
                var attack=sm.AddAnyStateTransition(states[2]);
                attack.canTransitionToSelf=false;
                attack.hasExitTime=false;
                attack.duration=.04f;
                attack.AddCondition(AnimatorConditionMode.If,0,"Attack");
                animator.runtimeAnimatorController=ctrl;
                root.AddComponent<UnityEngine.Rendering.SortingGroup>();
                PrefabUtility.SaveAsPrefabAsset(root,Prefab);
                AssetDatabase.SaveAssets();
                return "Built "+art.Count+" sprites";
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        static AnimationClip MakeClip(int mode)
        {
            bool run=mode==1, hit=mode==2;
            float duration=run?.44f:hit?.6f:1.6f;
            var clip=new AnimationClip {name=Names[mode],frameRate=60};
            var settings=AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime=!hit;
            AnimationUtility.SetAnimationClipSettings(clip,settings);
            void Curve(string part,string prop,params float[] values)
            {
                var curve=new AnimationCurve();
                for(int k=0;k<values.Length;k++) curve.AddKey(k*duration/(values.Length-1),values[k]);
                for(int k=0;k<values.Length;k++) curve.SmoothTangents(k,0);
                clip.SetCurve("Body"+(part==""?"":"/"+part),typeof(Transform),prop,curve);
            }
            const string z="localEulerAnglesRaw.z", y="m_LocalPosition.y", x="m_LocalPosition.x";

            Curve("",y,run?new[]{.91f,1.04f,.91f,1.04f,.91f}:hit?new[]{1f,.91f,.79f,.96f,1.04f,.85f,.88f,.97f,1f}:new[]{1f,1.045f,1f});
            Curve("",x,hit?new[]{0f,.09f,.21f,-.18f,-.55f,-.51f,-.28f,-.08f,0f}:new[]{0f,0f});
            Curve("",z,run?new[]{3f,-4,3,-4,3}:hit?new[]{0f,4,7,-6,-8,6,3,1,0}:new[]{0f,1,0});
            Curve("Neck",z,run?new[]{-2f,4,-2,4,-2}:hit?new[]{0f,-3,-9,-17,-12,4,2,0,0}:new[]{0f,-2,1,-4,0});
            Curve("Neck/Jaw",z,hit?new[]{0f,4,11,29,34,-4,0,2,0}:run?new[]{4f,10,3,8,4}:new[]{0f,3,0});
            Curve("Tail",z,run?new[]{-19f,-5,-23,-9,-19}:hit?new[]{0f,11,18,6,-23,-30,-14,3,0}:new[]{0f,9,2,-7,0});
            for(int i=0;i<4;i++)
            {
                var path="Paw"+i;
                var xs=new float[33]; var ys=new float[33]; var angles=new float[33];
                for(int k=0;k<=32;k++)
                {
                    float phase=k*Mathf.PI/16;
                    float stride=phase+(i==0||i==3?0:Mathf.PI);
                    float reach=run?-Mathf.Sin(stride):0;
                    float lift=run?Mathf.Max(0,Mathf.Cos(stride)):0;
                    float lunge=hit?Mathf.Pow(Mathf.Sin(phase*.5f),4):0;
                    xs[k]=new[]{-.25f,-.51f,.65f,.43f}[i]+reach*.13f+(i<2?-.1f:.15f)*lunge;
                    ys[k]=-.06f+lift*.29f+(i<2?.09f:0)*lunge;
                    angles[k]=(i<2?19f:8f)+reach*29+(i<2?-23:21)*lunge;
                }
                Curve(path,x,xs);
                Curve(path,y,ys);
                Curve(path,z,angles);
            }
            return clip;
        }
    }
}
