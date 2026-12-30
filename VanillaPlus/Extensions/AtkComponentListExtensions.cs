using FFXIVClientStructs.FFXIV.Component.GUI;

namespace VanillaPlus.Extensions;

public static class AtkComponentListExtensions {
    extension(ref AtkComponentList list) {
        public unsafe void ResizeHeight(float sizeAdjustment) {
            for (var index = 0; index < list.NumCategoryRenderers; ++index) {
                var category = list.CategoryItemRendererList[index];
                var renderer = category.AtkComponentListItemRenderer;
                if (renderer is null) continue;

                var rendererHeight = renderer->OwnerNode->AtkResNode.Height;
                if (rendererHeight is 0) continue;

                var targetHeight = renderer->OwnerNode->AtkResNode.Height + sizeAdjustment * 2.0f;

                var requiredCapacity = targetHeight / rendererHeight + 2;
                if (category.NodeCount >= requiredCapacity) continue;

                list.RebuildRendererNodes((uint) requiredCapacity);
            }

            var ownerNode = list.OwnerNode->AtkResNode;

            list.SetSize((ushort)ownerNode.Size.X, (ushort)(ownerNode.Size.Y + sizeAdjustment));
        }
    }
}
