using System;
using System.Linq;
using System.Collections.Generic;
using BeatSaberMarkupLanguage;
using BeatSaberMarkupLanguage.Util;
using BeatSaberMarkupLanguage.Attributes;
using BeatSaberMarkupLanguage.Components.Settings;
using HMUI;
using IPA.Utilities;
using MicMuter.Configuration;
using TMPro;
using UnityEngine;

namespace MicMuter.UI {
    public class ConfigView : PersistentSingleton<ConfigView> { 
        //Extra width for the microphone dropdown, taken from the empty space next to its label
        private const float MicDropdownExtraWidth = 32f;

        private PluginConfig _settings = PluginConfig.Instance;

        [UIComponent("micdevice-dropdown")]
        private DropDownListSetting micDeviceDropdown;

        [UIAction("#post-parse")]
        protected void PostParse() {
            //Device names are long: widen the dropdown to the left and keep the selected name on one line
            SimpleTextDropdown dropdown = micDeviceDropdown.Dropdown;
            var rect = (RectTransform)dropdown.transform;
            rect.offsetMin = new Vector2(rect.offsetMin.x - MicDropdownExtraWidth, rect.offsetMin.y);

            var text = dropdown.GetField<TextMeshProUGUI, SimpleTextDropdown>("_text");
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
        }

        [UIValue("single-enabled")]
        protected bool SingleEnabled {
            get => _settings.SingleEnabled;
            set => _settings.SingleEnabled = value;
        }

        [UIValue("pause-unmute")]
        protected bool UnmuteOnPause {
            get => _settings.UnmuteOnPause;
            set => _settings.UnmuteOnPause = value;
        }

        [UIValue("multi-enabled")]
        protected bool MultiEnabled {
            get => _settings.MultiEnabled;
            set => _settings.MultiEnabled = value;
        }

        [UIValue("micdevice-value")]
        protected object MicDeviceValue {
            get {
                if (!string.IsNullOrEmpty(_settings.MicDeviceID)) {
                    string deviceName = MicDeviceUtils.micDeviceList.FirstOrDefault(x => x.Value == _settings.MicDeviceID).Key;
                    return (object)deviceName;
                }
                else {
                    return "";
                }
            }
            set {
                _settings.MicDeviceID = MicDeviceUtils.micDeviceList[value as string];
            }
        }

        [UIValue("zero-volume")]
        protected bool ZeroVolumeOnMute {
            get => _settings.ZeroVolumeOnMute;
            set {
                _settings.ZeroVolumeOnMute = value;
                //Apply to the current state right away
                MicDeviceUtils.SetMicMute(MicDeviceUtils.GetMuteStatus());
            }
        }

        [UIValue("micdevice-options")]
        public List<object> micSelectOptions = MicDeviceUtils.micSelectOptions;


        [UIValue("pttEnabled")]
        protected bool PttEnabled {
            get => _settings.PTTEnabled;
            set => _settings.PTTEnabled = value;
        }

        [UIValue("ptt-key-options")]
        protected List<object> pttComboOptions = new object[] { "L Trigger", "R Trigger", "L+R Trigger", "L Grip", "R Grip", "L+R Grip" }.ToList();

        [UIValue("ptt-key-value")]
        protected string pttCombo {
            get => _settings.PTTKey;
            set => _settings.PTTKey = value;
        }

        [UIValue("ptt-action-options")]
        protected List<object> pttActionOptions = new object[] { "Push-to-talk", "Push-to-mute", "Push-to-toggle" }.ToList();

        [UIValue("ptt-action-value")]
        protected string pttAction
        {
            get => _settings.PTTActionMode;
            set => _settings.PTTActionMode = value;
        }

        [UIValue("screenEnabled")]
        protected bool ScreenEnabled {
            get => _settings.ScreenEnabled;
            set { 
                _settings.ScreenEnabled = value;
                //Reset button text in case that the handle is activated but the gameobject gets removed
                toggleScreenHandleBtnText.text = "Show movement handle";
            }
        }


        [UIComponent("togglescreenhandlebtn")]
        private TextMeshProUGUI toggleScreenHandleBtnText;

        [UIAction("togglescreenhandle")]
        protected void ClickToggleButtonAction() {
            if (MuteButtonWindowController.Instance.MuteButtonScreen != null) {
                Plugin.Log.Debug("Toggle screen handle visibility");
                bool oldstate = MuteButtonWindowController.Instance.MuteButtonScreen.ShowHandle;
                MuteButtonWindowController.Instance.MuteButtonScreen.ShowHandle = !oldstate;
                if (oldstate) {
                    toggleScreenHandleBtnText.text = "Show movement handle";
                }
                else {
                    toggleScreenHandleBtnText.text = "Hide movement handle";
                }
            }
        }
    }
}
