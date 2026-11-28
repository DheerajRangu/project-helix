using System;
using UnityEngine;

namespace ProjectRex
{
    [Serializable]
    public sealed class RexTraversalTuning
    {
        [Min(.1f)] public float walk = 1.8f, jog = 4.5f, sprint = 7, superSprint = 18;
        [Min(.1f)] public float acceleration = 22, braking = 28, superAcceleration = 16, gravity = 24;
        [Min(.1f)] public float tapJumpHeight = 1.45f, chargedJumpHeight = 12, chargeSeconds = .85f;
        [Min(.1f)] public float dashDistance = 12, dashSeconds = .32f;
        [Min(.1f)] public float wallSpeed = 10, wallSeconds = 3.5f;
        [Range(.2f, 2)] public float wallReach = 1.10f;

        public float GroundSpeed(float amount, bool sprinting, bool surging)
        {
            if (surging) return amount<.5f ? Mathf.Lerp(0,jog,amount*2) : Mathf.Lerp(jog,superSprint,(amount-.5f)*2);
            if (sprinting) return Mathf.Lerp(0,sprint,amount);
            return amount<.48f ? Mathf.Lerp(0,walk,amount/.48f) : Mathf.Lerp(walk,jog,(amount-.48f)/.52f);
        }

        public float JumpSpeed(float heldSeconds)
        {
            float charge = Mathf.Clamp01(heldSeconds/Mathf.Max(.1f,chargeSeconds));
            return Mathf.Sqrt(2*gravity*Mathf.Lerp(tapJumpHeight,chargedJumpHeight,charge*charge));
        }
    }
}
