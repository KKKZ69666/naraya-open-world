using System;
using UnityEngine;

namespace Naraya.Vehicles
{
    public enum VehicleType
    {
        SmallMotorcycle,
        Scooter,
        Sedan,
        PickupTruck,
        CityVan
    }

    [Serializable]
    public class VehicleSpec
    {
        public VehicleType Type;
        public string DisplayName;
        public float MaxSpeed;      // m/s
        public float ReverseSpeed;  // m/s
        public float Acceleration;  // m/s^2
        public float BrakeForce;    // m/s^2
        public float TurnSpeed;     // deg/s
        public float Mass;          // kg
        public float MaxDurability;
        public float Width;
        public float Height;
        public float Length;
        public float EnginePitchBase;
        public bool IsTwoWheeler;
    }

    public static class VehicleCatalog
    {
        public static VehicleSpec GetSpec(VehicleType type)
        {
            switch (type)
            {
                case VehicleType.SmallMotorcycle:
                    return new VehicleSpec
                    {
                        Type = VehicleType.SmallMotorcycle,
                        DisplayName = "Kira 125",
                        MaxSpeed = 26f,
                        ReverseSpeed = 4.5f,
                        Acceleration = 13.5f,
                        BrakeForce = 18f,
                        TurnSpeed = 112f,
                        Mass = 140f,
                        MaxDurability = 75f,
                        Width = 0.78f,
                        Height = 1.15f,
                        Length = 2.05f,
                        EnginePitchBase = 1.45f,
                        IsTwoWheeler = true
                    };
                case VehicleType.Scooter:
                    return new VehicleSpec
                    {
                        Type = VehicleType.Scooter,
                        DisplayName = "Nara Matic",
                        MaxSpeed = 20f,
                        ReverseSpeed = 4.0f,
                        Acceleration = 11.0f,
                        BrakeForce = 16f,
                        TurnSpeed = 128f,
                        Mass = 115f,
                        MaxDurability = 65f,
                        Width = 0.74f,
                        Height = 1.12f,
                        Length = 1.85f,
                        EnginePitchBase = 1.75f,
                        IsTwoWheeler = true
                    };
                case VehicleType.Sedan:
                    return new VehicleSpec
                    {
                        Type = VehicleType.Sedan,
                        DisplayName = "Surya Sedan",
                        MaxSpeed = 28f,
                        ReverseSpeed = 8.5f,
                        Acceleration = 10.5f,
                        BrakeForce = 19f,
                        TurnSpeed = 76f,
                        Mass = 1250f,
                        MaxDurability = 120f,
                        Width = 1.85f,
                        Height = 1.42f,
                        Length = 4.25f,
                        EnginePitchBase = 0.95f,
                        IsTwoWheeler = false
                    };
                case VehicleType.PickupTruck:
                    return new VehicleSpec
                    {
                        Type = VehicleType.PickupTruck,
                        DisplayName = "Bima Pickup",
                        MaxSpeed = 23f,
                        ReverseSpeed = 7.5f,
                        Acceleration = 8.2f,
                        BrakeForce = 16f,
                        TurnSpeed = 62f,
                        Mass = 1850f,
                        MaxDurability = 165f,
                        Width = 2.05f,
                        Height = 1.72f,
                        Length = 4.85f,
                        EnginePitchBase = 0.76f,
                        IsTwoWheeler = false
                    };
                case VehicleType.CityVan:
                default:
                    return new VehicleSpec
                    {
                        Type = VehicleType.CityVan,
                        DisplayName = "Angkot Naraya",
                        MaxSpeed = 21f,
                        ReverseSpeed = 6.5f,
                        Acceleration = 7.5f,
                        BrakeForce = 15f,
                        TurnSpeed = 58f,
                        Mass = 2100f,
                        MaxDurability = 180f,
                        Width = 2.0f,
                        Height = 2.05f,
                        Length = 4.6f,
                        EnginePitchBase = 0.72f,
                        IsTwoWheeler = false
                    };
            }
        }
    }
}
