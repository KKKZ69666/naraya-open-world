using System.Collections.Generic;
using UnityEngine;

namespace Naraya.World
{
    public enum NarayaDistrict
    {
        Downtown,
        Residential,
        Industrial,
        Coastal,
        Suburban
    }

    /// <summary>
    /// Constructs the interconnected, deliberately designed PS2-era Indonesian-inspired city of NARAYA.
    /// Map spans ~240m x 240m with 5 distinct districts, road loop, sidewalks, palm trees,
    /// streetlights, beach/harbor, school, park, industrial yard, and Downtown plaza.
    /// </summary>
    public class NarayaCityBuilder : MonoBehaviour
    {
        public static NarayaCityBuilder Instance { get; private set; }
        public List<Light> StreetLights { get; private set; } = new List<Light>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public static NarayaDistrict GetDistrictAt(Vector3 pos)
        {
            if (pos.z < -62f) return NarayaDistrict.Coastal;
            if (pos.z > 56f) return NarayaDistrict.Suburban;
            if (pos.x < -30f) return NarayaDistrict.Residential;
            if (pos.x > 30f) return NarayaDistrict.Industrial;
            return NarayaDistrict.Downtown;
        }

        public void BuildCity()
        {
            StreetLights.Clear();
            Transform cityRoot = new GameObject("NarayaCityWorld").transform;
            cityRoot.SetParent(transform, false);

            BuildGroundAndCoast(cityRoot);
            BuildRoadNetwork(cityRoot);
            BuildDowntownDistrict(cityRoot);
            BuildResidentialDistrict(cityRoot);
            BuildIndustrialDistrict(cityRoot);
            BuildCoastalDistrict(cityRoot);
            BuildSuburbanDistrict(cityRoot);
            BuildPropsAndVegetation(cityRoot);
            RegisterStaticMapMarkers();
        }

        private void BuildGroundAndCoast(Transform root)
        {
            Material groundMat = ProceduralTextureFactory.GetSolidMaterial("ground_urban", new Color(0.46f, 0.50f, 0.36f), 0.05f, 18f);
            Material sandMat = ProceduralTextureFactory.GetSolidMaterial("ground_sand", new Color(0.82f, 0.75f, 0.56f), 0.05f, 12f);
            Material oceanMat = ProceduralTextureFactory.GetSolidMaterial("ground_ocean", new Color(0.18f, 0.44f, 0.62f), 0.03f, 20f);
            Material concreteMat = ProceduralTextureFactory.GetSidewalkMaterial();

            // Main urban land (-130..130 X, -75..130 Z)
            CreateStaticBox(root, "CityGround", new Vector3(0f, -0.5f, 27.5f), new Vector3(260f, 1f, 205f), groundMat, true);
            // Concrete central Downtown slab
            CreateStaticBox(root, "DowntownPlaza", new Vector3(0f, -0.45f, -4f), new Vector3(64f, 0.96f, 80f), concreteMat, true);
            // Beach sand strip
            CreateStaticBox(root, "BeachSand", new Vector3(0f, -0.55f, -92f), new Vector3(260f, 1f, 36f), sandMat, true);
            // Ocean water
            CreateStaticBox(root, "OceanWater", new Vector3(0f, -0.85f, -155f), new Vector3(360f, 1f, 110f), oceanMat, false);

            // World perimeter curbs so player stays inside playable city
            Material wallMat = ProceduralTextureFactory.GetSolidMaterial("border_wall", new Color(0.55f, 0.52f, 0.48f), 0.04f, 8f);
            CreateStaticBox(root, "BorderNorth", new Vector3(0f, 1.5f, 128f), new Vector3(260f, 3f, 2f), wallMat, true);
            CreateStaticBox(root, "BorderWest", new Vector3(-128f, 1.5f, 10f), new Vector3(2f, 3f, 240f), wallMat, true);
            CreateStaticBox(root, "BorderEast", new Vector3(128f, 1.5f, 10f), new Vector3(2f, 3f, 240f), wallMat, true);
        }

