using System;
using System.Collections.Generic;
using Naraya.SaveSystem;
using Naraya.World;
using UnityEngine;

namespace Naraya.Player
{
    [Serializable]
    public class OutfitDefinition
    {
        public string Id;
        public string DisplayName;
        public int Price;
        public bool DefaultUnlocked;
    }

    /// <summary>
    /// Manages the protagonist's 5 outfits directly inspired by the Project NARAYA reference sheet.
    /// </summary>
    public class OutfitCustomizationManager : MonoBehaviour
    {
        public static OutfitCustomizationManager Instance { get; private set; }

        public readonly List<OutfitDefinition> Outfits = new List<OutfitDefinition>
        {
            new OutfitDefinition { Id = "ClassicStreet", DisplayName = "Dark Jacket & Jeans", Price = 0, DefaultUnlocked = true },
            new OutfitDefinition { Id = "WhiteGraphicTee", DisplayName = "White Tee & Shorts", Price = 60, DefaultUnlocked = false },
            new OutfitDefinition { Id = "DarkHoodie", DisplayName = "Charcoal Hoodie", Price = 85, DefaultUnlocked = false },
            new OutfitDefinition { Id = "PlaidFlannel", DisplayName = "Plaid Flannel & Khaki", Price = 95, DefaultUnlocked = false },
            new OutfitDefinition { Id = "Jersey12", DisplayName = "Street Jersey #12", Price = 110, DefaultUnlocked = false }
        };

        public string EquippedOutfitId { get; private set; } = "ClassicStreet";
        private readonly HashSet<string> _unlocked = new HashSet<string> { "ClassicStreet" };
        private ArticulatedCharacterRig _rig;

        public event Action<string> OnOutfitChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public void BindRig(ArticulatedCharacterRig rig)
        {
            _rig = rig;
            ApplyOutfit(EquippedOutfitId);
        }

        public bool IsUnlocked(string outfitId) => _unlocked.Contains(outfitId);

        public bool TryUnlockAndEquip(string outfitId)
        {
            OutfitDefinition def = Outfits.Find(o => o.Id == outfitId);
            if (def == null) return false;

            if (!IsUnlocked(outfitId))
            {
                if (EconomyAndInventory.Instance == null || !EconomyAndInventory.Instance.TrySpendMoney(def.Price, def.DisplayName))
                    return false;
                _unlocked.Add(outfitId);
            }

            ApplyOutfit(outfitId);
            return true;
        }

