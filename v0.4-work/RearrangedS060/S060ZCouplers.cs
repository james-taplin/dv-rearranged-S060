#if B99_S060_ARTICULATED
using System;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace RearrangedS060
{
    // Compatibility with the ZCouplers 2.4.2 hierarchy and gadget follower.
    // The other mod retains ownership of the socket, hook and gadget objects.
    internal static class S060ZCouplers
    {
        private const BindingFlags PrivateInstance = BindingFlags.NonPublic | BindingFlags.Instance;
        private static readonly Lazy<Contract> Api = new Lazy<Contract>(FindContract);
        internal static bool Available => Api.Value != null;

        private sealed class Contract
        {
            internal Func<ChainCouplerInteraction, Transform> GetPivot;
            internal Type Follower;
            internal FieldInfo VanillaPosition, AtVanillaPose;
        }

        private static Contract FindContract()
        {
            try
            {
                var assembly = AppDomain.CurrentDomain.GetAssemblies()
                    .FirstOrDefault(a => a.GetName().Name == "ZCouplers");
                if (assembly == null) return null;

                var manager = assembly.GetType("DvMod.ZCouplers.Visuals.HookManager");
                var follower = assembly.GetType("DvMod.ZCouplers.Visuals.GadgetAnchorFollower");
                var getPivot = manager?.GetMethod("GetPivot", new[] { typeof(ChainCouplerInteraction) });
                var position = follower?.GetField("vanillaLocalPosition", PrivateInstance);
                var atVanilla = follower?.GetField("atVanillaPose", PrivateInstance);
                if (getPivot?.ReturnType != typeof(Transform) || !getPivot.IsStatic ||
                    position?.FieldType != typeof(Vector3) || atVanilla?.FieldType != typeof(bool) ||
                    !typeof(Component).IsAssignableFrom(follower))
                {
                    Main.Logger?.Warning("ZCouplers hook and gadget layout is unrecognized. S060 compatibility is inactive.");
                    return null;
                }
                return new Contract
                {
                    GetPivot = (Func<ChainCouplerInteraction, Transform>)getPivot.CreateDelegate(
                        typeof(Func<ChainCouplerInteraction, Transform>)),
                    Follower = follower, VanillaPosition = position, AtVanillaPose = atVanilla
                };
            }
            catch (Exception ex)
            {
                Main.Logger?.LogException("Could not bind optional ZCouplers compatibility", ex);
                return null;
            }
        }

        internal static IDisposable Follow(Coupler coupler, bool plateMoves = false)
        {
            if (!Available || coupler == null) return null;
            try { return new CouplingMove(coupler, plateMoves); }
            catch (Exception ex)
            {
                Main.Logger?.LogException("Could not capture ZCouplers coupling geometry", ex);
                return null;
            }
        }

        internal static IDisposable FollowPlate(Transform plate)
        {
            if (plate == null || !Available) return null;
            return new SocketMove(plate);
        }

        private sealed class SocketMove : IDisposable
        {
            private readonly Transform plate, socket;
            private readonly Vector3 offset;

            internal SocketMove(Transform plate)
            {
                this.plate = plate;
                if (plate == null) return;
                // 2.4.2 parents the socket beside its source plate. A late
                // socket is already created using the plate's current pose.
                socket = plate.parent.Find(plate.name == "HookPlate_R" ? "ZC_Socket_R" : "ZC_Socket_F");
                if (socket != null) offset = socket.localPosition - plate.localPosition;
            }

            public void Dispose()
            {
                if (plate == null || socket == null) return;
                socket.localPosition = plate.localPosition + offset;
                // Leave the socket's active state, rotation and scale to ZCouplers.
                plate.gameObject.SetActive(false);
            }
        }

        private sealed class CouplingMove : IDisposable
        {
            private readonly Coupler coupler;
            private readonly Transform interior, chain, snap;
            private readonly Component follower;
            private readonly SocketMove socket;
            private readonly Vector3 originalChain, originalSnap;

            internal CouplingMove(Coupler coupler, bool plateMoves)
            {
                this.coupler = coupler;
                interior = coupler.train?.interior;
                var visual = coupler.visualCoupler;
                chain = visual?.chain;
                snap = visual?.couplerSnapPoint?.transform;
                if (chain != null) originalChain = chain.position;
                if (snap != null)
                {
                    originalSnap = snap.position;
                    follower = snap.GetComponent(Api.Value.Follower);
                }
                if (plateMoves && coupler.train != null)
                    socket = new SocketMove(coupler.train.transform.Find(
                        coupler.isFrontCoupler ? "[buffers]/HookPlate_F" : "[buffers]/HookPlate_R"));
            }

            public void Dispose()
            {
                try
                {
                    socket?.Dispose();
                    if (coupler == null || interior == null) return;
                    var script = chain != null ? chain.GetComponent<ChainCouplerInteraction>() : null;
                    var pivot = Api.Value.GetPivot(script);
                    // ZCouplers can retain the named interior pivot during a
                    // rebind. Its public lookup only covers registered chains.
                    if (pivot == null)
                        pivot = interior.Find(coupler.isFrontCoupler ? "ZCouplers pivot front" : "ZCouplers pivot rear");
                    var hookShift = Vector3.zero;
                    if (pivot != null)
                    {
                        var position = coupler.transform.TransformPoint(new Vector3(0f, -.067f, -1f));
                        hookShift = position - pivot.position;
                        pivot.position = position;
                    }
                    if (chain == null || snap == null) return;
                    var chainShift = chain.position - originalChain;
                    if (follower == null)
                    {
                        // Native initialization makes the snap a sibling of
                        // the chain. A later ZCouplers attach captures this pose.
                        snap.position = originalSnap + chainShift;
                        return;
                    }
                    var baseline = (Vector3)Api.Value.VanillaPosition.GetValue(follower) +
                        interior.InverseTransformVector(chainShift);
                    Api.Value.VanillaPosition.SetValue(follower, baseline);
                    snap.position = (bool)Api.Value.AtVanillaPose.GetValue(follower)
                        ? interior.TransformPoint(baseline) : originalSnap + hookShift;
                }
                catch (Exception ex)
                {
                    Main.Logger?.LogException("Could not update ZCouplers coupling geometry", ex);
                }
            }
        }
    }
}
#endif
