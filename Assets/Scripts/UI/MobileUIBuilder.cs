using Naraya.Audio;
using Naraya.Missions;
using Naraya.Player;
using Naraya.SaveSystem;
using Naraya.Settings;
using Naraya.Vehicles;
using Naraya.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Naraya.UI
{
    /// <summary>
    /// Builds the complete responsive Android touch HUD and menus cleanly at runtime.
    /// Layout inspired by classic retro PS2 open-world games (clock, health bar, $cash counter,
    /// circular minimap) with comfortable touch targets for mid-range Android phones.
    /// </summary>
    public class MobileUIBuilder : MonoBehaviour
    {
        public static MobileUIBuilder Instance { get; private set; }

        private Font _font;
        private Text _clockText;
        private Text _cashText;
        private Text _districtText;
        private Text _missionText;
        private Text _toastText;
        private float _toastTimer;
        private Image _healthFill;
        private Image _staminaFill;
        private Text _fpsText;

        private GameObject _onFootControls;
        private GameObject _drivingControls;
        private Text _interactLabel;
        private Button _interactBtn;
        private Text _speedText;
        private Image _vehHealthFill;

        private VirtualJoystick _joystick;
        private TouchButton _sprintBtn;
        private TouchButton _gasBtn;
        private TouchButton _brakeBtn;
        private TouchButton _leftBtn;
        private TouchButton _rightBtn;
        private TouchButton _handbrakeBtn;

        private GameObject _dialoguePanel;
        private Text _dialogueSpeaker;
        private Text _dialogueBody;

        private GameObject _pausePanel;
        private GameObject _settingsPanel;
        private GameObject _shopPanel;
        private Transform _shopListRoot;
        private Text _shopTitle;

        private bool _isPaused;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public void BuildUI()
        {
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? Resources.GetBuiltinResource<Font>("Arial.ttf");

            // Ensure EventSystem exists for touch/click input
            if (FindObjectOfType<EventSystem>() == null)
            {
                GameObject es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }

            GameObject canvasGo = new GameObject("NarayaHUDCanvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();
            RectTransform root = canvasGo.GetComponent<RectTransform>();

            // Camera drag zone covers right half behind buttons
            GameObject dragGo = CreatePanel(root, "CameraDragZone", new Vector2(0.45f, 0f), new Vector2(1f, 1f), new Color(0f, 0f, 0f, 0f));
            dragGo.AddComponent<CameraDragZone>();

            BuildTopRightHud(root);
            BuildMissionBanner(root);
            BuildMinimap(root);
            BuildOnFootControls(root);
            BuildDrivingControls(root);
            BuildDialoguePanel(root);
            BuildPausePanel(root);
            BuildSettingsPanel(root);
            BuildShopPanel(root);
            BuildToast(root);

            // Wire events
            if (DialogueManager.Instance != null)
                DialogueManager.Instance.OnDialogueUpdated += RefreshDialogue;
            if (ShopManager.Instance != null)
                ShopManager.Instance.OnShopChanged += RefreshShop;
            if (EconomyAndInventory.Instance != null)
                EconomyAndInventory.Instance.OnToastRequested += ShowToast;
            if (MissionManager.Instance != null)
                MissionManager.Instance.OnBannerNotification += ShowToast;
        }

        private void BuildTopRightHud(RectTransform root)
        {
            RectTransform box = CreatePanel(root, "TopRightHUD", new Vector2(1f, 1f), new Vector2(1f, 1f), new Color(0.08f, 0.09f, 0.11f, 0.72f)).GetComponent<RectTransform>();
            box.pivot = new Vector2(1f, 1f);
            box.anchoredPosition = new Vector2(-18f, -14f);
            box.sizeDelta = new Vector2(250f, 126f);

            _clockText = CreateText(box, "14:27", 28, TextAnchor.MiddleRight, Color.white, new Vector2(-16f, -18f), new Vector2(160f, 34f), new Vector2(1f, 1f));
            _districtText = CreateText(box, "DOWNTOWN", 13, TextAnchor.MiddleLeft, new Color(0.86f, 0.80f, 0.62f), new Vector2(12f, -18f), new Vector2(130f, 24f), new Vector2(0f, 1f));

            // Health bar
            _healthFill = CreateBar(box, "HealthBar", new Vector2(12f, -46f), new Vector2(226f, 16f), new Color(0.82f, 0.22f, 0.20f));
            // Stamina bar
            _staminaFill = CreateBar(box, "StaminaBar", new Vector2(12f, -68f), new Vector2(226f, 10f), new Color(0.28f, 0.72f, 0.90f));
            // Cash counter (inspired by classic retro style)
            _cashText = CreateText(box, "$00000150", 22, TextAnchor.MiddleRight, new Color(0.46f, 0.90f, 0.48f), new Vector2(-16f, -96f), new Vector2(190f, 28f), new Vector2(1f, 1f));

            // Pause button (top-left)
            Button pauseBtn = CreateActionButton(root, "PauseBtn", "||", new Vector2(0f, 1f), new Vector2(18f, -14f), new Vector2(58f, 52f), new Color(0.10f, 0.11f, 0.14f, 0.80f));
            pauseBtn.onClick.AddListener(TogglePause);

            _fpsText = CreateText(root, "", 14, TextAnchor.MiddleLeft, Color.yellow, new Vector2(88f, -24f), new Vector2(120f, 24f), new Vector2(0f, 1f));
        }

        private void BuildMissionBanner(RectTransform root)
        {
            RectTransform bar = CreatePanel(root, "MissionBanner", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Color(0.08f, 0.09f, 0.11f, 0.68f)).GetComponent<RectTransform>();
            bar.pivot = new Vector2(0.5f, 1f);
            bar.anchoredPosition = new Vector2(0f, -14f);
            bar.sizeDelta = new Vector2(460f, 44f);
            _missionText = CreateText(bar, "Explore Naraya", 16, TextAnchor.MiddleCenter, new Color(0.98f, 0.86f, 0.42f), Vector2.zero, new Vector2(440f, 38f), new Vector2(0.5f, 0.5f));
            _missionText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        }

        private void BuildMinimap(RectTransform root)
        {
            RectTransform frame = CreatePanel(root, "MinimapFrame", new Vector2(0f, 0f), new Vector2(0f, 0f), new Color(0.06f, 0.07f, 0.09f, 0.90f)).GetComponent<RectTransform>();
            frame.pivot = new Vector2(0f, 0f);
            frame.anchoredPosition = new Vector2(18f, 16f);
            frame.sizeDelta = new Vector2(138f, 138f);

            GameObject mapGo = new GameObject("MapImage");
            mapGo.transform.SetParent(frame, false);
            RawImage raw = mapGo.AddComponent<RawImage>();
            RectTransform mapRt = raw.rectTransform;
            mapRt.anchorMin = Vector2.zero;
            mapRt.anchorMax = Vector2.one;
            mapRt.offsetMin = new Vector2(5f, 5f);
            mapRt.offsetMax = new Vector2(-5f, -5f);

            GameObject markersGo = new GameObject("MarkerContainer");
            markersGo.transform.SetParent(mapRt, false);
            RectTransform markersRt = markersGo.AddComponent<RectTransform>();
            markersRt.anchorMin = new Vector2(0.5f, 0.5f);
            markersRt.anchorMax = new Vector2(0.5f, 0.5f);
            markersRt.sizeDelta = Vector2.zero;

            GameObject arrowGo = new GameObject("PlayerArrow");
            arrowGo.transform.SetParent(markersRt, false);
            Image arrowImg = arrowGo.AddComponent<Image>();
            arrowImg.color = Color.white;
            arrowImg.rectTransform.sizeDelta = new Vector2(10f, 14f);

            MinimapRenderer mr = frame.gameObject.AddComponent<MinimapRenderer>();
            mr.Initialize(raw, arrowImg.rectTransform, markersRt);
        }

        private void BuildOnFootControls(RectTransform root)
        {
            _onFootControls = new GameObject("OnFootControls");
            RectTransform parent = _onFootControls.AddComponent<RectTransform>();
            parent.SetParent(root, false);
            parent.anchorMin = Vector2.zero;
            parent.anchorMax = Vector2.one;
            parent.offsetMin = Vector2.zero;
            parent.offsetMax = Vector2.zero;

            // Left movement joystick (positioned beside minimap)
            RectTransform joyBg = CreatePanel(parent, "JoystickBG", new Vector2(0f, 0f), new Vector2(0f, 0f), new Color(1f, 1f, 1f, 0.18f)).GetComponent<RectTransform>();
            joyBg.pivot = new Vector2(0f, 0f);
            joyBg.anchoredPosition = new Vector2(174f, 24f);
            joyBg.sizeDelta = new Vector2(142f, 142f);

            RectTransform joyHandle = CreatePanel(joyBg, "Handle", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Color(1f, 1f, 1f, 0.62f)).GetComponent<RectTransform>();
            joyHandle.pivot = new Vector2(0.5f, 0.5f);
            joyHandle.anchoredPosition = Vector2.zero;
            joyHandle.sizeDelta = new Vector2(58f, 58f);

            _joystick = joyBg.gameObject.AddComponent<VirtualJoystick>();
            _joystick.Background = joyBg;
            _joystick.Handle = joyHandle;
            _joystick.MaxRadius = 48f;

            // Right-side action buttons
            Button jumpBtn = CreateActionButton(parent, "JumpBtn", "JUMP", new Vector2(1f, 0f), new Vector2(-24f, 28f), new Vector2(88f, 88f), new Color(0.18f, 0.52f, 0.78f, 0.78f));
            jumpBtn.onClick.AddListener(() => PlayerController.Instance?.RequestJump());

            Button sprintGo = CreateActionButton(parent, "SprintBtn", "SPRINT", new Vector2(1f, 0f), new Vector2(-124f, 28f), new Vector2(88f, 76f), new Color(0.24f, 0.62f, 0.42f, 0.78f));
            _sprintBtn = sprintGo.gameObject.AddComponent<TouchButton>();

            Button crouchBtn = CreateActionButton(parent, "CrouchBtn", "CROUCH", new Vector2(1f, 0f), new Vector2(-24f, 128f), new Vector2(88f, 58f), new Color(0.32f, 0.34f, 0.40f, 0.78f));
            crouchBtn.onClick.AddListener(() => PlayerController.Instance?.ToggleCrouch());

            _interactBtn = CreateActionButton(parent, "InteractBtn", "INTERACT", new Vector2(1f, 0f), new Vector2(-124f, 118f), new Vector2(142f, 62f), new Color(0.86f, 0.60f, 0.16f, 0.90f));
            _interactLabel = _interactBtn.GetComponentInChildren<Text>();
            _interactBtn.onClick.AddListener(() =>
            {
                if (InteractionSystem.Instance != null && PlayerController.Instance != null)
                    InteractionSystem.Instance.TriggerCurrent(PlayerController.Instance.gameObject);
            });
            _interactBtn.gameObject.SetActive(false);
        }

        private void BuildDrivingControls(RectTransform root)
        {
            _drivingControls = new GameObject("DrivingControls");
            RectTransform parent = _drivingControls.AddComponent<RectTransform>();
            parent.SetParent(root, false);
            parent.anchorMin = Vector2.zero;
            parent.anchorMax = Vector2.one;
            parent.offsetMin = Vector2.zero;
            parent.offsetMax = Vector2.zero;

            // Steering buttons (left side above minimap)
            Button left = CreateActionButton(parent, "SteerLeft", "<", new Vector2(0f, 0f), new Vector2(174f, 28f), new Vector2(92f, 82f), new Color(0.18f, 0.20f, 0.24f, 0.80f));
            _leftBtn = left.gameObject.AddComponent<TouchButton>();

            Button right = CreateActionButton(parent, "SteerRight", ">", new Vector2(0f, 0f), new Vector2(276f, 28f), new Vector2(92f, 82f), new Color(0.18f, 0.20f, 0.24f, 0.80f));
            _rightBtn = right.gameObject.AddComponent<TouchButton>();

            // Gas / Brake / Handbrake / Horn / Exit
            Button gas = CreateActionButton(parent, "GasBtn", "GAS", new Vector2(1f, 0f), new Vector2(-24f, 28f), new Vector2(96f, 108f), new Color(0.22f, 0.68f, 0.34f, 0.85f));
            _gasBtn = gas.gameObject.AddComponent<TouchButton>();

            Button brake = CreateActionButton(parent, "BrakeBtn", "BRAKE", new Vector2(1f, 0f), new Vector2(-130f, 28f), new Vector2(92f, 82f), new Color(0.78f, 0.24f, 0.20f, 0.85f));
            _brakeBtn = brake.gameObject.AddComponent<TouchButton>();

            Button handbrake = CreateActionButton(parent, "HandbrakeBtn", "DRIFT", new Vector2(1f, 0f), new Vector2(-232f, 28f), new Vector2(82f, 64f), new Color(0.55f, 0.38f, 0.16f, 0.82f));
            _handbrakeBtn = handbrake.gameObject.AddComponent<TouchButton>();

            Button hornBtn = CreateActionButton(parent, "HornBtn", "HORN", new Vector2(1f, 0f), new Vector2(-130f, 120f), new Vector2(84f, 52f), new Color(0.86f, 0.72f, 0.18f, 0.84f));
            hornBtn.onClick.AddListener(() => PlayerController.Instance?.CurrentVehicle?.Honk());

            Button exitBtn = CreateActionButton(parent, "ExitVehBtn", "EXIT", new Vector2(1f, 0f), new Vector2(-24f, 146f), new Vector2(96f, 54f), new Color(0.28f, 0.30f, 0.36f, 0.88f));
            exitBtn.onClick.AddListener(() => PlayerController.Instance?.ExitVehicle());

            // Speedometer & vehicle durability
            RectTransform dash = CreatePanel(parent, "SpeedoDash", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Color(0.08f, 0.09f, 0.11f, 0.78f)).GetComponent<RectTransform>();
            dash.pivot = new Vector2(0.5f, 0f);
            dash.anchoredPosition = new Vector2(0f, 20f);
            dash.sizeDelta = new Vector2(180f, 64f);
            _speedText = CreateText(dash, "0 km/h", 24, TextAnchor.MiddleCenter, Color.white, new Vector2(0f, 12f), new Vector2(170f, 34f), new Vector2(0.5f, 0.5f));
            _speedText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            _vehHealthFill = CreateBar(dash, "VehDurability", new Vector2(14f, -44f), new Vector2(152f, 10f), new Color(0.95f, 0.72f, 0.22f));

            _drivingControls.SetActive(false);
        }

        private void BuildDialoguePanel(RectTransform root)
        {
            _dialoguePanel = CreatePanel(root, "DialoguePanel", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Color(0.08f, 0.09f, 0.12f, 0.92f));
            RectTransform rt = _dialoguePanel.GetComponent<RectTransform>();
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 118f);
            rt.sizeDelta = new Vector2(580f, 132f);

            _dialogueSpeaker = CreateText(rt, "Speaker", 20, TextAnchor.MiddleLeft, new Color(0.98f, 0.80f, 0.28f), new Vector2(18f, -14f), new Vector2(360f, 28f), new Vector2(0f, 1f));
            _dialogueBody = CreateText(rt, "", 17, TextAnchor.UpperLeft, Color.white, new Vector2(18f, -46f), new Vector2(460f, 70f), new Vector2(0f, 1f));
            Button next = CreateActionButton(rt, "NextBtn", "NEXT", new Vector2(1f, 0f), new Vector2(-16f, 16f), new Vector2(92f, 46f), new Color(0.24f, 0.62f, 0.42f, 0.92f));
            next.onClick.AddListener(() => DialogueManager.Instance?.Advance());

            _dialoguePanel.SetActive(false);
        }

        private void BuildPausePanel(RectTransform root)
        {
            _pausePanel = CreatePanel(root, "PausePanel", Vector2.zero, Vector2.one, new Color(0.05f, 0.06f, 0.08f, 0.82f));
            RectTransform card = CreatePanel(_pausePanel.GetComponent<RectTransform>(), "PauseCard", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Color(0.12f, 0.14f, 0.18f, 0.96f)).GetComponent<RectTransform>();
            card.pivot = new Vector2(0.5f, 0.5f);
            card.sizeDelta = new Vector2(380f, 440f);

            CreateText(card, "NARAYA — PAUSED", 24, TextAnchor.MiddleCenter, new Color(0.98f, 0.82f, 0.30f), new Vector2(0f, -26f), new Vector2(340f, 36f), new Vector2(0.5f, 1f)).rectTransform.pivot = new Vector2(0.5f, 1f);

            CreateMenuBtn(card, "RESUME", -88f, TogglePause);
            CreateMenuBtn(card, "OUTFITS / WARDROBE", -144f, () =>
            {
                TogglePause();
                ShopManager.Instance?.OpenShop("Naraya Wardrobe", "wardrobe");
            });
            CreateMenuBtn(card, "SETTINGS", -200f, () =>
            {
                _pausePanel.SetActive(false);
                _settingsPanel.SetActive(true);
            });
            CreateMenuBtn(card, "SAVE GAME", -256f, () =>
            {
                bool ok = SaveManager.Instance != null && SaveManager.Instance.SaveGame();
                ShowToast(ok ? "Game Saved" : "Save Failed");
            });
            CreateMenuBtn(card, "LOAD GAME", -312f, () =>
            {
                bool ok = SaveManager.Instance != null && SaveManager.Instance.LoadGame();
                ShowToast(ok ? "Save Loaded" : "No Save Found");
            });
            CreateMenuBtn(card, "QUIT APP", -368f, () => Application.Quit());

            _pausePanel.SetActive(false);
        }

        private void BuildSettingsPanel(RectTransform root)
        {
            _settingsPanel = CreatePanel(root, "SettingsPanel", Vector2.zero, Vector2.one, new Color(0.05f, 0.06f, 0.08f, 0.82f));
            RectTransform card = CreatePanel(_settingsPanel.GetComponent<RectTransform>(), "SettingsCard", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Color(0.12f, 0.14f, 0.18f, 0.96f)).GetComponent<RectTransform>();
            card.pivot = new Vector2(0.5f, 0.5f);
            card.sizeDelta = new Vector2(440f, 390f);

            CreateText(card, "SETTINGS", 24, TextAnchor.MiddleCenter, new Color(0.98f, 0.82f, 0.30f), new Vector2(0f, -24f), new Vector2(360f, 36f), new Vector2(0.5f, 1f)).rectTransform.pivot = new Vector2(0.5f, 1f);
            CreateText(card, "Graphics Quality", 16, TextAnchor.MiddleCenter, Color.white, new Vector2(0f, -72f), new Vector2(320f, 24f), new Vector2(0.5f, 1f)).rectTransform.pivot = new Vector2(0.5f, 1f);

            CreateSmallBtn(card, "LOW", new Vector2(-110f, -110f), () => { GraphicsSettingsManager.Instance?.ApplyPreset(GraphicsQualityPreset.Low); ShowToast("Graphics: Low (30 FPS)"); });
            CreateSmallBtn(card, "MEDIUM", new Vector2(0f, -110f), () => { GraphicsSettingsManager.Instance?.ApplyPreset(GraphicsQualityPreset.Medium); ShowToast("Graphics: Medium (30 FPS)"); });
            CreateSmallBtn(card, "HIGH", new Vector2(110f, -110f), () => { GraphicsSettingsManager.Instance?.ApplyPreset(GraphicsQualityPreset.High); ShowToast("Graphics: High (60 FPS)"); });

            CreateMenuBtn(card, "TOGGLE RAIN WEATHER", -178f, () =>
            {
                if (TimeAndWeatherSystem.Instance == null) return;
                WeatherType next = (WeatherType)(((int)TimeAndWeatherSystem.Instance.CurrentWeather + 1) % 3);
                TimeAndWeatherSystem.Instance.SetWeather(next);
                ShowToast($"Weather: {next}");
            });

            CreateMenuBtn(card, "TOGGLE FPS COUNTER", -234f, () =>
            {
                if (GraphicsSettingsManager.Instance == null) return;
                GraphicsSettingsManager.Instance.Settings.ShowFpsCounter = !GraphicsSettingsManager.Instance.Settings.ShowFpsCounter;
            });

            CreateMenuBtn(card, "BACK", -310f, () =>
            {
                _settingsPanel.SetActive(false);
                _pausePanel.SetActive(true);
            });

            _settingsPanel.SetActive(false);
        }

        private void BuildShopPanel(RectTransform root)
        {
            _shopPanel = CreatePanel(root, "ShopPanel", Vector2.zero, Vector2.one, new Color(0.05f, 0.06f, 0.08f, 0.78f));
            RectTransform card = CreatePanel(_shopPanel.GetComponent<RectTransform>(), "ShopCard", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Color(0.12f, 0.14f, 0.18f, 0.96f)).GetComponent<RectTransform>();
            card.pivot = new Vector2(0.5f, 0.5f);
            card.sizeDelta = new Vector2(460f, 430f);

            _shopTitle = CreateText(card, "SHOP", 22, TextAnchor.MiddleCenter, new Color(0.98f, 0.82f, 0.30f), new Vector2(0f, -22f), new Vector2(400f, 34f), new Vector2(0.5f, 1f));
            _shopTitle.rectTransform.pivot = new Vector2(0.5f, 1f);

            GameObject listGo = new GameObject("ShopList");
            RectTransform listRt = listGo.AddComponent<RectTransform>();
            listRt.SetParent(card, false);
            listRt.anchorMin = new Vector2(0.5f, 1f);
            listRt.anchorMax = new Vector2(0.5f, 1f);
            listRt.pivot = new Vector2(0.5f, 1f);
            listRt.anchoredPosition = new Vector2(0f, -70f);
            listRt.sizeDelta = new Vector2(420f, 280f);
            _shopListRoot = listRt;

            CreateMenuBtn(card, "CLOSE", -364f, () => ShopManager.Instance?.CloseShop());
            _shopPanel.SetActive(false);
        }

        private void BuildToast(RectTransform root)
        {
            _toastText = CreateText(root, "", 18, TextAnchor.MiddleCenter, new Color(1f, 0.94f, 0.55f), new Vector2(0f, -68f), new Vector2(480f, 34f), new Vector2(0.5f, 1f));
            _toastText.rectTransform.pivot = new Vector2(0.5f, 1f);
        }

        private void ShowToast(string msg)
        {
            if (_toastText == null) return;
            _toastText.text = msg;
            _toastTimer = 3.2f;
        }

        private void TogglePause()
        {
            _isPaused = !_isPaused;
            Time.timeScale = _isPaused ? 0f : 1f;
            _pausePanel.SetActive(_isPaused);
            if (!_isPaused) _settingsPanel.SetActive(false);
            ProceduralAudioManager.Instance?.PlayUiClick();
        }

        private void RefreshDialogue()
        {
            if (DialogueManager.Instance == null) return;
            bool open = DialogueManager.Instance.IsOpen;
            _dialoguePanel.SetActive(open);
            if (open)
            {
                _dialogueSpeaker.text = $"{DialogueManager.Instance.SpeakerName} ({DialogueManager.Instance.SpeakerRole})";
                _dialogueBody.text = DialogueManager.Instance.CurrentLine;
            }
        }

        private void RefreshShop()
        {
            if (ShopManager.Instance == null) return;
            bool open = ShopManager.Instance.IsOpen;
            _shopPanel.SetActive(open);
            if (!open) return;

            _shopTitle.text = ShopManager.Instance.ShopTitle.ToUpperInvariant();
            for (int i = _shopListRoot.childCount - 1; i >= 0; i--)
                Destroy(_shopListRoot.GetChild(i).gameObject);

            float y = 0f;
            string type = ShopManager.Instance.ShopType;
            if (type == "wardrobe" && OutfitCustomizationManager.Instance != null)
            {
                foreach (var outfit in OutfitCustomizationManager.Instance.Outfits)
                {
                    bool unlocked = OutfitCustomizationManager.Instance.IsUnlocked(outfit.Id);
                    bool equipped = OutfitCustomizationManager.Instance.EquippedOutfitId == outfit.Id;
                    string label = equipped ? $"{outfit.DisplayName} [EQUIPPED]" :
                        (unlocked ? $"{outfit.DisplayName} [WEAR]" : $"{outfit.DisplayName} - ${outfit.Price}");
                    string capturedId = outfit.Id;
                    CreateRowButton(_shopListRoot, label, y, () =>
                    {
                        OutfitCustomizationManager.Instance.TryUnlockAndEquip(capturedId);
                        RefreshShop();
                    });
                    y -= 52f;
                }
            }
            else if (type == "garage")
            {
                CreateRowButton(_shopListRoot, "Repair & Claim Nearest Vehicle - $35", y, () =>
                {
                    ShopManager.Instance.RepairNearestVehicle();
                    RefreshShop();
                });
                y -= 52f;
                CreateRowButton(_shopListRoot, "Buy Wrench Repair Kit - $65", y, () =>
                {
                    ShopManager.Instance.BuyItem("repair_kit");
                });
            }
            else if (EconomyAndInventory.Instance != null)
            {
                foreach (var item in EconomyAndInventory.Instance.Catalog)
                {
                    string capturedId = item.Id;
                    CreateRowButton(_shopListRoot, $"{item.DisplayName} - ${item.Price} ({item.Description})", y, () =>
                    {
                        ShopManager.Instance.BuyItem(capturedId);
                    });
                    y -= 52f;
                }
            }
        }

        private void Update()
        {
            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.unscaledDeltaTime;
                if (_toastTimer <= 0f && _toastText != null) _toastText.text = "";
            }

            if (TimeAndWeatherSystem.Instance != null && _clockText != null)
                _clockText.text = TimeAndWeatherSystem.Instance.GetFormattedTime();

            if (EconomyAndInventory.Instance != null && _cashText != null)
                _cashText.text = $"${EconomyAndInventory.Instance.Money:00000000}";

            if (PlayerController.Instance != null)
            {
                var p = PlayerController.Instance;
                if (_districtText != null)
                    _districtText.text = NarayaCityBuilder.GetDistrictAt(p.transform.position).ToString().ToUpperInvariant();
                if (_healthFill != null) _healthFill.fillAmount = Mathf.Clamp01(p.Health / p.MaxHealth);
                if (_staminaFill != null) _staminaFill.fillAmount = Mathf.Clamp01(p.Stamina / 100f);

                bool driving = p.IsInVehicle;
                if (_onFootControls != null) _onFootControls.SetActive(!driving);
                if (_drivingControls != null) _drivingControls.SetActive(driving);

                if (driving && p.CurrentVehicle != null)
                {
                    var v = p.CurrentVehicle;
                    v.TouchThrottle = _gasBtn != null && _gasBtn.IsHeld ? 1f : 0f;
                    v.TouchBrake = _brakeBtn != null && _brakeBtn.IsHeld ? 1f : 0f;
                    v.TouchSteer = (_rightBtn != null && _rightBtn.IsHeld ? 1f : 0f) - (_leftBtn != null && _leftBtn.IsHeld ? 1f : 0f);
                    v.TouchHandbrake = _handbrakeBtn != null && _handbrakeBtn.IsHeld;

                    if (_speedText != null) _speedText.text = $"{Mathf.RoundToInt(v.GetSpeedKmh())} km/h";
                    if (_vehHealthFill != null) _vehHealthFill.fillAmount = Mathf.Clamp01(v.Durability / v.Spec.MaxDurability);
                }
                else
                {
                    p.TouchMoveInput = _joystick != null ? _joystick.InputValue : Vector2.zero;
                    p.TouchSprintHeld = _sprintBtn != null && _sprintBtn.IsHeld;

                    if (_interactBtn != null && InteractionSystem.Instance != null)
                    {
                        var target = InteractionSystem.Instance.CurrentTarget;
                        _interactBtn.gameObject.SetActive(target != null);
                        if (target != null && _interactLabel != null)
                            _interactLabel.text = target.InteractionPrompt.ToUpperInvariant();
                    }
                }
            }

            if (MissionManager.Instance != null && _missionText != null)
            {
                var m = MissionManager.Instance.ActiveMission;
                if (m != null && m.CurrentObjective != null)
                {
                    float d = MissionManager.Instance.GetDistanceToActiveObjective();
                    _missionText.text = $"{m.Title}: {m.CurrentObjective.Description} ({Mathf.RoundToInt(d)}m)";
                }
                else
                {
                    _missionText.text = "Free Roam — Explore Naraya";
                }
            }

            if (_fpsText != null && GraphicsSettingsManager.Instance != null)
            {
                bool show = GraphicsSettingsManager.Instance.Settings.ShowFpsCounter;
                _fpsText.text = show ? $"{Mathf.RoundToInt(1f / Mathf.Max(0.001f, Time.unscaledDeltaTime))} FPS" : "";
            }
        }

        // UI helper factories
        private GameObject CreatePanel(RectTransform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Color color)
        {
            GameObject go = new GameObject(name);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            Image img = go.AddComponent<Image>();
            img.color = color;
            return go;
        }

        private Text CreateText(RectTransform parent, string content, int size, TextAnchor align, Color color, Vector2 pos, Vector2 dims, Vector2 anchor)
        {
            GameObject go = new GameObject("Text");
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = dims;
            Text t = go.AddComponent<Text>();
            t.font = _font;
            t.fontSize = size;
            t.alignment = align;
            t.color = color;
            t.text = content;
            return t;
        }

        private Image CreateBar(RectTransform parent, string name, Vector2 pos, Vector2 size, Color fillCol)
        {
            RectTransform bg = CreatePanel(parent, name, new Vector2(0f, 1f), new Vector2(0f, 1f), new Color(0.2f, 0.2f, 0.2f, 0.9f)).GetComponent<RectTransform>();
            bg.pivot = new Vector2(0f, 1f);
            bg.anchoredPosition = pos;
            bg.sizeDelta = size;

            GameObject fillGo = new GameObject("Fill");
            RectTransform fillRt = fillGo.AddComponent<RectTransform>();
            fillRt.SetParent(bg, false);
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            Image fill = fillGo.AddComponent<Image>();
            fill.color = fillCol;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillAmount = 1f;
            return fill;
        }

        private Button CreateActionButton(RectTransform parent, string name, string label, Vector2 anchor, Vector2 pos, Vector2 size, Color color)
        {
            GameObject go = CreatePanel(parent, name, anchor, anchor, color);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            Button btn = go.AddComponent<Button>();
            Text t = CreateText(rt, label, 15, TextAnchor.MiddleCenter, Color.white, Vector2.zero, size, new Vector2(0.5f, 0.5f));
            t.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            return btn;
        }

        private void CreateMenuBtn(RectTransform parent, string label, float y, UnityEngine.Events.UnityAction onClick)
        {
            Button btn = CreateActionButton(parent, label, label, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(320f, 44f), new Color(0.22f, 0.26f, 0.34f, 0.95f));
            btn.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);
            btn.onClick.AddListener(() => { ProceduralAudioManager.Instance?.PlayUiClick(); onClick?.Invoke(); });
        }

        private void CreateSmallBtn(RectTransform parent, string label, Vector2 pos, UnityEngine.Events.UnityAction onClick)
        {
            Button btn = CreateActionButton(parent, label, label, new Vector2(0.5f, 1f), pos, new Vector2(96f, 40f), new Color(0.22f, 0.44f, 0.58f, 0.95f));
            btn.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);
            btn.onClick.AddListener(() => { ProceduralAudioManager.Instance?.PlayUiClick(); onClick?.Invoke(); });
        }

        private void CreateRowButton(Transform parent, string label, float y, UnityEngine.Events.UnityAction onClick)
        {
            Button btn = CreateActionButton(parent.GetComponent<RectTransform>(), "Row", label, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(400f, 44f), new Color(0.20f, 0.24f, 0.30f, 0.96f));
            btn.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);
            btn.onClick.AddListener(() => { ProceduralAudioManager.Instance?.PlayUiClick(); onClick?.Invoke(); });
        }
    }
}
