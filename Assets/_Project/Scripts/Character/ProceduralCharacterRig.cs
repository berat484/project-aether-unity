using UnityEngine;

namespace ProjectAether.Character
{
    /// <summary>
    /// Articulated 3D anime-style character rig driven procedurally for instant walk, run,
    /// climb, glider-wing deployment, and 3-hit melee/cast animations without external FBX clips.
    /// Automatically coexists with Unity Humanoid Animators when VRoid/Blender models are swapped in.
    /// </summary>
    public class ProceduralCharacterRig : MonoBehaviour
    {
        public Transform Torso;
        public Transform Head;
        public Transform Cape;
        public Transform LeftArmPivot;
        public Transform RightArmPivot;
        public Transform LeftLegPivot;
        public Transform RightLegPivot;
        public Transform WeaponMount;
        public GameObject GliderWings;
        public Transform FloatingOrb;

        private float _cycleTime;
        private float _attackTimer;
        private int _attackStep;
        private float _castTimer;

        public void TriggerAttack(int comboStep)
        {
            _attackStep = comboStep;
            _attackTimer = 0.34f;
        }

        public void TriggerSkillOrBurst(bool isBurst)
        {
            _castTimer = isBurst ? 0.65f : 0.42f;
        }

        public void TickPose(float normalizedSpeed, bool isGrounded, bool isGliding, bool isClimbing, float dt)
        {
            if (FloatingOrb != null)
            {
                FloatingOrb.Rotate(Vector3.up, 110f * dt, Space.Self);
                FloatingOrb.localPosition = new Vector3(0.58f, 1.25f + Mathf.Sin(Time.time * 3.5f) * 0.08f, 0.25f);
            }

            if (GliderWings != null && GliderWings.activeSelf != isGliding)
                GliderWings.SetActive(isGliding);

            if (_attackTimer > 0f) _attackTimer = Mathf.Max(0f, _attackTimer - dt);
            if (_castTimer > 0f) _castTimer = Mathf.Max(0f, _castTimer - dt);

            float strideFreq = isClimbing ? 7.5f : Mathf.Lerp(2.2f, 11.5f, normalizedSpeed);
            _cycleTime += dt * strideFreq;

            Vector3 torsoEuler = Vector3.zero;
            Vector3 leftArm = Vector3.zero;
            Vector3 rightArm = Vector3.zero;
            Vector3 leftLeg = Vector3.zero;
            Vector3 rightLeg = Vector3.zero;
            float capePitch = 12f;

            if (isGliding)
            {
                torsoEuler = new Vector3(14f, 0f, 0f);
                leftArm = new Vector3(-155f, 0f, -18f);
                rightArm = new Vector3(-155f, 0f, 18f);
                leftLeg = new Vector3(18f, 0f, 0f);
                rightLeg = new Vector3(26f, 0f, 0f);
                capePitch = 52f + Mathf.Sin(Time.time * 8f) * 6f;
            }
            else if (isClimbing)
            {
                float s = Mathf.Sin(_cycleTime);
                leftArm = new Vector3(-115f + s * 35f, 0f, 0f);
                rightArm = new Vector3(-115f - s * 35f, 0f, 0f);
                leftLeg = new Vector3(-s * 35f, 0f, 0f);
                rightLeg = new Vector3(s * 35f, 0f, 0f);
                capePitch = 8f;
            }
            else if (!isGrounded)
            {
                leftArm = new Vector3(-40f, 0f, -20f);
                rightArm = new Vector3(-40f, 0f, 20f);
                leftLeg = new Vector3(-22f, 0f, 0f);
                rightLeg = new Vector3(28f, 0f, 0f);
                capePitch = 40f;
            }
            else if (normalizedSpeed > 0.05f)
            {
                float s = Mathf.Sin(_cycleTime) * (32f + normalizedSpeed * 28f);
                torsoEuler = new Vector3(normalizedSpeed * 10f, 0f, 0f);
                leftArm = new Vector3(-s, 0f, -8f);
                rightArm = new Vector3(s, 0f, 8f);
                leftLeg = new Vector3(s, 0f, 0f);
                rightLeg = new Vector3(-s, 0f, 0f);
                capePitch = 16f + normalizedSpeed * 42f + Mathf.Sin(_cycleTime * 2f) * 5f;
            }
            else
            {
                float breath = Mathf.Sin(Time.time * 2.4f);
                leftArm = new Vector3(0f, 0f, -8f - breath * 2f);
                rightArm = new Vector3(-10f, 0f, 8f + breath * 2f);
                capePitch = 10f + breath * 3f;
            }

            if (_castTimer > 0f)
            {
                leftArm = new Vector3(-125f, 0f, -25f);
                rightArm = new Vector3(-135f, 0f, 25f);
                torsoEuler.x = -8f;
            }
            else if (_attackTimer > 0f)
            {
                float p = 1f - (_attackTimer / 0.34f);
                float swing = Mathf.Lerp(-120f, 55f, p);
                if (_attackStep == 1) { rightArm = new Vector3(swing, -35f, 25f); torsoEuler.y = Mathf.Lerp(-28f, 28f, p); }
                else if (_attackStep == 2) { rightArm = new Vector3(swing, 40f, -20f); torsoEuler.y = Mathf.Lerp(28f, -28f, p); }
                else { rightArm = new Vector3(Mathf.Lerp(-160f, 45f, p), 0f, 8f); torsoEuler.x = Mathf.Lerp(-15f, 18f, p); }
            }

            ApplyRot(Torso, torsoEuler, dt);
            ApplyRot(LeftArmPivot, leftArm, dt);
            ApplyRot(RightArmPivot, rightArm, dt);
            ApplyRot(LeftLegPivot, leftLeg, dt);
            ApplyRot(RightLegPivot, rightLeg, dt);
            ApplyRot(Cape, new Vector3(capePitch, 0f, 0f), dt);
        }

        private static void ApplyRot(Transform t, Vector3 euler, float dt)
        {
            if (t == null) return;
            t.localRotation = Quaternion.Slerp(t.localRotation, Quaternion.Euler(euler), Mathf.Clamp01(dt * 18f));
        }
    }
}
