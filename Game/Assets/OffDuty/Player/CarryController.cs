using OffDuty.Play;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OffDuty.Game
{
    public sealed class CarryController : MonoBehaviour
    {
        [SerializeField] private InputActionAsset controls = null;
        [SerializeField] private float radiansPerPixel = .0027f;
        public bool TapMode { get; set; }
        public float Sensitivity { get; set; } = 1;
        public bool Active => source != null;
        private UnityIntentSource source;
        internal System.Action CancelRequested { get; set; }

        public void Begin(long round, int sequence = 0, bool release = false)
        {
            End();
            source = new UnityIntentSource(controls, round, sequence, release, CancelRequested);
            if (Application.isFocused)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        private void Update() => source?.Capture(radiansPerPixel * Sensitivity);
        public PlayerIntent Read(int slot) => source.Read(slot, TapMode);

        public void End()
        {
            if (source == null) return;
            source.Dispose();
            source = null;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void OnDisable() => End();
    }
}
