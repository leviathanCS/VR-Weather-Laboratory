using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.OpenXR;

namespace WeatherLab.XRPlayer.Diagnostics
{
    [DisallowMultipleComponent]
    public sealed class XrStartupReport : MonoBehaviour
    {
        private IEnumerator Start()
        {
            var displays = new List<XRDisplaySubsystem>();
            var wait = new WaitForSecondsRealtime(0.25f);
            float deadline = Time.realtimeSinceStartup + 10f;

            while (Time.realtimeSinceStartup < deadline)
            {
                SubsystemManager.GetSubsystems(displays);
                foreach (var display in displays)
                {
                    if (!display.running || !display.TryGetDisplayRefreshRate(out float refreshRate))
                        continue;

                    Debug.Log($"[WeatherLab M02] XR runtime: {OpenXRRuntime.name} {OpenXRRuntime.version}. " +
                              $"Display: {refreshRate:F1} Hz. Graphics: {SystemInfo.graphicsDeviceType}.");
                    yield break;
                }

                yield return wait;
            }

            var running = displays.Exists(display => display.running);
            Debug.LogWarning(running
                ? "[WeatherLab M02] XR display running. Refresh rate unavailable via the runtime."
                : "[WeatherLab M02] No XR display started. Check the headset and active OpenXR runtime.");
        }
    }
}
