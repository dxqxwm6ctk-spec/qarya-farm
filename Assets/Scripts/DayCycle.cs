using System;
using UnityEngine;

namespace Qarya
{
    /// <summary>Drives sun, sky, fog and lamps through a day. Visual only, it never affects growth.</summary>
    public class DayCycle : MonoBehaviour
    {
        [Serializable]
        public struct Key
        {
            public float time, elevation, yaw, intensity, night;
            public Color sun, skyTop, horizon, ambientSky, ambientGround;
        }

        public Light sun;
        public ParticleSystem fireflies, pollen;
        [Tooltip("Up to 12 lights: xyz position, w reach in metres.")]
        public Vector4[] lamps;
        [Min(10)] public float dayLengthSeconds = 300;
        [Range(0, 1)] public float time;
        public Key[] keys;

        static readonly int Night = Shader.PropertyToID("_QaryaNight"), Top = Shader.PropertyToID("_QaryaSkyTop"),
            Horizon = Shader.PropertyToID("_QaryaSkyHorizon"), SunColor = Shader.PropertyToID("_QaryaSunColor"), SunDir = Shader.PropertyToID("_QaryaSunDir"), Lamps = Shader.PropertyToID("_QaryaLamps");
        readonly Vector4[] lampBuffer = new Vector4[12];

        void Update()
        {
            time = Mathf.Repeat(time + Time.deltaTime / dayLengthSeconds, 1);
            Apply();
        }

        public float NightAmount { get; private set; }

        public void Apply()
        {
            int i = keys.Length - 1;
            while (i > 0 && keys[i].time > time) i--;
            Key a = keys[i], b = keys[(i + 1) % keys.Length];
            float t = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a.time, i == keys.Length - 1 ? 1 : b.time, time));

            float night = Mathf.Lerp(a.night, b.night, t);
            NightAmount = night;
            var color = Color.Lerp(a.sun, b.sun, t);
            var horizon = Color.Lerp(a.horizon, b.horizon, t);
            sun.transform.rotation = Quaternion.Euler(Mathf.Lerp(a.elevation, b.elevation, t), Mathf.LerpAngle(a.yaw, b.yaw, t), 0);
            sun.color = color;
            sun.intensity = Mathf.Lerp(a.intensity, b.intensity, t);
            RenderSettings.ambientSkyColor = Color.Lerp(a.ambientSky, b.ambientSky, t);
            RenderSettings.ambientGroundColor = Color.Lerp(a.ambientGround, b.ambientGround, t);
            RenderSettings.ambientEquatorColor = Color.Lerp(RenderSettings.ambientSkyColor, RenderSettings.ambientGroundColor, 0.5f);
            RenderSettings.fogColor = horizon;
            System.Array.Copy(lamps, lampBuffer, Mathf.Min(lamps.Length, 12));
            Shader.SetGlobalVectorArray(Lamps, lampBuffer);
            Shader.SetGlobalFloat(Night, night);
            Shader.SetGlobalColor(Top, Color.Lerp(a.skyTop, b.skyTop, t));
            Shader.SetGlobalColor(Horizon, horizon);
            Shader.SetGlobalColor(SunColor, color);
            Shader.SetGlobalVector(SunDir, -sun.transform.forward);
            SetEmitting(fireflies, night > 0.5f);
            SetEmitting(pollen, night < 0.3f);
        }

        static void SetEmitting(ParticleSystem p, bool on)
        {
            if (!p || !Application.isPlaying) return;
            var emission = p.emission;
            emission.enabled = on;
        }
    }
}
