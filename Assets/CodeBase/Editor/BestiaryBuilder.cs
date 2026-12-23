using System.Collections.Generic;
using System.Linq;
using CodeBase.StaticData.Enemy;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Duskward.Editor
{
    public static class BestiaryBuilder
    {
        internal const string Dir = "Assets/DuskwardArt/Bestiary/";

        internal static SpriteRect Part(string name, int x, int y, int w, int h, int px, int py) =>
            new SpriteRect { name = name, rect = new Rect(x,1024-y-h,w,h),
                alignment = SpriteAlignment.Custom, pivot = new Vector2((px-x)/(float)w,1-(py-y)/(float)h),
                spriteID = GUID.Generate() };

        internal static Dictionary<string,Sprite> Slice(string sheet, params SpriteRect[] parts)
        {
            string path = Dir + sheet + ".png";
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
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
            var old = dp.GetSpriteRects().ToDictionary(s=>s.name);
            foreach (var p in parts)
                if (old.TryGetValue(p.name, out var original)) p.spriteID = original.spriteID;
            dp.SetSpriteRects(parts);
            dp.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(
                parts.Select(p=>new SpriteNameFileIdPair(p.name,p.spriteID)).ToList());
            dp.Apply();
            imp.SaveAndReimport();
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToDictionary(s=>s.name);
        }

        [MenuItem("Tools/Duskward/Rebuild forest enemies")]
        public static void Build()
        {
            var sprites = Slice("Wanderers",
                Part("Hood",16,12,355,354,199,277), Part("Coat",409,45,350,320,578,202),
                Part("Arm",829,8,260,365,954,112), Part("Cleaver",1162,110,364,205,1253,195),
                Part("Boar",15,380,364,300,155,547), Part("Mane",393,381,376,299,577,536),
                Part("Hoof",865,418,186,255,958,490), Part("Tail",1200,403,291,263,1271,627),
                Part("Witch",14,697,365,327,236,931), Part("Cape",400,736,340,271,592,821),
                Part("Staff",870,684,192,334,942,886), Part("Boot",1263,785,163,157,1336,830));
            foreach (var pair in Slice("Wisps",
                Part("Spore",25,32,358,324,209,199), Part("Wick",502,93,181,197,553,250),
                Part("Spark",784,12,355,350,957,189), Part("Toe",1268,122,156,164,1340,176),
                Part("Bat",108,370,236,298,231,535), Part("WingL",406,373,350,270,693,557),
                Part("WingR",817,373,328,270,876,556), Part("Bolt",1164,368,362,298,1247,447),
                Part("Spirit",83,682,285,335,220,834), Part("WispA",403,756,353,183,698,852),
                Part("WispB",812,755,321,189,1067,868), Part("Heal",1234,735,225,220,1341,848)))
                sprites.Add(pair.Key, pair.Value);
            var style = Resources.Load<DuskwardStyle>("StaticData/DuskwardStyle");
            sprites.Add("Shadow",style.shadow);
            var scene = EditorSceneManager.NewPreviewScene();
            var rigs = new List<ForestEnemyRig>();
            try
            {
                GameObject New(string name)
                {
                    var go = new GameObject(name);
                    SceneManager.MoveGameObjectToScene(go,scene);
                    return go;
                }
                Transform Add(Transform parent,string key,float x,float y,float scale,int order)
                {
                    var go = New(key);
                    var t = go.transform;
                    t.SetParent(parent,false);
                    t.localPosition = new Vector3(x,y);
                    t.localScale = new Vector3(scale,scale,1);
                    if (key == "Body") return t;
                    var renderer = go.AddComponent<SpriteRenderer>();
                    renderer.sprite = sprites[key];
                    renderer.sortingOrder = order;
                    return t;
                }
                ForestEnemyRig Start(EnemyTypeId kind,float y,float width)
                {
                    var root = New(kind.ToString());
                    root.AddComponent<SortingGroup>();
                    var rig = root.AddComponent<ForestEnemyRig>();
                    rig.kind = kind;
                    rig.body = Add(root.transform,"Body",0,y,1,0);
                    var shadow = Add(root.transform,"Shadow",0,0,1,-2);
                    shadow.localScale = new Vector3(width * .74f,.112f * width,1);
                    shadow.GetComponent<SpriteRenderer>().color = new Color(.08f,.02f,.09f,.72f);
                    return rig;
                }
                void Save(ForestEnemyRig puppet)
                {
                    var prefab = PrefabUtility.SaveAsPrefabAsset(puppet.gameObject,Dir + puppet.kind + ".prefab");
                    rigs.Add(prefab.GetComponent<ForestEnemyRig>());
                }

                var r = Start(EnemyTypeId.Tank,1.34f,1.43f);
                r.rearLeft = Add(r.body,"Boot",-.73f,-.88f,.56f,1);
                r.rearRight = Add(r.body,"Boot",.72f,-.88f,.56f,1);
                Add(r.body,"Coat",0,0,.84f,3);
                r.right = Add(r.body,"Arm",1.02f,.55f,.70f,2);
                r.head = Add(r.body,"Hood",.22f,.49f,.68f,5);
                r.left = Add(r.body,"Arm",-1.03f,.56f,.72f,8);
                r.prop = Add(r.left,"Cleaver",.40f,-1.85f,.88f,7);
                Save(r);

                r = Start(EnemyTypeId.Charger,1.23f,1.53f);
                r.prop = Add(r.body,"Tail",-1.52f,-.15f,.52f,1);
                r.prop.localScale = new Vector3(-.52f,.52f,1);
                r.rearLeft = Add(r.body,"Hoof",-.89f,-.26f,.61f,4);
                r.rearRight = Add(r.body,"Hoof",-.69f,-.17f,.59f,1);
                r.left = Add(r.body,"Hoof",.37f,-.27f,.6f,4);
                r.right = Add(r.body,"Hoof",.68f,-.18f,.57f,1);
                Add(r.body,"Mane",-.33f,.18f,.84f,3);
                r.head = Add(r.body,"Boar",.60f,-.02f,.79f,6);
                Save(r);

                r = Start(EnemyTypeId.Caster,1.08f,.79f);
                r.left = Add(r.body,"Boot",-.22f,-.77f,.35f,1);
                r.right = Add(r.body,"Boot",.30f,-.75f,.35f,1);
                Add(r.body,"Cape",0,0,.58f,3);
                r.head = Add(r.body,"Witch",.04f,.26f,.61f,4);
                r.prop = Add(r.body,"Staff",.54f,-.21f,.74f,6);
                Save(r);

                r = Start(EnemyTypeId.Kamikadze,.78f,.64f);
                Add(r.body,"Spore",0,0,.44f,4);
                r.left = Add(r.body,"Toe",-.29f,-.49f,.35f,5);
                r.right = Add(r.body,"Toe",.28f,-.49f,.35f,5);
                r.prop = Add(r.body,"Wick",.07f,.55f,.32f,2);
                r.extra = Add(r.body,"Spark",.34f,.91f,.18f,6);
                Save(r);

                r = Start(EnemyTypeId.Ranger,1.32f,.52f);
                r.left = Add(r.body,"WingL",-.27f,0,.40f,2);
                r.right = Add(r.body,"WingR",.26f,0,.40f,1);
                r.head = Add(r.body,"Bat",0,0,.45f,3);
                r.prop = Add(r.body,"Bolt",.18f,-.24f,.31f,5);
                r.prop.gameObject.SetActive(false);
                Save(r);

                r = Start(EnemyTypeId.Healer,1.36f,.58f);
                r.head = Add(r.body,"Spirit",.13f,0,.56f,3);
                r.left = Add(r.body,"WispA",.04f,-.18f,.54f,2);
                r.right = Add(r.body,"WispB",-.09f,-.55f,.49f,1);
                r.prop = Add(r.body,"Heal",.85f,.58f,.36f,5);
                r.prop.gameObject.SetActive(false);
                Save(r);

                style.enemies = rigs.Concat(style.enemies.Where(old => old && rigs.All(r => r.kind != old.kind))).ToArray();
                EditorUtility.SetDirty(style);
                AssetDatabase.SaveAssets();
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}