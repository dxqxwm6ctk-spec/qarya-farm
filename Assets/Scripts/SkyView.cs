using UnityEngine;

namespace Qarya
{
    /// <summary>Colours the world by season and shows the weather. The rules decide both.</summary>
    public class SkyView : MonoBehaviour
    {
        /// <summary>True while people need umbrellas and hens stay in.</summary>
        public static bool Raining { get; private set; }

        public DayCycle day;
        public CameraRig rig;
        public ParticleSystem rain, snow, leaves;
        public SoundSpot rainSound, windSound;
        [Tooltip("Flowers of spring.")] public GameObject[] poppies, daisies;

        static readonly int Tint = Shader.PropertyToID("_QaryaTint"), Snow = Shader.PropertyToID("_QaryaSnow"), Wind = Shader.PropertyToID("_QaryaWind"), Wet = Shader.PropertyToID("_QaryaWet");
        // Colour of dry or cold leaves, and how much of the green gives way to it.
        static readonly Vector4[] Tints = { new Vector4(1, 1, 1, 0), new Vector4(1.62f, 1.18f, 0.42f, 0.62f), new Vector4(1.75f, 0.92f, 0.34f, 0.66f), new Vector4(1.02f, 1.02f, 0.9f, 0.55f) };
        static readonly Color[] Light = { Color.white, new Color(1.06f, 1, 0.88f), new Color(1.05f, 0.93f, 0.8f), new Color(0.88f, 0.95f, 1.06f) };
        Vector4 tint;
        Color tone;
        float gloom, wind, white, wet;
        bool first = true;

        public void Refresh(FarmLogic farm)
        {
            var season = farm.Season;
            var weather = farm.Weather;
            Raining = weather == Weather.Rain;
            float k = first ? 1 : 1 - Mathf.Exp(-0.7f * Time.deltaTime);
            first = false;
            tint = Vector4.Lerp(tint, Tints[(int)season], k);
            tone = Color.Lerp(tone, Light[(int)season], k);
            gloom = Mathf.Lerp(gloom, weather switch { Weather.Rain => 0.75f, Weather.Snow => 0.5f, Weather.Cloud => 0.5f, Weather.Wind => 0.15f, _ => 0 }, k);
            wind = Mathf.Lerp(wind, weather switch { Weather.Wind => 1.6f, Weather.Rain => 0.5f, _ => 0 }, k);
            white = Mathf.Lerp(white, season == Season.Winter ? weather == Weather.Snow ? 0.66f : 0.4f : 0, k);
            wet = Mathf.Lerp(wet, Raining ? 1 : 0, k);
            Shader.SetGlobalVector(Tint, tint);
            Shader.SetGlobalFloat(Snow, white);
            Shader.SetGlobalFloat(Wind, Options.Calm ? 0 : wind);
            Shader.SetGlobalFloat(Wet, wet);
            day.tone = tone;
            day.gloom = gloom;
            foreach (var p in poppies) p.SetActive(season == Season.Spring);
            foreach (var d in daisies) d.SetActive(season is Season.Spring or Season.Winter);

            transform.position = rig.Centre;
            Emit(rain, Raining);
            Emit(snow, weather == Weather.Snow);
            Emit(leaves, season == Season.Autumn || weather == Weather.Wind && season != Season.Winter);
            rainSound.on = Raining;
            windSound.on = weather == Weather.Wind;
        }

        static void Emit(ParticleSystem p, bool on) { var e = p.emission; e.enabled = on; }
    }
}
