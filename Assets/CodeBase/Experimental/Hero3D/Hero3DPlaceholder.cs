using UnityEngine;

namespace Duskward.Hero3D
{
    // A stand-in 3D hero built from Unity primitives, for the 3D-in-2D-style experiment.
    // Chibi proportions like the 2D heroes: big hooded head, short body and legs.
    // Only spheres and capsules: they have smooth normals, so the inverted-hull outline
    // has no gaps. The face looks along -Z (towards the preview camera), feet at y = 0.
    public sealed class Hero3DPlaceholder
    {
        public Transform Root;
        public Transform Body, Head, LeftLeg, RightLeg, LeftArm, RightArm, Cape;

        // Palette from the art briefs; the main colour is new, so the hero doesn't read as Talon.
        public static readonly Color Main = Hex(0x8E3B46);
        public static readonly Color Hood = Hex(0x5E2433);
        public static readonly Color Cream = Hex(0xF5E3CF);
        public static readonly Color Strap = Hex(0xA0592A);
        public static readonly Color Gold = Hex(0xFFB52E);
        public static readonly Color Ink = Hex(0x1A0612);

        // Built at a height of about 2.05 units; Hero3DPreview rescales it to its target height.
        public static Hero3DPlaceholder Build(Transform parent, Material toonTemplate)
        {
            var h = new Hero3DPlaceholder();
            h.Root = new GameObject("Placeholder hero").transform;
            h.Root.SetParent(parent, false);

            h.LeftLeg = Pivot("Left leg", h.Root, new Vector3(-.15f, .52f, 0));
            h.RightLeg = Pivot("Right leg", h.Root, new Vector3(.15f, .52f, 0));
            foreach (var leg in new[] { h.LeftLeg, h.RightLeg })
            {
                Part(PrimitiveType.Capsule, leg, new Vector3(0, -.24f, 0), new Vector3(.24f, .26f, .24f), Hood, toonTemplate);
                Part(PrimitiveType.Sphere, leg, new Vector3(0, -.46f, -.06f), new Vector3(.27f, .17f, .36f), Strap, toonTemplate);
            }

            h.Body = Pivot("Body", h.Root, new Vector3(0, .5f, 0));
            Part(PrimitiveType.Capsule, h.Body, new Vector3(0, .42f, 0), new Vector3(.62f, .42f, .5f), Main, toonTemplate);
            Part(PrimitiveType.Sphere, h.Body, new Vector3(0, .26f, 0), new Vector3(.66f, .11f, .54f), Strap, toonTemplate);
            Part(PrimitiveType.Sphere, h.Body, new Vector3(0, .26f, -.27f), new Vector3(.13f, .13f, .06f), Gold, toonTemplate);

            h.Cape = Pivot("Cape", h.Body, new Vector3(0, .78f, .16f));
            Part(PrimitiveType.Capsule, h.Cape, new Vector3(0, -.32f, .06f), new Vector3(.62f, .36f, .12f), Gold, toonTemplate);

            h.LeftArm = Pivot("Left arm", h.Body, new Vector3(-.36f, .72f, 0));
            h.RightArm = Pivot("Right arm", h.Body, new Vector3(.36f, .72f, 0));
            foreach (var arm in new[] { h.LeftArm, h.RightArm })
            {
                Part(PrimitiveType.Capsule, arm, new Vector3(0, -.22f, 0), new Vector3(.19f, .24f, .19f), Main, toonTemplate);
                Part(PrimitiveType.Sphere, arm, new Vector3(0, -.48f, 0), new Vector3(.17f, .17f, .17f), Strap, toonTemplate);
            }

            h.Head = Pivot("Head", h.Body, new Vector3(0, .98f, 0));
            Part(PrimitiveType.Sphere, h.Head, new Vector3(0, .1f, .04f), new Vector3(.92f, .86f, .88f), Hood, toonTemplate);
            Part(PrimitiveType.Sphere, h.Head, new Vector3(0, .5f, .26f), new Vector3(.26f, .3f, .26f), Hood, toonTemplate);
            Part(PrimitiveType.Sphere, h.Head, new Vector3(0, .06f, -.36f), new Vector3(.6f, .52f, .2f), Cream, toonTemplate);
            Part(PrimitiveType.Sphere, h.Head, new Vector3(-.12f, .1f, -.46f), new Vector3(.09f, .13f, .05f), Ink, toonTemplate, outline: false);
            Part(PrimitiveType.Sphere, h.Head, new Vector3(.12f, .1f, -.46f), new Vector3(.09f, .13f, .05f), Ink, toonTemplate, outline: false);
            return h;
        }

        private static Transform Pivot(string name, Transform parent, Vector3 localPosition)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = localPosition;
            return t;
        }

        private static void Part(PrimitiveType type, Transform parent, Vector3 localPosition, Vector3 localScale,
            Color color, Material template, bool outline = true)
        {
            var go = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = localScale;
            var mat = new Material(template) { name = $"Toon {ColorUtility.ToHtmlStringRGB(color)}" };
            mat.SetColor("_BaseColor", color);
            if (!outline) mat.SetFloat("_OutlineWidth", 0f);
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private static Color Hex(int rgb) =>
            new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);
    }
}