        private void BuildRoadNetwork(Transform root)
        {
            Transform roads = new GameObject("RoadNetwork").transform;
            roads.SetParent(root, false);
            Material asphalt = ProceduralTextureFactory.GetAsphaltMaterial();
            Material stripeMat = ProceduralTextureFactory.GetSolidMaterial("road_stripe", new Color(0.90f, 0.84f, 0.46f), 0.02f);

            // Main north-south avenue (x = 0)
            CreateStaticBox(roads, "MainAvenueNS", new Vector3(0f, 0.02f, 4f), new Vector3(14f, 0.08f, 176f), asphalt, false);
            // Main east-west boulevard (z = 0)
            CreateStaticBox(roads, "MainBoulevardEW", new Vector3(0f, 0.025f, 0f), new Vector3(190f, 0.08f, 14f), asphalt, false);
            // Outer ring road (matches TrafficVehicleAI waypoints at ±48, ±52)
            CreateStaticBox(roads, "RingNorth", new Vector3(0f, 0.02f, 52f), new Vector3(114f, 0.08f, 12f), asphalt, false);
            CreateStaticBox(roads, "RingSouth", new Vector3(0f, 0.02f, -52f), new Vector3(114f, 0.08f, 12f), asphalt, false);
            CreateStaticBox(roads, "RingEast", new Vector3(48f, 0.02f, 0f), new Vector3(12f, 0.08f, 114f), asphalt, false);
            CreateStaticBox(roads, "RingWest", new Vector3(-48f, 0.02f, 0f), new Vector3(12f, 0.08f, 114f), asphalt, false);
            // Coastal promenade road
            CreateStaticBox(roads, "CoastalRoad", new Vector3(0f, 0.025f, -80f), new Vector3(180f, 0.08f, 11f), asphalt, false);
            // Suburban school road
            CreateStaticBox(roads, "SuburbanRoad", new Vector3(0f, 0.02f, 78f), new Vector3(120f, 0.08f, 10f), asphalt, false);

            // Dashed center line markers along main avenue
            for (float z = -72f; z <= 80f; z += 10f)
            {
                if (Mathf.Abs(z) < 8f || Mathf.Abs(z - 52f) < 7f || Mathf.Abs(z + 52f) < 7f) continue;
                CreateStaticBox(roads, $"DashNS_{z}", new Vector3(0f, 0.07f, z), new Vector3(0.32f, 0.02f, 4.2f), stripeMat, false);
            }
            for (float x = -85f; x <= 85f; x += 10f)
            {
                if (Mathf.Abs(x) < 8f || Mathf.Abs(x - 48f) < 7f || Mathf.Abs(x + 48f) < 7f) continue;
                CreateStaticBox(roads, $"DashEW_{x}", new Vector3(x, 0.075f, 0f), new Vector3(4.2f, 0.02f, 0.32f), stripeMat, false);
            }
        }

        private void BuildDowntownDistrict(Transform root)
        {
            Transform dt = new GameObject("District_Downtown").transform;
            dt.SetParent(root, false);

            // Office & commercial buildings (warm weathered plaster PS2 tones)
            CreateBuilding(dt, "OfficeTowerA", new Vector3(-24f, 0f, 22f), new Vector3(16f, 22f, 16f),
                new Color(0.76f, 0.72f, 0.64f), new Color(0.24f, 0.34f, 0.42f), 4, 5, false);
            CreateBuilding(dt, "OfficeTowerB", new Vector3(24f, 0f, 24f), new Vector3(18f, 18f, 15f),
                new Color(0.70f, 0.68f, 0.65f), new Color(0.22f, 0.30f, 0.38f), 4, 4, false);
            CreateBuilding(dt, "ShoppingArcade", new Vector3(22f, 0f, -22f), new Vector3(18f, 9.5f, 16f),
                new Color(0.84f, 0.76f, 0.62f), new Color(0.20f, 0.28f, 0.32f), 4, 2, false);
            CreateBuilding(dt, "NarayaHotel", new Vector3(-24f, 0f, -26f), new Vector3(16f, 15f, 16f),
                new Color(0.78f, 0.68f, 0.56f), new Color(0.26f, 0.32f, 0.36f), 3, 4, false);

            // Warung Kopi Naraya stall (Pak Hendra's spot)
            CreateWarungStall(dt, "WarungKopiNaraya", new Vector3(-11f, 0f, -12f), new Color(0.22f, 0.52f, 0.44f));

            // Naraya Streetwear Kiosk (Mira's spot)
            CreateWarungStall(dt, "StreetwearKiosk", new Vector3(13f, 0f, -24f), new Color(0.72f, 0.30f, 0.24f));

            // Parking lot stripes on east plaza
            Material lineMat = ProceduralTextureFactory.GetSolidMaterial("park_line", new Color(0.88f, 0.88f, 0.86f), 0.01f);
            for (int i = 0; i < 4; i++)
            {
                CreateStaticBox(dt, $"ParkSlot_{i}", new Vector3(15f + i * 3.8f, 0.06f, -9f), new Vector3(0.18f, 0.02f, 5.2f), lineMat, false);
            }
        }

