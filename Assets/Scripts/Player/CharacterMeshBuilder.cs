using Naraya.World;
using UnityEngine;

namespace Naraya.Player
{
    public class ArticulatedCharacterRig
    {
        public Transform Root;
        public Transform Hips;
        public Transform Torso;
        public Transform Head;
        public Transform LeftArm;
        public Transform RightArm;
        public Transform LeftLeg;
        public Transform RightLeg;

        public Renderer TorsoRenderer;
        public Renderer LeftSleeveRenderer;
        public Renderer RightSleeveRenderer;
        public Renderer LeftLegRenderer;
        public Renderer RightLegRenderer;
        public Renderer LeftShoeRenderer;
        public Renderer RightShoeRenderer;
        public GameObject JacketTrim;
        public GameObject CapObject;
        public GameObject InnerTee;
        public GameObject LeftSock;
        public GameObject RightSock;
        public Renderer LeftLowerLegSkin;
        public Renderer RightLowerLegSkin;
    }

    /// <summary>
    /// Constructs a cohesive PS2-era low-poly articulated humanoid rig matching Project NARAYA's
    /// visual reference (middle-part dark hair, warm skin tone, relaxed streetwear silhouette).
    /// Also used with color variations for NPCs so character art direction stays unified.
    /// </summary>
    public static class CharacterMeshBuilder
    {
        public static ArticulatedCharacterRig BuildRig(Transform parent, string name, Color skinTone, Color hairColor, bool includeWardrobeExtras = true)
        {
            ArticulatedCharacterRig rig = new ArticulatedCharacterRig();

            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            rig.Root = root.transform;

            Material skinMat = ProceduralTextureFactory.GetSolidMaterial($"skin_{ColorUtility.ToHtmlStringRGB(skinTone)}", skinTone, 0.02f);
            Material hairMat = ProceduralTextureFactory.GetSolidMaterial($"hair_{ColorUtility.ToHtmlStringRGB(hairColor)}", hairColor, 0.03f);
            Material darkMat = ProceduralTextureFactory.GetSolidMaterial("char_jacket_dark", new Color(0.14f, 0.15f, 0.17f), 0.035f);
            Material jeansMat = ProceduralTextureFactory.GetSolidMaterial("char_jeans_dark", new Color(0.18f, 0.20f, 0.24f), 0.045f);
            Material teeMat = ProceduralTextureFactory.GetSolidMaterial("char_white_tee", new Color(0.90f, 0.89f, 0.86f), 0.02f);
            Material shoeMat = ProceduralTextureFactory.GetSolidMaterial("char_shoe_cream", new Color(0.84f, 0.82f, 0.77f), 0.025f);

            // Hips anchor at y=0.92 (1.75m tall protagonist)
            GameObject hips = new GameObject("Hips");
            hips.transform.SetParent(root.transform, false);
            hips.transform.localPosition = new Vector3(0f, 0.92f, 0f);
            rig.Hips = hips.transform;

            GameObject pelvis = CreatePart(hips.transform, "Pelvis", PrimitiveType.Cube, new Vector3(0f, 0f, 0f), new Vector3(0.32f, 0.14f, 0.22f), jeansMat);

            // Torso
            GameObject torsoPivot = new GameObject("TorsoPivot");
            torsoPivot.transform.SetParent(hips.transform, false);
            torsoPivot.transform.localPosition = new Vector3(0f, 0.06f, 0f);
            rig.Torso = torsoPivot.transform;

            GameObject torsoMesh = CreatePart(torsoPivot.transform, "TorsoMesh", PrimitiveType.Cube, new Vector3(0f, 0.25f, 0f), new Vector3(0.36f, 0.48f, 0.22f), darkMat);
            rig.TorsoRenderer = torsoMesh.GetComponent<Renderer>();

            // Inner white tee strip visible on front jacket
            rig.InnerTee = CreatePart(torsoPivot.transform, "InnerTee", PrimitiveType.Cube, new Vector3(0f, 0.23f, 0.105f), new Vector3(0.14f, 0.49f, 0.04f), teeMat);
            rig.JacketTrim = CreatePart(torsoPivot.transform, "JacketHem", PrimitiveType.Cube, new Vector3(0f, -0.01f, 0f), new Vector3(0.37f, 0.05f, 0.23f), teeMat);

            // Neck & Head
            CreatePart(torsoPivot.transform, "Neck", PrimitiveType.Cylinder, new Vector3(0f, 0.52f, 0f), new Vector3(0.11f, 0.06f, 0.11f), skinMat);

            GameObject headPivot = new GameObject("HeadPivot");
            headPivot.transform.SetParent(torsoPivot.transform, false);
            headPivot.transform.localPosition = new Vector3(0f, 0.56f, 0f);
            rig.Head = headPivot.transform;

            CreatePart(headPivot.transform, "HeadMesh", PrimitiveType.Cube, new Vector3(0f, 0.11f, 0f), new Vector3(0.21f, 0.24f, 0.22f), skinMat);
            // Middle-part dark hair inspired by reference
            CreatePart(headPivot.transform, "HairTop", PrimitiveType.Cube, new Vector3(0f, 0.23f, -0.01f), new Vector3(0.24f, 0.09f, 0.25f), hairMat);
            CreatePart(headPivot.transform, "HairBack", PrimitiveType.Cube, new Vector3(0f, 0.14f, -0.10f), new Vector3(0.23f, 0.18f, 0.08f), hairMat);
            CreatePart(headPivot.transform, "HairLeftBang", PrimitiveType.Cube, new Vector3(-0.075f, 0.18f, 0.09f), new Vector3(0.095f, 0.085f, 0.07f), hairMat);
            CreatePart(headPivot.transform, "HairRightBang", PrimitiveType.Cube, new Vector3(0.075f, 0.18f, 0.09f), new Vector3(0.095f, 0.085f, 0.07f), hairMat);

            // Eyes (subtle PS2 silhouette)
            Material eyeMat = ProceduralTextureFactory.GetSolidMaterial("char_eye", new Color(0.12f, 0.11f, 0.10f), 0f);
            CreatePart(headPivot.transform, "EyeL", PrimitiveType.Cube, new Vector3(-0.048f, 0.12f, 0.112f), new Vector3(0.032f, 0.018f, 0.012f), eyeMat);
            CreatePart(headPivot.transform, "EyeR", PrimitiveType.Cube, new Vector3(0.048f, 0.12f, 0.112f), new Vector3(0.032f, 0.018f, 0.012f), eyeMat);

            // Optional black cap (for White Graphic Tee outfit)
            if (includeWardrobeExtras)
            {
                GameObject cap = new GameObject("BlackCap");
                cap.transform.SetParent(headPivot.transform, false);
                Material capMat = ProceduralTextureFactory.GetSolidMaterial("char_cap", new Color(0.10f, 0.10f, 0.12f), 0.02f);
                CreatePart(cap.transform, "CapDome", PrimitiveType.Cube, new Vector3(0f, 0.24f, 0f), new Vector3(0.245f, 0.09f, 0.25f), capMat);
                CreatePart(cap.transform, "CapBrim", PrimitiveType.Cube, new Vector3(0f, 0.20f, -0.15f), new Vector3(0.22f, 0.025f, 0.13f), capMat);
                cap.SetActive(false);
                rig.CapObject = cap;
            }

            // Arms
            rig.LeftArm = CreateArm(torsoPivot.transform, "LeftArm", -0.24f, darkMat, skinMat, out rig.LeftSleeveRenderer);
            rig.RightArm = CreateArm(torsoPivot.transform, "RightArm", 0.24f, darkMat, skinMat, out rig.RightSleeveRenderer);

            // Legs
            rig.LeftLeg = CreateLeg(hips.transform, "LeftLeg", -0.10f, jeansMat, shoeMat, skinMat, teeMat, includeWardrobeExtras,
                out rig.LeftLegRenderer, out rig.LeftShoeRenderer, out rig.LeftSock, out rig.LeftLowerLegSkin);
            rig.RightLeg = CreateLeg(hips.transform, "RightLeg", 0.10f, jeansMat, shoeMat, skinMat, teeMat, includeWardrobeExtras,
                out rig.RightLegRenderer, out rig.RightShoeRenderer, out rig.RightSock, out rig.RightLowerLegSkin);

            return rig;
        }

