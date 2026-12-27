using Naraya.Vehicles;
using UnityEngine;

namespace Naraya.AI
{
    /// <summary>
    /// Simple road-loop traffic AI for NPC vehicles. Automatically yields to obstacles,
    /// stops cleanly, and hands control over immediately if the player enters the vehicle.
    /// </summary>
    public class TrafficVehicleAI : MonoBehaviour
    {
        private VehicleController _vehicle;
        private int _index;
        private float _cruiseSpeed = 8.5f;

        private static readonly Vector3[] LoopWaypoints = new Vector3[]
        {
            new Vector3(4f, 0.2f, 52f),
            new Vector3(48f, 0.2f, 52f),
            new Vector3(48f, 0.2f, -52f),
            new Vector3(-48f, 0.2f, -52f),
            new Vector3(-48f, 0.2f, 52f),
            new Vector3(-4f, 0.2f, 52f)
        };

        public void Initialize(VehicleController vehicle, int startIndex)
        {
            _vehicle = vehicle;
            _index = Mathf.Abs(startIndex) % LoopWaypoints.Length;
            _cruiseSpeed = vehicle.Spec.Type == VehicleType.CityVan ? 7.2f : 9.2f;
        }

        private void FixedUpdate()
        {
            if (_vehicle == null || _vehicle.IsPlayerControlled) return;

            Vector3 target = LoopWaypoints[_index];
            Vector3 toTarget = target - transform.position;
            toTarget.y = 0f;

            if (toTarget.magnitude < 5.5f)
            {
                _index = (_index + 1) % LoopWaypoints.Length;
                return;
            }

            // Check obstacle ahead
            bool blocked = Physics.Raycast(transform.position + Vector3.up * 0.9f, transform.forward, 6.5f);
            float throttle = blocked ? 0f : (_vehicle.CurrentSpeed < _cruiseSpeed ? 0.55f : 0.1f);
            float brake = blocked ? 0.9f : 0f;

            Vector3 localDir = transform.InverseTransformDirection(toTarget.normalized);
            float steer = Mathf.Clamp(localDir.x * 2.2f, -1f, 1f);

            _vehicle.ApplyDrivePhysics(throttle, brake, steer, false);
        }
    }
}
