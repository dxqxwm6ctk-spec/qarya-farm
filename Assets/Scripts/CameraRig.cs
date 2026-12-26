using System;
using UnityEngine;

namespace Qarya
{
    /// <summary>Opening flight, then the play view with pan, zoom and small impulses.</summary>
    [RequireComponent(typeof(Camera)), DefaultExecutionOrder(-50)]
    public class CameraRig : MonoBehaviour
    {
        [Serializable] public struct Shot { public Vector3 position, lookAt; public float fov; }

        public Shot[] intro;
        public float introSeconds = 9;
        public Vector3 focus;
        public float pitch = 36, yaw = 45, fov = 22, fitWidth = 17.5f, fitHeight = 13.5f;

        [Tooltip("Ground the view may be centred on: xz centre and z radius.")] public Vector3[] areas;
        /// <summary>More ground, opened by the story.</summary>
        [NonSerialized] public Vector3[] opened = { };
        [Tooltip("The audio listener; it follows what the player looks at.")] public Transform ear;

        public bool InIntro { get; private set; } = true;
        public event Action IntroEnded;
        /// <summary>0 to 1 through the opening flight.</summary>
        public float IntroProgress => clock / introSeconds;

        Camera cam;
        float clock, zoom = 1, zoomTarget = 1, kick;
        Vector3 pan, panTarget, momentAt;
        float moment, momentSize, momentYaw, momentPitch;
        bool holding;

        /// <summary>0 in the play view, 1 fully at a special view.</summary>
        public float MomentShare => Mathf.SmoothStep(0, 1, moment);
        public bool InMoment => holding || moment > 0;

        /// <summary>Glides to a place and stays there until EndMoment. size is about the height of what should fill the view; it looks along the yaw from, and down.</summary>
        public void BeginMoment(Vector3 at, float size, float? from = null, float down = 21) { momentAt = at; momentSize = size; momentYaw = from ?? yaw; momentPitch = down; holding = true; }
        public void EndMoment() => holding = false;
        /// <summary>Is at the special view at once, for when the picture was just covered.</summary>
        public void CutToMoment() => moment = 1;
        /// <summary>Is back at the farm at once.</summary>
        public void CutToPlay() => moment = 0;
        /// <summary>Goes along with something.</summary>
        public void ShiftMoment(Vector3 at, float from) { momentAt = at; momentYaw = from; }

        /// <summary>
        /// The yaw for a special view from which no tree, stall or house stands before the place: as near to from as possible,
        /// and never further than reach from middle.
        /// </summary>
        public static float Open(Vector3 at, float size, float from, float down, float middle, float reach = 180)
        {
            var look = at + Vector3.up * (size * 0.42f);
            float best = from, least = float.MaxValue;
            var boxes = FindObjectsByType<Spot>(FindObjectsInactive.Exclude);
            for (int i = 0; i < 31; i++)
            {
                float turn = (i + 1) / 2 * (i % 2 == 0 ? 12 : -12), yaw = from + turn;
                if (i > 0 && Mathf.Abs(Mathf.DeltaAngle(middle, yaw)) > reach) continue;
                var eye = Quaternion.Euler(down, yaw, 0);
                float hidden = Mathf.Abs(turn) * 0.012f;
                foreach (var spot in boxes)
                    if (spot.kind is Spot.Kind.Tree or Spot.Kind.Stall or Spot.Kind.Well or Spot.Kind.Workshop or Spot.Kind.Place or Spot.Kind.Home or Spot.Kind.House or Spot.Kind.Market or Spot.Kind.Bus && spot.TryGetComponent<BoxCollider>(out var box))
                        for (int side = -1; side <= 1; side++) hidden += Through(box, look + eye * new Vector3(side * size * 0.45f, 0, 0), look + eye * new Vector3(side * size * 0.12f, 0, size * -3.1f));
                if (hidden < least) { least = hidden; best = yaw; }
            }
            return best;
        }

        /// <summary>How many metres of the way from a to b lie in the box.</summary>
        static float Through(BoxCollider box, Vector3 a, Vector3 b)
        {
            Vector3 p = box.transform.InverseTransformPoint(a) - box.center, d = box.transform.InverseTransformPoint(b) - box.center - p, half = box.size * 0.5f;
            float lo = 0, hi = 1;
            for (int i = 0; i < 3; i++)
            {
                if (Mathf.Abs(d[i]) < 1e-5f) { if (Mathf.Abs(p[i]) > half[i]) return 0; continue; }
                float u = (-half[i] - p[i]) / d[i], v = (half[i] - p[i]) / d[i];
                lo = Mathf.Max(lo, Mathf.Min(u, v));
                hi = Mathf.Min(hi, Mathf.Max(u, v));
            }
            return hi > lo ? (hi - lo) * Vector3.Distance(a, b) : 0;
        }

        void Awake() => cam = GetComponent<Camera>();

        public void SkipIntro() { if (InIntro) clock = Mathf.Max(clock, introSeconds - 1.2f); }
        public void Kick(float amount) => kick = Options.Calm ? 0 : Mathf.Min(kick + amount, 1);
        public void Zoom(float factor) => zoomTarget = Mathf.Clamp(zoomTarget * factor, 0.55f, 1.35f);

        /// <summary>Moves the view so the ground follows the finger.</summary>
        public void Pan(Vector2 screenFrom, Vector2 screenTo)
        {
            var move = Ground(screenFrom) - Ground(screenTo);
            panTarget = Inside(panTarget + move);
            pan = panTarget;
        }