        public void ApplyOutfit(string outfitId)
        {
            EquippedOutfitId = outfitId;
            if (_rig == null) return;

            Material darkJacket = ProceduralTextureFactory.GetSolidMaterial("outfit_dark_jacket", new Color(0.14f, 0.15f, 0.17f), 0.035f);
            Material darkHoodie = ProceduralTextureFactory.GetSolidMaterial("outfit_hoodie", new Color(0.19f, 0.21f, 0.24f), 0.035f);
            Material whiteTee = ProceduralTextureFactory.GetSolidMaterial("outfit_white_tee", new Color(0.90f, 0.89f, 0.86f), 0.02f);
            Material darkJeans = ProceduralTextureFactory.GetSolidMaterial("outfit_dark_jeans", new Color(0.17f, 0.19f, 0.23f), 0.045f);
            Material khakiPants = ProceduralTextureFactory.GetSolidMaterial("outfit_khaki_pants", new Color(0.56f, 0.50f, 0.39f), 0.04f);
            Material flannel = ProceduralTextureFactory.GetFlannelPlaidMaterial();
            Material jersey12 = ProceduralTextureFactory.GetJersey12Material();
            Material creamShoe = ProceduralTextureFactory.GetSolidMaterial("outfit_shoe_cream", new Color(0.84f, 0.82f, 0.77f), 0.025f);
            Material darkShoe = ProceduralTextureFactory.GetSolidMaterial("outfit_shoe_dark", new Color(0.16f, 0.17f, 0.20f), 0.025f);

            bool shortsMode = outfitId == "WhiteGraphicTee";

            if (_rig.CapObject != null) _rig.CapObject.SetActive(shortsMode);
            if (_rig.InnerTee != null) _rig.InnerTee.SetActive(outfitId == "ClassicStreet" || outfitId == "DarkHoodie" || outfitId == "PlaidFlannel");
            if (_rig.JacketTrim != null) _rig.JacketTrim.SetActive(outfitId == "ClassicStreet" || outfitId == "Jersey12");

            if (_rig.LeftSock != null) _rig.LeftSock.SetActive(shortsMode);
            if (_rig.RightSock != null) _rig.RightSock.SetActive(shortsMode);
            if (_rig.LeftLowerLegSkin != null) _rig.LeftLowerLegSkin.gameObject.SetActive(shortsMode);
            if (_rig.RightLowerLegSkin != null) _rig.RightLowerLegSkin.gameObject.SetActive(shortsMode);

            switch (outfitId)
            {
                case "WhiteGraphicTee":
                    SetMat(_rig.TorsoRenderer, whiteTee);
                    SetMat(_rig.LeftSleeveRenderer, whiteTee);
                    SetMat(_rig.RightSleeveRenderer, whiteTee);
                    SetMat(_rig.LeftLegRenderer, darkJeans);
                    SetMat(_rig.RightLegRenderer, darkJeans);
                    _rig.LeftLegRenderer.transform.localScale = new Vector3(0.17f, 0.44f, 0.185f);
                    _rig.LeftLegRenderer.transform.localPosition = new Vector3(0f, -0.22f, 0f);
                    _rig.RightLegRenderer.transform.localScale = new Vector3(0.17f, 0.44f, 0.185f);
                    _rig.RightLegRenderer.transform.localPosition = new Vector3(0f, -0.22f, 0f);
                    SetMat(_rig.LeftShoeRenderer, darkShoe);
                    SetMat(_rig.RightShoeRenderer, darkShoe);
                    break;

                case "DarkHoodie":
                    SetMat(_rig.TorsoRenderer, darkHoodie);
                    SetMat(_rig.LeftSleeveRenderer, darkHoodie);
                    SetMat(_rig.RightSleeveRenderer, darkHoodie);
                    SetFullPants(_rig, darkJeans, creamShoe);
                    break;

                case "PlaidFlannel":
                    SetMat(_rig.TorsoRenderer, flannel);
                    SetMat(_rig.LeftSleeveRenderer, flannel);
                    SetMat(_rig.RightSleeveRenderer, flannel);
                    SetFullPants(_rig, khakiPants, creamShoe);
                    break;

                case "Jersey12":
                    SetMat(_rig.TorsoRenderer, jersey12);
                    SetMat(_rig.LeftSleeveRenderer, darkJacket);
                    SetMat(_rig.RightSleeveRenderer, darkJacket);
                    SetFullPants(_rig, darkJeans, creamShoe);
                    break;

                default: // ClassicStreet
                    SetMat(_rig.TorsoRenderer, darkJacket);
                    SetMat(_rig.LeftSleeveRenderer, darkJacket);
                    SetMat(_rig.RightSleeveRenderer, darkJacket);
                    SetFullPants(_rig, darkJeans, creamShoe);
                    break;
            }

            OnOutfitChanged?.Invoke(outfitId);
        }

        private static void SetFullPants(ArticulatedCharacterRig rig, Material pants, Material shoe)
        {
            SetMat(rig.LeftLegRenderer, pants);
            SetMat(rig.RightLegRenderer, pants);
            if (rig.LeftLegRenderer != null)
            {
                rig.LeftLegRenderer.transform.localScale = new Vector3(0.165f, 0.78f, 0.185f);
                rig.LeftLegRenderer.transform.localPosition = new Vector3(0f, -0.38f, 0f);
            }
            if (rig.RightLegRenderer != null)
            {
                rig.RightLegRenderer.transform.localScale = new Vector3(0.165f, 0.78f, 0.185f);
                rig.RightLegRenderer.transform.localPosition = new Vector3(0f, -0.38f, 0f);
            }
            SetMat(rig.LeftShoeRenderer, shoe);
            SetMat(rig.RightShoeRenderer, shoe);
        }

        private static void SetMat(Renderer r, Material m)
        {
            if (r != null && m != null) r.material = m;
        }

        public void WriteToSave(SaveData data)
        {
            data.EquippedOutfitId = EquippedOutfitId;
            data.UnlockedOutfits = new List<string>(_unlocked);
        }

        public void ReadFromSave(SaveData data)
        {
            _unlocked.Clear();
            _unlocked.Add("ClassicStreet");
            if (data.UnlockedOutfits != null)
            {
                foreach (string id in data.UnlockedOutfits)
                    _unlocked.Add(id);
            }
            ApplyOutfit(string.IsNullOrEmpty(data.EquippedOutfitId) ? "ClassicStreet" : data.EquippedOutfitId);
        }
    }
}
