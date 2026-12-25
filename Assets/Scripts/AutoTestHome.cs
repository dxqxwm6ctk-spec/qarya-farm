#if DEVELOPMENT_BUILD || STORE_SHOTS
using System.Collections;
using UnityEngine;

namespace Qarya
{
    /// <summary>Grandpa at home.</summary>
    public partial class AutoTest
    {
        /// <summary>The button in the window of the house, over the steps, through the door, on the chair, the talk, and out again.</summary>
        IEnumerator AtHome()
        {
            yield return SkipIntro();
            Grant(12, 20_000);
            State.donkeyName = "أبو صابر";
            State.house = 1;
            day.time = 0.1f;
            var house = game.house;
            var visit = game.visit;
            var man = visit.man;
            var middle = Vector3.up * 1.35f;
            yield return new WaitForSeconds(0.5f);
            yield return CloseUp("house_front", house.transform.position + middle, new Vector3(-4.4f, 2.6f, -6.2f));
            yield return CloseUp("house_side", house.transform.position + middle, new Vector3(4.6f, 2.4f, -5.6f));
            yield return CloseUp("house_door", house.transform.position + Vector3.up * 1.1f, new Vector3(-1.0f, 0.5f, -3.6f));
            yield return LookAt(house.transform.position);
            yield return Shot("house_play");
            for (float t = 0; t < 20 && !visit.Possible; t += Time.deltaTime) yield return null;
            Check("he is free and the door is closed", visit.Possible && house.Bare == 0);
            yield return Tap(Over(house.transform, 1.2f));
            yield return new WaitForSeconds(0.4f);
            yield return Shot("house_window");
            yield return Click("visit");
            Check("the button closes the window and calls him", !game.hud.PanelOpen && game.InScene);
            for (float t = 0; t < 3 && visit.part != HouseVisit.Part.Come; t += Time.deltaTime) yield return null;
            // All the way in: never a jump, never through the leaf of the door, with the feet on the steps.
            float leap = 0, sink = 0, rise = 0, clock = 0;
            var was = man.transform.position;
            int next = 0;
            bool shut = true;
            for (; clock < 25 && visit.part != HouseVisit.Part.Rest; clock += Time.deltaTime)
            {
                yield return null;
                var p = man.transform.position;
                float dt = Mathf.Max(Time.deltaTime, 0.001f);
                leap = Mathf.Max(leap, new Vector2(p.x - was.x, p.z - was.z).magnitude / dt);
                rise = Mathf.Max(rise, Mathf.Abs(p.y - was.y) / dt);
                was = p;
                if (HumanRig.floor(p) is { } f) sink = Mathf.Max(sink, Mathf.Abs(f - p.y));
                if (Mathf.Abs(p.z - house.transform.position.z + 1.35f) < 0.15f) shut &= house.Open < 0.9f;
                if (clock > next * 0.75f && next < 24)
                {
                    yield return new WaitForEndOfFrame();
                    ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, $"home_1_in_{next++:00}.png"));
                }
            }
            Check($"he walked in and sat down in {clock:0.0} s, never faster than {leap:0.0} m/s", visit.Seated && leap < 1.3f);
            Check($"the door was open for him", !shut);
            Check($"steps: never more than {sink * 100:0} cm off, {rise:0.00} m/s", sink < 0.14f && rise < 0.5f);
            var hips = man.human.bones[0].position - house.transform.position;
            Check($"he sits on the chair at {hips:0.00}", hips.y > 0.68f && hips.y < 0.80f && Vector2.Distance(new Vector2(hips.x, hips.z), new Vector2(0.98f, 0.52f)) < 0.12f);
            Check("the front is out of the way", house.Bare == 1 && !house.hides[0].enabled);
            for (float t = 0; t < 3 && !game.hud.Talking; t += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(0.8f);
            Check("he has something to say", game.hud.Talking && game.hud.Line.who == "jiddo" && man.human.talker.Speaking);
            yield return Shot("home_2_talk");
            yield return CloseUp("home_2_chair", man.human.HeadPosition - Vector3.up * 0.35f, new Vector3(-1.5f, 0.5f, -1.5f));
            yield return CloseUp("home_2_chair_side", man.human.HeadPosition - Vector3.up * 0.35f, new Vector3(-1.7f, 0.5f, 0.6f));
            yield return CloseUp("home_2_room", house.transform.position + new Vector3(0, 0.75f, 0.2f), new Vector3(-2.3f, 2.4f, -3.6f));
            yield return Tap(new Vector2(Screen.width * 0.5f, Screen.height * 0.6f));
            yield return new WaitForSeconds(0.6f);
            yield return Tap(new Vector2(Screen.width * 0.5f, Screen.height * 0.6f));
            yield return new WaitForSeconds(0.6f);
            yield return Shot("home_3_sits");
            next = 0;
            for (clock = 0; clock < 30 && game.InScene; clock += Time.deltaTime)
            {
                yield return null;
                if (clock > next * 1.2f && next < 20)
                {
                    yield return new WaitForEndOfFrame();
                    ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, $"home_4_out_{next++:00}.png"));
                }
            }
            Check($"he came out again after {clock:0.0} s", !game.InScene && !visit.Indoors && man.transform.position.y < 0.05f);
            yield return new WaitForSeconds(1.5f);
            Check("the house is whole and shut", house.Bare == 0 && house.hides[0].enabled && house.Open < 0.05f && visit.part == HouseVisit.Part.None);
            // By himself, while the player looks elsewhere; then the button shows him on his chair.
            for (float t = 0; t < 20 && !visit.Possible; t += Time.deltaTime) yield return null;
            day.time = 0.8f;
            visit.Begin(false, 60);
            for (float t = 0; t < 40 && !visit.Seated; t += Time.deltaTime) yield return null;
            Check("he also goes in by himself, and nothing opens for that", visit.Seated && house.Bare == 0 && !game.InScene);
            yield return CloseUp("house_night", house.transform.position + middle, new Vector3(-4.4f, 2.6f, -6.2f));
            game.hud.OpenHouse();
            yield return new WaitForSeconds(0.3f);
            yield return Click("visit");
            for (float t = 0; t < 5 && !game.hud.Talking; t += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(0.6f);
            Check("the button finds him there", game.hud.Talking && house.Bare == 1);
            yield return Shot("home_5_night");
            for (int i = 0; i < 2; i++) { yield return Tap(new Vector2(Screen.width * 0.5f, Screen.height * 0.6f)); yield return new WaitForSeconds(0.5f); }
            yield return Tap(new Vector2(Screen.width * 0.5f, Screen.height * 0.6f));
            for (float t = 0; t < 6 && game.InScene; t += Time.deltaTime) yield return null;
            Check("a tap ends the view", !game.InScene);
            yield return new WaitForSeconds(1.6f);
            Check("and the house is whole", house.Bare == 0);
            day.time = 0.1f;
            State.house = 3;
            State.doors = 4;
            yield return new WaitForSeconds(0.5f);
            yield return CloseUp("house_full", house.transform.position + Vector3.up * 1.9f, new Vector3(-4.8f, 3.2f, -7.0f));
            State.house = 0;
            yield return new WaitForSeconds(0.3f);
            yield return CloseUp("house_worn", house.transform.position + middle, new Vector3(-4.4f, 2.6f, -6.2f));
        }
    }
}
#endif
