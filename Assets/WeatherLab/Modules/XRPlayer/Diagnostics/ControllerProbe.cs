using UnityEngine;
using UnityEngine.InputSystem;

namespace WeatherLab.XRPlayer.Diagnostics
{
    [DisallowMultipleComponent]
    public sealed class ControllerProbe : MonoBehaviour
    {
        [SerializeField] private Renderer marker;
        [SerializeField] private Material idleMaterial;
        [SerializeField] private Material pressedMaterial;
        [SerializeField] private InputAction isTracked;
        [SerializeField] private InputAction trigger;

        public void Configure(Renderer markerRenderer, Material idle, Material pressed, string controllerPath)
        {
            marker = markerRenderer;
            idleMaterial = idle;
            pressedMaterial = pressed;
            isTracked = new InputAction("Is Tracked", InputActionType.Button, controllerPath + "/isTracked");
            trigger = new InputAction("Trigger", InputActionType.Button, controllerPath + "/triggerPressed");
        }

        private void OnEnable()
        {
            isTracked?.Enable();
            trigger?.Enable();
        }

        private void Update()
        {
            if (marker == null || isTracked == null || trigger == null)
                return;

            marker.enabled = isTracked.IsPressed();
            var material = trigger.IsPressed() ? pressedMaterial : idleMaterial;
            if (marker.sharedMaterial != material)
                marker.sharedMaterial = material;
        }

        private void OnDisable()
        {
            isTracked?.Disable();
            trigger?.Disable();
            if (marker != null)
                marker.enabled = false;
        }

        private void OnDestroy()
        {
            isTracked?.Dispose();
            trigger?.Dispose();
        }
    }
}
