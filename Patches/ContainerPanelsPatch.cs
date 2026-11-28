using EFT;
using HarmonyLib;
using SPT.Reflection.Patching;
using System.Reflection;
using System.Collections;
using EFT.InventoryLogic;
using EFT.UI;
using EFT.UI.DragAndDrop;
using UnityEngine;
using UnityEngine.UI;

namespace Meowcat.MoveMyPockets.Patches
{   
    // All patches must inherit ModulePatch from SPT.Reflection.
    // Enable this patch in Plugin.cs with: new Patches.ExamplePatch().Enable();
    internal class ContainerPanelsPatch : ModulePatch
    {   
        private const float MinSpecialSlotsHeight = 76f;

        protected override MethodBase GetTargetMethod()
        {
            // Target the method you want to patch.
            // This example patches Player.Jump() as a demonstration.
            // return AccessTools.Method(typeof(Player), nameof(Player.Jump));

            // Target ContainersPanel.Show in Assembly-CSharp
            return AccessTools.Method(typeof(ContainersPanel), nameof(ContainersPanel.Show));
        }

        // [PatchPrefix]
        // static bool Prefix()
        // {
        //     // Prefix runs BEFORE the original method.
        //     // Return true  -> original code will still execute.
        //     // Return false -> original code is skipped.

        //     Plugin.LogSource.LogWarning("Player is about to jump!");
        //     return true;
        // }

        [PatchPostfix]
        static void Postfix(ContainersPanel __instance)
        {   
            // Postfix runs AFTER the original method has executed.
            Plugin.LogSource.LogInfo("[Move My Pockets] trying to move all the special things!");
            ApplyLayout(__instance, Plugin.configEnableMod.Value);
        }

        public static void RefreshActivePanels(bool enabled)
        {
            foreach (ContainersPanel panel in Object.FindObjectsOfType<ContainersPanel>(true))
            {
                ApplyLayout(panel, enabled);
            }
        }

        public static void ApplyLayout(ContainersPanel panel, bool enabled)
        {
            if (panel == null) return;

            Transform pocketsSlot = panel.transform.Find("Content/Pockets Slot");
            if (pocketsSlot == null) return;

            RectTransform pocketsRect = pocketsSlot as RectTransform;
            Transform header = pocketsSlot.Find("Header Panel");
            Transform rightColumn = pocketsSlot.Find("PocketsRightVerticalColumn");

            RectTransform directGrid = pocketsSlot.Find("Default Grids Template(Clone)") as RectTransform;
            RectTransform directSpecial = pocketsSlot.Find("Special Slots Panel Template") as RectTransform;

            RectTransform pocketsGridRect = directGrid ?? (rightColumn != null
                ? rightColumn.Find("Default Grids Template(Clone)") as RectTransform
                : null);

            RectTransform specialSlotsRect = directSpecial ?? (rightColumn != null
                ? rightColumn.Find("Special Slots Panel Template") as RectTransform
                : null);

            if (pocketsGridRect == null || specialSlotsRect == null) return;

            if (directGrid != null && rightColumn != null)
            {
                Transform staleGrid = rightColumn.Find("Default Grids Template(Clone)");
                if (staleGrid != null && staleGrid != directGrid)
                {
                    Object.DestroyImmediate(staleGrid.gameObject);
                }
            }

            if (!enabled)
            {
                RestoreVanilla(pocketsSlot, pocketsRect, header, rightColumn, pocketsGridRect, specialSlotsRect);
                return;
            }

            ApplyVertical(pocketsSlot, pocketsRect, header, rightColumn, pocketsGridRect, specialSlotsRect);
        }

        private static void RestoreVanilla(
            Transform pocketsSlot, RectTransform pocketsRect, Transform header,
            Transform rightColumn, RectTransform pocketsGridRect, RectTransform specialSlotsRect)
        {
            if (rightColumn != null)
            {
                if (pocketsGridRect.parent == rightColumn) pocketsGridRect.SetParent(pocketsSlot, false);
                if (specialSlotsRect.parent == rightColumn) specialSlotsRect.SetParent(pocketsSlot, false);
                Object.DestroyImmediate(rightColumn.gameObject);
            }

            int idx = 0;
            if (header != null) header.SetSiblingIndex(idx++);
            pocketsGridRect.SetSiblingIndex(idx++);
            specialSlotsRect.SetSiblingIndex(idx++);

            float restoredGridH = GetMaxChildDimension(pocketsGridRect, true);
            if (pocketsRect != null)
            {
                pocketsRect.sizeDelta = new Vector2(pocketsRect.sizeDelta.x, restoredGridH);
            }

            LayoutElement restoredLayout = pocketsSlot.GetComponent<LayoutElement>();
            if (restoredLayout != null)
            {
                restoredLayout.minHeight = restoredGridH;
                restoredLayout.preferredHeight = restoredGridH;
            }

            RebuildOuterHierarchy(pocketsRect);
        }

