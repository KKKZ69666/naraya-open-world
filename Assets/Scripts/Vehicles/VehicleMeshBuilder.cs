using System.Collections.Generic;
using Naraya.World;
using UnityEngine;

namespace Naraya.Vehicles
{
    public class VehicleVisualParts
    {
        public Transform BodyPivot;
        public List<Transform> Wheels = new List<Transform>();
        public List<Transform> FrontSteerWheels = new List<Transform>();
        public Renderer BodyRenderer;
        public Light LeftHeadlight;
        public Light RightHeadlight;
        public GameObject DamageSmoke;
    }

    /// <summary>
    /// Builds distinct PS2-era low-poly silhouettes for Motorcycle, Scooter, Sedan, Pickup Truck, and City Van.
    /// </summary>
    public static class VehicleMeshBuilder
    {
        public static VehicleVisualParts BuildVehicle(Transform parent, VehicleSpec spec, Color bodyColor)
        {
            VehicleVisualParts parts = new VehicleVisualParts();
            GameObject bodyPivot = new GameObject("BodyPivot");
            bodyPivot.transform.SetParent(parent, false);
            parts.BodyPivot = bodyPivot.transform;

            Material bodyMat = ProceduralTextureFactory.GetSolidMaterial(
                $"veh_{spec.Type}_{ColorUtility.ToHtmlStringRGB(bodyColor)}", bodyColor, 0.03f);
            Material darkMat = ProceduralTextureFactory.GetSolidMaterial("veh_trim_dark", new Color(0.14f, 0.14f, 0.16f), 0.02f);
            Material glassMat = ProceduralTextureFactory.GetSolidMaterial("veh_glass", new Color(0.32f, 0.42f, 0.48f), 0.01f);
            Material headMat = ProceduralTextureFactory.GetEmissiveMaterial("veh_headlight", new Color(1.0f, 0.96f, 0.78f));
            Material tailMat = ProceduralTextureFactory.GetEmissiveMaterial("veh_taillight", new Color(0.9f, 0.18f, 0.14f));
            Material seatMat = ProceduralTextureFactory.GetSolidMaterial("veh_seat", new Color(0.18f, 0.16f, 0.15f), 0.02f);

            switch (spec.Type)
            {
                case VehicleType.SmallMotorcycle:
                    parts.BodyRenderer = CreateBox(bodyPivot.transform, "Frame", new Vector3(0f, 0.62f, 0f), new Vector3(0.34f, 0.34f, 1.38f), bodyMat);
                    CreateBox(bodyPivot.transform, "Tank", new Vector3(0f, 0.85f, 0.22f), new Vector3(0.38f, 0.24f, 0.56f), bodyMat);
                    CreateBox(bodyPivot.transform, "Seat", new Vector3(0f, 0.78f, -0.25f), new Vector3(0.30f, 0.14f, 0.62f), seatMat);
                    CreateBox(bodyPivot.transform, "Handlebar", new Vector3(0f, 1.02f, 0.58f), new Vector3(0.72f, 0.08f, 0.10f), darkMat);
                    CreateBox(bodyPivot.transform, "Fork", new Vector3(0f, 0.66f, 0.68f), new Vector3(0.18f, 0.68f, 0.12f), darkMat);
                    CreateBox(bodyPivot.transform, "Headlamp", new Vector3(0f, 0.92f, 0.78f), new Vector3(0.22f, 0.16f, 0.08f), headMat);
                    CreateBox(bodyPivot.transform, "TailLamp", new Vector3(0f, 0.78f, -0.78f), new Vector3(0.18f, 0.10f, 0.06f), tailMat);
                    AddWheel(parts, bodyPivot.transform, new Vector3(0f, 0.32f, 0.72f), 0.32f, 0.14f, true, darkMat);
                    AddWheel(parts, bodyPivot.transform, new Vector3(0f, 0.32f, -0.68f), 0.32f, 0.16f, false, darkMat);
                    break;

                case VehicleType.Scooter:
                    parts.BodyRenderer = CreateBox(bodyPivot.transform, "Deck", new Vector3(0f, 0.42f, 0f), new Vector3(0.46f, 0.18f, 1.32f), darkMat);
                    CreateBox(bodyPivot.transform, "FrontApron", new Vector3(0f, 0.72f, 0.52f), new Vector3(0.48f, 0.58f, 0.26f), bodyMat);
                    CreateBox(bodyPivot.transform, "RearBody", new Vector3(0f, 0.66f, -0.36f), new Vector3(0.48f, 0.42f, 0.68f), bodyMat);
                    CreateBox(bodyPivot.transform, "Seat", new Vector3(0f, 0.88f, -0.30f), new Vector3(0.38f, 0.12f, 0.56f), seatMat);
                    CreateBox(bodyPivot.transform, "Handlebar", new Vector3(0f, 1.04f, 0.48f), new Vector3(0.68f, 0.09f, 0.12f), bodyMat);
                    CreateBox(bodyPivot.transform, "Headlamp", new Vector3(0f, 0.82f, 0.67f), new Vector3(0.24f, 0.16f, 0.06f), headMat);
                    CreateBox(bodyPivot.transform, "TailLamp", new Vector3(0f, 0.72f, -0.72f), new Vector3(0.22f, 0.11f, 0.06f), tailMat);
                    AddWheel(parts, bodyPivot.transform, new Vector3(0f, 0.25f, 0.62f), 0.25f, 0.13f, true, darkMat);
                    AddWheel(parts, bodyPivot.transform, new Vector3(0f, 0.25f, -0.58f), 0.25f, 0.14f, false, darkMat);
                    break;

                case VehicleType.Sedan:
                    parts.BodyRenderer = CreateBox(bodyPivot.transform, "Chassis", new Vector3(0f, 0.58f, 0f), new Vector3(1.80f, 0.62f, 4.20f), bodyMat);
                    CreateBox(bodyPivot.transform, "Cabin", new Vector3(0f, 1.12f, -0.10f), new Vector3(1.56f, 0.56f, 2.20f), bodyMat);
                    CreateBox(bodyPivot.transform, "Windshield", new Vector3(0f, 1.11f, 1.02f), new Vector3(1.44f, 0.44f, 0.08f), glassMat);
                    CreateBox(bodyPivot.transform, "RearGlass", new Vector3(0f, 1.11f, -1.21f), new Vector3(1.44f, 0.42f, 0.08f), glassMat);
                    CreateBox(bodyPivot.transform, "SideGlassL", new Vector3(-0.79f, 1.12f, -0.10f), new Vector3(0.04f, 0.36f, 1.78f), glassMat);
                    CreateBox(bodyPivot.transform, "SideGlassR", new Vector3(0.79f, 1.12f, -0.10f), new Vector3(0.04f, 0.36f, 1.78f), glassMat);
                    CreateBox(bodyPivot.transform, "BumperF", new Vector3(0f, 0.36f, 2.12f), new Vector3(1.84f, 0.22f, 0.14f), darkMat);
                    CreateBox(bodyPivot.transform, "BumperR", new Vector3(0f, 0.36f, -2.12f), new Vector3(1.84f, 0.22f, 0.14f), darkMat);
                    AddCarLights(parts, bodyPivot.transform, 0.62f, 0.62f, 2.11f, -2.11f, headMat, tailMat);
                    AddFourWheels(parts, bodyPivot.transform, 0.88f, 1.32f, 0.34f, 0.24f, darkMat);
                    break;

                case VehicleType.PickupTruck:
                    parts.BodyRenderer = CreateBox(bodyPivot.transform, "Chassis", new Vector3(0f, 0.68f, 0f), new Vector3(1.98f, 0.66f, 4.80f), bodyMat);
                    CreateBox(bodyPivot.transform, "Cab", new Vector3(0f, 1.32f, 0.72f), new Vector3(1.82f, 0.72f, 1.75f), bodyMat);
                    CreateBox(bodyPivot.transform, "Windshield", new Vector3(0f, 1.32f, 1.61f), new Vector3(1.66f, 0.48f, 0.08f), glassMat);
                    CreateBox(bodyPivot.transform, "BedFloor", new Vector3(0f, 1.04f, -1.25f), new Vector3(1.74f, 0.10f, 2.10f), darkMat);
                    CreateBox(bodyPivot.transform, "CargoCrate", new Vector3(0f, 1.28f, -1.10f), new Vector3(1.10f, 0.48f, 0.90f),
                        ProceduralTextureFactory.GetSolidMaterial("veh_cargo", new Color(0.58f, 0.44f, 0.28f), 0.05f));
                    AddCarLights(parts, bodyPivot.transform, 0.70f, 0.72f, 2.41f, -2.41f, headMat, tailMat);
                    AddFourWheels(parts, bodyPivot.transform, 0.96f, 1.56f, 0.42f, 0.28f, darkMat);
                    break;

                case VehicleType.CityVan:
                default:
                    parts.BodyRenderer = CreateBox(bodyPivot.transform, "VanBody", new Vector3(0f, 1.12f, 0f), new Vector3(1.92f, 1.48f, 4.50f), bodyMat);
                    CreateBox(bodyPivot.transform, "Stripe", new Vector3(0f, 0.92f, 0f), new Vector3(1.95f, 0.18f, 4.52f),
                        ProceduralTextureFactory.GetSolidMaterial("veh_van_stripe", new Color(0.92f, 0.72f, 0.18f), 0.02f));
                    CreateBox(bodyPivot.transform, "Windshield", new Vector3(0f, 1.38f, 2.26f), new Vector3(1.68f, 0.62f, 0.08f), glassMat);
                    CreateBox(bodyPivot.transform, "SideGlassL", new Vector3(-0.97f, 1.38f, -0.10f), new Vector3(0.05f, 0.48f, 3.10f), glassMat);
                    CreateBox(bodyPivot.transform, "SideGlassR", new Vector3(0.97f, 1.38f, -0.10f), new Vector3(0.05f, 0.48f, 3.10f), glassMat);
                    CreateBox(bodyPivot.transform, "BumperF", new Vector3(0f, 0.42f, 2.28f), new Vector3(1.96f, 0.24f, 0.14f), darkMat);
                    AddCarLights(parts, bodyPivot.transform, 0.68f, 0.68f, 2.26f, -2.26f, headMat, tailMat);
                    AddFourWheels(parts, bodyPivot.transform, 0.92f, 1.44f, 0.36f, 0.26f, darkMat);
                    break;
            }

            // Damage smoke particle (off until durability < 35%)
            GameObject smokeGo = new GameObject("DamageSmoke");
            smokeGo.transform.SetParent(bodyPivot.transform, false);
            smokeGo.transform.localPosition = new Vector3(0f, 0.9f, spec.Length * 0.35f);
            ParticleSystem ps = smokeGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 1.1f;
            main.startSpeed = 2.4f;
            main.startSize = 0.65f;
            main.startColor = new Color(0.25f, 0.25f, 0.25f, 0.55f);
            main.maxParticles = 40;
            var emission = ps.emission;
            emission.rateOverTime = 16f;
            smokeGo.GetComponent<ParticleSystemRenderer>().material =
                new Material(Shader.Find("Sprites/Default") ?? Shader.Find("Standard"));
            ps.Stop();
            parts.DamageSmoke = smokeGo;

            return parts;
        }