        private void BuildResidentialDistrict(Transform root)
        {
            Transform res = new GameObject("District_Residential").transform;
            res.SetParent(root, false);

            Color[] wallColors = {
                new Color(0.84f, 0.78f, 0.66f),
                new Color(0.74f, 0.80f, 0.72f),
                new Color(0.86f, 0.74f, 0.62f),
                new Color(0.76f, 0.74f, 0.70f)
            };

            Vector3[] housePositions = {
                new Vector3(-68f, 0f, 18f),
                new Vector3(-86f, 0f, 18f),
                new Vector3(-68f, 0f, -18f),
                new Vector3(-86f, 0f, -18f),
                new Vector3(-68f, 0f, 38f),
                new Vector3(-86f, 0f, 38f),
                new Vector3(-68f, 0f, -38f),
                new Vector3(-86f, 0f, -38f)
            };

            for (int i = 0; i < housePositions.Length; i++)
            {
                CreateBuilding(res, $"KampungHouse_{i}", housePositions[i],
                    new Vector3(10f, 5.2f + (i % 2) * 1.4f, 9f),
                    wallColors[i % wallColors.Length], new Color(0.24f, 0.28f, 0.30f), 2, 1, true);
            }

            CreateWarungStall(res, "ResidentialWarung", new Vector3(-60f, 0f, -10f), new Color(0.78f, 0.48f, 0.20f));
        }

        private void BuildIndustrialDistrict(Transform root)
        {
            Transform ind = new GameObject("District_Industrial").transform;
            ind.SetParent(root, false);

            Material metalA = ProceduralTextureFactory.GetCorrugatedMetalMaterial("ind_metal_a", new Color(0.56f, 0.58f, 0.60f));
            Material metalB = ProceduralTextureFactory.GetCorrugatedMetalMaterial("ind_metal_b", new Color(0.44f, 0.48f, 0.52f));
            Material containerRed = ProceduralTextureFactory.GetCorrugatedMetalMaterial("cont_red", new Color(0.66f, 0.24f, 0.20f));
            Material containerBlue = ProceduralTextureFactory.GetCorrugatedMetalMaterial("cont_blue", new Color(0.20f, 0.38f, 0.56f));
            Material containerYellow = ProceduralTextureFactory.GetCorrugatedMetalMaterial("cont_yel", new Color(0.76f, 0.62f, 0.20f));

            // Warehouses
            CreateStaticBox(ind, "WarehouseA", new Vector3(76f, 4.5f, 22f), new Vector3(24f, 9f, 16f), metalA, true);
            CreateStaticBox(ind, "WarehouseB", new Vector3(76f, 5.0f, -20f), new Vector3(22f, 10f, 18f), metalB, true);
            CreateStaticBox(ind, "FactoryHall", new Vector3(104f, 6f, 16f), new Vector3(18f, 12f, 24f), metalA, true);

            // Smokestacks
            Material stackMat = ProceduralTextureFactory.GetSolidMaterial("smokestack", new Color(0.38f, 0.36f, 0.34f), 0.05f);
            CreateStaticCylinder(ind, "Smokestack1", new Vector3(106f, 12f, 22f), new Vector3(2.4f, 12f, 2.4f), stackMat);
            CreateStaticCylinder(ind, "Smokestack2", new Vector3(106f, 10f, 14f), new Vector3(2.0f, 10f, 2.0f), stackMat);

            // Shipping containers in loading yard
            CreateStaticBox(ind, "Container1", new Vector3(68f, 1.4f, 4f), new Vector3(2.8f, 2.8f, 7.2f), containerRed, true);
            CreateStaticBox(ind, "Container2", new Vector3(72f, 1.4f, 4f), new Vector3(2.8f, 2.8f, 7.2f), containerBlue, true);
            CreateStaticBox(ind, "Container3", new Vector3(68f, 4.2f, 4f), new Vector3(2.8f, 2.8f, 7.2f), containerYellow, true);
        }