        private static void ApplyVertical(
            Transform pocketsSlot, RectTransform pocketsRect, Transform header,
            Transform rightColumn, RectTransform pocketsGridRect, RectTransform specialSlotsRect)
        {
            if (rightColumn == null)
            {
                GameObject colObj = new GameObject("PocketsRightVerticalColumn", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
                colObj.transform.SetParent(pocketsSlot, false);
                rightColumn = colObj.transform;

                VerticalLayoutGroup vGroup = colObj.GetComponent<VerticalLayoutGroup>();
                vGroup.spacing = 0f;
                vGroup.childAlignment = TextAnchor.UpperLeft;
                vGroup.childControlWidth = false;
                vGroup.childControlHeight = false;
                vGroup.childForceExpandWidth = false;
                vGroup.childForceExpandHeight = false;

                ContentSizeFitter fitter = colObj.GetComponent<ContentSizeFitter>();
                fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
                fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            }

            if (header != null) { header.SetSiblingIndex(0); rightColumn.SetSiblingIndex(1); }
            else { rightColumn.SetSiblingIndex(0); }

            LayoutRebuilder.ForceRebuildLayoutImmediate(pocketsGridRect);
            LayoutRebuilder.ForceRebuildLayoutImmediate(specialSlotsRect);

            float actualGridHeight = GetMaxChildDimension(pocketsGridRect, true);
            float actualGridWidth = GetMaxChildDimension(pocketsGridRect, false);
            pocketsGridRect.sizeDelta = new Vector2(actualGridWidth, actualGridHeight);

            float measuredSpecialHeight = Mathf.Max(
                specialSlotsRect.rect.height,
                LayoutUtility.GetPreferredHeight(specialSlotsRect),
                MinSpecialSlotsHeight
            );
            float measuredSpecialWidth = Mathf.Max(
                specialSlotsRect.rect.width,
                LayoutUtility.GetPreferredWidth(specialSlotsRect)
            );
            specialSlotsRect.sizeDelta = new Vector2(measuredSpecialWidth, measuredSpecialHeight);

            float spacingAboveSpecial = Plugin.configSpecialSlotsSpacing.Value;
            Transform spacer = rightColumn.Find("SpecialSlotsTopSpacer");
            if (spacer == null)
            {
                GameObject spacerObj = new GameObject("SpecialSlotsTopSpacer", typeof(RectTransform), typeof(LayoutElement));
                spacerObj.transform.SetParent(rightColumn, false);
                spacer = spacerObj.transform;
            }
            RectTransform spacerRect = spacer as RectTransform;
            if (spacerRect != null) spacerRect.sizeDelta = new Vector2(10f, spacingAboveSpecial);

            LayoutElement spacerLayout = spacer.GetComponent<LayoutElement>();
            spacerLayout.minHeight = spacingAboveSpecial;
            spacerLayout.preferredHeight = spacingAboveSpecial;

            if (pocketsGridRect.parent != rightColumn) pocketsGridRect.SetParent(rightColumn, false);
            if (specialSlotsRect.parent != rightColumn) specialSlotsRect.SetParent(rightColumn, false);

            pocketsGridRect.SetSiblingIndex(0);
            spacer.SetSiblingIndex(1);
            specialSlotsRect.SetSiblingIndex(2);

            LayoutElement specLayout = specialSlotsRect.GetComponent<LayoutElement>();
            if (specLayout == null) specLayout = specialSlotsRect.gameObject.AddComponent<LayoutElement>();
            specLayout.ignoreLayout = false;
            
            float bottomSpacing = Plugin.configSpecialSlotsBottomSpacing.Value;
            float totalHeight = actualGridHeight + spacingAboveSpecial + measuredSpecialHeight + bottomSpacing;

            RectTransform rightColRect = rightColumn as RectTransform;
            if (rightColRect != null)
            {
                rightColRect.sizeDelta = new Vector2(Mathf.Max(actualGridWidth, measuredSpecialWidth), totalHeight);
            }

            if (pocketsRect != null) pocketsRect.sizeDelta = new Vector2(pocketsRect.sizeDelta.x, totalHeight);

            LayoutElement pocketsSlotLayout = pocketsSlot.GetComponent<LayoutElement>();
            if (pocketsSlotLayout == null) pocketsSlotLayout = pocketsSlot.gameObject.AddComponent<LayoutElement>();
            pocketsSlotLayout.minHeight = totalHeight;
            pocketsSlotLayout.preferredHeight = totalHeight;

            RebuildOuterHierarchy(pocketsRect);
        }

        private static float GetMaxChildDimension(RectTransform parentRect, bool height)
        {
            float maxVal = height ? parentRect.rect.height : parentRect.rect.width;
            for (int i = 0; i < parentRect.childCount; i++)
            {
                RectTransform child = parentRect.GetChild(i) as RectTransform;
                if (child != null && child.gameObject.activeSelf)
                {
                    LayoutRebuilder.ForceRebuildLayoutImmediate(child);
                    float val = height ? child.rect.height : child.rect.width;
                    if (val > maxVal) maxVal = val;
                }
            }
            return maxVal;
        }

        private static void RebuildOuterHierarchy(RectTransform pocketsRect)
        {
            if (pocketsRect == null) return;
            RectTransform contentRect = pocketsRect.parent as RectTransform;
            RectTransform scrollRect = contentRect != null ? contentRect.parent as RectTransform : null;

            LayoutRebuilder.ForceRebuildLayoutImmediate(pocketsRect);
            if (contentRect != null) LayoutRebuilder.ForceRebuildLayoutImmediate(contentRect);
            if (scrollRect != null) LayoutRebuilder.ForceRebuildLayoutImmediate(scrollRect);

            Canvas.ForceUpdateCanvases();
        }
    }
}
