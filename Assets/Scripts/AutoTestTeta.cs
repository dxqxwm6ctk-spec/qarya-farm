#if DEVELOPMENT_BUILD || STORE_SHOTS
using System.Collections;
using System.Linq;
using UnityEngine;

namespace Qarya
{
    /// <summary>Grandma: her clothes, her hands, her voice.</summary>
    public partial class AutoTest
    {
        IEnumerator Grandmother()
        {
            yield return SkipIntro();
            Grant(12, 20_000);
            day.time = 0.1f;
            var her = (Villager)game.juice.villagers[1];
            var rig = her.human;
            Check("she has bones of her own and no stick", rig && !rig.stick && rig.umbrella);
            Vector3 Before(float turn, float far, float high) => Quaternion.Euler(0, turn, 0) * her.transform.forward * far + Vector3.up * high;
            var middle = Vector3.up * 0.85f;
            yield return new WaitForSeconds(1.2f);
            yield return CloseUp("teta_1_work", her.transform.position + middle, Before(-35, 3.2f, 0.7f));
            yield return CloseUp("teta_1_work_side", her.transform.position + middle, Before(-90, 3.0f, 0.4f));
            // Hands stay before her and move while she works.
            Vector3 hand = rig.bones.First(b => b.name == "handR").position;
            float moved = 0;
            for (float t = 0; t < 1.5f; t += Time.deltaTime) { yield return null; moved = Mathf.Max(moved, Vector3.Distance(hand, rig.bones.First(b => b.name == "handR").position)); }
            Check($"her hands are busy: {moved * 100:0} cm", !her.AtWork || moved > 0.03f);
            yield return LookAt(her.transform.position);
            yield return Shot("teta_2_play");
            yield return Tap(Over(her.transform, 0.9f));
            float gape = 0;
            for (float t = 0; t < 1.2f; t += Time.deltaTime) { yield return null; gape = Mathf.Max(gape, rig.Gape); }
            Check("no dirty shade on her face", game.rig.contact && !game.rig.contact.isActive);
            Check($"a tap makes her speak, her mouth opens {gape:0.00}", game.hud.Talking && game.hud.Line.who == "teta" && rig.talker.Speaking && gape > 0.15f);
            yield return Shot("teta_3_talk");
            yield return CloseUp("teta_3_face", rig.HeadPosition + Vector3.up * 0.03f, Before(-12, 1.15f, 0.1f));
            yield return Tap(new Vector2(Screen.width * 0.5f, Screen.height * 0.6f));
            yield return new WaitForSeconds(0.4f);
            for (int i = 0; i < 4 && game.hud.Talking; i++) { yield return Tap(new Vector2(Screen.width * 0.5f, Screen.height * 0.6f)); yield return new WaitForSeconds(0.4f); }
            for (float t = 0; t < 25 && !her.Walking; t += Time.deltaTime) yield return null;
            Check("she walks", her.Walking);
            yield return new WaitForSeconds(0.6f);
            yield return CloseUp("teta_4_walk", her.transform.position + middle, Before(-40, 3.0f, 0.5f));
            yield return CloseUp("teta_4_walk_back", her.transform.position + middle, Before(150, 3.0f, 0.6f));
            for (float t = 0; t < 14 && her.Walking; t += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(1.3f);
            yield return CloseUp("teta_5_wave", her.transform.position + middle, Before(-20, 3.0f, 0.5f));
            her.Cheer();
            yield return new WaitForSeconds(0.7f);
            yield return CloseUp("teta_6_glad", her.transform.position + middle, Before(-20, 2.6f, 0.5f));
        }
    }
}
#endif
