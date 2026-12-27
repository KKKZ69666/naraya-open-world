using System.Collections.Generic;
using Naraya.AI;
using UnityEngine;

namespace Naraya.Vehicles
{
    /// <summary>
    /// Spawns usable player vehicles across all 5 Naraya districts plus ambient traffic vehicles.
    /// </summary>
    public class VehicleManager : MonoBehaviour
    {
        public static VehicleManager Instance { get; private set; }

        public readonly List<VehicleController> AllVehicles = new List<VehicleController>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public void SpawnInitialVehicles()
        {
            // Downtown
            SpawnVehicle("veh_dt_scooter", VehicleType.Scooter, new Vector3(8f, 0.2f, -14f), 180f, new Color(0.85f, 0.25f, 0.22f));
            SpawnVehicle("veh_dt_sedan", VehicleType.Sedan, new Vector3(-16f, 0.2f, -6f), 90f, new Color(0.24f, 0.36f, 0.52f));

            // Residential
            SpawnVehicle("veh_res_moto", VehicleType.SmallMotorcycle, new Vector3(-62f, 0.2f, 22f), 90f, new Color(0.18f, 0.19f, 0.22f));
            SpawnVehicle("veh_res_scooter", VehicleType.Scooter, new Vector3(-48f, 0.2f, -20f), 0f, new Color(0.20f, 0.58f, 0.54f));

            // Industrial
            SpawnVehicle("veh_ind_pickup", VehicleType.PickupTruck, new Vector3(68f, 0.2f, 34f), 270f, new Color(0.68f, 0.65f, 0.56f));
            SpawnVehicle("veh_ind_van", VehicleType.CityVan, new Vector3(54f, 0.2f, 18f), 180f, new Color(0.22f, 0.48f, 0.62f));

            // Coastal
            SpawnVehicle("veh_cst_moto", VehicleType.SmallMotorcycle, new Vector3(16f, 0.2f, -84f), 90f, new Color(0.78f, 0.42f, 0.16f));
            SpawnVehicle("veh_cst_pickup", VehicleType.PickupTruck, new Vector3(-18f, 0.2f, -84f), 270f, new Color(0.32f, 0.42f, 0.34f));

            // Suburban
            SpawnVehicle("veh_sub_sedan", VehicleType.Sedan, new Vector3(-24f, 0.2f, 78f), 90f, new Color(0.74f, 0.72f, 0.68f));
            SpawnVehicle("veh_sub_van", VehicleType.CityVan, new Vector3(26f, 0.2f, 74f), 270f, new Color(0.18f, 0.52f, 0.38f));

            // Traffic AI loop cars
            SpawnTrafficCar("traf_1", VehicleType.Sedan, new Vector3(4f, 0.2f, 40f), 180f, new Color(0.72f, 0.28f, 0.24f), 1);
            SpawnTrafficCar("traf_2", VehicleType.CityVan, new Vector3(-4f, 0.2f, -45f), 0f, new Color(0.20f, 0.44f, 0.66f), 0);
            SpawnTrafficCar("traf_3", VehicleType.Scooter, new Vector3(45f, 0.2f, -4f), 270f, new Color(0.84f, 0.76f, 0.22f), 2);
        }

        public VehicleController SpawnVehicle(string id, VehicleType type, Vector3 pos, float rotY, Color color)
        {
            GameObject go = new GameObject($"Vehicle_{id}");
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

            VehicleController vc = go.AddComponent<VehicleController>();
            vc.Initialize(id, type, color);
            AllVehicles.Add(vc);
            return vc;
        }

        private void SpawnTrafficCar(string id, VehicleType type, Vector3 pos, float rotY, Color color, int loopStartIndex)
        {
            VehicleController vc = SpawnVehicle(id, type, pos, rotY, color);
            TrafficVehicleAI ai = vc.gameObject.AddComponent<TrafficVehicleAI>();
            ai.Initialize(vc, loopStartIndex);
        }

        public VehicleController FindNearestVehicle(Vector3 pos, float maxDistance)
        {
            VehicleController best = null;
            float bestDistSq = maxDistance * maxDistance;
            for (int i = 0; i < AllVehicles.Count; i++)
            {
                VehicleController vc = AllVehicles[i];
                if (vc == null) continue;
                float d = (vc.transform.position - pos).sqrMagnitude;
                if (d < bestDistSq)
                {
                    bestDistSq = d;
                    best = vc;
                }
            }
            return best;
        }
    }
}
