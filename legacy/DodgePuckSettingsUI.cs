// DodgePuckSettingsUI.cs - Settings panel for DodgePuck mod
// Styled to match DashFall, Scoreboard, and PlayerInput UIs exactly

using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UIElements;
using UITK = UnityEngine.UIElements;

public class DodgePuckSettingsUI : MonoBehaviour
{
    // UI elements
    private UITK.UIDocument _doc;
    private UITK.VisualElement _panel;
    private UITK.VisualElement _backdrop;
    private UITK.ScrollView _scrollView;
    private bool _isVisible = false;
    
    // Config reference
    private DodgePuckClientConfig _config;
    
    // Cursor state
    private bool _savedCursorState = false;
    private CursorLockMode _prevLockState = CursorLockMode.None;
    private bool _prevCursorVisible = false;
    private bool _prevMouseActive = false;
    
    // Menu button hiding
    private List<UITK.VisualElement> _hiddenMenuElements = new List<UITK.VisualElement>();
    private static FieldInfo _fiMainSettings;
    private static FieldInfo _fiPauseSettings;
    
    // UI palette (matching base game exactly)
    private static readonly Color32 TextFieldBg = new Color32(57, 57, 57, 255);
    private static readonly Color32 RowBg = new Color32(61, 61, 61, 255);
    private static readonly Color32 ButtonBg = new Color32(57, 57, 57, 255);
    private static readonly Color32 PanelBg = new Color32(48, 48, 47, 255);
    private static readonly Color32 TabActiveBg = new Color32(80, 80, 80, 255);
    private static readonly Color32 TabInactiveBg = new Color32(66, 66, 66, 255);
    private static Font _uiFont;
    
    private void Awake()
    {
        _fiMainSettings = typeof(UIMainMenu).GetField("settingsButton", BindingFlags.Instance | BindingFlags.NonPublic);
        _fiPauseSettings = typeof(UIPauseMenu).GetField("settingsButton", BindingFlags.Instance | BindingFlags.NonPublic);
    }
    
    private void Start()
    {
        _config = DodgePuckConfigManager.LoadClientConfig();
        
        // Register with ModMenuHub
        try
        {
            PonceMods.Shared.ModMenuHub.RegisterMod(
                "DodgePuck",
                "DODGEBALL",
                () => ToggleUI(),
                35 // Priority
            );
            PonceMods.Shared.ModMenuHub.Initialize("DodgePuck");
            Debug.Log("[DodgePuck] Registered with ModMenuHub");
        }
        catch (Exception e)
        {
            Debug.LogError($"[DodgePuck] ModMenuHub registration failed: {e}");
        }
    }
    
    private void OnDestroy()
    {
        try
        {
            PonceMods.Shared.ModMenuHub.UnregisterMod("DodgePuck");
        }
        catch { }
        
        _panel?.RemoveFromHierarchy();
        _backdrop?.RemoveFromHierarchy();
    }
    
    public void ToggleUI()
    {
        if (_isVisible)
            HideUI();
        else
            ShowUI();
    }
    
    private void ShowUI()
    {
        if (_panel == null)
            CreateUI();
        
        if (_panel == null) return;
        
        // Save cursor state
        var ui = NetworkBehaviourSingleton<UIManager>.Instance;
        if (ui != null)
        {
            _prevMouseActive = ui.isMouseActive;
            ui.isMouseActive = true;
        }
        _prevLockState = UnityEngine.Cursor.lockState;
        _prevCursorVisible = UnityEngine.Cursor.visible;
        _savedCursorState = true;
        
        UnityEngine.Cursor.lockState = CursorLockMode.None;
        UnityEngine.Cursor.visible = true;
        
        // Menu buttons are already hidden by hub, no need to hide them again
        
        // Show panel
        _backdrop.style.display = DisplayStyle.Flex;
        _panel.style.display = DisplayStyle.Flex;
        _isVisible = true;
        
        // Reload config
        _config = DodgePuckConfigManager.LoadClientConfig();
        RefreshUI();
        
        Debug.Log("[DodgePuck] Settings UI opened");
    }
    
