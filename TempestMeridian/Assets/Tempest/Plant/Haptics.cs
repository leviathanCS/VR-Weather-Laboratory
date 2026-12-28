using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR.OpenXR.Input;

namespace Tempest
{
    public sealed partial class Station
    {
        // The event strengths distinguish a ratchet tooth from a latch or
        // a seated connector. Preserve those differences at both settings.
        public static Vector2 HapticImpulse(int level,float strength,float duration)
        {
            if(level==2||strength<=0||duration<=0)return Vector2.zero;
            bool strong=level==0;
            float amplitude=strong?.08f+1.94f*strength:1.16f*strength;
            float seconds=duration*(strong?1.55f:1.12f);
            return new Vector2(Mathf.Clamp01(amplitude),Mathf.Clamp(seconds,.018f,.14f));
        }

        InputAction hapticOutput;
        bool hapticsSuspended;

        // Only the isolated verification player implements this output sink.
        partial void SimulatedFeedback(XRControllerWithRumble controller,Vector2 impulse);

        void SendFeedback(XRControllerWithRumble controller,Vector2 impulse)
        {
            if(!controller.added || !controller.enabled)return;
            // A simulated controller in the Mac player has no live OpenXR runtime.
            if(verification){SimulatedFeedback(controller,impulse);return;}
            // Both Touch profiles expose /haptic. Restrict every command to
            // the controller making contact, even with both hands tracked.
            if(hapticOutput==null)
            {
                hapticOutput=new InputAction("Feedback",InputActionType.PassThrough,
                    "<XRController>/haptic",expectedControlType:"Haptic");
                hapticOutput.Enable();
            }
            if(OpenXRInput.GetActionHandle(hapticOutput,controller)!=0)
            {
                if(impulse.x>0)OpenXRInput.SendHapticImpulse(hapticOutput,impulse.x,impulse.y,controller);
                else OpenXRInput.StopHaptics(hapticOutput,controller);
            }
            else controller.SendImpulse(impulse.x,impulse.y);
        }

        sealed partial class Hand
        {
            readonly Station owner;
            XRControllerWithRumble output;
            float peak,pulseEnd,tailAt;
            public bool PurchaseTailPending=>tailAt>0;
            public Hand(Station station)=>owner=station;

            bool CanVibrate=>Active && owner.aligned && !owner.hapticsSuspended &&
                owner.career.Vibration!=2 && Device is XRControllerWithRumble &&
                Device.added && Device.enabled && Device.isTracked.isPressed;

            public void Pulse(float strength=.24f,float duration=.045f)
                =>Emit(strength,duration,Time.unscaledTime);

            void Emit(float strength,float duration,float now)
            {
                if(!CanVibrate)return;
                if(output!=null&&output!=Device)CancelFeedback();
                // Keep the short silent gap between the two receipt taps.
                if(PurchaseTailPending)return;
                var pulse=HapticImpulse(owner.career.Vibration,strength,duration);
                // A tiny adjustment immediately after a detent must not
                // replace the stronger impulse still playing on this hand.
                if(pulse.x==0 || now<pulseEnd && pulse.x<=peak)return;
                output=(XRControllerWithRumble)Device;
                pulseEnd=now+pulse.y;peak=pulse.x;
                owner.SendFeedback(output,pulse);
            }

            public void PurchasePulse()
            {
                if(!CanVibrate)return;
                // Payment takes priority over a simultaneously triggered detent.
                peak=pulseEnd=tailAt=0;
                Pulse(.63f,.061f);
                tailAt=pulseEnd+.055f;
            }

            public void AdvanceFeedback(float now)
            {
                if(output==null)return;
                if(output!=Device||!CanVibrate){CancelFeedback();return;}
                if(!PurchaseTailPending)
                {
                    if(now>=pulseEnd)output=null;
                    return;
                }
                if(now<tailAt)return;
                bool timely=now-tailAt<.1f && !owner.paused;
                tailAt=0;
                if(timely)Emit(.44f,.039f,now);
            }

            public void CancelFeedback()
            {
                if(output!=null&&Time.unscaledTime<pulseEnd)owner.SendFeedback(output,Vector2.zero);
                output=null;
                peak=pulseEnd=tailAt=0;
            }
        }

        void LateUpdate()
        {
            if(!xr){PreviewImpact();return;}
            if(hands==null)return;
            float now=Time.unscaledTime;
            foreach(var hand in hands)hand.AdvanceFeedback(now);
            if(aligned&&trial!=null&&transition<=0)FinishHands(Mathf.Min(Time.unscaledDeltaTime,.1f));
        }

        void OnApplicationFocus(bool focused)
        {
            hapticsSuspended=!focused;
            if(!focused)firingTrial=null;
            if(!focused && hands!=null)foreach(var hand in hands)hand.CancelFeedback();
        }

        void OnDisable()
        {
            RestorePreview();
            firingTrial=null;
            if(hands!=null)foreach(var hand in hands)hand.CancelFeedback();
            hapticOutput?.Dispose();
            hapticOutput=null;
        }
    }
}
