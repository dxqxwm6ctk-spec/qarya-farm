#if DEVELOPMENT_BUILD || STORE_SHOTS
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace Qarya
{
    /// <summary>Plays parts of the game with simulated touches. Run: QaryaFarm.exe -autotest [screenshot folder] [suite].
    /// Every suite has its own save file, so several can run side by side.</summary>
    public partial class AutoTest : MonoBehaviour
    {
        static string folder, suite;
        FarmGame game;
        DayCycle day;
        Touchscreen touch;
        bool failed;
        FarmState State => game.Farm.State;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-autotest");
            if (i < 0 || i + 2 >= args.Length) return;
            folder = args[i + 1];
            suite = args[i + 2];
            Directory.CreateDirectory(folder);
            SaveFile.FileName = $"autotest-{suite}.json";
            Options.Forget();
            SaveFile.Delete();
            Application.runInBackground = true;
            // Checks are silent; only a game that the player opens makes a sound.
            AudioListener.volume = 0;
            // Nothing may depend on the hour of the run.
            FarmLogic.Fixed = Weather.Sun;
            FarmLogic.FixedFeast = Feast.None;
            DontDestroyOnLoad(new GameObject("AutoTest").AddComponent<AutoTest>().gameObject);
        }

        IEnumerator Start()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            touch = InputSystem.AddDevice<Touchscreen>();
            // Somebody may be using the computer meanwhile.
            if (Mouse.current != null) InputSystem.DisableDevice(Mouse.current);
            // Suites run side by side, but only one window has the focus. The interface ignores touches without it, unless told otherwise.
            var runtime = typeof(VisualElement).Assembly.GetType("UnityEngine.UIElements.UIElementsRuntimeUtility");
            var mode = runtime?.GetProperty("eventSystemUpdateMode", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
            if (mode == null) { Debug.LogError("AUTOTEST FAIL: cannot make the interface listen without focus"); Application.Quit(1); yield break; }
            mode.SetValue(null, Enum.Parse(mode.PropertyType, "Always"));
            Debug.Log($"AUTOTEST info: focused {Application.isFocused}, interface listens {mode.GetValue(null)}");
            // An error anywhere in the game fails the suite, whatever the checks say.
            Application.logMessageReceived += (text, trace, type) =>
            {
                failed |= type is LogType.Exception or LogType.Error or LogType.Assert;
                // The suite itself stopped, so there is nothing to wait for.
                if (type == LogType.Exception && trace.Contains("AutoTest")) Application.Quit(1);
            };
            Find();
            var suites = new Dictionary<string, Func<IEnumerator>> { ["start"] = FirstMinutes, ["shops"] = Shops, ["life"] = Life, ["menus"] = Menus, ["land"] = Lands, ["village"] = Village, ["decor"] = Decorating, ["life2"] = FarmLife, ["year"] = Year, ["far"] = Far, ["look"] = Look, ["real"] = Realistic, ["donkey"] = DonkeyShow, ["ride"] = Riding, ["store"] = Store };
            yield return suites[suite]();
            Debug.Log(failed ? $"AUTOTEST FAILED {suite}" : $"AUTOTEST PASSED {suite}");
            game.enabled = false;
            Options.Forget();
            Application.Quit(failed ? 1 : 0);
        }

        void Find()
        {
            game = FindAnyObjectByType<FarmGame>();
            day = FindAnyObjectByType<DayCycle>();
        }

        // ---------- helpers ----------

        IEnumerator SkipIntro()
        {
            while (game.rig.IntroProgress < 0.05f) yield return null;
            yield return Tap(new Vector2(Screen.width, Screen.height) / 2);
            while (game.rig.InIntro) yield return null;
            yield return new WaitForSeconds(0.5f);
        }

        /// <summary>A farm where time and money have passed.</summary>
        void Grant(int level, int coins)
        {
            State.level = level;
            State.xp = 0;
            State.coins = coins;
            foreach (var g in game.config.goals) if (g.guide) game.Farm.Once($"goal:{g.id}");
            // Only the village suite wants the story to interrupt.
            foreach (var c in game.config.chapters) { game.Farm.Once($"scene:{c.id}"); game.Farm.Once($"chapter:{c.id}"); }
            foreach (var p in game.config.photos) game.Farm.Once($"photo:{p.id}");
            foreach (var a in game.config.areas) game.Farm.Once($"area:{a.id}");
            game.Farm.Once("donkey-name");
            foreach (var w in game.config.workshops) game.Farm.Once($"moment:{w.id}");
        }

        /// <summary>Lets special views and conversations finish, tapping through them.</summary>
        IEnumerator SeeScenes()
        {
            yield return Frames();
            for (float t = 0; game.InScene && t < 40; t += Time.deltaTime)
            {
                if (game.hud.Talking) yield return Tap(new Vector2(Screen.width * 0.5f, Screen.height * 0.6f));
                yield return null;
            }
        }

        void Give(string item, int count) => game.Farm.AddStock(item, count);
        void Wait(float seconds) => game.clockOffsetMs += (long)(seconds * 1000);
        WorkshopView View(string id) => game.workshops.First(w => game.config.workshops[w.spot.index].id == id);
        Workshop Shop(string id) => game.Farm.WorkshopOf(id);

        IEnumerator LookAt(Vector3 at)
        {
            game.rig.LookAt(at);
            yield return null;
            while (!game.rig.Settled) yield return null;
            yield return Frames();
        }

        IEnumerator Visit(Component place, float height = 0.8f)
        {
            yield return LookAt(place.transform.position);
            yield return Tap(Over(place.transform, height));
        }

        IEnumerator CloseUp(string name, Vector3 at, Vector3 offset)
        {
            game.rig.enabled = false;
            game.cam.fieldOfView = 34;
            game.cam.transform.position = at + offset;
            game.cam.transform.LookAt(at);
            yield return Shot(name);
            game.rig.enabled = true;
            yield return Frames();
        }

        Vector2 Over(Transform t, float height) => game.cam.WorldToScreenPoint(t.position + Vector3.up * height);
        Vector2 PlotPos(int i) => Over(game.plots[i].transform, 0.3f);
        int Count(PlotStatus s) => game.plots.Count(p => game.Farm.Status(p.index) == s);
        VisualElement Element(string name) => game.hud.GetComponent<UIDocument>().rootVisualElement.Q(name);

        /// <summary>Touches a named interface element at its centre.</summary>
        IEnumerator Click(string name)
        {
            yield return Frames();
            var e = Element(name);
            if (e == null) { Check($"element {name} exists", false); yield break; }
            var size = e.panel.visualTree.worldBound.size;
            var c = e.worldBound.center;
            yield return Tap(new Vector2(c.x / size.x * Screen.width, (1 - c.y / size.y) * Screen.height));
            yield return Frames();
        }

        IEnumerator Swipe(IEnumerable<int> plots)
        {
            var list = plots.ToArray();
            for (int i = 0; i < list.Length; i++)
            {
                Send(PlotPos(list[i]), i == 0 ? TouchPhase.Began : TouchPhase.Moved);
                yield return Frames();
            }
            Send(PlotPos(list[^1]), TouchPhase.Ended);
            yield return Frames();
        }

        void Check(string what, bool ok)
        {
            failed |= !ok;
            Debug.Log($"AUTOTEST {(ok ? "ok" : "FAIL")}: {what}{(ok ? "" : $" (coins {State.coins}, level {State.level}, wheat {game.Farm.StockOf("wheat")}, goal {game.Farm.Goal?.id})")}");
        }

        void Send(Vector2 pos, TouchPhase phase) =>
            InputSystem.QueueStateEvent(touch, new TouchState { touchId = 1, position = pos, phase = phase, pressure = 1 });

        static IEnumerator Frames() { for (int i = 0; i < 4; i++) yield return null; }

        IEnumerator Tap(Vector2 pos)
        {
            Send(pos, TouchPhase.Began);
            yield return Frames();
            Send(pos, TouchPhase.Ended);
            yield return Frames();
        }

        static IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, name + ".png"));
            yield return new WaitForSeconds(0.3f);
        }
    }
}
#endif