        private static void AddCarLights(VehicleVisualParts parts, Transform parent, float x, float y, float zFront, float zBack, Material headMat, Material tailMat)
        {
            CreateBox(parent, "HeadL", new Vector3(-x, y, zFront), new Vector3(0.32f, 0.18f, 0.06f), headMat);
            CreateBox(parent, "HeadR", new Vector3(x, y, zFront), new Vector3(0.32f, 0.18f, 0.06f), headMat);
            CreateBox(parent, "TailL", new Vector3(-x, y, zBack), new Vector3(0.32f, 0.16f, 0.06f), tailMat);
            CreateBox(parent, "TailR", new Vector3(x, y, zBack), new Vector3(0.32f, 0.16f, 0.06f), tailMat);

            parts.LeftHeadlight = CreateSpotLight(parent, "HeadSpotL", new Vector3(-x, y, zFront + 0.15f));
            parts.RightHeadlight = CreateSpotLight(parent, "HeadSpotR", new Vector3(x, y, zFront + 0.15f));
        }

        private static Light CreateSpotLight(Transform parent, string name, Vector3 pos)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
            Light l = go.AddComponent<Light>();
            l.type = LightType.Spot;
            l.range = 18f;
            l.spotAngle = 48f;
            l.intensity = 2.1f;
            l.color = new Color(1f, 0.94f, 0.78f);
            l.enabled = false;
            return l;
        }

