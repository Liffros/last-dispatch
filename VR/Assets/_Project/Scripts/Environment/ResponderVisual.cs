using UnityEngine;

namespace FirefighterVR.Environment
{
    public sealed class ResponderVisual
    {
        private readonly Transform model;
        private readonly Transform leftArm;
        private readonly Transform rightArm;
        private readonly Transform leftLeg;
        private readonly Transform rightLeg;
        private float step;
        private float walkingBlend;
        private float sittingBlend;

        public ResponderVisual(Transform model)
        {
            this.model = model;
            leftArm = model.Find("ArmLeft");
            rightArm = model.Find("ArmRight");
            leftLeg = model.Find("LegLeft");
            rightLeg = model.Find("LegRight");
            Pose(false, false, true);
        }

        public void Pose(bool sitting, bool walking, bool instant = false)
        {
            float delta = instant ? 1f : Time.deltaTime;
            walkingBlend = Mathf.MoveTowards(walkingBlend, walking ? 1f : 0f, delta * 6f);
            sittingBlend = Mathf.MoveTowards(sittingBlend, sitting ? 1f : 0f, delta * 3.2f);
            if (walkingBlend > .001f) step = Mathf.Repeat(step + Time.deltaTime * 10.5f, 2f * Mathf.PI);
            else step = 0f;

            float stride = Mathf.Sin(step) * walkingBlend;
            float seated = -71f * sittingBlend;
            leftLeg.localRotation = Quaternion.Euler(seated + stride * 21f, 0f, 0f);
            rightLeg.localRotation = Quaternion.Euler(seated - stride * 21f, 0f, 0f);
            leftArm.localRotation = Quaternion.Euler(-22f * sittingBlend - stride * 15f, 0f, 23f - sittingBlend * 6f);
            rightArm.localRotation = Quaternion.Euler(-22f * sittingBlend + stride * 15f, 0f, -23f + sittingBlend * 6f);

            float lift = (1f - Mathf.Cos(2f * step)) * .013f * walkingBlend;
            model.localPosition = Vector3.up * (lift - .49f * sittingBlend);
        }
    }
}
