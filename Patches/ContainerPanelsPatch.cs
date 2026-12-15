using HarmonyLib;
using SPT.Reflection.Patching;
using System.Reflection;
using EFT.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Meowcat.MoveMyPockets.Patches
{
    internal class ContainerPanelsPatch : ModulePatch
    {
        private const float MinSpecialSlotsHeight = 76f;

        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(ContainersPanel), nameof(ContainersPanel.Show));
        }

        [PatchPrefix]
        static void Prefix(ContainersPanel __instance)
        {
            if (__instance == null) return;
            Transform pocketsSlot = __instance.transform.Find("Content/Pockets Slot");
            if (pocketsSlot == null) return;

            Transform rightColumn = pocketsSlot.Find("PocketsRightVerticalColumn");
            if (rightColumn != null)
            {
                Transform dogtagInCol = rightColumn.Find("Dogtag Slot");
                if (dogtagInCol != null)
                {
                    dogtagInCol.SetParent(pocketsSlot, false);
                }
            }

            RectTransform directDogtag = pocketsSlot.Find("Dogtag Slot") as RectTransform;
            if (directDogtag != null)
            {
                LayoutElement addedLayout = directDogtag.GetComponent<LayoutElement>();
                if (addedLayout != null) Object.DestroyImmediate(addedLayout);
                directDogtag.sizeDelta = new Vector2(64f, 64f);
            }
        }

        [PatchPostfix]
        static void Postfix(ContainersPanel __instance)
        {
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
            RectTransform pocketsGridRect = directGrid ?? (rightColumn != null
                ? rightColumn.Find("Default Grids Template(Clone)") as RectTransform
                : null);

            if (pocketsGridRect == null) return;

            if (directGrid != null && rightColumn != null)
            {
                Transform staleGrid = rightColumn.Find("Default Grids Template(Clone)");
                if (staleGrid != null && staleGrid != directGrid)
                {
                    Object.DestroyImmediate(staleGrid.gameObject);
                }
            }

            RectTransform secondarySlotRect = FindSecondarySlot(pocketsSlot, rightColumn);
            if (secondarySlotRect == null)
            {
                if (rightColumn != null)
                {
                    RectTransform existingSecondary = (rightColumn.Find("Special Slots Panel Template") ?? rightColumn.Find("Dogtag Slot")) as RectTransform;
                    if (existingSecondary != null)
                    {
                        RestoreVanilla(pocketsSlot, pocketsRect, header, rightColumn, pocketsGridRect, existingSecondary);
                    }
                }
                return;
            }

            if (secondarySlotRect.name == "Dogtag Slot")
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(pocketsGridRect);
                GetMaxChildDimensions(pocketsGridRect, false, out float measuredGridW, out _);
                float gridWidth = Mathf.Max(measuredGridW, LayoutUtility.GetPreferredWidth(pocketsGridRect));
                if (gridWidth <= 400f)
                {
                    if (rightColumn != null)
                    {
                        RestoreVanilla(pocketsSlot, pocketsRect, header, rightColumn, pocketsGridRect, secondarySlotRect);
                    }
                    return;
                }
            }

            if (!enabled)
            {
                RestoreVanilla(pocketsSlot, pocketsRect, header, rightColumn, pocketsGridRect, secondarySlotRect);
                return;
            }

            ApplyVertical(pocketsSlot, pocketsRect, header, rightColumn, pocketsGridRect, secondarySlotRect);
        }

        private static RectTransform FindSecondarySlot(Transform pocketsSlot, Transform rightColumn)
        {
            RectTransform special = FindActiveSlot(pocketsSlot, rightColumn, "Special Slots Panel Template");
            if (special != null) return special;

            if (Plugin.configFixBotDogtagSlot.Value)
                return FindActiveSlot(pocketsSlot, rightColumn, "Dogtag Slot");

            return null;
        }

        private static RectTransform FindActiveSlot(Transform pocketsSlot, Transform rightColumn, string slotName)
        {
            RectTransform direct = pocketsSlot.Find(slotName) as RectTransform;
            if (direct != null && direct.gameObject.activeSelf)
            {
                if (rightColumn != null)
                {
                    Transform stale = rightColumn.Find(slotName);
                    if (stale != null && stale != direct)
                        Object.DestroyImmediate(stale.gameObject);
                }
                return direct;
            }

            if (rightColumn != null)
            {
                RectTransform inCol = rightColumn.Find(slotName) as RectTransform;
                if (inCol != null && inCol.gameObject.activeSelf)
                    return inCol;
            }

            return null;
        }

        private static void RestoreVanilla(
            Transform pocketsSlot, RectTransform pocketsRect, Transform header,
            Transform rightColumn, RectTransform pocketsGridRect, RectTransform secondarySlotRect)
        {
            if (rightColumn != null)
            {
                if (pocketsGridRect.parent == rightColumn) pocketsGridRect.SetParent(pocketsSlot, false);
                if (secondarySlotRect.parent == rightColumn) secondarySlotRect.SetParent(pocketsSlot, false);
                Object.DestroyImmediate(rightColumn.gameObject);
            }

            if (secondarySlotRect.name == "Dogtag Slot")
            {
                LayoutElement addedLayout = secondarySlotRect.GetComponent<LayoutElement>();
                if (addedLayout != null) Object.DestroyImmediate(addedLayout);
                secondarySlotRect.sizeDelta = new Vector2(64f, 64f);
            }

            int idx = 0;
            if (header != null) header.SetSiblingIndex(idx++);
            pocketsGridRect.SetSiblingIndex(idx++);
            secondarySlotRect.SetSiblingIndex(idx++);

            GetMaxChildDimensions(pocketsGridRect, true, out _, out float restoredGridH);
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
            Transform rightColumn, RectTransform pocketsGridRect, RectTransform secondarySlotRect)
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
            LayoutRebuilder.ForceRebuildLayoutImmediate(secondarySlotRect);

            GetMaxChildDimensions(pocketsGridRect, false, out float actualGridWidth, out float actualGridHeight);
            pocketsGridRect.sizeDelta = new Vector2(actualGridWidth, actualGridHeight);

            bool isSpecialSlots = secondarySlotRect.name == "Special Slots Panel Template";
            float minSecondaryWidth = 0f;
            float minSecondaryHeight = MinSpecialSlotsHeight;
            if (!isSpecialSlots)
            {
                GetMaxChildDimensions(secondarySlotRect, false, out float secW, out float secH);
                minSecondaryWidth = Mathf.Max(64f, secW);
                minSecondaryHeight = Mathf.Max(64f, secH);
            }

            float measuredSecondaryHeight = Mathf.Max(
                secondarySlotRect.rect.height,
                LayoutUtility.GetPreferredHeight(secondarySlotRect),
                minSecondaryHeight
            );
            float measuredSecondaryWidth = Mathf.Max(
                secondarySlotRect.rect.width,
                LayoutUtility.GetPreferredWidth(secondarySlotRect),
                minSecondaryWidth
            );
            secondarySlotRect.sizeDelta = new Vector2(measuredSecondaryWidth, measuredSecondaryHeight);

            float spacingAboveSecondary = isSpecialSlots
                ? Plugin.configSpecialSlotsSpacing.Value
                : Plugin.configDogtagSlotSpacing.Value;

            Transform spacer = rightColumn.Find("SpecialSlotsTopSpacer");
            if (spacer == null)
            {
                GameObject spacerObj = new GameObject("SpecialSlotsTopSpacer", typeof(RectTransform), typeof(LayoutElement));
                spacerObj.transform.SetParent(rightColumn, false);
                spacer = spacerObj.transform;
            }
            RectTransform spacerRect = spacer as RectTransform;
            if (spacerRect != null) spacerRect.sizeDelta = new Vector2(10f, spacingAboveSecondary);

            LayoutElement spacerLayout = spacer.GetComponent<LayoutElement>();
            spacerLayout.minHeight = spacingAboveSecondary;
            spacerLayout.preferredHeight = spacingAboveSecondary;

            if (pocketsGridRect.parent != rightColumn) pocketsGridRect.SetParent(rightColumn, false);
            if (secondarySlotRect.parent != rightColumn) secondarySlotRect.SetParent(rightColumn, false);

            pocketsGridRect.SetSiblingIndex(0);
            spacer.SetSiblingIndex(1);
            secondarySlotRect.SetSiblingIndex(2);

            LayoutElement secLayout = secondarySlotRect.GetComponent<LayoutElement>();
            if (secLayout == null) secLayout = secondarySlotRect.gameObject.AddComponent<LayoutElement>();
            secLayout.ignoreLayout = false;

            float bottomSpacing = Plugin.configSpecialSlotsBottomSpacing.Value;
            float totalHeight = actualGridHeight + spacingAboveSecondary + measuredSecondaryHeight + bottomSpacing;

            RectTransform rightColRect = rightColumn as RectTransform;
            if (rightColRect != null)
            {
                rightColRect.sizeDelta = new Vector2(Mathf.Max(actualGridWidth, measuredSecondaryWidth), totalHeight);
            }

            if (pocketsRect != null) pocketsRect.sizeDelta = new Vector2(pocketsRect.sizeDelta.x, totalHeight);

            LayoutElement pocketsSlotLayout = pocketsSlot.GetComponent<LayoutElement>();
            if (pocketsSlotLayout == null) pocketsSlotLayout = pocketsSlot.gameObject.AddComponent<LayoutElement>();
            pocketsSlotLayout.minHeight = totalHeight;
            pocketsSlotLayout.preferredHeight = totalHeight;

            RebuildOuterHierarchy(pocketsRect);
        }

        private static void GetMaxChildDimensions(RectTransform parentRect, bool rebuildChildren, out float maxW, out float maxH)
        {
            Rect r = parentRect.rect;
            maxW = r.width;
            maxH = r.height;
            for (int i = 0; i < parentRect.childCount; i++)
            {
                RectTransform child = parentRect.GetChild(i) as RectTransform;
                if (child != null && child.gameObject.activeSelf)
                {
                    if (rebuildChildren)
                        LayoutRebuilder.ForceRebuildLayoutImmediate(child);
                    Rect cr = child.rect;
                    if (cr.width > maxW) maxW = cr.width;
                    if (cr.height > maxH) maxH = cr.height;
                }
            }
        }

        private static void RebuildOuterHierarchy(RectTransform pocketsRect)
        {
            if (pocketsRect == null) return;
            RectTransform contentRect = pocketsRect.parent as RectTransform;
            RectTransform scrollRect = contentRect != null ? contentRect.parent as RectTransform : null;

            LayoutRebuilder.ForceRebuildLayoutImmediate(pocketsRect);
            if (contentRect != null) LayoutRebuilder.ForceRebuildLayoutImmediate(contentRect);
            if (scrollRect != null) LayoutRebuilder.ForceRebuildLayoutImmediate(scrollRect);
        }
    }
}