        private static void AddFourWheels(VehicleVisualParts parts, Transform parent, float x, float z, float radius, float width, Material mat)
        {
            AddWheel(parts, parent, new Vector3(-x, radius, z), radius, width, true, mat);
            AddWheel(parts, parent, new Vector3(x, radius, z), radius, width, true, mat);
            AddWheel(parts, parent, new Vector3(-x, radius, -z), radius, width, false, mat);
            AddWheel(parts, parent, new Vector3(x, radius, -z), radius, width, false, mat);
        }

        private static void AddWheel(VehicleVisualParts parts, Transform parent, Vector3 pos, float radius, float width, bool isFront, Material mat)
        {
            GameObject wheelPivot = new GameObject(isFront ? "FrontWheel" : "RearWheel");
            wheelPivot.transform.SetParent(parent, false);
            wheelPivot.transform.localPosition = pos;

            GameObject cyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cyl.transform.SetParent(wheelPivot.transform, false);
            cyl.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            cyl.transform.localScale = new Vector3(radius * 2f, width * 0.5f, radius * 2f);
            Collider col = cyl.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            cyl.GetComponent<Renderer>().material = mat;

            parts.Wheels.Add(cyl.transform);
            if (isFront) parts.FrontSteerWheels.Add(wheelPivot.transform);
        }

        private static Renderer CreateBox(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            Collider col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            Renderer r = go.GetComponent<Renderer>();
            r.material = mat;
            return r;
        }
    }
}
