using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CSCore.CoreAudioAPI;
using MicMuter.Configuration;

namespace MicMuter {
    class MicDeviceUtils {
        //GUI variables
        public static Dictionary<string, string> micDeviceList = new Dictionary<string, string>();
        public static List<object> micSelectOptions = new List<object>();

        //CoreAudioApi device and event guid
        public static MMDevice microphone;
        public static Guid eventguid;

        public static void Setup() {
            //Generate GUID to identify the plugin's interaction with the CoreAudioAPI
            eventguid = Guid.NewGuid();

            //Load microphone device
            UpdateMicrophoneList();
            SelectConfiguredMic(PluginConfig.Instance.MicDeviceID);

            //Mute when push-to-talk mode is used
            if (PluginConfig.Instance.PTTEnabled)
            {
                SetMicMute(PluginConfig.Instance.PTTActionMode == "Push-to-talk");
            }
            else
            {
                //Restores the volume if the game was closed while muted
                SetMicMute(GetMuteStatus());
            }
        }

        public static void UpdateMicrophoneList() {
            MMDeviceEnumerator enumerator = new MMDeviceEnumerator();
            micSelectOptions.Clear();
            micDeviceList.Clear();
            var devices = enumerator.EnumAudioEndpoints(DataFlow.Capture, DeviceState.Active);
            if (devices.Count > 0)
            {
                foreach (var mic in devices)
                {
                    micSelectOptions.Add(mic.FriendlyName);
                    micDeviceList.Add(mic.FriendlyName, mic.DeviceID);
                }
            }
            else
            {
                micSelectOptions.Add("No devices");
                micDeviceList.Add("No devices", "");
            }
        }

        public static void SelectConfiguredMic(string micDeviceID) {
            MMDevice previous = microphone;
            SelectMic(micDeviceID);

            //Give the volume back to the old device when switching while muted
            if (previous != null && previous.DeviceID != microphone?.DeviceID)
            {
                RestoreVolume(AudioEndpointVolume.FromDevice(previous));
            }
        }

        private static void SelectMic(string micDeviceID) {
            //Get microphone devices
            MMDeviceEnumerator enumerator = new MMDeviceEnumerator();
            var devices = enumerator.EnumAudioEndpoints(DataFlow.Capture, DeviceState.Active);


            //Load microphone id from config
            if (micDeviceID == "")
            {
                microphone = devices.FirstOrDefault();
                PluginConfig.Instance.MicDeviceID = microphone.DeviceID;
                Plugin.Log.Info($"No device configured, using default: {microphone.FriendlyName}");
            }
            else
            {
                bool devicePresent = false;
                foreach (var device in devices) 
                {
                    if (device.DeviceID == micDeviceID) 
                    { 
                        devicePresent = true;
                        break;
                    }
                }
                if (devicePresent)
                {
                    string previousID = microphone?.DeviceID;
                    microphone = enumerator.GetDevice(micDeviceID);
                    //Devices are checked on every config change, only log when the device actually changes
                    if (previousID == null)
                    {
                        Plugin.Log.Info($"Using device from config: {microphone.FriendlyName}");
                    }
                    else if (previousID != micDeviceID)
                    {
                        Plugin.Log.Info($"Switching device to {microphone.FriendlyName}");
                    }
                }
                else
                {
                    if (devices.Count > 0)
                    {
                        Plugin.Log.Error("Microphone from configuration is not present on system, switching to default device.");
                        microphone = devices.FirstOrDefault();
                    }
                    else
                    {
                        Plugin.Log.Error("No microphones present on this system, check your devices.");
                    }
                }
            }
        }

        public static void SetMicMute(bool muted)
        {
            if (microphone != null) {
                var endpoint = AudioEndpointVolume.FromDevice(microphone);
                if (endpoint.GetMute() != muted)
                {
                    endpoint.SetMute(muted, eventguid);
                    Plugin.Log.Info($"Microphone muted: {muted}");
                }

                if (muted && PluginConfig.Instance.ZeroVolumeOnMute)
                {
                    ZeroVolume(endpoint);
                }
                else
                {
                    RestoreVolume(endpoint);
                }
            }
        }

        //Some virtual devices (e.g. Oculus Virtual Audio) keep sending audio while muted, so drop the volume too
        private static void ZeroVolume(AudioEndpointVolume endpoint)
        {
            float volume = endpoint.GetMasterVolumeLevelScalar();
            if (volume <= 0f)
            {
                return;
            }

            //Saved in the config so the volume can still be restored after a crash
            if (PluginConfig.Instance.SavedMicVolume < 0f)
            {
                SaveVolume(volume);
            }
            endpoint.SetMasterVolumeLevelScalar(0f, eventguid);
            Plugin.Log.Info($"Microphone volume set to 0% (was {volume:P0})");
        }

        private static void RestoreVolume(AudioEndpointVolume endpoint)
        {
            float volume = PluginConfig.Instance.SavedMicVolume;
            if (volume < 0f)
            {
                return;
            }

            endpoint.SetMasterVolumeLevelScalar(volume, eventguid);
            SaveVolume(-1f);
            Plugin.Log.Info($"Microphone volume restored to {volume:P0}");
        }

        private static void SaveVolume(float volume)
        {
            PluginConfig.IgnoreChanges = true;
            try
            {
                PluginConfig.Instance.SavedMicVolume = volume;
            }
            finally
            {
                PluginConfig.IgnoreChanges = false;
            }
        }

        public static bool GetMuteStatus() {
            if (microphone != null)
            {
                var endpoint = AudioEndpointVolume.FromDevice(microphone);
                return endpoint.GetMute();
            }
            else
            {
                return false;
            }
        }
    }
}
