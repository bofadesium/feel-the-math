using System.Collections.Generic;
using UnityEngine;

namespace FeelTheMath.Core
{
    /// <summary>
    /// Marks a keyboard that is too small for fingers when the whole board is on the screen. While it is there, the phone
    /// version has a button that fills the picture with it.
    /// </summary>
    public sealed class PhoneCloseUp : MonoBehaviour
    {
        /// <summary>The keyboard and what is typed, in this object's x and y (metres).</summary>
        public Rect Area;
        /// <summary>Come closer without being asked: whoever chose this wants to type.</summary>
        public bool AtOnce;

        private static readonly List<PhoneCloseUp> All = new List<PhoneCloseUp>();

        private bool _taken;

        private void OnEnable() => All.Add(this);
        private void OnDisable() { All.Remove(this); _taken = false; }

        /// <summary>True once each time a keyboard opens that wants to be close at once.</summary>
        public bool TakeWish()
        {
            bool wish = AtOnce && !_taken;
            _taken = true;
            return wish;
        }

        /// <summary>Marks the keyboard under <paramref name="root"/>; does nothing in the headset.</summary>
        public static PhoneCloseUp Mark(Transform root, Rect area, bool atOnce = false)
        {
            if (!PhoneMode.On) return null;
            var mark = root.gameObject.AddComponent<PhoneCloseUp>();
            mark.Area = area;
            mark.AtOnce = atOnce;
            return mark;
        }

        /// <summary>The newest keyboard on the screen that is not part of <paramref name="not"/>, or null.</summary>
        public static PhoneCloseUp Current(Transform not)
        {
            for (int i = All.Count - 1; i >= 0; i--)
                if (All[i] != null && (not == null || !All[i].transform.IsChildOf(not))) return All[i];
            return null;
        }
    }
}
