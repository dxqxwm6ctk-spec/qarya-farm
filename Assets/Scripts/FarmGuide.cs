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
            if (focus is "plot" or "seeds") return plots[0].transform.position;
            if (focus == "orders") return board.transform.position;
            var shop = workshops.FirstOrDefault(w => config.workshops[w.spot.index].id == focus);
            if (shop) return shop.transform.position;
            var kind = trees.Where(t => config.trees[t.spot.index].itemId == focus).ToArray();
            var tree = kind.FirstOrDefault(t => Farm.TreeStatus(t.spot.index) is SiteStatus.Ready or SiteStatus.ForSale) ?? kind.FirstOrDefault();
            return tree ? tree.transform.position : null;
        }

        void Guide()
        {
            var goal = Farm.Goal;
            if (goal == null || rig.InIntro || (!hud.Guiding && Time.time > pointUntil)) { hud.Point(null); return; }
            if (hud.PanelOpen)
            {
                int ready = Enumerable.Range(0, Farm.State.orders.Count).FirstOrDefault(Farm.CanDeliver);
                if (goal.focus != "orders" || !hud.PointAt($"deliver-{ready}")) hud.Point(null);
                return;
            }
            switch (goal.focus)
            {
                case "plot": PointAtPlot(goal.id == "harvest"); break;
                case "seeds" when hud.Seed != "tomato": if (!hud.PointAt("seed-tomato")) hud.Point(null); break;
                case "seeds": PointAtPlot(false); break;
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
