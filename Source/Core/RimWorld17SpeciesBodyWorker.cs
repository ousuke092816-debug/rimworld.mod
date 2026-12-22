using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace Inheritance.Core
{
    // Vanilla fur inherits the hair dye. These sprites already contain the
    // species' skin and markings, just like their corresponding head textures.
    public sealed class RimWorld17SpeciesBodyNode : PawnRenderNode_Fur
    {
        public RimWorld17SpeciesBodyNode(Pawn pawn, PawnRenderNodeProperties properties, PawnRenderTree tree)
            : base(pawn, properties, tree) { }

        public override Color ColorFor(Pawn pawn)
        {
            Color color = pawn.Drawer.renderer.StatueColor ?? Color.white;
            return pawn.Drawer.renderer.CurRotDrawMode == RotDrawMode.Rotting
                ? PawnRenderUtility.GetRottenColor(color) : color;
        }
    }

    // Canonical six-species stature & build scaling attached to the Humanlike
    // root render node so body, head, hair, features, and worn apparel scale
    // together without detaching or distorting anime proportions.
    public sealed class RimWorld17SpeciesPhysiqueScale : PawnRenderSubWorker
    {
        public static float ScaleForHeadDef(string defName)
        {
            if (string.IsNullOrEmpty(defName) || !defName.StartsWith("INH_Head_", System.StringComparison.Ordinal))
                return 1f;
            if (defName.StartsWith("INH_Head_Starmound_", System.StringComparison.Ordinal)) return 1.20f;
            if (defName.StartsWith("INH_Head_Forge_", System.StringComparison.Ordinal)) return 1.14f;
            if (defName.StartsWith("INH_Head_Whitecrown_", System.StringComparison.Ordinal)) return 1.07f;
            if (defName.StartsWith("INH_Head_Irontree_", System.StringComparison.Ordinal)) return 1.00f;
            if (defName.StartsWith("INH_Head_Tidering_", System.StringComparison.Ordinal)) return 0.96f;
            if (defName.StartsWith("INH_Head_Skymark_", System.StringComparison.Ordinal)) return 0.88f;
            return 1f;
        }

        public override void TransformScale(PawnRenderNode node, PawnDrawParms parms, ref Vector3 scale)
        {
            if (parms.pawn == null) return;
            var story = parms.pawn.story;
            if (story == null || story.headType == null) return;
            float s = ScaleForHeadDef(story.headType.defName);
            if (s == 1f) return;
            // Keep portraits cleanly framed inside colonist bar boxes while
            // preserving noticeable stature differences.
            if (parms.Portrait) s = 1f + (s - 1f) * 0.45f;
            scale.x *= s;
            scale.z *= s;
        }

        public override void TransformOffset(PawnRenderNode node, PawnDrawParms parms,
            ref Vector3 offset, ref Vector3 pivot)
        {
            if (parms.pawn == null || parms.Portrait) return;
            var story = parms.pawn.story;
            if (story == null || story.headType == null) return;
            float s = ScaleForHeadDef(story.headType.defName);
            if (s == 1f) return;
            // Anchor feet cleanly on the ground line as height grows or shrinks.
            offset.z += (s - 1f) * 0.28f;
        }
    }

    // The INH profile art already places the head over the torso. Undo only
    // the forward component added by the vanilla head worker, at the common
    // parent of the face, hair, species features and headgear, and keep
    // large-bodied species' heads proportionally refined over their shoulders.
    public sealed class RimWorld17SpeciesHeadAlignment : PawnRenderSubWorker
    {
        private static float HeadScaleFactor(string defName)
        {
            if (string.IsNullOrEmpty(defName) || !defName.StartsWith("INH_Head_", System.StringComparison.Ordinal))
                return 1f;
            if (defName.StartsWith("INH_Head_Starmound_", System.StringComparison.Ordinal)) return 0.85f;
            if (defName.StartsWith("INH_Head_Forge_", System.StringComparison.Ordinal)) return 0.87f;
            if (defName.StartsWith("INH_Head_Whitecrown_", System.StringComparison.Ordinal)) return 0.94f;
            return 1f;
        }

        public override void TransformScale(PawnRenderNode node, PawnDrawParms parms, ref Vector3 scale)
        {
            if (parms.pawn == null) return;
            var story = parms.pawn.story;
            if (story == null || story.headType == null) return;
            float hs = HeadScaleFactor(story.headType.defName);
            if (hs == 1f) return;
            if (parms.Portrait) hs = 1f + (hs - 1f) * 0.55f;
            scale.x *= hs;
            scale.z *= hs;
        }

        public override void TransformOffset(PawnRenderNode node, PawnDrawParms parms,
            ref Vector3 offset, ref Vector3 pivot)
        {
            if (parms.pawn == null) return;
            var story = parms.pawn.story;
            if (story == null || story.headType == null ||
                !story.headType.defName.StartsWith("INH_Head_", System.StringComparison.Ordinal)) return;

            if (parms.facing.IsHorizontal)
            {
                // BaseHeadOffsetAt includes the direction sign and life-stage scale.
                offset.x -= parms.pawn.Drawer.renderer.BaseHeadOffsetAt(parms.facing).x;
            }

            float hs = HeadScaleFactor(story.headType.defName);
            if (hs < 1f && !parms.Portrait)
            {
                // Tuck slightly smaller head cleanly down onto the broad collar.
                offset.z -= (1f - hs) * 0.22f;
            }
        }
    }

    // A full-body burka is drawn on the clothing layer. In the starting
    // portrait, switching headgear off also disables its usual Head skip
    // flag. Honor the covering only if the garment actually made the queue.
    // This non-graphic child runs after hair and INH ear/leaf attachments.
    public sealed class RimWorld17CoveredHeadWorker : PawnRenderNodeWorker
    {
        public override void AppendDrawRequests(PawnRenderNode node, PawnDrawParms parms,
            List<PawnGraphicDrawRequest> requests)
        {
            if (!parms.Portrait || (parms.flags & PawnRenderFlags.Headgear) != 0 ||
                (parms.flags & PawnRenderFlags.Clothes) == 0 || !(node.parent is PawnRenderNode_Head))
                return;

            for (int i = 0; i < requests.Count; i++)
            {
                var apparel = requests[i].node.apparel;
                if (apparel == null || apparel.def.defName != "Apparel_Burka") continue;
                for (int j = requests.Count - 1; j >= 0; --j)
                {
                    for (PawnRenderNode part = requests[j].node; part != null; part = part.parent)
                    {
                        if (part != node.parent) continue;
                        requests.RemoveAt(j);
                        break;
                    }
                }
                return;
            }
        }
    }

    // Used exclusively by the six full-color INH appearance genes. The game
    // requires a drawable parent to visit its children, including all apparel.
    public sealed class RimWorld17SpeciesBodyWorker : PawnRenderNodeWorker_Fur
    {
        public override void AppendDrawRequests(PawnRenderNode node, PawnDrawParms parms,
            List<PawnGraphicDrawRequest> requests)
        {
            int before = requests.Count;
            base.AppendDrawRequests(node, parms, requests);
            if (requests.Count == before || !(node.parent is PawnRenderNode_Body)) return;
            bool isBaby = parms.pawn != null && parms.pawn.DevelopmentalStage == DevelopmentalStage.Baby;
            // A real replacement was queued. Remove only this pawn's ordinary
            // base skin (and the vanilla monochrome baby swaddle when our custom
            // full-color cultural swaddle is drawn), preserving clothing & overlays.
            for (int i = before - 1; i >= 0; --i)
            {
                PawnRenderNode existing = requests[i].node;
                if (existing == node.parent || (isBaby && existing is PawnRenderNode_Swaddle))
                {
                    requests.RemoveAt(i);
                }
            }
        }
    }

    // Draws dedicated youthful anime faces for Babies (0-2) and Children (3-12)
    // without touching pawn.story.headType or Save Schema v9, seamlessly
    // reverting to the pawn's genetic adult face upon reaching adulthood.
    public sealed class RimWorld17SpeciesChildHeadNode : PawnRenderNode
    {
        public RimWorld17SpeciesChildHeadNode(Pawn pawn, PawnRenderNodeProperties properties, PawnRenderTree tree)
            : base(pawn, properties, tree) { }

        public override Graphic GraphicFor(Pawn pawn)
        {
            if (pawn == null || props == null || string.IsNullOrEmpty(props.texPath)) return null;
            if (pawn.DevelopmentalStage != DevelopmentalStage.Baby &&
                pawn.DevelopmentalStage != DevelopmentalStage.Child) return null;
            string suffix = pawn.DevelopmentalStage == DevelopmentalStage.Baby ? "/Baby" : "/Child";
            Color color = pawn.Drawer.renderer.StatueColor ?? Color.white;
            if (pawn.Drawer.renderer.CurRotDrawMode == RotDrawMode.Rotting)
                color = PawnRenderUtility.GetRottenColor(color);
            return GraphicDatabase.Get<Graphic_Multi>(props.texPath + suffix, ShaderDatabase.Cutout, Vector2.one, color);
        }
    }

    public sealed class RimWorld17SpeciesChildHeadWorker : PawnRenderNodeWorker
    {
        public override bool CanDrawNow(PawnRenderNode node, PawnDrawParms parms)
        {
            if (parms.pawn == null) return false;
            if (parms.pawn.DevelopmentalStage != DevelopmentalStage.Baby &&
                parms.pawn.DevelopmentalStage != DevelopmentalStage.Child) return false;
            return base.CanDrawNow(node, parms);
        }

        public override void AppendDrawRequests(PawnRenderNode node, PawnDrawParms parms,
            List<PawnGraphicDrawRequest> requests)
        {
            if (parms.pawn == null) return;
            if (parms.pawn.DevelopmentalStage != DevelopmentalStage.Baby &&
                parms.pawn.DevelopmentalStage != DevelopmentalStage.Child) return;
            int before = requests.Count;
            base.AppendDrawRequests(node, parms, requests);
            if (requests.Count == before || !(node.parent is PawnRenderNode_Head)) return;
            for (int i = before - 1; i >= 0; --i)
            {
                if (requests[i].node != node.parent) continue;
                requests.RemoveAt(i);
                break;
            }
        }
    }
}
