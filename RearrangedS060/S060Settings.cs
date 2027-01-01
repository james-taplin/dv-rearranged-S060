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
            GUILayout.Label("Each arrangement uses its fitted wheel size. RESTORE STOCK returns the original 0-6-0.");
            GUILayout.Label("0-6-0 Short Wheelbase and 0-8-0 share 1.14 m drivers; stock 0-6-0 retains 1.42 m drivers.");
            GUILayout.Label("Gauge and cylinder size stay stock; cylinders, pipe connections and steam outlets follow the gear's movement. Brake parts that would not fit are hidden.");
            GUILayout.Label("The 0-8-0 rear axle stays at the stock rear-driver station.");
            GUILayout.Space(8);
            spawnRandom = GUILayout.Toggle(spawnRandom, "Random arrangements for newly spawned S060s");
            GUILayout.Label("Random spawn pool (existing saved locomotives keep their selection)");
            using (new GUILayout.HorizontalScope())
            {
                spawn060 = GUILayout.Toggle(spawn060, "0-6-0 (stock)");
                spawn060Short = GUILayout.Toggle(spawn060Short, "0-6-0 Short Wheelbase");
                spawn040 = GUILayout.Toggle(spawn040, "0-4-0");
                spawn080 = GUILayout.Toggle(spawn080, "0-8-0 (experimental)");
                spawn0100 = GUILayout.Toggle(spawn0100, "0-10-0 Tank (experimental; 1 m drivers)");
                spawn062 = GUILayout.Toggle(spawn062, "0-6-2 (experimental; stock drivers)");
            }
#if B99_S060_ARTICULATED
            using (new GUILayout.HorizontalScope())
            {
                spawnMeyer = GUILayout.Toggle(spawnMeyer, "Meyer compound");
                spawnDockside = GUILayout.Toggle(spawnDockside, "Franklin Dockside");
                spawnFairlie = GUILayout.Toggle(spawnFairlie, "Double Fairlie");
                spawnSaxon = GUILayout.Toggle(spawnSaxon, "Saxon XV HTV");
            }
            using (new GUILayout.HorizontalScope())
            {
                spawnShay = GUILayout.Toggle(spawnShay, "Shay");
                spawnDryope = GUILayout.Toggle(spawnDryope, "Dryope geared");
                spawnTender = GUILayout.Toggle(spawnTender, "0-6-0 Tender (spawns with its tender)");
            }
            GUILayout.Label("A locomotive stays stock if its random arrangement does not fit where it spawned. Garage and museum locomotives are never randomized.");
#endif
            GUILayout.Space(8);
            bool boost = GUILayout.Toggle(powerBoost, "Power boost for converted arrangements (+2.8 bar safety valve, firebox and steam flow x1.2)");
            GUILayout.Label("The stock 0-6-0 is never boosted. A boosted boiler at working pressure explodes below about 40% body health instead of about 20%. In multiplayer the host's setting decides.");
            if (boost != powerBoost) { powerBoost = boost; PowerBoostChanged?.Invoke(); }
            if (!spawn060 && !spawn040 && !spawn080 && !spawn0100 && !spawn062 && !spawnMeyer && !spawnDockside &&
                !spawn060Short && !spawnShay && !spawnDryope && !spawnFairlie && !spawnSaxon && !spawnTender) GUILayout.Label("Empty pool: new locomotives remain stock.");
        }
    }
}
#endif
