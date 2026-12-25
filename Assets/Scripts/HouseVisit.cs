using System;
using System.Linq;
using UnityEngine;

namespace Qarya
{
    /// <summary>Grandpa goes home: over the steps, through the door, sits down on his chair, and later comes out again.</summary>
    public class HouseVisit : MonoBehaviour
    {
        public enum Part { None, Come, Down, Rest, Up, Leave }

        public HouseView house;
        public Villager man;
        public Part part { get; private set; }
        /// <summary>He stays on his chair until this is false.</summary>
        [NonSerialized] public bool wait;
        [NonSerialized] public float rest;
        public bool Possible => part == Part.None && man.human && !man.called && !man.Cheering && !man.Asked && !man.human.Donkey;
        public bool Seated => part == Part.Rest;
        /// <summary>He is behind the door.</summary>
        public bool Indoors => man.transform.position.z > house.transform.position.z - 1.3f && Mathf.Abs(man.transform.position.x - house.transform.position.x) < 1.6f && man.transform.position.z < house.transform.position.z + 1.4f;

        /// <summary>near: he starts just before the steps, for when the picture was just covered.</summary>
        public void Begin(bool near, float seconds)
        {
            rest = seconds;
            float length = 0;
            for (int i = 2; i < house.way.Length; i++) length += (house.way[i] - house.way[i - 1]).magnitude;
            man.Meet(house.way, house.seatFacing, near ? length + 0.35f : -1);
            part = Part.Come;
        }

        /// <summary>Time to go.</summary>
        public void Leave() { wait = false; rest = 0; }

        void Update()
        {
            switch (part)
            {
                case Part.Come:
                    if (!man.Met) break;
                    man.human.SitDown(house.seatHigh, house.seatBack);
                    part = Part.Down;
                    break;
                case Part.Down:
                    if (man.human.Sitting >= 1) part = Part.Rest;
                    break;
                case Part.Rest:
                    rest -= Time.deltaTime;
                    if (wait || rest > 0 && !man.called) break;
                    man.human.StandUp();
                    part = Part.Up;
                    break;
                case Part.Up:
                    if (man.human.Sitting > 0) break;
                    man.Meet(house.way.Reverse().ToArray(), 180);
                    part = Part.Leave;
                    break;
                case Part.Leave:
                    if (!man.Met) break;
                    man.Part();
                    part = Part.None;
                    break;
            }
        }
    }
}