        private static Transform CreateArm(Transform torso, string name, float xOffset, Material sleeveMat, Material skinMat, out Renderer sleeveRenderer)
        {
            GameObject pivot = new GameObject(name);
            pivot.transform.SetParent(torso, false);
            pivot.transform.localPosition = new Vector3(xOffset, 0.44f, 0f);

            GameObject sleeve = CreatePart(pivot.transform, "Sleeve", PrimitiveType.Cube, new Vector3(0f, -0.18f, 0f), new Vector3(0.125f, 0.40f, 0.13f), sleeveMat);
            sleeveRenderer = sleeve.GetComponent<Renderer>();
            CreatePart(pivot.transform, "Hand", PrimitiveType.Cube, new Vector3(0f, -0.43f, 0f), new Vector3(0.095f, 0.11f, 0.095f), skinMat);

            return pivot.transform;
        }

        private static Transform CreateLeg(Transform hips, string name, float xOffset, Material pantsMat, Material shoeMat, Material skinMat, Material sockMat,
            bool extras, out Renderer legRenderer, out Renderer shoeRenderer, out GameObject sockObj, out Renderer lowerLegSkin)
        {
            GameObject pivot = new GameObject(name);
            pivot.transform.SetParent(hips, false);
            pivot.transform.localPosition = new Vector3(xOffset, -0.04f, 0f);

            GameObject pants = CreatePart(pivot.transform, "Pants", PrimitiveType.Cube, new Vector3(0f, -0.38f, 0f), new Vector3(0.165f, 0.78f, 0.185f), pantsMat);
            legRenderer = pants.GetComponent<Renderer>();

            GameObject shoe = CreatePart(pivot.transform, "Shoe", PrimitiveType.Cube, new Vector3(0f, -0.82f, 0.035f), new Vector3(0.13f, 0.10f, 0.24f), shoeMat);
            shoeRenderer = shoe.GetComponent<Renderer>();

            sockObj = null;
            lowerLegSkin = null;
            if (extras)
            {
                GameObject skin = CreatePart(pivot.transform, "LowerLegSkin", PrimitiveType.Cube, new Vector3(0f, -0.60f, 0f), new Vector3(0.11f, 0.28f, 0.11f), skinMat);
                lowerLegSkin = skin.GetComponent<Renderer>();
                skin.SetActive(false);

                sockObj = CreatePart(pivot.transform, "Sock", PrimitiveType.Cube, new Vector3(0f, -0.73f, 0f), new Vector3(0.118f, 0.14f, 0.118f), sockMat);
                sockObj.SetActive(false);
            }

            return pivot.transform;
        }

        private static GameObject CreatePart(Transform parent, string name, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            Collider col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            Renderer r = go.GetComponent<Renderer>();
            if (r != null) r.material = mat;
            return go;
        }
    }
}
