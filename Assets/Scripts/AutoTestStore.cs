#if DEVELOPMENT_BUILD || STORE_SHOTS
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Qarya
{
    /// <summary>The eight pictures for the stores, at twice the size of the window.</summary>
    public partial class AutoTest
    {
        IEnumerator Store()
        {
            yield return SkipIntro();
            Grant(30, 900_000);
            foreach (var g in game.config.goals) game.Farm.Once($"goal:{g.id}");
            State.store = game.config.stores.Length - 1;
            foreach (var w in State.workshops) w.owned = true;
            foreach (var t in State.trees) t.owned = true;
            foreach (var l in game.config.lands) State.lands.Add(l.id);
            foreach (var p in game.config.places.Take(5)) Finish(p);
            foreach (var i in new[] { "tomato", "oil", "egg", "bread" }) Give(i, 12);
            for (int i = 0; i < game.plots.Length; i++) game.Farm.Plant(i, game.config.crops[i % game.config.crops.Length].id);
            Wait(100_000);
            State.coins = 48_250;
            day.time = 0.1f;
            yield return new WaitForSeconds(4);
            yield return SeeScenes();
            var root = game.hud.GetComponent<UIDocument>().rootVisualElement;

            yield return LookAt(new Vector3(1.1f, 0, 1.3f));
            yield return new WaitForSeconds(4);
            yield return Big("1_farm");
            yield return Click("book");
            yield return new WaitForSeconds(0.6f);
            var meal = Element($"book-{game.config.Workshop("kitchen").recipes.Last().output}");
            meal.GetFirstAncestorOfType<ScrollView>().ScrollTo(meal);
            yield return new WaitForSeconds(0.5f);
            yield return Big("4_book");
            yield return Click("close");
            yield return new WaitForSeconds(0.5f);

            root.style.opacity = 0;
            yield return View("2_field", new Vector3(0.6f, 0.4f, -0.4f), new Vector3(-4.6f, 3.4f, -6.4f));
            var old = game.jiddo.transform;
            var turned = old.rotation;
            old.rotation = Quaternion.Euler(0, 215, 0);
            yield return View("9_wide", new Vector3(0.9f, 0.9f, 1.4f), new Vector3(-5.8f, 3, -8.2f));
            old.rotation = turned;
            Give("olive", 8);
            var press = Shop("press");
            press.Start(press.Def.recipes[0]);
            yield return new WaitForSeconds(5);
            yield return View("3_press", View("press").transform.position + Vector3.up, new Vector3(-4.4f, 3.4f, -6.6f));
            yield return View("7_valley", View("pond").transform.position + new Vector3(1.5f, 1.2f, 1.5f), new Vector3(-7.5f, 3.6f, -9.5f));
            yield return View("5_square", new Vector3(12.8f, 1.6f, 13), new Vector3(-6.5f, 3.4f, -8.5f));

            FarmLogic.FixedFeast = Feast.Ramadan;
            yield return new WaitForSeconds(0.5f);
            yield return SeeScenes();
            day.time = 0.7f;
            yield return new WaitForSeconds(9);
            day.time = 0.76f;
            yield return View("8_ramadan", new Vector3(12.8f, 1.6f, 13), new Vector3(-7.5f, 4.4f, -10));
            FarmLogic.FixedFeast = Feast.None;
            yield return new WaitForSeconds(0.5f);
            yield return SeeScenes();

            State.coins = 900_000;
            Finish(game.config.places[5]);
            State.coins = 48_250;
            day.time = 0.78f;
            yield return new WaitForSeconds(1.6f);
            yield return SeeScenes();
            game.party.Begin(0);
            yield return new WaitForSeconds(1.2f);
            yield return View("6_wedding", game.places[4].transform.position + Vector3.up * 1.2f, new Vector3(-5.6f, 4, -6.6f));
        }

        void Finish(PlaceDef place)
        {
            while (!game.Farm.Restored(place.id))
            {
                foreach (var i in place.steps[game.Farm.PlaceStep(place)].items) Give(i.id, i.count);
                if (!game.Farm.Restore(place)) break;
            }
        }

        IEnumerator View(string name, Vector3 at, Vector3 from)
        {
            game.rig.enabled = false;
            game.cam.fieldOfView = 34;
            game.cam.transform.position = at + from;
            game.cam.transform.LookAt(at);
            yield return new WaitForSeconds(0.5f);
            yield return Big(name);
            game.rig.enabled = true;
            yield return Frames();
        }

        static IEnumerator Big(string name)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, name + ".png"), Screen.width == 960 ? 4 : 2);
            yield return new WaitForSeconds(1.2f);
        }
    }
}
#endif
