using UnityEngine;
using UnityEngine.UI;

namespace LootSort
{
    public sealed class ItemMotion : MonoBehaviour
    {
        enum Pose { Rest, Held, Landing, Returning, Advancing }
        Pose pose;
        Vector3 rest, offset;
        float age, duration, tilt;
        Shadow shadow;
        Vector2 normalShadow;
        float baseScale, maxTilt;

        void Awake()
        {
            shadow = GetComponent<ItemView>().icon.GetComponent<Shadow>();
            normalShadow = shadow.effectDistance;
            rest = transform.localPosition;
        }

        public void ResetPose()
        {
            if (pose == Pose.Rest) return;
            if (pose == Pose.Advancing) AdvanceFrame(1);
            pose = Pose.Rest;
            transform.localRotation = Quaternion.identity;
            transform.localScale = Vector3.one;
            transform.localPosition = rest;
            shadow.effectDistance = normalShadow;
        }

        public void Lift(float scale, float angle)
        {
            ResetPose();
            rest = transform.localPosition;
            baseScale = scale;
            maxTilt = angle;
            tilt = age = 0;
            pose = Pose.Held;
            shadow.effectDistance = new Vector2(4, -14);
        }

        public void Lean(float velocity)
        {
            tilt = Mathf.Clamp(-velocity / 950f, -1, 1) * maxTilt;
        }

        public void Land()
        {
            ResetPose();
            age = 0;
            pose = Pose.Landing;
        }

        public void Return(Vector3 from, float seconds)
        {
            ResetPose();
            if (seconds <= 0) return;
            age = 0;
            duration = seconds;
            offset = transform.parent.InverseTransformPoint(from) - rest;
            transform.localPosition = rest + offset;
            pose = Pose.Returning;
        }

        float rearLight;
        public void Advance(float height, float scale, float brightness)
        {
            ResetPose();
            rest = transform.localPosition;
            baseScale = scale;
            rearLight = brightness;
            offset = Vector3.up * height;
            age = 0;
            pose = Pose.Advancing;
            AdvanceFrame(0);
        }

        void AdvanceFrame(float progress)
        {
            transform.localPosition = rest + offset * (1 - progress);
            transform.localScale = Vector3.one * Mathf.Lerp(baseScale, 1, progress);
            float light = Mathf.Lerp(rearLight, 1, progress);
            GetComponent<ItemView>().icon.color = new Color(light, light, light, 1);
        }

        void LateUpdate()
        {
            if (pose == Pose.Rest) return;
            float dt = Time.unscaledDeltaTime;
            age += dt;
            if (pose == Pose.Held)
            {
                transform.localScale = Vector3.one * Mathf.SmoothStep(1, baseScale, age / .085f);
                transform.localRotation = Quaternion.Slerp(transform.localRotation,
                    Quaternion.Euler(0, 0, tilt), 1 - Mathf.Exp(-22 * dt));
                tilt *= Mathf.Exp(-9 * dt);
            }
            else if (pose == Pose.Advancing)
            {
                AdvanceFrame(Mathf.SmoothStep(0, 1, age / SlotView.AdvanceTime));
                if (age >= SlotView.AdvanceTime) ResetPose();
            }
            else if (pose == Pose.Returning)
            {
                transform.localPosition = rest + offset * (1 - Mathf.SmoothStep(0, 1, age / duration));
                if (age >= duration) ResetPose();
            }
            else
            {
                float t = Mathf.Clamp01(age / .23f);
                float squash = .19f * Mathf.Sin(t * 3 * Mathf.PI) * (1 - t);
                transform.localScale = new Vector3(1 + squash, 1 - squash, 1);
                if (t >= 1) ResetPose();
            }
        }
    }
}
