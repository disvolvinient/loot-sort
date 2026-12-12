using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LootSort
{
    public sealed class TitleShowcase : MonoBehaviour
    {
        public StageTable table;
        public Image[] counter;
        public Image[] besideLogo;
        static Sprite[] selection;

        // Also reset on entering Play Mode with domain reload disabled.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSession() => selection = null;

        void Awake()
        {
            if (selection == null)
            {
                var pool = new List<Sprite>();
                foreach (var item in table.catalog)
                    if (item && item.icon && !pool.Contains(item.icon)) pool.Add(item.icon);

                // Keep decorative choices independent from board generation.
                var random = new System.Random();
                selection = new Sprite[counter.Length + besideLogo.Length];
                for (int i = 0; i < selection.Length && pool.Count > 0; i++)
                {
                    int index = random.Next(pool.Count);
                    selection[i] = pool[index];
                    pool.RemoveAt(index);
                }
            }

            int slot = 0;
            foreach (var image in counter) Assign(image, slot++);
            foreach (var image in besideLogo) Assign(image, slot++);
        }

        static void Assign(Image image, int slot)
        {
            image.sprite = slot < selection.Length ? selection[slot] : null;
            image.enabled = image.sprite != null;
        }
    }
}
