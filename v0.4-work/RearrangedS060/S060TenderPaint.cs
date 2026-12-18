#if B99_S060_ARTICULATED
using System;
using System.Collections;
using System.Linq;
using DV.Customization.Paint;
using HarmonyLib;
using UnityEngine;

namespace RearrangedS060
{
    internal static class S060TenderPaint
    {
        private const string Body = "LocoS060Green_Body";
        private static bool matching, reported;

        internal static void Register(Harmony harmony)
        {
            harmony.CreateClassProcessor(typeof(CoupledPair)).Patch();
            harmony.CreateClassProcessor(typeof(ExteriorPaintChange)).Patch();
        }

        internal static void Match(TrainCar loco)
        {
            if (matching || loco == null) return;
            var rear = loco.rearCoupler;
            var front = rear?.coupledTo;
            var tender = front?.train;
            if (tender == null || front.coupledTo != rear || front != tender.frontCoupler ||
                !S060TenderIdentity.PaintPair(loco.carLivery?.id, tender.carLivery?.id)) return;
            var theme = loco.PaintExterior?.CurrentTheme;
            if (theme == null) return;
            matching = true;
            try
            {
                bool refresh = EnsureBodySet(loco, tender);
                // Skin Manager 4.4.1 intercepts UpdateTheme even for stock
                // themes. Resolve the same theme on the locomotive first,
                // before the tender's non-themeable prefab can downgrade it.
                if (theme.GetType().FullName != "SkinManagerMod.CustomPaintTheme" &&
                    UnityModManagerNet.UnityModManager.FindMod("SkinManagerMod")?.Active == true)
                {
                    var provider = AccessTools.TypeByName("SkinManagerMod.SkinProvider");
                    var args = new object[] { theme.name, null };
                    if (provider != null && (bool)provider.GetMethod("TryGetTheme").Invoke(null, args))
                        theme = (PaintTheme)args[1];
                }
                if (theme.GetType().FullName == "SkinManagerMod.CustomPaintTheme")
                    ApplySkin(loco, tender, theme, refresh);
                else if (tender.PaintExterior.CurrentTheme != theme)
                    tender.PaintExterior.CurrentTheme = theme;
                else if (refresh) tender.PaintExterior.UpdateTheme();
            }
            catch (Exception e)
            {
                if (reported) return;
                reported = true;
                Main.Logger?.Warning("S060 tender paint: " + e.GetBaseException().Message);
            }
            finally { matching = false; }
        }

        private static bool EnsureBodySet(TrainCar loco, TrainCar tender)
        {
            // Skin Manager can create an exterior component with empty sets at spawn.
            var paint = tender.PaintExterior;
            var sets = paint?.sets ?? Array.Empty<TrainCarPaint.MaterialSet>();
            if (sets.Any(s => s.OriginalMaterial?.name == Body && s.renderers.Length != 0)) return false;
            var slots = tender.GetComponentsInChildren<MeshRenderer>(true)
                .SelectMany(r => r.sharedMaterials.Select((m,i) => (material:m, slot:new TrainCarPaint.RendererMaterialReplacement(r,i))))
                .Where(p => p.material != null && (p.material.name == Body || p.material.name == Body + " (Instance)"))
                .ToArray();
            if (slots.Length == 0) throw new InvalidOperationException("No S060 body material slots on tender.");
            var original = loco.PaintExterior.sets?.Select(s => s.OriginalMaterial).FirstOrDefault(m => m != null && m.name == Body);
            var body = new TrainCarPaint.MaterialSet
            {
                originalMaterial = original ?? slots[0].material,
                renderers = slots.Select(p => p.slot).ToArray()
            };
            if (paint == null) tender.PaintExterior = paint = tender.gameObject.AddComponent<TrainCarPaint>();
            paint.sets = sets.Concat(new[] { body }).ToArray();
            return true;
        }

        // Optional Skin Manager. Its custom theme applies textures by livery ID.
        private static void ApplySkin(TrainCar loco, TrainCar tender, PaintTheme theme, bool refresh)
        {
            var custom = theme.GetType();
            Type Api(string name) => custom.Assembly.GetType("SkinManagerMod." + name, true);
            string id = S060TenderIdentity.Livery;
            // SupportsVehicle can also mean a CCL substitution without a skin.
            var entries = (IDictionary)AccessTools.Field(custom, "_skins").GetValue(theme);
            if (!entries.Contains(id))
            {
                var source = entries[loco.carLivery.id];
                var skin = Api("Skin");
                var basis = source == null
                    ? Api("SkinProvider").GetMethod("GetThemeTypeByName").Invoke(null, new object[] { theme.name })
                    : skin.GetField("BaseTheme").GetValue(source);
                var factory = theme.IsStrippedSurface || basis.ToString() == "Primer" ? "Primer" : "Default";
                var copy = skin.GetMethod(factory).Invoke(null, new[] { id, basis });
                if (source != null)
                {
                    var field = skin.GetField("SkinTextures");
                    var list = (IList)field.GetValue(copy);
                    foreach (object texture in (IList)field.GetValue(source)) list.Add(texture);
                }
                custom.GetMethod("AddSkin").Invoke(theme, new[] { copy });
                refresh = true;
            }
            if (tender.PaintExterior.CurrentTheme != theme)
            {
                var area = Api("PaintArea");
                Api("SkinManager").GetMethod("ApplySkin", new[] { typeof(TrainCar), custom, area })
                    .Invoke(null, new object[] { tender, theme, Enum.Parse(area, "Exterior") });
            }
            else if (refresh) tender.PaintExterior.UpdateTheme();
        }

        [HarmonyPatch(typeof(Coupler), nameof(Coupler.CoupleTo))]
        private static class CoupledPair
        {
            private static void Postfix(Coupler __instance, Coupler other, TrainCar __result)
            {
                if (__result == null) return;
                if (other.train?.carLivery?.id == S060TenderIdentity.Livery) Match(__instance.train);
                else if (__instance.train?.carLivery?.id == S060TenderIdentity.Livery) Match(other.train);
            }
        }

        [HarmonyPatch(typeof(TrainCarPaint), nameof(TrainCarPaint.CurrentTheme), MethodType.Setter)]
        private static class ExteriorPaintChange
        {
            private static void Postfix(TrainCarPaint __instance)
            {
                if (matching) return;
                var car = __instance.GetComponent<TrainCar>();
                if (car == null || car.PaintExterior != __instance) return;
                Match(car.carLivery?.id == S060TenderIdentity.Livery ? car.frontCoupler?.coupledTo?.train : car);
            }
        }
    }
}
#endif