        /// <summary>The ground in the middle of the view.</summary>
        public Vector3 Centre => new Vector3(focus.x + pan.x, 0, focus.z + pan.z);
        public void LookAt(Vector3 place) => panTarget = Inside(place - focus);
        /// <summary>True once the view has stopped sliding.</summary>
        public bool Settled => (pan - panTarget).sqrMagnitude < 0.0004f;

        Vector3 Inside(Vector3 offset)
        {
            offset.y = 0;
            var p = new Vector2(focus.x + offset.x, focus.z + offset.z);
            var best = p;
            float least = float.MaxValue;
            foreach (var a in System.Linq.Enumerable.Concat(areas, opened))
            {
                var c = new Vector2(a.x, a.y);
                var q = c + Vector2.ClampMagnitude(p - c, a.z);
                float d = Vector2.Distance(p, q);
                if (d < least) { least = d; best = q; }
            }
            return new Vector3(best.x - focus.x, 0, best.y - focus.z);
        }

        Vector3 Ground(Vector2 screen)
        {
            var ray = cam.ScreenPointToRay(screen);
            return ray.GetPoint(-ray.origin.y / Mathf.Min(ray.direction.y, -0.05f));
        }

        [Tooltip("Shade where things touch. On a face seen from close by it looks like dirt, so it goes for a talk.")] public UnityEngine.Rendering.Universal.ScriptableRendererFeature contact;
        [Tooltip("Its focus follows the camera close to a face.")] public UnityEngine.Rendering.Volume look;
        UnityEngine.Rendering.Universal.DepthOfField depth;
        float farStart, farEnd, farSoft;

        /// <summary>Keeps what is so many metres away sharp and lets the rest behind it go soft. share 0 is the usual view.</summary>
        public void Focus(float metres, float share)
        {
            if (!depth)
            {
                if (!look || !look.profile.TryGet(out depth)) return;
                (farStart, farEnd, farSoft) = (depth.gaussianStart.value, depth.gaussianEnd.value, depth.gaussianMaxRadius.value);
            }
            depth.gaussianStart.value = Mathf.Lerp(farStart, metres + 0.9f, share);
            depth.gaussianEnd.value = Mathf.Lerp(farEnd, metres + 8, share);
            depth.gaussianMaxRadius.value = Mathf.Lerp(farSoft, 1.5f, share);
        }

        void OnDestroy() { if (contact) contact.SetActive(true); }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            zoom = Mathf.Lerp(zoom, zoomTarget, 1 - Mathf.Exp(-9 * dt));
            pan = Vector3.Lerp(pan, panTarget, 1 - Mathf.Exp(-9 * dt));
            kick = Mathf.MoveTowards(kick, 0, dt * 3.5f);

            var play = PlayShot();
            ear.position = play.lookAt + Vector3.up * (3 * zoom);
            if (InIntro)
            {
                clock += Mathf.Min(dt, 0.05f);
                float t = Mathf.Clamp01(clock / introSeconds);
                Apply(Sample(Mathf.SmoothStep(0, 1, t), play));
                if (t >= 1) { InIntro = false; IntroEnded?.Invoke(); }
                return;
            }
            // A barely visible drift keeps the frame alive.
            if (!Options.Calm) play.position += new Vector3(Mathf.Sin(Time.time * 0.23f), Mathf.Sin(Time.time * 0.31f) * 0.6f, 0) * 0.12f;
            play.fov -= Mathf.Sin(kick * Mathf.PI) * 0.35f;
            moment = Mathf.MoveTowards(moment, holding ? 1 : 0, dt / 0.8f);
            if (contact) contact.SetActive(moment < 0.5f || momentSize > 1.6f);
            Focus(momentSize * 3.1f, momentSize > 1.6f ? 0 : MomentShare);
            if (moment > 0)
            {
                float turn = Options.Calm ? 0 : Mathf.Sin(Time.time * 0.35f) * 7;
                var look = momentAt + Vector3.up * (momentSize * 0.42f);
                var close = new Shot { position = look - Quaternion.Euler(momentPitch, momentYaw + turn, 0) * Vector3.forward * (momentSize * 3.1f), lookAt = look, fov = 32 };
                float k = MomentShare;
                play = new Shot { position = Vector3.Lerp(play.position, close.position, k), lookAt = Vector3.Lerp(play.lookAt, close.lookAt, k), fov = Mathf.Lerp(play.fov, close.fov, k) };
            }
            Apply(play);
        }

        Shot PlayShot()
        {
            float tan = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
            float distance = Mathf.Max(fitHeight, fitWidth / cam.aspect) * 0.5f / tan * zoom;
            var look = focus + pan;
            return new Shot { position = look - Quaternion.Euler(pitch, yaw, 0) * Vector3.forward * distance, lookAt = look, fov = fov };
        }

        Shot Sample(float t, Shot end)
        {
            // Catmull-Rom through the intro shots and into the live play view.
            int n = intro.Length;
            Shot At(int i) => i >= n ? end : intro[Mathf.Max(i, 0)];
            float f = t * n;
            int k = Mathf.Min((int)f, n - 1);
            f -= k;
            Shot a = At(k - 1), b = At(k), c = At(k + 1), d = At(k + 2);
            return new Shot
            {
                position = Curve(a.position, b.position, c.position, d.position, f),
                lookAt = Curve(a.lookAt, b.lookAt, c.lookAt, d.lookAt, f),
                fov = Mathf.Lerp(b.fov, c.fov, Mathf.SmoothStep(0, 1, f))
            };
        }

        static Vector3 Curve(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) =>
            0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);

        void Apply(Shot s)
        {
            cam.fieldOfView = s.fov;
            transform.SetPositionAndRotation(s.position, Quaternion.LookRotation(s.lookAt - s.position));
        }
    }
}
