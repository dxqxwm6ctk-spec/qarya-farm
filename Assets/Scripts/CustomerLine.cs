using System;
using UnityEngine;

namespace Qarya
{
    /// <summary>Keeps the people at the order board in step with the orders.</summary>
    public class CustomerLine : MonoBehaviour
    {
        [Tooltip("In the order of the customers in the config.")] public Customer[] people;
        public Vector3[] road, places;
        int[] shown;
        int delivered;

        public Customer At(int slot) => shown != null && shown[slot] >= 0 ? people[shown[slot]] : null;

        public void Refresh(FarmConfig config, FarmLogic farm)
        {
            bool first = shown == null;
            if (first)
            {
                shown = new int[places.Length];
                Array.Fill(shown, -1);
                foreach (var p in people) { p.road = road; p.gameObject.SetActive(false); }
                delivered = farm.CounterOf("deliver");
            }
            bool served = farm.CounterOf("deliver") > delivered;
            delivered = farm.CounterOf("deliver");
            for (int i = 0; i < shown.Length; i++)
            {
                var name = farm.State.orders[i].customer;
                int who = Array.FindIndex(config.customers, c => c.name == name);
                if (who == shown[i]) continue;
                if (shown[i] >= 0) people[shown[i]].Leave(served);
                shown[i] = who;
                if (who < 0) continue;
                people[who].Come(places[i], first);
                people[who].GetComponent<Spot>().index = i;
            }
        }
    }
}
