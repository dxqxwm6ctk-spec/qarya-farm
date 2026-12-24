using System;
using UnityEngine;

namespace Qarya
{
    /// <summary>Strolls back and forth along a route, does something at each stop, and celebrates sales. Visual only.</summary>
    public class Villager : MonoBehaviour
    {
        public enum Act { Pass, Wave, Work, Look }
        [Serializable] public struct Stop { public Vector3 position; public Act act; public float facing; }

        public Transform body, head, armLeft, armRight, footLeft, footRight;
        public Stop[] route;
        public float speed = 0.75f, stopSeconds = 5;
        [Tooltip("Keeps the right hand on a walking stick.")]
        public bool holdsCane;

        public bool Walking { get; private set; }

        int target = 1, direction = 1;
        float wait, stride, cheer, walk, act;
        Act current;
        Vector3 bodyRest, headRest, armLeftRest, armRightRest, footLeftRest, footRightRest;

        void Awake()
        {
            bodyRest = body.localPosition; headRest = head.localPosition;
            armLeftRest = armLeft.localPosition; armRightRest = armRight.localPosition;
            footLeftRest = footLeft.localPosition; footRightRest = footRight.localPosition;
            transform.position = route[0].position;
            current = route[0].act;
            wait = stopSeconds;
        }

        public void Cheer() => cheer = 1;

        void Update()
        {
            float dt = Time.deltaTime;
            cheer = Mathf.MoveTowards(cheer, 0, dt * 0.5f);
            Walking = cheer <= 0 && (wait -= dt) <= 0;

            if (Walking) Walk(dt);
            else Turn(cheer > 0 ? 225 : Facing(), dt);

            walk = Mathf.MoveTowards(walk, Walking ? 1 : 0, dt * 4);
            act = Mathf.MoveTowards(act, !Walking && cheer <= 0 && wait > 0.4f ? 1 : 0, dt * 3);
            Pose();
        }

        float Facing() => route[Mathf.Clamp(target - direction, 0, route.Length - 1)].facing;

        void Walk(float dt)
        {
            var to = route[target].position - transform.position;
            to.y = 0;
            float step = speed * dt;
            if (to.magnitude > step)
            {
                float yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                Turn(yaw, dt);
                // Turn first, then set off, so nobody slides sideways.
                float aligned = Mathf.InverseLerp(70, 15, Mathf.Abs(Mathf.DeltaAngle(transform.eulerAngles.y, yaw)));
                transform.position += to.normalized * (step * aligned);
                stride += step * aligned * 8.5f;
                return;
            }
            transform.position = route[target].position;
            current = route[target].act;
            if (target + direction < 0 || target + direction >= route.Length) direction = -direction;
            target += direction;
            if (current != Act.Pass) wait = stopSeconds;
        }

        void Turn(float yaw, float dt) =>
            transform.rotation = Quaternion.Euler(0, Mathf.MoveTowardsAngle(transform.eulerAngles.y, yaw, 300 * dt), 0);

        void Pose()
        {
            float t = Time.time, swing = Mathf.Sin(stride) * walk, breath = Mathf.Sin(t * 2) * 0.012f;
            float joy = Mathf.Clamp01(cheer * 3), hop = Mathf.Abs(Mathf.Sin(cheer * Mathf.PI * 4)) * 0.26f * joy;
            float bob = Mathf.Abs(Mathf.Cos(stride)) * 0.035f * walk + hop;
            float wave = current == Act.Wave ? act : 0, work = current == Act.Work ? act : 0, look = current == Act.Look ? act : 0;
            float knead = Mathf.Sin(t * 5);

            body.localPosition = bodyRest + Vector3.up * bob;
            body.localRotation = Quaternion.Euler(3 * walk + work * (13 + knead * 4), swing * 5, swing * 3.5f);
            body.localScale = new Vector3(1 - breath, 1 + breath, 1 - breath);

            var lean = body.localRotation;
            head.localPosition = body.localPosition + lean * (headRest - bodyRest);
            head.localRotation = lean * Quaternion.Euler(work * 10 - joy * 12, look * Mathf.Sin(t * 0.9f) * 38 + (1 - walk) * Mathf.Sin(t * 0.5f) * 8, wave * 7);
            armLeft.localPosition = body.localPosition + lean * (armLeftRest - bodyRest);
            armRight.localPosition = body.localPosition + lean * (armRightRest - bodyRest);

            // Negative X swings a hanging arm forward; roll lifts it outward.
            var left = Quaternion.Euler(-swing * 32, 0, -14);
            left = Quaternion.Slerp(left, Quaternion.Euler(0, 0, -148 + Mathf.Sin(t * 9) * 16), wave);
            left = Quaternion.Slerp(left, Quaternion.Euler(-62 + knead * 14, 0, 6), work);
            left = Quaternion.Slerp(left, Quaternion.Euler(0, 0, -155 + Mathf.Sin(t * 16) * 14), joy);
            var right = holdsCane ? Quaternion.Euler(-16 + swing * 14, 0, 12) : Quaternion.Euler(swing * 32, 0, 14);
            right = Quaternion.Slerp(right, Quaternion.Euler(-62 - knead * 14, 0, -6), work);
            if (!holdsCane) right = Quaternion.Slerp(right, Quaternion.Euler(0, 0, 155 - Mathf.Sin(t * 16) * 14), joy);
            armLeft.localRotation = lean * left;
            armRight.localRotation = lean * right;

            PoseFoot(footLeft, footLeftRest, stride, hop);
            PoseFoot(footRight, footRightRest, stride + Mathf.PI, hop);
        }

        void PoseFoot(Transform foot, Vector3 rest, float phase, float hop)
        {
            foot.localPosition = rest + new Vector3(0, Mathf.Max(0, Mathf.Cos(phase)) * 0.07f * walk + hop, Mathf.Sin(phase) * 0.15f * walk);
            foot.localRotation = Quaternion.Euler(-Mathf.Sin(phase) * 16 * walk, 0, 0);
        }
    }
}
