#if DEVELOPMENT_BUILD || STORE_SHOTS
using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace Qarya
{
    /// <summary>Films the shots for the store video, 30 pictures a second with the sounds of the game. Art/film/film.sh runs it, Art/film/cut.py joins them.
    /// Beside every shot lies a list with the moments at which somebody begins to speak.</summary>
    public partial class AutoTest
    {
        Process coder;
        FileStream sound;
        byte[] raw;
        int filmed;
        bool rolling;
        string notes;

        void Roll(string name)
        {
            notes = Path.Combine(folder, name + ".txt");
            File.WriteAllText(notes, "");
            int w = Screen.width, h = Screen.height;
            coder = Process.Start(new ProcessStartInfo("ffmpeg", $"-y -loglevel error -f rawvideo -pix_fmt rgba -s {w}x{h} -r 30 -i - -vf vflip,scale=out_color_matrix=bt709 -c:v libx264 -threads 6 -preset superfast -crf 14 -pix_fmt yuv420p \"{Path.Combine(folder, name + ".mp4")}\"") { UseShellExecute = false, RedirectStandardInput = true, CreateNoWindow = true });
            sound = new FileStream(Path.Combine(folder, name + ".f32"), FileMode.Create);
            filmed = 0;
            rolling = true;
        }

        void Cut()
        {
            rolling = false;
            sound.Close();
            coder.StandardInput.Close();
            coder.WaitForExit();
            UnityEngine.Debug.Log($"AUTOTEST ok: filmed {Path.GetFileNameWithoutExtension(notes)}, {filmed} pictures");
        }

        IEnumerator Camera_()
        {
            var end = new WaitForEndOfFrame();
            while (true)
            {
                yield return end;
                int n = AudioRenderer.GetSampleCountForCaptureFrame();
                using (var a = new NativeArray<float>(n * 2, Allocator.Temp))
                {
                    AudioRenderer.Render(a);
                    if (rolling) { var by = a.Reinterpret<byte>(4).ToArray(); sound.Write(by, 0, by.Length); }
                }
                if (!rolling) continue;
                var t = ScreenCapture.CaptureScreenshotAsTexture();
                var px = new NativeArray<Color32>(t.GetPixels32(), Allocator.Temp).Reinterpret<byte>(4);
                raw ??= new byte[px.Length];
                px.CopyTo(raw);
                coder.StandardInput.BaseStream.Write(raw, 0, raw.Length);
                Destroy(t);
                filmed++;
            }
        }

        /// <summary>One shot: from and to are where the camera stands and what it looks at; the way between is soft. near: metres to what must be sharp, 0 for all.</summary>
        IEnumerator Take(string name, float seconds, Func<float, (Vector3 eye, Vector3 at)> way, float fov, float near = 0, Action<int> each = null, bool hud = false)
        {
            var root = game.hud.GetComponent<UIDocument>().rootVisualElement;
            root.style.opacity = hud ? 1 : 0;
            game.rig.enabled = way == null;
            if (way != null)
            {
                game.cam.fieldOfView = fov;
                game.rig.Focus(near > 0 ? near : 42, near > 0 ? 1 : 0);
                if (game.rig.contact) game.rig.contact.SetActive(near <= 0);
            }
            void Aim(float t)
            {
                if (way == null) return;
                var (eye, at) = way(t);
                // The breath of a hand that holds the camera.
                float c = t * seconds;
                eye += new Vector3(Mathf.Sin(c * 0.9f), Mathf.Sin(c * 1.3f + 1), Mathf.Sin(c * 0.7f + 2)) * 0.006f * Vector3.Distance(eye, at) * 0.4f;
                game.cam.transform.position = eye;
                game.cam.transform.LookAt(at);
                game.rig.ear.position = Vector3.Lerp(eye, at, 0.7f);
            }
            Aim(0);
            for (int i = 0; i < 24; i++) yield return null;
            Roll(name);
            int frames = Mathf.RoundToInt(seconds * 30);
            for (int i = 0; i < frames; i++)
            {
                Aim(i / (float)frames);
                each?.Invoke(i);
                yield return null;
            }
            Cut();
            game.rig.enabled = true;
        }

        void Says(string who, string text)
        {
            File.AppendAllText(notes, $"{filmed} {who}|{Spoken.Letters(text)}\n");
            var line = Spoken.Find(game.juice.spoken, who, text);
            if (who == "donkey") ((PressView)View("press")).rig.Say(text, line);
            else (who == "jiddo" ? game.jiddo.human : game.juice.villagers[1].human).talker.Say(text, 1.1f, line);
        }

        static float Soft(float t) => Mathf.SmoothStep(0, 1, t);
        static Vector3 Turned(float yaw, float down, float far) => Quaternion.Euler(down, yaw, 0) * Vector3.back * far;

        IEnumerator Film()
        {
            var only = Environment.GetEnvironmentVariable("SHOTS")?.Split(',');
            bool Want(string s) => only == null || only.Length == 0 || only.Contains(s);
            yield return SkipIntro();
            Grant(30, 900_000);
            foreach (var g in game.config.goals) game.Farm.Once($"goal:{g.id}");
            State.store = game.config.stores.Length - 1;
            State.donkeyName = "أبو صابر";
            State.house = 3; State.doors = 4;
            foreach (var w in State.workshops) w.owned = true;
            foreach (var t in State.trees) t.owned = true;
            foreach (var l in game.config.lands) State.lands.Add(l.id);
            foreach (var p in game.config.places.Take(2)) Finish(p);
            foreach (var i in new[] { "tomato", "oil", "egg", "bread", "olive" }) Give(i, 14);
            for (int i = 0; i < game.plots.Length; i++) game.Farm.Plant(i, game.config.crops[i % 4 == 3 ? 1 : 0].id);
            Wait(100_000);
            State.coins = 4_820;
            State.level = 14;
            day.time = 0.1f;
            yield return new WaitForSeconds(3);
            yield return SeeScenes();

            var urp = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
            urp.renderScale = 2;
            QualitySettings.vSyncCount = 0;
            day.dayLengthSeconds = 100_000;
            game.juice.musicVolume = 0;
            game.juice.music.volume = game.juice.nightMusic.volume = 0;
            Time.captureFramerate = 30;
            // The sound goes to the file and not to the loudspeakers.
            AudioRenderer.Start();
            AudioListener.volume = 1;
            StartCoroutine(Camera_());
            void Show(Component c, bool on) { if (c) foreach (var x in c.GetComponentsInChildren<Renderer>(true)) x.forceRenderingOff = !on; }
            void Guests(bool on) { foreach (var c in FindObjectsByType<Customer>(FindObjectsInactive.Exclude)) Show(c, on); }

            var press = (PressView)View("press");
            var beast = press.beast;
            var man = game.jiddo;
            var her = (Villager)game.juice.villagers[1];
            var house = game.house.transform.position;

            if (Want("donkey"))
            {
                press.hold = press.rig.attentive = true;
                for (int i = 0; i < 60; i++) yield return null;
                float behind = beast.eulerAngles.y + 180, size = 0.85f;
                var face = beast.TransformPoint(0, 1.2f, 0.62f);
                float yaw = CameraRig.Open(face - Vector3.up * size * 0.42f, size, behind - 28, 5, behind, 50);
                var side = Quaternion.Euler(0, yaw, 0) * Vector3.right;
                yield return Take("donkey", 5.4f, t => { var at = face - Vector3.up * 0.04f + side * Mathf.Lerp(0.36f, 0.26f, Soft(t)); return (at + Turned(yaw + Mathf.Lerp(-7, 5, t), 4, Mathf.Lerp(2.3f, 1.55f, Soft(t))), at); }, 30, 1.9f, i => { Guests(false); if (i == 24) Says("donkey", "يا صاحبي! أنا مش حمار، أنا تكسي القرية!"); });
                press.hold = press.rig.attentive = false;
            }
            if (Want("reveal"))
                yield return Take("reveal", 4, t => (Vector3.Lerp(new Vector3(-6.6f, 1.5f, -8.6f), new Vector3(-7.6f, 5.2f, -10.4f), Soft(t)), Vector3.Lerp(new Vector3(0.4f, 1.2f, 0.6f), new Vector3(1.6f, 0.2f, 2.2f), Soft(t))), 36, 0, i => Guests(false));
            if (Want("harvest"))
            {
                yield return LookAt(new Vector3(0.6f, 0, -0.6f));
                game.rig.Zoom(0.62f);
                var row = Enumerable.Range(0, game.plots.Length).Where(i => game.Farm.Status(i) == PlotStatus.Ripe).Take(8).ToArray();
                for (int i = 0; i < 40; i++) yield return null;
                yield return Take("harvest", 4, null, 0, 0, i =>
                {
                    Guests(false);
                    int k = (i - 12) / 9;
                    if (i < 12 || k > row.Length) return;
                    if (k == row.Length) { if ((i - 12) % 9 == 0) Send(PlotPos(row[^1]), UnityEngine.InputSystem.TouchPhase.Ended); return; }
                    var from = PlotPos(row[Mathf.Max(0, k - 1)]);
                    Send(Vector2.Lerp(from, PlotPos(row[k]), ((i - 12) % 9 + 1) / 9f), i == 12 ? UnityEngine.InputSystem.TouchPhase.Began : UnityEngine.InputSystem.TouchPhase.Moved);
                }, true);
                game.rig.Zoom(1.7f);
            }
            if (Want("press") || Want("mill"))
            {
                var shop = Shop("press");
                shop.Start(shop.Def.recipes[0]);
                for (int i = 0; i < 900 && !press.Harnessed; i++) yield return null;
                var mill = press.wheel.position;
                var toCamera = Turned(10, 0, 1);
                for (int i = 0; i < 900 && (i < 60 || Vector3.Dot(beast.forward, toCamera) < 0.4f || Vector3.Dot((beast.position - mill).normalized, toCamera) > -0.35f); i++) yield return null;
                yield return Take("mill", 4, t => { var at = mill + Vector3.up * 0.75f; return (at + Turned(Mathf.Lerp(-6, 24, t), Mathf.Lerp(9, 15, t), 5.2f), at); }, 34, 0, i => Guests(false));
                yield return Take("press", 4, t => { var at = press.plate.position; return (at + Turned(Mathf.Lerp(62, 34, t), 12, Mathf.Lerp(3.9f, 3.1f, Soft(t))), at); }, 32, 3.2f);
            }
            if (Want("teta"))
            {
                her.enabled = false;
                var cats = FindObjectsByType<Transform>(FindObjectsInactive.Exclude).Where(c => c.name.ToLowerInvariant().StartsWith("cat")).ToArray();
                foreach (var c in cats) Show(c, false);
                Show(man, false);
                Guests(false);
                her.transform.SetPositionAndRotation(her.route[0].position, Quaternion.Euler(0, her.route[0].facing, 0));
                her.human.act = Person.Act.Work;
                for (int i = 0; i < 60; i++) yield return null;
                float yaw = her.transform.eulerAngles.y + 180;
                yield return Take("knead", 3, t => { var at = her.transform.position + Vector3.up * 1.05f; return (at + Turned(yaw + Mathf.Lerp(48, 30, t), 9, 2.7f), at); }, 32, 2.6f);
                her.human.act = Person.Act.Pass;
                her.human.attentive = true;
                for (int i = 0; i < 45; i++) yield return null;
                var head = her.human.HeadPosition;
                var side = Quaternion.Euler(0, yaw + 18, 0) * Vector3.right;
                yield return Take("teta", 5, t => { var at = head - Vector3.up * 0.10f + side * 0.30f; return (at + Turned(yaw + Mathf.Lerp(24, 13, t), 4, Mathf.Lerp(1.75f, 1.2f, Soft(t))), at); }, 30, 1.4f, i => { if (i == 12) Says("teta", "أكلت إشي يا حبيبي؟ وجهك أصفر، تعال كول!"); });
                her.human.attentive = false;
                her.enabled = true;
                foreach (var c in cats) Show(c, true);
                Show(man, true);
            }
            if (Want("repair"))
            {
                var place = game.config.places[2];
                var ruin = game.places[2];
                var at = ruin.transform.position + Vector3.up * 1.2f;
                yield return Take("repair", 5, t => (at + new Vector3(Mathf.Lerp(-4.6f, -3.4f, t), Mathf.Lerp(2.9f, 2.3f, t), Mathf.Lerp(-6.4f, -5.8f, t)), at), 38, 0, i => { foreach (var one in FindObjectsByType<Person>(FindObjectsInactive.Exclude)) Show(one, false); if (i == 60) { State.coins = 900_000; Finish(place); game.juice.Build(ruin.transform.position); State.coins = 4_820; } });
                for (int i = 0; i < 90; i++) yield return null;
                foreach (var one in FindObjectsByType<Person>(FindObjectsInactive.Include)) Show(one, true);
                yield return SeeScenes();
            }
            if (Want("ride"))
            {
                for (int i = 0; i < 1500 && (press.Harnessed || press.Busy || !game.ride.Possible); i++) { if (press.Busy && i == 10) Wait(3000); yield return null; }
                man.called = false;
                for (int i = 0; i < 600 && !game.ride.Possible; i++) yield return null;
                game.ride.Begin(true);
                for (int i = 0; i < 900 && game.ride.part != DonkeyRide.Part.Ride; i++) yield return null;
                game.ride.wait = false;
                foreach (var (name, from) in new[] { ("ride", 0.68f) })
                {
                    for (int i = 0; i < 2400 && game.ride.Done < from && game.ride.part == DonkeyRide.Part.Ride; i++) yield return null;
                    // Two metres ahead of them, from the side that is open.
                    var middle = beast.position;
                    var ahead = beast.position + beast.forward * 2.2f;
                    float front = beast.eulerAngles.y + 180, yaw = CameraRig.Open(ahead + Vector3.up * 0.9f, 1.15f, front + 34, 3, front, 62);
                    float lean = Mathf.DeltaAngle(front, yaw) > 0 ? 1 : -1;
                    yield return Take(name, 5.2f, t =>
                    {
                        middle = Vector3.Lerp(middle, beast.position, 0.3f);
                        var at = middle + Vector3.up * Mathf.Lerp(1.5f, 1.72f, Soft(t)) + Quaternion.Euler(0, yaw, 0) * Vector3.right * (0.4f * lean);
                        return (at + Turned(yaw - lean * Mathf.Lerp(0, 8, t), 3, Mathf.Lerp(3.7f, 2.7f, Soft(t))), at);
                    }, 30, 3.0f, i => { Guests(false); if (i == 12) Says("jiddo", "شايف هالأرض؟ كل حجر فيها بيعرفني."); });
                }
                for (int i = 0; i < 3000 && game.ride.part != DonkeyRide.Part.None; i++) yield return null;
            }
            if (Want("home"))
            {
                man.enabled = false;
                day.time = 0.50f;
                man.transform.SetPositionAndRotation(new Vector3(2.2f, 0, 0.45f), Quaternion.Euler(0, 208, 0));
                her.enabled = false;
                her.transform.SetPositionAndRotation(new Vector3(3.0f, 0, 0.42f), Quaternion.Euler(0, 212, 0));
                her.human.act = Person.Act.Pass;
                man.human.attentive = her.human.attentive = press.rig.attentive = true;
                press.Lend();
                beast.SetPositionAndRotation(new Vector3(4.1f, 0, 1.0f), Quaternion.Euler(0, 232, 0));
                for (int i = 0; i < 90; i++) yield return null;
                var head = man.human.HeadPosition;
                foreach (var p in game.config.places.Skip(2).Take(2)) Finish(p);
                State.coins = 4_820;
                for (int i = 0; i < 90; i++) yield return null;
                yield return SeeScenes();
                yield return Take("home", 7.2f, t =>
                {
                    float k = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.33f, 0.97f, t));
                    var at = Vector3.Lerp(head - Vector3.up * 0.22f + new Vector3(0.75f, 0, -0.1f), house + new Vector3(0.6f, 1.7f, -1.4f), k);
                    return (at + Turned(Mathf.Lerp(24, 36, k), Mathf.Lerp(3, 15, k), Mathf.Lerp(3.3f, 12.5f, k)), at);
                }, 32, 0, i => { Guests(false); if (game.rig.contact) game.rig.contact.SetActive(false); day.time = Mathf.Lerp(0.50f, 0.60f, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(75, 200, i))); if (i == 10) Says("jiddo", "أهلا وسهلا يا ابني، نوّرت المزرعة."); if (i == 100) man.human.act = Person.Act.Wave; });
                man.human.act = Person.Act.Pass;
                man.human.attentive = her.human.attentive = press.rig.attentive = false;
                man.enabled = her.enabled = true;
                press.TakeBack();
            }
            if (Want("feast"))
            {
                FarmLogic.FixedFeast = Feast.Ramadan;
                for (int i = 0; i < 20; i++) yield return null;
                yield return SeeScenes();
                day.time = 0.77f;
                for (int i = 0; i < 200; i++) yield return null;
                yield return Take("feast", 3, t => (new Vector3(12.8f, 1.6f, 13) + new Vector3(Mathf.Lerp(-7.8f, -6.4f, t), Mathf.Lerp(3.2f, 3.8f, t), Mathf.Lerp(-9.6f, -9.0f, t)), new Vector3(12.8f, 1.5f, 13)), 36);
                FarmLogic.FixedFeast = Feast.None;
            }
            if (Want("snow"))
            {
                day.time = 0.12f;
                game.Farm.Begin(Season.Winter);
                FarmLogic.Fixed = Weather.Snow;
                for (int i = 0; i < 30 * 9; i++) yield return null;
                yield return SeeScenes();
                yield return Take("snow", 3, t => (house + new Vector3(Mathf.Lerp(-4.2f, -3.2f, t), 3.6f, Mathf.Lerp(-8.6f, -8.0f, t)), house + new Vector3(0.3f, 1.5f, -0.8f)), 36);
                FarmLogic.Fixed = Weather.Sun;
            }
            AudioListener.volume = 0;
            AudioRenderer.Stop();
            Time.captureFramerate = 0;
            urp.renderScale = 1;
        }
    }
}
#endif