        private void BuildCoastalDistrict(Transform root)
        {
            Transform coast = new GameObject("District_Coastal").transform;
            coast.SetParent(root, false);

            Material woodMat = ProceduralTextureFactory.GetSolidMaterial("pier_wood", new Color(0.46f, 0.34f, 0.22f), 0.06f);
            Material boatWhite = ProceduralTextureFactory.GetSolidMaterial("boat_white", new Color(0.86f, 0.85f, 0.82f), 0.03f);
            Material boatBlue = ProceduralTextureFactory.GetSolidMaterial("boat_blue", new Color(0.20f, 0.42f, 0.58f), 0.03f);

            // Harbor wooden pier extending over ocean
            CreateStaticBox(coast, "HarborPier", new Vector3(0f, 0.45f, -106f), new Vector3(8f, 0.45f, 34f), woodMat, true);
            CreateStaticBox(coast, "HarborDeck", new Vector3(0f, 0.45f, -92f), new Vector3(24f, 0.45f, 10f), woodMat, true);

            // Pier pilings
            for (float z = -96f; z >= -120f; z -= 8f)
            {
                CreateStaticCylinder(coast, $"PilingL_{z}", new Vector3(-3.5f, -0.4f, z), new Vector3(0.45f, 1.4f, 0.45f), woodMat);
                CreateStaticCylinder(coast, $"PilingR_{z}", new Vector3(3.5f, -0.4f, z), new Vector3(0.45f, 1.4f, 0.45f), woodMat);
            }

            // Fishing boats docked near pier
            CreateFishingBoat(coast, "Boat1", new Vector3(-10f, -0.15f, -110f), 12f, boatWhite, boatBlue);
            CreateFishingBoat(coast, "Boat2", new Vector3(11f, -0.15f, -114f), -18f, boatBlue, boatWhite);
            CreateFishingBoat(coast, "Boat3", new Vector3(-34f, -0.15f, -116f), 4f, boatWhite, boatBlue);
        }

        private void BuildSuburbanDistrict(Transform root)
        {
            Transform sub = new GameObject("District_Suburban").transform;
            sub.SetParent(root, false);

            // School campus (north-west suburban)
            CreateBuilding(sub, "NarayaSchoolMain", new Vector3(-28f, 0f, 96f), new Vector3(28f, 7.5f, 12f),
                new Color(0.88f, 0.84f, 0.72f), new Color(0.24f, 0.32f, 0.36f), 5, 2, true);
            // School flagpole
            Material poleMat = ProceduralTextureFactory.GetSolidMaterial("flagpole", new Color(0.76f, 0.76f, 0.78f), 0.01f);
            CreateStaticCylinder(sub, "Flagpole", new Vector3(-28f, 4.5f, 86f), new Vector3(0.18f, 4.5f, 0.18f), poleMat);

            // City park fountain (center-east suburban)
            Material stoneMat = ProceduralTextureFactory.GetSolidMaterial("fountain_stone", new Color(0.72f, 0.70f, 0.66f), 0.04f);
            Material waterMat = ProceduralTextureFactory.GetSolidMaterial("fountain_water", new Color(0.24f, 0.56f, 0.74f), 0.02f);
            CreateStaticCylinder(sub, "ParkFountainRim", new Vector3(24f, 0.35f, 94f), new Vector3(7f, 0.35f, 7f), stoneMat);
            CreateStaticCylinder(sub, "ParkFountainWater", new Vector3(24f, 0.45f, 94f), new Vector3(5.8f, 0.25f, 5.8f), waterMat);
            CreateStaticCylinder(sub, "ParkFountainCore", new Vector3(24f, 1.3f, 94f), new Vector3(1.1f, 1.2f, 1.1f), stoneMat);

            // Larger suburban homes
            CreateBuilding(sub, "SuburbanHouse1", new Vector3(54f, 0f, 92f), new Vector3(14f, 6.8f, 12f),
                new Color(0.82f, 0.78f, 0.72f), new Color(0.22f, 0.30f, 0.34f), 3, 2, true);
            CreateBuilding(sub, "SuburbanHouse2", new Vector3(-62f, 0f, 92f), new Vector3(14f, 6.8f, 12f),
                new Color(0.78f, 0.82f, 0.76f), new Color(0.22f, 0.30f, 0.34f), 3, 2, true);
        }

