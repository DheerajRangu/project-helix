using UnityEngine;

namespace HelixCity
{
    // Pose the lightweight skeleton from actual travel so a blocked or parked actor idles.
    public sealed class CharacterStride : MonoBehaviour
    {
        public Transform pelvis, leftArm, rightArm, leftThigh, rightThigh, leftShin, rightShin;
        private Vector3 previous;
        private float phase, strength;

        private void OnEnable() => previous = transform.position;

        private void LateUpdate()
        {
            Vector3 step = transform.position - previous;
            previous = transform.position;
            step.y = 0;
            float distance = step.magnitude;
            if (distance > 1.5f) distance = 0; // A teleport should not advance the stride.
            float speed = distance / Mathf.Max(Time.deltaTime, .001f);
            float running = Mathf.InverseLerp(2, 7, speed);
            phase = Mathf.Repeat(phase + distance * Mathf.Lerp(4.7f, 3.1f, running), Mathf.PI * 2);
            strength = Mathf.MoveTowards(strength, Mathf.Clamp01(speed * 1.3f), Time.deltaTime * 7);
            float swing = Mathf.Sin(phase) * strength;
            float amplitude = Mathf.Lerp(27, 47, running);
            leftThigh.localRotation = Quaternion.Euler(-amplitude * swing, 0, 0);
            rightThigh.localRotation = Quaternion.Euler(amplitude * swing, 0, 0);
            leftArm.localRotation = Quaternion.Euler(amplitude * .8f * swing - 5 * running, 0, 0);
            rightArm.localRotation = Quaternion.Euler(-amplitude * .8f * swing - 5 * running, 0, 0);
            float lift = Mathf.Cos(phase) * strength * Mathf.Lerp(32, 63, running);
            leftShin.localRotation = Quaternion.Euler(Mathf.Max(0, lift), 0, 0);
            rightShin.localRotation = Quaternion.Euler(Mathf.Max(0, -lift), 0, 0);
            pelvis.localPosition = Vector3.up * (.91f + Mathf.Abs(swing) * .025f);
        }
    }
}
