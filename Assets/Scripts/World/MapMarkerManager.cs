using System;
using System.Collections.Generic;
using UnityEngine;

namespace Naraya.World
{
    public enum MapMarkerType
    {
        Mission,
        Shop,
        Wardrobe,
        Garage,
        Landmark,
        Vehicle
    }

    public class MapMarker
    {
        public string Id;
        public string Label;
        public MapMarkerType Type;
        public Vector3 Position;
        public Color Color;
        public bool Active = true;
    }

    /// <summary>
    /// Central registry for minimap markers and world beacons.
    /// </summary>
    public class MapMarkerManager : MonoBehaviour
    {
        public static MapMarkerManager Instance { get; private set; }

        private readonly List<MapMarker> _markers = new List<MapMarker>();
        private GameObject _missionBeacon;

        public IReadOnlyList<MapMarker> Markers => _markers;
        public event Action OnMarkersChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public MapMarker AddOrUpdateMarker(string id, string label, MapMarkerType type, Vector3 position, Color color)
        {
            MapMarker existing = _markers.Find(m => m.Id == id);
            if (existing != null)
            {
                existing.Label = label;
                existing.Type = type;
                existing.Position = position;
                existing.Color = color;
                existing.Active = true;
            }
            else
            {
                existing = new MapMarker
                {
                    Id = id,
                    Label = label,
                    Type = type,
                    Position = position,
                    Color = color,
                    Active = true
                };
                _markers.Add(existing);
            }

            if (type == MapMarkerType.Mission)
            {
                UpdateWorldBeacon(position, color);
            }

            OnMarkersChanged?.Invoke();
            return existing;
        }

        public void RemoveMarker(string id)
        {
            MapMarker existing = _markers.Find(m => m.Id == id);
            if (existing != null)
            {
                _markers.Remove(existing);
                if (existing.Type == MapMarkerType.Mission && _missionBeacon != null)
                {
                    _missionBeacon.SetActive(false);
                }
                OnMarkersChanged?.Invoke();
            }
        }

        public void ClearMissionBeacon()
        {
            if (_missionBeacon != null)
                _missionBeacon.SetActive(false);
        }

        private void UpdateWorldBeacon(Vector3 position, Color color)
        {
            if (_missionBeacon == null)
            {
                _missionBeacon = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                _missionBeacon.name = "MissionWorldBeacon";
                Collider col = _missionBeacon.GetComponent<Collider>();
                if (col != null) Destroy(col);
                _missionBeacon.transform.localScale = new Vector3(1.8f, 18f, 1.8f);
                var renderer = _missionBeacon.GetComponent<Renderer>();
                Shader shader = Shader.Find("Sprites/Default") ?? Shader.Find("Standard");
                Material mat = new Material(shader);
                mat.color = new Color(color.r, color.g, color.b, 0.35f);
                renderer.material = mat;
            }

            _missionBeacon.SetActive(true);
            _missionBeacon.transform.position = new Vector3(position.x, position.y + 18f, position.z);
        }

        private void Update()
        {
            if (_missionBeacon != null && _missionBeacon.activeSelf)
            {
                float pulse = 1.6f + Mathf.Sin(Time.time * 3.5f) * 0.35f;
                _missionBeacon.transform.localScale = new Vector3(pulse, 18f, pulse);
            }
        }
    }
}
