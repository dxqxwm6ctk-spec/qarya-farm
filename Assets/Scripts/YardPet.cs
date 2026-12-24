using UnityEngine;

namespace Qarya
{
    /// <summary>The dog greets everybody who arrives.</summary>
    public class YardPet : MonoBehaviour
    {
        public Animal animal;
        public Transform tail, greet;
        public CustomerLine line;
        public AudioClip bark;
        int there;
        float busy;

        public void Refresh(FarmLogic farm)
        {
            bool here = farm.State.level >= farm.Config.dogLevel;
            if (animal.gameObject.activeSelf != here) animal.gameObject.SetActive(here);
            if (!here) return;
            int now = 0;
            for (int i = 0; i < line.places.Length; i++) if (line.At(i) is { } who && who.Here) now |= 1 << i;
            if ((now & ~there) != 0 && Time.timeSinceLevelLoad > 3) { busy = 3; Bark(); }
            there = now;
            busy -= Time.deltaTime;
            animal.Go(busy > 0 ? greet : null, true);
            tail.localRotation = Quaternion.Euler(0, Mathf.Sin(Time.time * (busy > 0 ? 22 : 9)) * (busy > 0 ? 38 : 20), 0);
        }

        public void Bark()
        {
            animal.Hop();
            SoundSpot.Once(bark, animal.transform.position, 0.5f);
        }
    }
}
