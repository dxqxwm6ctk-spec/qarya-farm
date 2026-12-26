using System.Collections;
using System.Linq;
using UnityEngine;

namespace Qarya
{
    /// <summary>Grandpa at home.</summary>
    public partial class FarmGame
    {
        public HouseVisit visit;
        float nextVisit;

        void StartHome()
        {
            if (!jiddo.human) return;
            hud.visitRefused = () => visit.part != HouseVisit.Part.None ? visit.Seated ? null : "جدّي عالباب هسا" : visit.Possible ? null : "جدّي مشغول هسا";
            hud.GoHomeClicked += () => { if (!InScene && (visit.Possible || visit.Seated)) StartCoroutine(ShowVisit()); else juice.Deny(); };
            nextVisit = Time.time + Random.Range(100f, 160f);
        }

        /// <summary>Now and then he goes in by himself, sooner when it rains or gets dark.</summary>
        void UpdateHome()
        {
            if (!jiddo.human) return;
            nextVisit -= Time.deltaTime * (SkyView.Raining || juice.day.NightAmount > 0.7f ? 2 : 0);
            if (Time.time < nextVisit) return;
            nextVisit = Time.time + Random.Range(180f, 300f);
            if (visit.Possible && !InScene && !rig.InIntro) visit.Begin(false, Random.Range(20f, 45f));
        }

        IEnumerator Curtain(float to)
        {
            float from = hud.curtain;
            for (float t = 0; t < 1; t += Time.deltaTime / 0.4f) { hud.curtain = Mathf.Lerp(from, to, Mathf.SmoothStep(0, 1, t)); yield return null; }
            hud.curtain = to;
        }

        /// <summary>He goes up to his door, the front gives way to the eye, he sits down and says something, and then he comes out again.</summary>
        IEnumerator ShowVisit()
        {
            rideShown = true;
            rideSkipped = false;
            hud.ClosePanel();
            juice.Moment();
            bool tall = cam.aspect < 1, sits = visit.Seated;
            var home = house.transform.position;
            Vector3 door = home + new Vector3(tall ? 0 : -0.15f, 0.1f, -1.9f), room = home + new Vector3(tall ? 0.35f : 0.1f, -0.05f, 0);
            float doorSize = tall ? 3.4f : 2.5f, roomSize = tall ? 3.6f : 2.45f;
            visit.wait = true;
            yield return Curtain(1);
            // The grandmother is busy elsewhere for a moment, or she stands before the picture.
            var others = juice.villagers.OfType<Villager>().Where(v => v != jiddo && v.gameObject.activeSelf && !v.called && (v.transform.position - home).magnitude < 5).ToArray();
            foreach (var v in others) v.gameObject.SetActive(false);
            house.inside = sits;
            if (sits) { house.Jump(); rig.BeginMoment(room, roomSize, 36, 33); }
            else { visit.Begin(true, 0); rig.BeginMoment(door, doorSize, 24, 13); }
            rig.CutToMoment();
            for (int i = 0; i < 3; i++) yield return null;
            yield return Curtain(0);
            // Through the door with him; the camera glides after him while the front goes.
            while (!visit.Indoors && !rideSkipped) yield return null;
            house.inside = true;
            for (float t = 0; t < 1 && !sits && !rideSkipped; t += Time.deltaTime / 2.2f)
            {
                float k = Mathf.SmoothStep(0, 1, t);
                rig.BeginMoment(Vector3.Lerp(door, room, k), Mathf.Lerp(doorSize, roomSize, k), Mathf.Lerp(24, 36, k), Mathf.Lerp(13, 33, k));
                yield return null;
            }
            while (!visit.Seated && !rideSkipped) yield return null;
            if (!rideSkipped)
            {
                // Closer, for the talk.
                var near = home + new Vector3(tall ? 0.95f : 0.80f, 0.12f, 0.35f);
                float nearSize = tall ? 2.2f : 1.5f;
                for (float t = 0; t < 1 && !rideSkipped; t += Time.deltaTime / 1.6f)
                {
                    float k = Mathf.SmoothStep(0, 1, t);
                    rig.BeginMoment(Vector3.Lerp(room, near, k), Mathf.Lerp(roomSize, nearSize, k), Mathf.Lerp(36, 32, k), Mathf.Lerp(33, 15, k));
                    yield return null;
                }
                bool talked = false;
                hud.Talk(FarmStory.HomeTalk(juice.day.NightAmount > 0.6f, SkyView.Raining), () => talked = true);
                while (!talked) yield return null;
                jiddo.human.talker.Hush();
                juice.Hush();
                for (float t = 0; t < 1 && !rideSkipped; t += Time.deltaTime / 2.2f)
                {
                    float k = Mathf.SmoothStep(0, 1, t);
                    rig.BeginMoment(Vector3.Lerp(near, room, k), Mathf.Lerp(nearSize, roomSize, k), Mathf.Lerp(32, 36, k), Mathf.Lerp(15, 33, k));
                    yield return null;
                }
            }
            visit.wait = false;
            if (rideSkipped) { house.inside = false; }
            // Out again: when he is at the door the house closes behind him.
            while (visit.part != HouseVisit.Part.Leave && !rideSkipped) yield return null;
            while (visit.Indoors && !rideSkipped) yield return null;
            house.inside = false;
            for (float t = 0; t < 1 && !rideSkipped; t += Time.deltaTime / 1.8f)
            {
                float k = Mathf.SmoothStep(0, 1, t);
                rig.BeginMoment(Vector3.Lerp(room, door, k), Mathf.Lerp(roomSize, doorSize, k), Mathf.Lerp(36, 24, k), Mathf.Lerp(33, 13, k));
                yield return null;
            }
            while (visit.part == HouseVisit.Part.Leave && !rideSkipped) yield return null;
            yield return Curtain(1);
            foreach (var v in others) v.gameObject.SetActive(true);
            house.Jump();
            rig.LookAt(home + Vector3.back * 1.5f);
            rig.EndMoment();
            rig.CutToPlay();
            yield return null;
            yield return Curtain(0);
            rideShown = false;
        }
    }
}
