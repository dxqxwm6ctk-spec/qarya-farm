#if DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace Qarya
{
    /// <summary>Plays one full loop with simulated touches. Run: QaryaFarm.exe -autotest [screenshot folder]. Uses its own save file.</summary>
    public class AutoTest : MonoBehaviour
    {
        static string folder;
        FarmGame game;
        Touchscreen touch;
        bool failed, trespass;
        float closest = 99;
        Villager[] villagers;
        readonly System.Collections.Generic.HashSet<Villager> walked = new System.Collections.Generic.HashSet<Villager>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-autotest");
            if (i < 0 || i + 1 >= args.Length) return;
            folder = args[i + 1];
            Directory.CreateDirectory(folder);
            SaveFile.FileName = "autotest.json";
            SaveFile.Delete();
            Application.runInBackground = true;
            DontDestroyOnLoad(new GameObject("AutoTest").AddComponent<AutoTest>().gameObject);
        }

        IEnumerator Start()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            touch = InputSystem.AddDevice<Touchscreen>();
            game = FindAnyObjectByType<FarmGame>();
            var day = FindAnyObjectByType<DayCycle>();
            while (game.rig.IntroProgress < 0.08f) yield return null;
            yield return Shot("0_intro_a");
            while (game.rig.IntroProgress < 0.45f) yield return null;
            yield return Shot("0_intro_b");
            yield return Tap(new Vector2(Screen.width, Screen.height) / 2);
            yield return new WaitForSeconds(2f);
            Check("a tap skips the opening", !game.rig.InIntro);
            Check("skipping plants nothing", Count(PlotStatus.Empty) == 6);
            yield return new WaitForSeconds(0.6f);
            yield return Shot("1_start");

            Send(PlotPos(0), TouchPhase.Began);
            yield return Frames();
            foreach (int p in new[] { 1, 2, 5, 4, 3 })
            {
                Send(PlotPos(p), TouchPhase.Moved);
                yield return Frames();
            }
            Send(PlotPos(3), TouchPhase.Ended);
            yield return new WaitForSeconds(0.4f);
            Check("swipe planted 6 plots, coins 20 -> 8", game.Farm.State.coins == 8 && Count(PlotStatus.Growing) == 6);
            yield return Shot("2_planted");

            game.clockOffsetMs += 11_000;
            yield return new WaitForSeconds(0.5f);
            yield return Tap(PlotPos(1));
            Check("tapping a growing plot changes nothing", Count(PlotStatus.Growing) == 6);
            yield return Shot("3_growing");

            game.clockOffsetMs += 9_000;
            yield return new WaitForSeconds(0.6f);
            Check("all ripe", Count(PlotStatus.Ripe) == 6);
            yield return Shot("4_ripe");

            for (int p = 0; p < 5; p++) yield return Tap(PlotPos(p));
            Check("harvested 5", game.Farm.StockOf("wheat") == 5 && Count(PlotStatus.Ripe) == 1);
            yield return Shot("5_harvested");

            yield return Tap(game.cam.WorldToScreenPoint(game.stall.transform.position + Vector3.up));
            Check("tapping the stall opens the storage", game.hud.PanelOpen);
            yield return Shot("6_storage");
            yield return Click("sell-all-wheat");
            Check("sold 5 wheat, coins 33", game.Farm.State.coins == 33 && game.Farm.StockOf("wheat") == 0);
            yield return Click("close");
            Check("window closes", !game.hud.PanelOpen);

            foreach (var spot in FindObjectsByType<Spot>())
            {
                Vector2 at = Over(spot.transform, 1);
                Check($"{spot.name} is fully on screen", at.x > 90 && at.x < Screen.width - 90 && at.y > 60 && at.y < Screen.height - 60);
                bool reachable = true;
                foreach (float height in new[] { 0.3f, 0.8f, 1.5f })
                    reachable &= Physics.Raycast(game.cam.ScreenPointToRay(Over(spot.transform, height)), out var hit) && hit.collider.GetComponentInParent<Spot>() == spot;
                Check($"{spot.name} is not covered by another place", reachable);
            }

            // Another round of wheat reaches level 2 by playing.
            yield return Tap(PlotPos(5));
            for (int p = 0; p < 6; p++) yield return Tap(PlotPos(p));
            game.clockOffsetMs += 21_000;
            yield return new WaitForSeconds(0.5f);
            for (int p = 0; p < 6; p++) yield return Tap(PlotPos(p));
            yield return new WaitForSeconds(0.6f);
            Check("reached level 2 with 7 wheat and a gift of 20", game.Farm.State.level == 2 && game.Farm.StockOf("wheat") == 7 && game.Farm.State.coins == 41);
            yield return Shot("7_level_up");

            var first = game.trees[0].transform;
            yield return Tap(Over(first, 0.8f));
            Check("one tap does not buy a tree", game.Farm.TreeStatus(0) == SiteStatus.ForSale);
            yield return Tap(Over(first, 0.8f));
            Check("second tap buys it for 40", game.Farm.TreeStatus(0) == SiteStatus.Busy && game.Farm.State.coins == 1);
            game.clockOffsetMs += 61_000;
            yield return new WaitForSeconds(0.8f);
            yield return Tap(Over(first, 1.2f));
            Check("picked 3 olives", game.Farm.StockOf("olive") == 3);

            // Shortcut to the press: grant what an hour of play would bring.
            var state = game.Farm.State;
            state.level = 3; state.xp = 0; state.coins = 400;
            state.stock.Find(i => i.cropId == "olive").count = 12;
            for (int t = 1; t < 3; t++) { yield return Tap(Over(game.trees[t].transform, 0.8f)); yield return Tap(Over(game.trees[t].transform, 0.8f)); }
            var press = game.press.transform;
            yield return Tap(Over(press, 0.8f));
            yield return Tap(Over(press, 0.8f));
            Check("bought two trees and the press, coins 200", state.coins == 200 && game.Farm.PressStatus == SiteStatus.Idle);
            yield return Tap(Over(press, 0.8f));
            Check("tapping the press opens its window", game.hud.PanelOpen);
            yield return Tap(new Vector2(Screen.width * 0.93f, Screen.height * 0.5f));
            Check("a touch outside closes it", !game.hud.PanelOpen);
            yield return Tap(Over(press, 0.8f));
            yield return Click("press-start");
            yield return Click("press-start");
            Check("two batches take 8 olives", state.press.batches == 2 && game.Farm.StockOf("olive") == 4);
            game.clockOffsetMs += 14_000;
            yield return new WaitForSeconds(1.2f);
            yield return Shot("8_press_window");
            yield return Click("close");
            float turned = game.press.wheel.eulerAngles.y;
            yield return new WaitForSeconds(1f);
            Check("the donkey turns the mill", Mathf.Abs(Mathf.DeltaAngle(turned, game.press.wheel.eulerAngles.y)) > 5);
            float Around(Vector3 at) => Vector2.Distance(new Vector2(at.x, at.z), new Vector2(press.position.x, press.position.z));
            Check("the donkey passes clear of the oil vat", Around(game.press.donkey.TransformPoint(0.12f, 0, 1.12f)) < Around(game.press.oil.position) - 0.34f);
            Check("olives lie under the stone and one basket waits", game.press.olives.activeSelf && Array.FindAll(game.press.baskets, x => x.activeSelf).Length == 1);
            Check("trees blossom first", Array.TrueForAll(game.trees, t => !t.ripe.activeSelf) && Array.Exists(game.trees, t => t.blossom.activeSelf));
            game.clockOffsetMs += 13_000;
            yield return new WaitForSeconds(1.5f);
            Check("oil runs while the screw presses", game.press.stream.activeSelf && !game.press.olives.activeSelf | game.Farm.PressProgress < 0.75f);
            yield return CloseUp("8_press_close", press.position + Vector3.up * 0.9f, new Vector3(-2.2f, 3.8f, -7.6f));
            game.clockOffsetMs += 14_000;
            yield return new WaitForSeconds(0.4f);
            Check("a jar of oil is ready while the next batch works", game.press.jars[0].activeSelf && game.Farm.Pressing);
            yield return Tap(Over(press, 0.8f));
            Check("tapping collects the oil", game.Farm.StockOf("oil") == 1 && game.Farm.PressStatus == SiteStatus.Busy);
            for (int p = 0; p < 6; p++) yield return Tap(PlotPos(p));
            game.clockOffsetMs += 41_000;
            yield return new WaitForSeconds(3f);
            Check("ripe trees stand over their nets", Array.TrueForAll(game.trees, t => t.ripe.activeSelf && t.net.activeSelf && !t.green.activeSelf));
            yield return Shot("8_everything");
            yield return CloseUp("8_grove_close", game.trees[1].transform.position + Vector3.up * 0.7f, new Vector3(-5.5f, 4.8f, -6.5f));
            yield return Tap(Over(press, 0.8f));
            Check("second batch collected, press empty", game.Farm.StockOf("oil") == 2 && game.Farm.PressStatus == SiteStatus.Idle);

            foreach (var line in state.orders[0].lines) for (int n = 0; n < line.count; n++) Give(line.cropId);
            yield return Click("orders");
            Check("orders window opens", game.hud.PanelOpen);
            yield return Shot("9_orders");
            int coins = state.coins, pay = state.orders[0].coins, slot1Pay = state.orders[1].coins;
            yield return Click("deliver-0");
            Check("delivery pays its reward", state.coins >= coins + pay && state.orders[0].Waiting);
            yield return Click("skip-1");
            Check("an order can be swapped", state.orders[1].Waiting);
            yield return Shot("9_waiting");
            game.clockOffsetMs += 46_000;
            yield return new WaitForSeconds(0.3f);
            Check("new customers arrive", !state.orders[0].Waiting && !state.orders[1].Waiting);
            yield return Click("close");
            var saved = SaveFile.Load();
            Check("save file matches", saved.coins == state.coins && saved.press.owned && saved.trees.TrueForAll(t => t.owned) && saved.level == state.level);

            float seconds = 0; int frames = 0;
            while (seconds < 2) { seconds += Time.unscaledDeltaTime; frames++; yield return null; }
            Debug.Log($"AUTOTEST info: {frames / seconds:0} fps (capped at 60) on {SystemInfo.graphicsDeviceName}");
            foreach (var (label, time) in new[] { ("a_noon", 0.3f), ("b_night", 0.82f) })
            {
                day.time = time;
                yield return new WaitForSeconds(2f);
                yield return Shot(label);
            }
            // Everyone must have walked by now, and nobody may ever step on a plot.
            Check("villagers walked", Array.TrueForAll(villagers, v => walked.Contains(v)));
            Check("villagers stayed off the plots", !trespass);
            Check($"villagers do not walk through each other (closest {closest:0.00} m)", closest > 0.6f);
            var before = game.cam.transform.position;
            Vector2 ground = new Vector2(Screen.width * 0.12f, Screen.height * 0.2f);
            Send(ground, TouchPhase.Began); yield return Frames();
            Send(ground + new Vector2(150, 60), TouchPhase.Moved); yield return Frames();
            Send(ground + new Vector2(150, 60), TouchPhase.Ended); yield return Frames();
            Check("dragging the ground pans the view", Vector3.Distance(before, game.cam.transform.position) > 0.8f);

            Debug.Log(failed ? "AUTOTEST FAILED" : "AUTOTEST PASSED");
            SaveFile.Delete();
            Application.Quit(failed ? 1 : 0);
        }

        void Update()
        {
            villagers ??= FindObjectsByType<Villager>();
            closest = Mathf.Min(closest, Vector3.Distance(villagers[0].transform.position, villagers[1].transform.position));
            foreach (var v in villagers)
            {
                if (v.Walking) walked.Add(v);
                foreach (var p in game.plots)
                {
                    var d = v.transform.position - p.transform.position;
                    trespass |= Mathf.Abs(d.x) < 1.2f && Mathf.Abs(d.z) < 1.2f;
                }
            }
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

        void Give(string item)
        {
            var entry = game.Farm.State.stock.Find(i => i.cropId == item);
            if (entry == null) game.Farm.State.stock.Add(new StockData { cropId = item, count = 1 });
            else entry.count++;
        }

        /// <summary>Touches a named interface element at its centre.</summary>
        IEnumerator Click(string name)
        {
            yield return Frames();
            var e = game.hud.GetComponent<UIDocument>().rootVisualElement.Q(name);
            if (e == null) { Check($"element {name} exists", false); yield break; }
            var size = e.panel.visualTree.worldBound.size;
            var c = e.worldBound.center;
            yield return Tap(new Vector2(c.x / size.x * Screen.width, (1 - c.y / size.y) * Screen.height));
            yield return Frames();
        }

        Vector2 PlotPos(int i) => game.cam.WorldToScreenPoint(game.plots[i].transform.position + Vector3.up * 0.3f);

        int Count(PlotStatus s)
        {
            int n = 0;
            for (int i = 0; i < game.plots.Length; i++) if (game.Farm.Status(i) == s) n++;
            return n;
        }

        void Check(string what, bool ok)
        {
            failed |= !ok;
            Debug.Log($"AUTOTEST {(ok ? "ok" : "FAIL")}: {what} (coins {game.Farm.State.coins}, level {game.Farm.State.level}, wheat {game.Farm.StockOf("wheat")})");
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
