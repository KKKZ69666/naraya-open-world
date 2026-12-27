using System.Collections.Generic;
using Naraya.Player;
using Naraya.World;
using UnityEngine;
using UnityEngine.UI;

namespace Naraya.UI
{
    /// <summary>
    /// Renders a live top-down minimap texture of Naraya's roads, beach, ocean, and districts,
    /// with updating player arrow and world marker blips (mission, shops, wardrobe, garage).
    /// </summary>
    public class MinimapRenderer : MonoBehaviour
    {
        private RawImage _mapImage;
        private RectTransform _playerArrow;
        private RectTransform _markerContainer;
        private readonly Dictionary<string, Image> _blips = new Dictionary<string, Image>();

        private const float WorldHalfSpan = 130f;

        public void Initialize(RawImage mapImage, RectTransform playerArrow, RectTransform markerContainer)
        {
            _mapImage = mapImage;
            _playerArrow = playerArrow;
            _markerContainer = markerContainer;
            _mapImage.texture = GenerateCityMapTexture();
        }

        private Texture2D GenerateCityMapTexture()
        {
            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGB24, false);

            for (int y = 0; y < size; y++)
            {
                float wz = ((float)y / size) * 260f - 130f;
                for (int x = 0; x < size; x++)
                {
                    float wx = ((float)x / size) * 260f - 130f;

                    Color c = new Color(0.24f, 0.28f, 0.22f); // grass/land
                    if (wz < -104f) c = new Color(0.16f, 0.36f, 0.56f); // ocean
                    else if (wz < -76f) c = new Color(0.68f, 0.62f, 0.44f); // beach
                    else if (Mathf.Abs(wx) < 32f && wz > -44f && wz < 36f) c = new Color(0.38f, 0.37f, 0.35f); // downtown

                    // Roads
                    bool mainNS = Mathf.Abs(wx) < 7.5f && wz > -84f && wz < 92f;
                    bool mainEW = Mathf.Abs(wz) < 7.5f && wx > -95f && wx < 95f;
                    bool ring =
                        (Mathf.Abs(wz - 52f) < 6f && Mathf.Abs(wx) < 57f) ||
                        (Mathf.Abs(wz + 52f) < 6f && Mathf.Abs(wx) < 57f) ||
                        (Mathf.Abs(wx - 48f) < 6f && Mathf.Abs(wz) < 57f) ||
                        (Mathf.Abs(wx + 48f) < 6f && Mathf.Abs(wz) < 57f);
                    bool coastal = Mathf.Abs(wz + 80f) < 5.5f && Mathf.Abs(wx) < 90f;
                    bool suburban = Mathf.Abs(wz - 78f) < 5f && Mathf.Abs(wx) < 60f;

                    if (mainNS || mainEW || ring || coastal || suburban)
                        c = new Color(0.15f, 0.15f, 0.17f);

                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            return tex;
        }

        private void Update()
        {
            if (PlayerController.Instance == null || _mapImage == null || _playerArrow == null)
                return;

            Transform target = PlayerController.Instance.IsInVehicle && PlayerController.Instance.CurrentVehicle != null
                ? PlayerController.Instance.CurrentVehicle.transform
                : PlayerController.Instance.transform;

            Vector2 size = _mapImage.rectTransform.rect.size;
            _playerArrow.anchoredPosition = WorldToMapPos(target.position, size);
            _playerArrow.localRotation = Quaternion.Euler(0f, 0f, -target.eulerAngles.y);

            if (MapMarkerManager.Instance == null || _markerContainer == null)
                return;

            var markers = MapMarkerManager.Instance.Markers;
            for (int i = 0; i < markers.Count; i++)
            {
                MapMarker m = markers[i];
                if (!m.Active) continue;
                if (!_blips.TryGetValue(m.Id, out Image img))
                {
                    GameObject go = new GameObject($"Blip_{m.Id}");
                    go.transform.SetParent(_markerContainer, false);
                    img = go.AddComponent<Image>();
                    RectTransform rt = img.rectTransform;
                    rt.sizeDelta = m.Type == MapMarkerType.Mission ? new Vector2(12f, 12f) : new Vector2(8f, 8f);
                    _blips[m.Id] = img;
                }
                img.color = m.Color;
                img.rectTransform.anchoredPosition = WorldToMapPos(m.Position, size);
                img.gameObject.SetActive(true);
            }
        }

        private static Vector2 WorldToMapPos(Vector3 worldPos, Vector2 mapSize)
        {
            float nx = Mathf.Clamp(worldPos.x / WorldHalfSpan, -0.92f, 0.92f);
            float nz = Mathf.Clamp(worldPos.z / WorldHalfSpan, -0.92f, 0.92f);
            return new Vector2(nx * mapSize.x * 0.5f, nz * mapSize.y * 0.5f);
        }
    }
}
