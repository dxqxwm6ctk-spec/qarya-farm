#if DEVELOPMENT_BUILD || STORE_SHOTS
using System.Collections;
using System.Linq;
using UnityEngine;

namespace Qarya
{
    /// <summary>Grandpa on the donkey.</summary>
    public partial class AutoTest
    {
        /// <summary>The button in the donkey's window, getting on, the talk, the round, getting off, and the donkey's way home.</summary>
        IEnumerator Riding()
        {
            yield return SkipIntro();
            Grant(12, 20_000);
            Shop("press").Data.owned = true;
            State.donkeyName = "أبو صابر";
            day.time = 0.1f;
            var press = (PressView)View("press");
            var ride = game.ride;
            var beast = press.beast;
            for (float t = 0; t < 25 && (press.Harnessed || Vector3.Distance(beast.position, press.pasture) > 0.9f); t += Time.deltaTime) yield return null;
            var man = ride.Man;
            Check("grandpa has bones and the donkey is free", man && ride.Possible);
            yield return LookAt(beast.position);
            yield return Tap(Over(beast, 0.9f));
            yield return Tap(new Vector2(Screen.width * 0.5f, Screen.height * 0.6f));
            yield return new WaitForSeconds(0.5f);
            yield return Shot("ride_0_window");
            yield return Click("ride");
            Check("the button closes the window and calls him", !game.hud.PanelOpen && game.InScene);
            for (float t = 0; t < 3 && ride.part != DonkeyRide.Part.Meet; t += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(1.2f);
            yield return Shot("ride_1_comes");
            float waited = 0;
            for (; waited < 10 && ride.part != DonkeyRide.Part.Up; waited += Time.deltaTime) yield return null;
            Check($"he is beside the donkey after {waited:0.0} s", ride.part == DonkeyRide.Part.Up);
            var shots = new[] { 0.12f, 0.3f, 0.42f, 0.52f, 0.64f, 0.8f, 0.97f };
            int next = 0;
            for (float t = 0; t < 8 && !man.Seated; t += Time.deltaTime)
            {
                if (next < shots.Length && man.Riding >= shots[next])
                {
                    yield return new WaitForEndOfFrame();
                    ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, $"ride_2_on_{next++}.png"));
                }
                yield return null;
            }
            Vector3 Seat() => Quaternion.Inverse(Quaternion.Euler(0, beast.eulerAngles.y, 0)) * (man.bones[0].position - beast.position);
            Check($"he sits on its back at {Seat():0.00}", man.Seated && Mathf.Abs(Seat().x) < 0.05f && Seat().y > 1.05f && Seat().y < 1.2f);
            for (float t = 0; t < 3 && !game.hud.Talking; t += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(0.6f);
            Check("he has something to say", game.hud.Talking && game.hud.Line.who == "jiddo" && man.talker.Speaking);
            yield return Shot("ride_3_talk");
            yield return Tap(new Vector2(Screen.width * 0.5f, Screen.height * 0.6f));
            yield return new WaitForSeconds(0.6f);
            Check("and the donkey answers", game.hud.Talking && game.hud.Line.who == "donkey" && press.rig.Speaking);
            yield return Shot("ride_4_answer");
            Check("nobody sets off before that", Vector3.Distance(beast.position, ride.way[0]) < 0.05f);
            yield return Tap(new Vector2(Screen.width * 0.5f, Screen.height * 0.6f));

            // The round: smooth, never faster than a walk, and always with him on its back.
            float far = 0, leap = 0, spin = 0, slip = 0, low = 9;
            var was = beast.position;
            float yaw = beast.eulerAngles.y, clock = 0;
            next = 0;
            var stops = new[] { 0.03f, 0.08f, 0.13f, 0.18f, 0.35f, 0.5f, 0.62f, 0.8f, 0.97f };
            bool tapped = false;
            for (; clock < 70 && ride.part is DonkeyRide.Part.Up or DonkeyRide.Part.Ride; clock += Time.deltaTime)
            {
                yield return null;
                float dt = Mathf.Max(Time.deltaTime, 0.001f), step = Vector3.Distance(was, beast.position);
                far += step;
                leap = Mathf.Max(leap, step / dt);
                spin = Mathf.Max(spin, Mathf.Abs(Mathf.DeltaAngle(yaw, beast.eulerAngles.y)) / dt);
                was = beast.position;
                yaw = beast.eulerAngles.y;
                if (man.Seated) { slip = Mathf.Max(slip, Mathf.Abs(Seat().x)); low = Mathf.Min(low, Seat().y); }
                if (next < stops.Length && ride.Done >= stops[next])
                {
                    yield return new WaitForEndOfFrame();
                    ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, $"ride_5_way_{next++}.png"));
                }
                if (tapped || ride.Done < 0.88f) continue;
                // A tap on him: they stop, he says something, they go on.
                tapped = true;
                Check($"the view goes along with them, {Vector3.Distance(game.rig.Centre, beast.position):0.0} m off", Vector3.Distance(game.rig.Centre, beast.position) < 1.5f);
                yield return Tap(Over(beast, 1.75f));
                yield return new WaitForSeconds(1.2f);
                var stood = beast.position;
                Check("a tap finds him in the saddle", game.hud.Talking && game.hud.Line.who == "jiddo");
                yield return Shot("ride_6_says");
                Check("they stand while he speaks", Vector3.Distance(stood, beast.position) < 0.02f);
                yield return Tap(new Vector2(Screen.width * 0.5f, Screen.height * 0.6f));
                for (float t = 0; t < 3 && game.rig.InMoment; t += Time.deltaTime) yield return null;
                was = beast.position;
                yaw = beast.eulerAngles.y;
            }
            Check($"they went round, {far:0} m in {clock:0} s", far > 25 && ride.part == DonkeyRide.Part.Down);
            Check($"never faster than {leap:0.0} m/s, never turned faster than {spin:0} degrees/s", leap < 1.7f && spin < 130);
            Check($"he never slid by more than {slip * 100:0} cm and sat at least {low:0.00} m high", slip < 0.08f && low > 1.0f);
            next = 0;
            var offs = new[] { 0.8f, 0.6f, 0.45f, 0.25f, 0.08f };
            for (float t = 0; t < 8 && man.Donkey; t += Time.deltaTime)
            {
                if (next < offs.Length && man.Riding <= offs[next])
                {
                    yield return new WaitForEndOfFrame();
                    ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, $"ride_7_off_{next++}.png"));
                }
                yield return null;
            }
            Check("he stands on the ground in front of the house", !man.Donkey && ride.rider.transform.position.y < 0.05f && Vector3.Distance(ride.rider.transform.position, ride.home[0]) < 0.8f);
            var left = ride.rider.transform.position;
            float back = 0;
            for (; back < 40 && ride.part != DonkeyRide.Part.None; back += Time.deltaTime) yield return null;
            Check($"the donkey is home after {back:0} s", ride.part == DonkeyRide.Part.None && Vector3.Distance(beast.position, press.pasture) < 1.2f);
            Check("and he went on with his day", Vector3.Distance(left, ride.rider.transform.position) > 0.5f);
            Check("everything is as before", !press.Lent && !game.InScene && ride.Possible);
        }
    }
}
#endif
