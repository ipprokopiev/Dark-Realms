using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace DarkRealms
{
    internal sealed class InventoryDrag : IDisposable
    {
        private const float DragThreshold = 6f;
        private readonly HeroInventory inventory;
        private readonly VisualElement sheet, board;
        private readonly Button[] gearButtons;
        private readonly int cellSize;
        private readonly Action<ItemRoll> select;
        private readonly Action<EquipmentSlot> selectGear;
        private readonly Action<string> showNote;
        private Image ghost;
        private VisualElement placement;
        private Button source, highlightedSlot;
        private ItemRoll item;
        private Vector2 pressPoint, grabOffset;
        private float cardScale;
        private int pointer = -1;
        private bool dragging;
        public bool IsDragging => dragging;

        public InventoryDrag(HeroInventory inventory, VisualElement sheet, VisualElement board,
            Button[] gearButtons, int cellSize, Action<ItemRoll> select, Action<EquipmentSlot> selectGear, Action<string> showNote)
        {
            this.inventory = inventory;
            this.sheet = sheet;
            this.board = board;
            this.gearButtons = gearButtons;
            this.cellSize = cellSize;
            this.select = select;
            this.selectGear = selectGear;
            this.showNote = showNote;
            sheet.RegisterCallback<PointerDownEvent>(OnPress, TrickleDown.TrickleDown);
            sheet.RegisterCallback<PointerMoveEvent>(OnMove);
            sheet.RegisterCallback<PointerUpEvent>(OnRelease);
            sheet.RegisterCallback<PointerCancelEvent>(OnCancel);
            sheet.RegisterCallback<PointerCaptureOutEvent>(OnCaptureOut);
        }

        private void OnPress(PointerDownEvent evt)
        {
            if (evt.button != 0 || pointer >= 0)
                return;
            var button = evt.target as Button;
            if (button == null)
                return;
            var roll = button.userData as ItemRoll;
            var equippedSlot = GearAt((Vector2)evt.position);
            if (roll == null && equippedSlot is { } slot)
                roll = inventory.Equipped(slot);
            if (roll == null)
                return;

            source = button;
            item = roll;
            pointer = evt.pointerId;
            pressPoint = evt.position;
            Vector2 size = (Vector2)item.Definition.Size * cellSize;
            // Preserve the cell the player grabbed, including when dragging a multi-cell item.
            cardScale = button.layout.width > 0f ? button.worldBound.width / button.layout.width : 1f;
            grabOffset = equippedSlot.HasValue ? size * (.5f * cardScale) :
                pressPoint - button.worldBound.position + Vector2.one * (2f * cardScale);
            sheet.CapturePointer(pointer);
            evt.StopImmediatePropagation();
        }

        private void OnMove(PointerMoveEvent evt)
        {
            if (evt.pointerId != pointer)
                return;
            Vector2 point = evt.position;
            if (!dragging && (point - pressPoint).sqrMagnitude >= DragThreshold * DragThreshold)
                BeginDrag();
            if (dragging)
                UpdatePreview(point);
            evt.StopPropagation();
        }

        private void BeginDrag()
        {
            dragging = true;
            source.AddToClassList("inventory-drag-source");
            ghost = new Image { name = "inventory-drag-ghost", pickingMode = PickingMode.Ignore, scaleMode = ScaleMode.ScaleToFit };
            ghost.AddToClassList("inventory-drag-ghost");
            ghost.style.width = item.Definition.Size.x * cellSize * cardScale;
            ghost.style.height = item.Definition.Size.y * cellSize * cardScale;
            ItemPortraits.Show(ghost, item.Definition, item.Definition.Slot);
            sheet.Add(ghost);
            placement = new VisualElement { pickingMode = PickingMode.Ignore };
            placement.AddToClassList("inventory-placement");
            board.Add(placement);
        }

        private void UpdatePreview(Vector2 point)
        {
            Vector2 topLeft = sheet.WorldToLocal(point - grabOffset);
            ghost.style.left = topLeft.x;
            ghost.style.top = topLeft.y;
            ClearSlotHighlight();
            if (GearAt(point) is { } slot)
            {
                highlightedSlot = gearButtons[(int)slot];
                highlightedSlot.AddToClassList(inventory.CanEquip(item, slot) || inventory.Equipped(slot) == item
                    ? "inventory-drop-valid" : "inventory-drop-invalid");
            }

            bool overBoard = board.worldBound.Contains(point);
            placement.style.display = overBoard ? DisplayStyle.Flex : DisplayStyle.None;
            if (overBoard)
            {
                Vector2Int cell = CellAt(point);
                placement.style.left = cell.x * cellSize;
                placement.style.top = cell.y * cellSize;
                placement.style.width = item.Definition.Size.x * cellSize;
                placement.style.height = item.Definition.Size.y * cellSize;
                placement.EnableInClassList("inventory-drop-valid", inventory.CanPlace(item, cell));
                placement.EnableInClassList("inventory-drop-invalid", !inventory.CanPlace(item, cell));
            }
        }

        private Vector2Int CellAt(Vector2 point)
        {
            Vector2 local = board.WorldToLocal(point - grabOffset);
            return new Vector2Int(Mathf.RoundToInt(local.x / cellSize), Mathf.RoundToInt(local.y / cellSize));
        }

        private EquipmentSlot? GearAt(Vector2 point)
        {
            for (int i = 0; i < gearButtons.Length; i++)
                if (gearButtons[i].worldBound.Contains(point))
                    return (EquipmentSlot)i;
            return null;
        }

        private void OnRelease(PointerUpEvent evt)
        {
            if (evt.pointerId != pointer || evt.button != 0)
                return;
            evt.StopPropagation();
            Vector2 point = evt.position;
            var roll = item;
            var button = source;
            bool wasDrag = dragging;
            bool overBoard = board.worldBound.Contains(point);
            Vector2Int cell = CellAt(point);
            EquipmentSlot? slot = GearAt(point);
            Cancel();

            if (!wasDrag)
            {
                if (!button.worldBound.Contains(point))
                    return;
                if (slot.HasValue)
                    selectGear(slot.Value);
                else
                    select(roll);
                return;
            }

            select(roll);
            if (slot.HasValue)
            {
                if (!HeroInventory.FitsSlot(roll, slot.Value))
                    showNote("This item belongs in a different slot.");
                else if (inventory.Equipped(slot.Value) != roll && !inventory.Equip(roll, slot.Value))
                    showNote("There is no room for the previous item.");
            }
            else if (overBoard && !inventory.Place(roll, cell))
                showNote("This item does not fit here.");
        }

        private void OnCancel(PointerCancelEvent evt)
        {
            if (evt.pointerId == pointer)
                Cancel();
        }

        private void OnCaptureOut(PointerCaptureOutEvent evt)
        {
            if (evt.pointerId == pointer)
                Cancel();
        }

        private void ClearSlotHighlight()
        {
            highlightedSlot?.RemoveFromClassList("inventory-drop-valid");
            highlightedSlot?.RemoveFromClassList("inventory-drop-invalid");
            highlightedSlot = null;
        }

        public void Cancel()
        {
            if (pointer < 0)
                return;
            int captured = pointer;
            pointer = -1;
            source.RemoveFromClassList("inventory-drag-source");
            ghost?.RemoveFromHierarchy();
            placement?.RemoveFromHierarchy();
            ClearSlotHighlight();
            source = null;
            ghost = null;
            placement = null;
            item = null;
            dragging = false;
            if (sheet.HasPointerCapture(captured))
                sheet.ReleasePointer(captured);
        }

        public void Dispose()
        {
            Cancel();
            sheet.UnregisterCallback<PointerDownEvent>(OnPress, TrickleDown.TrickleDown);
            sheet.UnregisterCallback<PointerMoveEvent>(OnMove);
            sheet.UnregisterCallback<PointerUpEvent>(OnRelease);
            sheet.UnregisterCallback<PointerCancelEvent>(OnCancel);
            sheet.UnregisterCallback<PointerCaptureOutEvent>(OnCaptureOut);
        }
    }
}
