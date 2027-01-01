#if B99_S060_FUNCTIONAL
using System;
using UnityEngine;
using UnityModManagerNet;

namespace RearrangedS060
{
    public sealed class S060Settings : UnityModManager.ModSettings
    {
        public float driverScale = 1f; // legacy XML only; release geometry ignores this tuning value
        public bool spawnRandom = false;
        public bool spawn060 = true;
        public bool spawn040 = true;
        public bool spawn080 = false;
        public bool spawn0100 = false;
        public bool spawn062 = false;
        public bool spawnMeyer = false;
        public bool spawnDockside = false;
        public bool spawn060Short = false;
        public bool spawnShay = false;
        public bool spawnDryope = false;
        public bool spawnFairlie = false;
        public bool spawnSaxon = false;
        public bool spawnTender = false;
        public bool powerBoost = false;
        // Runtime hook (S060PowerBoost.RefreshAll); kept out of this file so tests compile it alone.
        internal static Action PowerBoostChanged;

        public override void Save(UnityModManager.ModEntry entry) => Save(this, entry);

        internal float ValidScale => S060Selection.IsValidScale(driverScale) ? driverScale : 1f;

        internal S060Selection PickInitial(System.Random random)
            => S060Selection.PickInitial(spawnRandom, spawn060, spawn040, spawn080, 1f, random, spawn062, spawnMeyer, spawnDockside, spawn0100,
                spawn060Short, spawnShay, spawnDryope, spawnFairlie, spawnSaxon, spawnTender);

        internal void Draw()
        {
            bool pool = spawnRandom;
            spawnRandom = GUILayout.Toggle(spawnRandom, "Random arrangements for newly spawned S060s");
            if (pool) DrawPool();
            GUILayout.Space(8);
            bool boost = GUILayout.Toggle(powerBoost, "Power boost for rearranged S060s");
            GUILayout.Label("20% more steam flow, a bigger fire and 2.8 bar more boiler pressure. A damaged boiler explodes sooner.");
            if (boost != powerBoost) { powerBoost = boost; PowerBoostChanged?.Invoke(); }
        }

        private void DrawPool()
        {
            bool empty = !spawn060 && !spawn040 && !spawn080 && !spawn0100 && !spawn062 && !spawnMeyer && !spawnDockside &&
                !spawn060Short && !spawnShay && !spawnDryope && !spawnFairlie && !spawnSaxon && !spawnTender;
            GUILayout.Label(empty ? "Choose from (none ticked: new S060s stay stock):" : "Choose from:");
            using (new GUILayout.HorizontalScope())
            {
                spawn060 = GUILayout.Toggle(spawn060, "0-6-0 (stock)");
                spawn060Short = GUILayout.Toggle(spawn060Short, "0-6-0 Short Wheelbase");
#if B99_S060_ARTICULATED
                spawnTender = GUILayout.Toggle(spawnTender, "0-6-0 Tender");
#endif
                spawn040 = GUILayout.Toggle(spawn040, "0-4-0");
                spawn062 = GUILayout.Toggle(spawn062, "0-6-2");
                spawn080 = GUILayout.Toggle(spawn080, "0-8-0");
                spawn0100 = GUILayout.Toggle(spawn0100, "0-10-0");
            }
#if B99_S060_ARTICULATED
            using (new GUILayout.HorizontalScope())
            {
                spawnMeyer = GUILayout.Toggle(spawnMeyer, "Meyer");
                spawnDockside = GUILayout.Toggle(spawnDockside, "Franklin Dockside");
                spawnFairlie = GUILayout.Toggle(spawnFairlie, "Double Fairlie");
                spawnSaxon = GUILayout.Toggle(spawnSaxon, "Saxon XV HTV");
                spawnShay = GUILayout.Toggle(spawnShay, "Shay");
                spawnDryope = GUILayout.Toggle(spawnDryope, "Dryope");
            }
#endif
            GUILayout.Label("Saved, garage and museum locomotives are not changed. One that does not fit where it spawns stays stock.");
        }
    }
}
#endif