    private void HideUI()
    {
        if (_panel == null) return;
        
        // Check if panel is already closed - don't re-open hub if so
        bool wasVisible = _isVisible;
        
        // Save config before closing
        if (wasVisible)
        {
            SaveConfig();
        }
        
        _panel.style.display = DisplayStyle.None;
        _backdrop.style.display = DisplayStyle.None;
        _isVisible = false;
        
        // Only return to hub if the panel was actually visible
        if (!wasVisible) return;
        
        // Don't restore menu buttons - hub will manage them
        // Don't restore cursor state - hub will manage it
        
        Debug.Log("[DodgePuck] Settings UI closed, returning to hub");
        
        // Return to ModMenuHub
        try
        {
            PonceMods.Shared.ModMenuHub.OpenPanel();
        }
        catch (Exception e)
        {
            Debug.LogError($"[DodgePuck] Failed to open hub: {e}");
            // Fallback: restore state manually
            HideMenuButtons(false);
            if (_savedCursorState)
            {
                var ui = NetworkBehaviourSingleton<UIManager>.Instance;
                if (ui != null)
                    ui.isMouseActive = _prevMouseActive;
                UnityEngine.Cursor.lockState = _prevLockState;
                UnityEngine.Cursor.visible = _prevCursorVisible;
                _savedCursorState = false;
            }
        }
    }
    