        private void BuildPropsAndVegetation(Transform root)
        {
            Transform props = new GameObject("PropsAndTrees").transform;
            props.SetParent(root, false);

            // Palm trees lining Downtown avenue, Coastal promenade, and Suburban park
            Vector3[] palmCoords = {
                new Vector3(-9.5f, 0f, -20f), new Vector3(9.5f, 0f, -20f),
                new Vector3(-9.5f, 0f, 12f), new Vector3(9.5f, 0f, 12f),
                new Vector3(-9.5f, 0f, 36f), new Vector3(9.5f, 0f, 36f),
                new Vector3(-32f, 0f, -72f), new Vector3(-16f, 0f, -72f),
                new Vector3(16f, 0f, -72f), new Vector3(32f, 0f, -72f),
                new Vector3(48f, 0f, -72f), new Vector3(-48f, 0f, -72f),
                new Vector3(14f, 0f, 88f), new Vector3(34f, 0f, 88f),
                new Vector3(14f, 0f, 102f), new Vector3(34f, 0f, 102f)
            };

            for (int i = 0; i < palmCoords.Length; i++)
            {
                CreatePalmTree(props, $"PalmTree_{i}", palmCoords[i], 7.5f + (i % 3) * 1.1f);
            }

            // Streetlights along main corridors (auto-enabled at night by TimeAndWeatherSystem)
            Vector3[] lampCoords = {
                new Vector3(-8.5f, 0f, -36f), new Vector3(8.5f, 0f, -36f),
                new Vector3(-8.5f, 0f, -6f), new Vector3(8.5f, 0f, -6f),
                new Vector3(-8.5f, 0f, 24f), new Vector3(8.5f, 0f, 24f),
                new Vector3(-28f, 0f, -74f), new Vector3(28f, 0f, -74f),
                new Vector3(42f, 0f, 18f), new Vector3(-42f, 0f, 18f)
            };

            for (int i = 0; i < lampCoords.Length; i++)
            {
                CreateStreetLight(props, $"StreetLight_{i}", lampCoords[i]);
            }
        }

        private void RegisterStaticMapMarkers()
        {
            if (MapMarkerManager.Instance == null) return;
            MapMarkerManager.Instance.AddOrUpdateMarker("shop_warung", "Warung Kopi", MapMarkerType.Shop, new Vector3(-7f, 0f, -11f), new Color(0.28f, 0.85f, 0.48f));
            MapMarkerManager.Instance.AddOrUpdateMarker("shop_wardrobe", "Streetwear", MapMarkerType.Wardrobe, new Vector3(11f, 0f, -24f), new Color(0.86f, 0.45f, 0.92f));
            MapMarkerManager.Instance.AddOrUpdateMarker("shop_garage", "Bengkel Garage", MapMarkerType.Garage, new Vector3(48f, 0f, 12f), new Color(0.35f, 0.72f, 0.95f));
            MapMarkerManager.Instance.AddOrUpdateMarker("lm_harbor", "Harbor Pier", MapMarkerType.Landmark, new Vector3(0f, 0f, -92f), new Color(0.65f, 0.82f, 0.92f));
            MapMarkerManager.Instance.AddOrUpdateMarker("lm_school", "Naraya School", MapMarkerType.Landmark, new Vector3(-28f, 0f, 88f), new Color(0.92f, 0.85f, 0.62f));
        }

        private void CreateBuilding(Transform parent, string name, Vector3 pos, Vector3 size, Color wallCol, Color winCol, int cols, int rows, bool tiledRoof)
        {
            Material wallMat = ProceduralTextureFactory.GetPlasterWallMaterial($"wall_{name}", wallCol, winCol, cols, rows);
            GameObject b = CreateStaticBox(parent, name, new Vector3(pos.x, size.y * 0.5f, pos.z), size, wallMat, true);

            if (tiledRoof)
            {
                Material roofMat = ProceduralTextureFactory.GetRoofTileMaterial("roof_terracotta", new Color(0.62f, 0.28f, 0.20f));
                CreateStaticBox(parent, $"{name}_Roof", new Vector3(pos.x, size.y + 0.55f, pos.z),
                    new Vector3(size.x + 1.1f, 1.1f, size.z + 1.1f), roofMat, false);
            }
            else
            {
                Material parapetMat = ProceduralTextureFactory.GetSolidMaterial("roof_concrete", new Color(0.54f, 0.52f, 0.48f), 0.04f);
                CreateStaticBox(parent, $"{name}_Trim", new Vector3(pos.x, size.y + 0.35f, pos.z),
                    new Vector3(size.x + 0.5f, 0.7f, size.z + 0.5f), parapetMat, false);
            }

            // Add lightweight LODGroup for Android culling
            LODGroup lod = b.AddComponent<LODGroup>();
            Renderer r = b.GetComponent<Renderer>();
            lod.SetLODs(new[] { new LOD(0.03f, new[] { r }) });
            lod.RecalculateBounds();
        }

