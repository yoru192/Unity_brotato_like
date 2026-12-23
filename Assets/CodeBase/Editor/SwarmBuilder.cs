using System.Collections.Generic;
using System.Linq;
using CodeBase.StaticData.Enemy;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Duskward.Editor
{
    /// <summary>
    /// Builds the second bestiary sheet: the Brood Queen with her larva, the shield scarab and the splitters.
    /// Joints are given in pixels of the artist's assembled picture (art-drafts/bestiary-2/assembled.png),
    /// so a part can be checked against it directly.
    /// </summary>
    public static class SwarmBuilder
    {
        private sealed class Puppet
        {
            public ForestEnemyRig Rig;
            public Vector2 Foot;
            public float Unit;
        }

        [MenuItem("Tools/Duskward/Rebuild swarm enemies")]
        public static void Build()
        {
            Dictionary<string, Sprite> sprites = BestiaryBuilder.Slice("Swarm",
                BestiaryBuilder.Part("ScarabShell", 87, 28, 369, 355, 272, 228),
                BestiaryBuilder.Part("ScarabHead", 543, 67, 312, 277, 643, 241),
                BestiaryBuilder.Part("Shield", 942, 61, 292, 288, 1027, 189),
                BestiaryBuilder.Part("ScarabLeg", 1321, 125, 127, 161, 1402, 167),
                BestiaryBuilder.Part("SplitterBody", 65, 422, 356, 258, 243, 577),
                BestiaryBuilder.Part("EyeCluster", 486, 415, 384, 272, 678, 615),
                BestiaryBuilder.Part("SplitterLeg", 935, 484, 108, 133, 1004, 520),
                BestiaryBuilder.Part("SplitlingBody", 1108, 456, 208, 190, 1212, 564),
                BestiaryBuilder.Part("SplitlingLeg", 1381, 500, 90, 101, 1436, 530),
                BestiaryBuilder.Part("LarvaBody", 109, 730, 408, 256, 322, 871),
                BestiaryBuilder.Part("LarvaHead", 626, 720, 343, 277, 749, 894),
                BestiaryBuilder.Part("LarvaLeg", 1078, 804, 99, 109, 1141, 836),
                BestiaryBuilder.Part("LarvaTailTip", 1286, 792, 138, 133, 1381, 843));
            AddAll(sprites, BestiaryBuilder.Slice("Queen",
                BestiaryBuilder.Part("LeftWing", 43, 29, 404, 461, 401, 247),
                BestiaryBuilder.Part("RightWing", 490, 28, 398, 463, 536, 246),
                BestiaryBuilder.Part("RuffChest", 931, 74, 561, 370, 1211, 375),
                BestiaryBuilder.Part("Abdomen", 39, 537, 466, 445, 313, 616),
                BestiaryBuilder.Part("EggCluster", 544, 604, 397, 311, 742, 755),
                BestiaryBuilder.Part("QueenHead", 980, 524, 514, 471, 1205, 726)));
            AddAll(sprites, BestiaryBuilder.Slice("Queen2",
                BestiaryBuilder.Part("RightMandible", 93, 90, 242, 348, 164, 169),
                BestiaryBuilder.Part("LeftMandible", 428, 91, 236, 346, 594, 170),
                BestiaryBuilder.Part("Crown", 757, 136, 283, 256, 898, 359),
                BestiaryBuilder.Part("Antenna", 1133, 103, 308, 322, 1167, 400),
                BestiaryBuilder.Part("ClawArm", 75, 570, 414, 354, 151, 733),
                BestiaryBuilder.Part("LowerLeg", 564, 641, 145, 211, 624, 686),
                BestiaryBuilder.Part("Egg", 784, 594, 257, 306, 912, 747),
                BestiaryBuilder.Part("AcidSpit", 1116, 652, 341, 190, 1359, 747)));

            var style = Resources.Load<DuskwardStyle>("StaticData/DuskwardStyle");
            var rigs = style.enemies.Where(r => r).ToList();
            Scene scene = EditorSceneManager.NewPreviewScene();
            try
            {
                GameObject New(string name, Transform parent)
                {
                    var go = new GameObject(name);
                    SceneManager.MoveGameObjectToScene(go, scene);
                    if (parent) go.transform.SetParent(parent, false);
                    return go;
                }

                // unit: world size of one pixel of the assembled picture; the body bobs around bodyY.
                Puppet Start(EnemyTypeId kind, float footX, float footY, float bodyY, float unit, float shadowWidth)
                {
                    GameObject root = New(kind.ToString(), null);
                    root.AddComponent<SortingGroup>();
                    var rig = root.AddComponent<ForestEnemyRig>();
                    rig.kind = kind;
                    rig.body = New("Body", root.transform).transform;
                    rig.body.localPosition = new Vector3(0, (footY - bodyY) * unit);

                    var shadow = New("Shadow", root.transform).AddComponent<SpriteRenderer>();
                    shadow.sprite = style.shadow;
                    shadow.color = new Color(.08f, .02f, .09f, .72f);
                    shadow.sortingOrder = -2;
                    shadow.transform.localScale = new Vector3(shadowWidth * .74f, shadowWidth * .112f, 1);
                    return new Puppet { Rig = rig, Foot = new Vector2(footX, footY), Unit = unit };
                }

                // x, y: where the joint sits in the assembled picture; size: part size there relative to the sheet.
                Transform Add(Puppet p, Transform parent, string key, float x, float y, float size, int order, bool mirror = false)
                {
                    var part = New(key, null).AddComponent<SpriteRenderer>();
                    part.sprite = sprites[key];
                    part.sortingOrder = order;
                    float scale = size * p.Unit * part.sprite.pixelsPerUnit;
                    part.transform.position = new Vector3((x - p.Foot.x) * p.Unit, (p.Foot.y - y) * p.Unit);
                    part.transform.localScale = new Vector3(mirror ? -scale : scale, scale, 1);
                    part.transform.SetParent(parent, true);
                    return part.transform;
                }

                void Save(Puppet p)
                {
                    GameObject prefab = PrefabUtility.SaveAsPrefabAsset(p.Rig.gameObject, BestiaryBuilder.Dir + p.Rig.kind + ".prefab");
                    rigs.RemoveAll(r => r.kind == p.Rig.kind);
                    rigs.Add(prefab.GetComponent<ForestEnemyRig>());
                }

                Puppet q = Start(EnemyTypeId.Shielded, 180, 1330, 1186, .0094f, 1.25f);
                Transform body = q.Rig.body;
                q.Rig.right = Add(q, body, "ScarabLeg", 184, 1274, .46f, 10);
                Add(q, body, "ScarabShell", 165, 1186, .69f, 20);
                q.Rig.left = Add(q, body, "ScarabLeg", 94, 1267, .49f, 25);
                q.Rig.head = Add(q, body, "ScarabHead", 195, 1138, .58f, 30);
                q.Rig.prop = Add(q, body, "Shield", 198, 1241, .71f, 40);
                Save(q);

                q = Start(EnemyTypeId.Splitter, 945, 1340, 1300, .0086f, 1.3f);
                body = q.Rig.body;
                Add(q, body, "SplitterBody", 944, 1228, .85f, 20);
                q.Rig.head = Add(q, body, "EyeCluster", 945, 1137, .763f, 30);
                q.Rig.feet = new[]
                {
                    Add(q, body, "SplitterLeg", 844, 1274, .58f, 25),
                    Add(q, body, "SplitterLeg", 908, 1290, .58f, 25),
                    Add(q, body, "SplitterLeg", 982, 1292, .58f, 25),
                    Add(q, body, "SplitterLeg", 1052, 1277, .58f, 10, true),
                };
                Save(q);

                q = Start(EnemyTypeId.Splitling, 1246, 1328, 1310, .0095f, .62f);
                body = q.Rig.body;
                Add(q, body, "SplitlingBody", 1246, 1255, .71f, 20);
                q.Rig.feet = new[]
                {
                    Add(q, body, "SplitlingLeg", 1218, 1286, .62f, 25),
                    Add(q, body, "SplitlingLeg", 1288, 1288, .62f, 10, true),
                };
                Save(q);

                q = Start(EnemyTypeId.Larva, 1600, 1306, 1290, .0066f, .95f);
                body = q.Rig.body;
                q.Rig.extra = Add(q, body, "LarvaTailTip", 1477, 1236, .6f, 5);
                Add(q, body, "LarvaBody", 1590, 1168, .68f, 20);
                q.Rig.head = Add(q, body, "LarvaHead", 1643, 1226, .62f, 30);
                q.Rig.feet = new[]
                {
                    Add(q, body, "LarvaLeg", 1525, 1252, .5f, 10),
                    Add(q, body, "LarvaLeg", 1590, 1262, .5f, 10),
                    Add(q, body, "LarvaLeg", 1645, 1268, .5f, 10),
                };
                Save(q);

                q = Start(EnemyTypeId.BroodQueen, 375, 925, 560, .0069f, 1.75f);
                body = q.Rig.body;
                q.Rig.right = Add(q, body, "RightWing", 508, 368, 1f, 1);
                q.Rig.left = Add(q, body, "LeftWing", 400, 336, 1f, 2);
                q.Rig.feet = new[]
                {
                    Add(q, body, "LowerLeg", 172, 801, .73f, 10, true),
                    Add(q, body, "LowerLeg", 568, 801, .73f, 10),
                };
                q.Rig.extra = Add(q, body, "Abdomen", 419, 539, 1.047f, 20);
                q.Rig.prop = Add(q, q.Rig.extra, "EggCluster", 375, 799, .9f, 35);
                Add(q, body, "RuffChest", 472, 545, .8f, 30);
                Transform head = q.Rig.head = Add(q, body, "QueenHead", 523, 312, .72f, 50);
                Add(q, head, "Antenna", 483, 228, .54f, 40, true);
                Add(q, head, "Antenna", 622, 226, .51f, 40);
                Add(q, head, "Crown", 548, 199, .466f, 55);
                q.Rig.jawRight = Add(q, head, "RightMandible", 655, 362, .375f, 60);
                q.Rig.jawLeft = Add(q, head, "LeftMandible", 590, 360, .375f, 61);
                q.Rig.rearRight = Add(q, body, "ClawArm", 625, 567, .53f, 69);
                q.Rig.rearLeft = Add(q, body, "ClawArm", 361, 568, .56f, 70);
                Save(q);

                style.enemies = rigs.ToArray();
                EditorUtility.SetDirty(style);
                AssetDatabase.SaveAssets();
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static void AddAll(Dictionary<string, Sprite> to, Dictionary<string, Sprite> from)
        {
            foreach (KeyValuePair<string, Sprite> pair in from)
                to.Add(pair.Key, pair.Value);
        }
    }
}