    private void Update()
    {
        if (_isVisible)
        {
            // Handle ESC key to fully close panel
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                FullCloseUI();
                return;
            }
            
            // Keep cursor unlocked
            if (UnityEngine.Cursor.lockState != CursorLockMode.None)
                UnityEngine.Cursor.lockState = CursorLockMode.None;
            if (!UnityEngine.Cursor.visible)
                UnityEngine.Cursor.visible = true;
        }
    }
    
    /// <summary>
    /// Fully close panel without returning to hub (ESC behavior).
    /// </summary>
    private void FullCloseUI()
    {
        if (_panel == null) return;
        
        // Save config before closing
        if (_isVisible)
        {
            SaveConfig();
        }
        
        _panel.style.display = DisplayStyle.None;
        _backdrop.style.display = DisplayStyle.None;
        _isVisible = false;
        
        Debug.Log("[DodgePuck] Settings UI fully closed via ESC");
        
        // Use ModMenuHub's FullClose to handle cursor and menu buttons properly
        try
        {
            PonceMods.Shared.ModMenuHub.FullClose();
        }
        catch (Exception e)
        {
            Debug.LogError($"[DodgePuck] Failed to full close: {e}");
            // Fallback: restore state manually
            HideMenuButtons(false);
            if (_savedCursorState)
            {
                var ui = NetworkBehaviourSingleton<UIManager>.Instance;
                if (ui != null)
                    ui.isMouseActive = _prevMouseActive;
                UnityEngine.Cursor.lockState = _prevLockState;
                UnityEngine.Cursor.visible = _prevCursorVisible;
                _savedCursorState = false;
            }
        }
    }
    
    private void CreateUI()
    {
        try
        {
            var uiMgr = FindFirstObjectByType<UIManager>(FindObjectsInactive.Include);
            _doc = uiMgr?.UiDocument ?? FindFirstObjectByType<UITK.UIDocument>(FindObjectsInactive.Include);
            if (_doc?.rootVisualElement == null) return;
            
            var root = _doc.rootVisualElement;
            
            // Backdrop
            _backdrop = new UITK.VisualElement { name = "DodgePuck_Backdrop" };
            _backdrop.style.position = UITK.Position.Absolute;
            _backdrop.style.left = 0; _backdrop.style.top = 0;
            _backdrop.style.right = 0; _backdrop.style.bottom = 0;
            _backdrop.style.backgroundColor = new UITK.StyleColor(new Color(0, 0, 0, 0.0f));
            _backdrop.style.display = UITK.DisplayStyle.None;
            _backdrop.pickingMode = UITK.PickingMode.Position;
            _backdrop.RegisterCallback<UITK.PointerUpEvent>(_ => HideUI());

            // Main panel
            _panel = new UITK.VisualElement { name = "DodgePuck_Panel" };
            _panel.style.position = UITK.Position.Absolute;
            _panel.style.left = new UITK.Length(50, UITK.LengthUnit.Percent);
            _panel.style.top = new UITK.Length(50, UITK.LengthUnit.Percent);
            _panel.style.translate = new UITK.Translate(
                new UITK.Length(-50, UITK.LengthUnit.Percent),
                new UITK.Length(-50, UITK.LengthUnit.Percent), 0f);
            int targetW = Mathf.Clamp(Mathf.RoundToInt(Screen.width * 0.58f), 680, 980);
            _panel.style.width = targetW;
            _panel.style.height = new UITK.Length(84, UITK.LengthUnit.Percent);
            _panel.style.minHeight = new UITK.Length(56, UITK.LengthUnit.Percent);
            _panel.style.maxHeight = new UITK.Length(56, UITK.LengthUnit.Percent);
            _panel.style.overflow = UITK.Overflow.Hidden;
            _panel.style.flexDirection = UITK.FlexDirection.Column;
            _panel.style.backgroundColor = new UITK.StyleColor(PanelBg);
            _panel.style.paddingLeft = 8; _panel.style.paddingRight = 8;
            _panel.style.paddingTop = 8; _panel.style.paddingBottom = 12;
            _panel.style.display = UITK.DisplayStyle.None;
            _panel.pickingMode = UITK.PickingMode.Position;
            _panel.RegisterCallback<UITK.PointerUpEvent>(e => e.StopPropagation());
            
            // Title
            var title = new UITK.Label("DODGEBALL");
            title.style.fontSize = 50;
            title.style.marginBottom = 8;
            MakeReadable(title);
            _panel.Add(title);
            
            // Tab bar (single GENERAL tab for consistency)
            var tabBar = new UITK.VisualElement();
            tabBar.style.flexDirection = UITK.FlexDirection.Row;
            tabBar.style.marginBottom = 26;
            tabBar.style.height = 50;
            
            var tabGeneral = MakeTabButton("GENERAL", true, () => { });
            tabBar.Add(tabGeneral);
            _panel.Add(tabBar);
            
            // Scroll view
            _scrollView = new UITK.ScrollView();
            _scrollView.style.flexGrow = 1;
            _scrollView.verticalScrollerVisibility = ScrollerVisibility.Auto;
            _scrollView.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            _panel.Add(_scrollView);
            
            // Button row at bottom - match DashFall styling
            var buttonRow = new UITK.VisualElement();
            buttonRow.style.flexDirection = UITK.FlexDirection.Row;
            
            var donateBtn = MakeDonateButton("COFFEE?", () => Application.OpenURL("https://buymeacoffee.com/amikiir"));
            var resetBtn = MakeResetButton("RESET TO DEFAULTS", ResetToDefaults);
            var closeBtn = MakeCloseButton("CLOSE", () =>
            {
                SaveConfig();
                HideUI();
            });
            
            buttonRow.Add(donateBtn);
            buttonRow.Add(resetBtn);
            buttonRow.Add(closeBtn);
            _panel.Add(buttonRow);
            
            root.Add(_backdrop);
            _backdrop.Add(_panel);
            
            RefreshUI();
            Debug.Log("[DodgePuck] Settings UI created");
        }
        catch (Exception e)
        {
            Debug.LogError($"[DodgePuck] Failed to create settings UI: {e}");
        }
    }
    
    private void RefreshUI()
    {
        if (_scrollView == null) return;
        _scrollView.Clear();
        
        // Section header
        AddSectionHeader("DISPLAY");
        
        AddToggleRow("Show UI Elements", _config.ShowUI, v => { _config.ShowUI = v; });
        AddToggleRow("Show Kill Feed", _config.ShowKillFeed, v => { _config.ShowKillFeed = v; });
        AddToggleRow("Show Revival Queue", _config.ShowRevivalQueue, v => { _config.ShowRevivalQueue = v; });
        
        // Ice Skin section
        AddSectionHeader("ICE SKIN");
        AddDropdownRow("Auto-Load Skin", new[] { "Default", "Light", "Dark" }, _config.IceSkinMode, v => { 
            _config.IceSkinMode = v; 
            // Apply the skin immediately
            ApplyIceSkin(v);
        });
        
        // Sound section
        AddSectionHeader("SOUND");
        
        AddToggleRow("Enable Hit Sounds", _config.EnableHitSounds, v => { _config.EnableHitSounds = v; });
        AddSliderRow("Hit Sound Volume", _config.HitSoundVolume * 100f, 0f, 100f, v => { _config.HitSoundVolume = v / 100f; });
        
        // Debug section
        AddSectionHeader("DEBUG");
        
        AddToggleRow("Debug Logging", _config.Debug, v => { _config.Debug = v; });
        
        // Info label
        var infoLabel = new UITK.Label("Note: DodgePuck is a server-side mod.\nThese settings only affect your local experience.");
        infoLabel.style.fontSize = 14;
        infoLabel.style.marginTop = 20;
        infoLabel.style.whiteSpace = UITK.WhiteSpace.Normal;
        ForceUIFont(infoLabel);
        _scrollView.Add(infoLabel);
    }
    
    private void ApplyIceSkin(int mode)
    {
        try
        {
            // Call SetMode directly on IceSkinManager with forceApply = true
            IceSkinManager.SetMode((IceSkinManager.IceMode)mode, forceApply: true);
        }
        catch (Exception e)
        {
            Debug.LogError($"[DodgePuck] Failed to apply ice skin: {e.Message}");
        }
    }
    
    private void AddDropdownRow(string label, string[] options, int selectedIndex, Action<int> onChanged)
    {
        var row = new UITK.VisualElement();
        row.style.flexDirection = FlexDirection.Row;
        row.style.justifyContent = Justify.SpaceBetween;
        row.style.alignItems = Align.Center;
        row.style.backgroundColor = new StyleColor(RowBg);
        row.style.paddingLeft = 12;
        row.style.paddingRight = 12;
        row.style.paddingTop = 10;
        row.style.paddingBottom = 10;
        row.style.marginBottom = 6;
        row.style.borderTopLeftRadius = 4;
        row.style.borderTopRightRadius = 4;
        row.style.borderBottomLeftRadius = 4;
        row.style.borderBottomRightRadius = 4;
        
        var labelElement = new UITK.Label(label.ToUpperInvariant());
        labelElement.style.fontSize = 24;
        MakeReadable(labelElement);
        row.Add(labelElement);
        
        var dropdown = new UITK.DropdownField();
        dropdown.choices = new List<string>(options);
        dropdown.index = Mathf.Clamp(selectedIndex, 0, options.Length - 1);
        dropdown.style.width = 150;
        dropdown.style.backgroundColor = new StyleColor(ButtonBg);
        dropdown.style.color = Color.white;
        ForceUIFont(dropdown);
        
        // Style the dropdown label
        var dropdownLabel = dropdown.Q<UITK.Label>();
        if (dropdownLabel != null)
        {
            dropdownLabel.style.color = Color.white;
            ForceUIFont(dropdownLabel);
        }
        
        dropdown.RegisterValueChangedCallback(evt => {
            onChanged?.Invoke(dropdown.index);
        });
        row.Add(dropdown);
        
        _scrollView.Add(row);
    }
    
    private void AddSectionHeader(string text)
    {
        var header = new UITK.Label(text);
        header.style.fontSize = 24;
        header.style.marginTop = 16;
        header.style.marginBottom = 8;
        ForceUIFont(header);
        _scrollView.Add(header);
    }
    
    private void AddToggleRow(string label, bool initialValue, Action<bool> onChanged)
    {
        var row = new UITK.VisualElement();
        row.style.flexDirection = FlexDirection.Row;
        row.style.justifyContent = Justify.SpaceBetween;
        row.style.alignItems = Align.Center;
        row.style.backgroundColor = new StyleColor(RowBg);
        row.style.paddingLeft = 12;
        row.style.paddingRight = 12;
        row.style.paddingTop = 10;
        row.style.paddingBottom = 10;
        row.style.marginBottom = 6;
        
        var lbl = new UITK.Label(label.ToUpperInvariant());
        lbl.style.fontSize = 24;
        MakeReadable(lbl);
        row.Add(lbl);
        
        var toggle = new UITK.Toggle();
        toggle.value = initialValue;
        toggle.RegisterValueChangedCallback(e => onChanged(e.newValue));
        row.Add(toggle);
        
        _scrollView.Add(row);
    }
    
    private void AddSliderRow(string label, float initialValue, float min, float max, Action<float> onChanged)
    {
        var row = new UITK.VisualElement();
        row.style.flexDirection = FlexDirection.Row;
        row.style.alignItems = Align.Center;
        row.style.whiteSpace = WhiteSpace.NoWrap;
        row.style.height = 50;
        row.style.backgroundColor = new StyleColor(RowBg);
        row.style.paddingLeft = 12;
        row.style.paddingRight = 12;
        row.style.paddingTop = 8;
        row.style.paddingBottom = 8;
        row.style.marginBottom = 6;
        
        var lbl = new UITK.Label(label.ToUpperInvariant());
        lbl.style.fontSize = 24;
        lbl.style.whiteSpace = WhiteSpace.NoWrap;
        lbl.style.minWidth = 220;
        lbl.style.maxWidth = 220;
        MakeReadable(lbl);
        row.Add(lbl);
        
        // Spacer
        var spacer = new UITK.VisualElement();
        spacer.style.flexGrow = 1;
        row.Add(spacer);
        
        // Slider
        var slider = new UITK.Slider(min, max);
        slider.value = initialValue;
        slider.style.width = 300;
        slider.style.height = 20;
        slider.style.marginLeft = 8;
        slider.style.marginRight = 8;
        StyleSlider(slider);
        row.Add(slider);
        
        // Text field for value
        var valueField = new UITK.TextField();
        valueField.value = initialValue.ToString("F2");
        valueField.style.width = 60;
        valueField.style.unityTextAlign = TextAnchor.MiddleRight;
        valueField.style.backgroundColor = new StyleColor(TextFieldBg);
        valueField.style.color = Color.white;
        ForceUIFont(valueField);
        row.Add(valueField);
        
        // Two-way binding
        slider.RegisterValueChangedCallback(e =>
        {
            float clamped = Mathf.Clamp(e.newValue, min, max);
            valueField.SetValueWithoutNotify(clamped.ToString("F2"));
            onChanged(clamped);
        });
        
        valueField.RegisterValueChangedCallback(e =>
        {
            if (float.TryParse(e.newValue, out float newVal))
            {
                float clamped = Mathf.Clamp(newVal, min, max);
                slider.SetValueWithoutNotify(clamped);
                onChanged(clamped);
            }
        });
        
        _scrollView.Add(row);
    }
    
    private UITK.Button MakeButton(string text, Action onClick)
    {
        var btn = new UITK.Button(onClick) { text = text.ToUpperInvariant() };
        btn.style.unityTextAlign = new UITK.StyleEnum<TextAnchor>(TextAnchor.MiddleCenter);
        btn.style.height = 50;
        btn.style.marginTop = 8;
        btn.style.marginBottom = 8;
        btn.style.paddingLeft = 18;
        btn.style.paddingRight = 18;
        btn.style.backgroundColor = new UITK.StyleColor(ButtonBg);
        MakeReadable(btn);
        AddButtonFlash(btn);
        return btn;
    }
    
    private UITK.Button MakeDonateButton(string t, Action onClick)
    {
        var b = new UITK.Button(onClick) { text = t.ToUpperInvariant() };
        b.style.unityTextAlign = new UITK.StyleEnum<TextAnchor>(TextAnchor.MiddleCenter);
        b.style.height = 50;
        b.style.marginTop = 8;
        b.style.marginBottom = 8;
        b.style.paddingLeft = 18; b.style.paddingRight = 18;
        b.style.backgroundColor = new UITK.StyleColor(ButtonBg);
        MakeReadable(b);
        AddButtonFlash(b);
        return b;
    }
    
    private UITK.Button MakeResetButton(string t, Action onClick)
    {
        var b = new UITK.Button(onClick) { text = t.ToUpperInvariant() };
        b.style.unityTextAlign = new UITK.StyleEnum<TextAnchor>(TextAnchor.MiddleCenter);
        b.style.height = 50;
        b.style.marginTop = 8;
        b.style.marginBottom = 22;
        b.style.paddingLeft = 18; b.style.paddingRight = 18;
        b.style.marginLeft = 238;
        b.style.backgroundColor = new UITK.StyleColor(ButtonBg);
        MakeReadable(b);
        AddButtonFlash(b);
        return b;
    }
    
    private UITK.Button MakeCloseButton(string t, Action onClick)
    {
        var b = new UITK.Button(onClick) { text = t.ToUpperInvariant() };
        b.style.unityTextAlign = new UITK.StyleEnum<TextAnchor>(TextAnchor.MiddleCenter);
        b.style.height = 50;
        b.style.marginTop = 8;
        b.style.marginBottom = 22;
        b.style.paddingLeft = 18; b.style.paddingRight = 182;
        b.style.marginLeft = 8;
        b.style.backgroundColor = new UITK.StyleColor(ButtonBg);
        MakeReadable(b);
        AddButtonFlash(b);
        return b;
    }
    
    private UITK.Button MakeTabButton(string text, bool isActive, Action onClick)
    {
        var btn = new UITK.Button(onClick) { text = text };
        btn.style.height = 50;
        btn.style.flexGrow = 1;
        btn.style.paddingLeft = 8;
        btn.style.paddingRight = 8;
        btn.style.marginRight = 8;
        btn.style.fontSize = 24;
        btn.style.unityTextAlign = new UITK.StyleEnum<TextAnchor>(TextAnchor.MiddleCenter);
        btn.style.borderTopLeftRadius = 6;
        btn.style.borderTopRightRadius = 6;
        btn.style.borderBottomLeftRadius = 0;
        btn.style.borderBottomRightRadius = 0;
        btn.style.borderBottomWidth = isActive ? 3 : 0;
        btn.style.borderBottomColor = new UITK.StyleColor(Color.white);
        btn.style.backgroundColor = new UITK.StyleColor(isActive ? TabActiveBg : TabInactiveBg);
        btn.style.color = isActive ? Color.white : new Color(0.7f, 0.7f, 0.7f);
        ForceUIFont(btn);
        
        // Hover effect
        btn.RegisterCallback<UITK.PointerEnterEvent>(_ => {
            if (btn.resolvedStyle.borderBottomWidth < 1)
            {
                btn.style.backgroundColor = new UITK.StyleColor(Color.white);
                btn.style.color = Color.black;
            }
        });
        btn.RegisterCallback<UITK.PointerLeaveEvent>(_ => {
            if (btn.resolvedStyle.borderBottomWidth < 1)
            {
                btn.style.backgroundColor = new UITK.StyleColor(TabInactiveBg);
                btn.style.color = new Color(0.7f, 0.7f, 0.7f);
            }
        });
        
        return btn;
    }
    
    private void SaveConfig()
    {
        DodgePuckConfigManager.SaveClientConfig(_config);
        Debug.Log("[DodgePuck] Config saved");
    }
    
    private void ResetToDefaults()
    {
        _config = new DodgePuckClientConfig();
        SaveConfig();
        RefreshUI();
        Debug.Log("[DodgePuck] Config reset to defaults");
    }
    
    private static Font GetUIFont()
    {
        if (_uiFont != null) return _uiFont;
        try
        {
            var uiManager = MonoBehaviourSingleton<UIManager>.Instance;
            if (uiManager != null && uiManager.PanelSettings != null)
            {
                var textSettings = uiManager.PanelSettings.textSettings;
                if (textSettings != null && textSettings.defaultFontAsset != null)
                {
                    _uiFont = textSettings.defaultFontAsset.sourceFontFile;
                    if (_uiFont != null) return _uiFont;
                }
            }
        }
        catch { }
        try { _uiFont = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { }
        if (_uiFont == null)
        {
            try { _uiFont = Font.CreateDynamicFontFromOSFont(new[] { "Arial", "Segoe UI" }, 16); } catch { }
        }
        return _uiFont;
    }
    
    private static void ForceUIFont(UITK.VisualElement ve)
    {
        var f = GetUIFont();
        if (f != null) ve.style.unityFont = f;
    }
    
    private static void MakeReadable(UITK.Label l)
    {
        l.style.color = Color.white;
        ForceUIFont(l);
    }
    
    private static void MakeReadable(UITK.Button b)
    {
        b.style.color = Color.white;
        ForceUIFont(b);
    }
    
    private static void StyleSlider(UITK.Slider slider)
    {
        slider.style.height = 26;
        slider.style.marginLeft = 6;
        slider.style.marginRight = 6;
        
        var tracker = slider.Q<VisualElement>(className: "unity-slider__tracker");
        var dragger = slider.Q<VisualElement>(className: "unity-slider__dragger");
        if (tracker != null)
        {
            tracker.style.height = 4;
            tracker.style.marginTop = 11;
            tracker.style.backgroundColor = new StyleColor(new Color(1, 1, 1, 0.15f));
            tracker.style.borderTopLeftRadius = 2;
            tracker.style.borderTopRightRadius = 2;
            tracker.style.borderBottomLeftRadius = 2;
            tracker.style.borderBottomRightRadius = 2;
        }
        if (dragger != null)
        {
            dragger.style.width = 18;
            dragger.style.height = 18;
            dragger.style.marginTop = 4;
            dragger.style.backgroundColor = new StyleColor(Color.white);
            dragger.style.borderTopLeftRadius = 9;
            dragger.style.borderTopRightRadius = 9;
            dragger.style.borderBottomLeftRadius = 9;
            dragger.style.borderBottomRightRadius = 9;
        }
    }
    
    private static void AddButtonFlash(UITK.Button b)
    {
        var baseBg = b.style.backgroundColor.value;
        b.focusable = true;
        
        void SetBase()
        {
            b.style.backgroundColor = new StyleColor(baseBg);
            b.style.color = new StyleColor(Color.white);
        }
        
        SetBase();
        bool hover = false, flashing = false;
        
        b.RegisterCallback<PointerEnterEvent>(_ =>
        {
            hover = true;
            b.style.backgroundColor = new StyleColor(Color.white);
            b.style.color = new StyleColor(Color.black);
        });
        
        b.RegisterCallback<PointerLeaveEvent>(_ =>
        {
            hover = false;
            if (!flashing) SetBase();
        });
        
        b.RegisterCallback<PointerUpEvent>(_ =>
        {
            flashing = true;
            b.style.backgroundColor = new StyleColor(Color.white);
            b.style.color = new StyleColor(Color.black);
            b.schedule.Execute(() => { flashing = false; if (!hover) SetBase(); }).StartingIn(140);
        });
    }
    
    private void HideMenuButtons(bool hide)
    {
        if (hide)
        {
            _hiddenMenuElements.Clear();
            
            var main = NetworkBehaviourSingleton<UIMainMenu>.Instance;
            if (main != null && _fiMainSettings != null)
            {
                var refBtn = _fiMainSettings.GetValue(main) as UITK.Button;
                if (refBtn?.parent != null)
                {
                    foreach (var child in refBtn.parent.Children())
                    {
                        if (child.style.display != DisplayStyle.None)
                        {
                            _hiddenMenuElements.Add(child);
                            child.style.display = DisplayStyle.None;
                        }
                    }
                }
            }
            
            var pause = NetworkBehaviourSingleton<UIPauseMenu>.Instance;
            if (pause != null && _fiPauseSettings != null)
            {
                var refBtn = _fiPauseSettings.GetValue(pause) as UITK.Button;
                if (refBtn?.parent != null)
                {
                    foreach (var child in refBtn.parent.Children())
                    {
                        if (child.style.display != DisplayStyle.None)
                        {
                            _hiddenMenuElements.Add(child);
                            child.style.display = DisplayStyle.None;
                        }
                    }
                }
            }
        }
        else
        {
            foreach (var elem in _hiddenMenuElements)
            {
                if (elem != null)
                    elem.style.display = DisplayStyle.Flex;
            }
            _hiddenMenuElements.Clear();
        }
    }
}