        private void CreateWarungStall(Transform parent, string name, Vector3 pos, Color awningColor)
        {
            Material wood = ProceduralTextureFactory.GetSolidMaterial("warung_wood", new Color(0.48f, 0.34f, 0.20f), 0.05f);
            Material awning = ProceduralTextureFactory.GetSolidMaterial($"awning_{ColorUtility.ToHtmlStringRGB(awningColor)}", awningColor, 0.03f);
            CreateStaticBox(parent, $"{name}_Counter", new Vector3(pos.x, 0.55f, pos.z), new Vector3(4.2f, 1.1f, 1.4f), wood, true);
            CreateStaticBox(parent, $"{name}_Roof", new Vector3(pos.x, 2.7f, pos.z), new Vector3(4.8f, 0.25f, 2.8f), awning, false);
            CreateStaticBox(parent, $"{name}_PostL", new Vector3(pos.x - 1.9f, 1.35f, pos.z - 0.5f), new Vector3(0.18f, 2.7f, 0.18f), wood, false);
            CreateStaticBox(parent, $"{name}_PostR", new Vector3(pos.x + 1.9f, 1.35f, pos.z - 0.5f), new Vector3(0.18f, 2.7f, 0.18f), wood, false);
        }

        private void CreateFishingBoat(Transform parent, string name, Vector3 pos, float yaw, Material hull, Material cabin)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            CreateStaticBox(go.transform, "Hull", new Vector3(0f, 0.45f, 0f), new Vector3(2.8f, 0.9f, 7.6f), hull, true);
            CreateStaticBox(go.transform, "Cabin", new Vector3(0f, 1.3f, -1.2f), new Vector3(2.1f, 1.1f, 2.6f), cabin, false);
        }

        private void CreatePalmTree(Transform parent, string name, Vector3 pos, float height)
        {
            GameObject tree = new GameObject(name);
            tree.transform.SetParent(parent, false);
            tree.transform.position = pos;

            Material trunkMat = ProceduralTextureFactory.GetSolidMaterial("palm_trunk", new Color(0.42f, 0.34f, 0.24f), 0.05f);
            Material frondMat = ProceduralTextureFactory.GetSolidMaterial("palm_frond", new Color(0.24f, 0.44f, 0.22f), 0.04f);

            CreateStaticCylinder(tree.transform, "Trunk", new Vector3(0f, height * 0.5f, 0f), new Vector3(0.42f, height * 0.5f, 0.42f), trunkMat);

            for (int i = 0; i < 6; i++)
            {
                float angle = i * 60f;
                GameObject frond = GameObject.CreatePrimitive(PrimitiveType.Cube);
                frond.transform.SetParent(tree.transform, false);
                frond.transform.localPosition = new Vector3(0f, height, 0f) + Quaternion.Euler(0f, angle, 0f) * new Vector3(0f, 0f, 1.65f);
                frond.transform.localRotation = Quaternion.Euler(18f, angle, 0f);
                frond.transform.localScale = new Vector3(0.75f, 0.14f, 3.2f);
                Collider c = frond.GetComponent<Collider>();
                if (c != null) Destroy(c);
                frond.GetComponent<Renderer>().material = frondMat;
            }
        }

        private void CreateStreetLight(Transform parent, string name, Vector3 pos)
        {
            Material poleMat = ProceduralTextureFactory.GetSolidMaterial("lamp_pole", new Color(0.28f, 0.29f, 0.31f), 0.02f);
            Material bulbMat = ProceduralTextureFactory.GetEmissiveMaterial("lamp_bulb", new Color(1f, 0.94f, 0.72f));

            CreateStaticCylinder(parent, $"{name}_Pole", new Vector3(pos.x, 3.2f, pos.z), new Vector3(0.18f, 3.2f, 0.18f), poleMat);
            GameObject head = CreateStaticBox(parent, $"{name}_Bulb", new Vector3(pos.x, 6.4f, pos.z), new Vector3(0.6f, 0.22f, 0.6f), bulbMat, false);

            Light l = head.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = 16f;
            l.intensity = 1.6f;
            l.color = new Color(1f, 0.86f, 0.60f);
            l.enabled = false;
            StreetLights.Add(l);
        }

        private static GameObject CreateStaticBox(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, bool withCollider)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().material = mat;
            if (!withCollider)
            {
                Collider c = go.GetComponent<Collider>();
                if (c != null) Destroy(c);
            }
            return go;
        }

        private static GameObject CreateStaticCylinder(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().material = mat;
            return go;
        }
    }
}
