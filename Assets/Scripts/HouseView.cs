using UnityEngine;

namespace Qarya
{
    /// <summary>The family house: grows in steps and wears the chosen door colour.</summary>
    public class HouseView : MonoBehaviour
    {
        [Tooltip("The same house, once for every colour.")] public GameObject[] colours;
        public GameObject worn;
        public GameObject[] parts;

        public void Refresh(FarmLogic farm)
        {
            for (int i = 0; i < colours.Length; i++) colours[i].SetActive(i == farm.State.doors);
            worn.SetActive(farm.State.house == 0);
            for (int i = 0; i < parts.Length; i++) parts[i].SetActive(farm.State.house > i);
        }
    }
}
