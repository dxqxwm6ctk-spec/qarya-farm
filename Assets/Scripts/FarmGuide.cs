using System.Linq;
using UnityEngine;

namespace Qarya
{
    /// <summary>Points at the next thing to do: always in the first minutes, later when the goal is tapped.</summary>
    public partial class FarmGame
    {
        float pointUntil;

        void ShowGoal()
        {
            var goal = Farm.Goal;
            if (goal == null) return;
            hud.ClosePanel();
            if (Place(goal.focus) is { } at) rig.LookAt(at);
            pointUntil = Time.time + 5;
        }

        /// <summary>The place in the world a goal is about.</summary>
        Vector3? Place(string focus)
        {
            if (focus is "plot" or "manure" || focus.StartsWith("seeds:")) return plots[0].transform.position;
            if (focus == "orders") return board.transform.position;
            if (focus == "well") return well.transform.position;
            if (focus == "bus") return bus.transform.position;
            var land = lands.FirstOrDefault(l => config.lands[l.spot.index].id == focus);
            if (land) return land.transform.position;
            var shop = workshops.FirstOrDefault(w => config.workshops[w.spot.index].id == focus);
            if (shop) return shop.transform.position;
            var kind = trees.Where(t => config.trees[t.spot.index].itemId == focus).ToArray();
            if (focus == "house") return house.transform.position;
            var ruin = places.FirstOrDefault(p => config.places[p.spot.index].id == focus);
            if (ruin) return ruin.transform.position;
            var tree = kind.FirstOrDefault(t => Farm.TreeStatus(t.spot.index) is SiteStatus.Ready or SiteStatus.ForSale) ?? kind.FirstOrDefault();
            return tree ? tree.transform.position : null;
        }

        void Guide()
        {
            var goal = Farm.Goal;
            // Grandfather walks along: he waits at home for the opening, goes to the edge of the field, then to the order board.
            jiddo.called = hud.Guiding;
            jiddo.speed = jiddo.called ? 1.3f : 0.75f;
            if (jiddo.called) jiddo.reach = rig.InIntro ? 0 : goal.focus == "orders" ? jiddo.errand.Length : 3;
            if (goal == null || rig.InIntro || (!hud.Guiding && Time.time > pointUntil)) { hud.Point(null); return; }
            if (InScene || yard.Open) { hud.Point(null); return; }
            if (hud.PanelOpen)
            {
                int ready = Enumerable.Range(0, Farm.State.orders.Count).FirstOrDefault(Farm.CanDeliver);
                if (goal.focus != "orders" || !hud.PointAt($"deliver-{ready}")) hud.Point(null);
                return;
            }
            switch (goal.focus)
            {
                case "": if (!hud.PointAt("decorate")) hud.Point(null); break;
                case "plot": PointAtPlot(goal.id == "harvest"); break;
                case { } f when f.StartsWith("seeds:"):
                    if (hud.Seed == f[6..]) PointAtPlot(false);
                    else if (!hud.PointAt("seed-" + f[6..])) hud.Point(null);
                    break;
                case "well" when Farm.State.water > 0:
                    var dry = plots.FirstOrDefault(p => Farm.Status(p.index) == PlotStatus.Growing && !Farm.State.plots[p.index].watered);
                    if (dry) hud.Point(OnScreen(dry.transform.position + Vector3.up * 0.3f)); else PointAtPlot(false);
                    break;
                case "manure":
                    if (Farm.State.manure == 0) hud.Point(Place("coop") is { } coop ? OnScreen(coop + Vector3.up) : null);
                    else if (!hud.Spreading) hud.PointAt("manure");
                    else if (plots.FirstOrDefault(p => Farm.Status(p.index) == PlotStatus.Growing && !Farm.State.plots[p.index].rich) is { } poor) hud.Point(OnScreen(poor.transform.position + Vector3.up * 0.3f));
                    else PointAtPlot(false);
                    break;
                case "orders":
                    if (Enumerable.Range(0, Farm.State.orders.Count).Any(Farm.CanDeliver)) hud.PointAt("orders");
                    else PointAtPlot(true);
                    break;
                default: hud.Point(Place(goal.focus) is { } at ? OnScreen(at + Vector3.up) : null); break;
            }
        }

        void PointAtPlot(bool ripeFirst)
        {
            var plot = ripeFirst ? plots.FirstOrDefault(p => Farm.Status(p.index) == PlotStatus.Ripe) : null;
            plot ??= plots.FirstOrDefault(p => Farm.Status(p.index) == PlotStatus.Empty);
            hud.Point(plot ? OnScreen(plot.transform.position + Vector3.up * 0.3f) : null);
        }
    }
}
