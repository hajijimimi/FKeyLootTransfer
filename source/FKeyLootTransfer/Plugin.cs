using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using SPTushonka.Reflection.Patching;
using SPTushonka.Reflection.Il2Cpp;
using Comfort.Common;
using Diz.LanguageExtensions;
using EFT.Communications;
using EFT.InventoryLogic;
using EFT.UI;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using Grid = EFT.InventoryLogic.Grid;

namespace FKeyLootTransfer
{
    [BepInPlugin("local.spt.fkeytransfer", "F键快速转移 / F-Key Quick Transfer", "1.1.3")]
    [BepInDependency("com.sptushonka.core")]
    [BepInProcess("EscapeFromTarkov.exe")]
    public sealed class Plugin : BasePlugin
    {
        internal static ConfigEntry<bool> Enabled;
        internal static ConfigEntry<string> TransferKey;
        internal static ConfigEntry<bool> HoldToRepeat;
        internal static ConfigEntry<float> HoldDelay;
        internal static ConfigEntry<float> RepeatInterval;
        internal static ConfigEntry<bool> OnlyTakeIntoInventory;
        internal static ConfigEntry<bool> AutoEquip;
        internal static ConfigEntry<bool> PlaySound;

        internal static new ManualLogSource Log;

        public override void Load()
        {
            Log = base.Log;

            // The single-language 1.1.3 build used a Chinese section and keys.
            // The bilingual build uses English keys, but migrates those old
            // entries in place so a player's key and switches survive the
            // upgrade. ConfigurationManager shows the text below in both
            // languages, while in-game warnings follow EFT's language.
            const string legacySection = "转移";
            Enabled = BindMigrated(legacySection, "启用", "Transfer", "Enabled", true,
                new ConfigDescription(
                    "打开背包或容器后，用下面的按键把鼠标下的物品快速转移。\n" +
                    "Quick-transfer the item under the cursor with the key below while the inventory or a container is open."));
            TransferKey = BindMigrated(legacySection, "转移按键", "Transfer", "Transfer key", "F",
                new ConfigDescription(
                    "默认 F。填 UnityEngine.KeyCode 的键名，例如 F、H、Mouse4。鼠标放在物品上点一下，效果和 Ctrl+单击相同。\n" +
                    "Default: F. Use a UnityEngine.KeyCode name such as F, H, or Mouse4. Hover an item and press once to mirror Ctrl+Click."));
            HoldToRepeat = BindMigrated(legacySection, "按住连续转移", "Transfer", "Hold to repeat", true,
                new ConfigDescription(
                    "按住超过「长按判定时间」后，才继续转移鼠标下面的普通物品。武器、护甲、背包等装备只响应点按，不会被长按连续换上。\n" +
                    "After holding past the hold threshold, keep transferring ordinary items under the cursor. Weapons, armor, backpacks, and other equipment only respond to a tap, so holding will not repeatedly equip them."));
            HoldDelay = BindMigrated(legacySection, "长按判定时间（秒）", "Transfer", "Hold delay (seconds)", 0.32f,
                new ConfigDescription(
                    "按键需要按住这么久，才算长按并开始连续转移。点按装备时手指还没松开，也不会被算成长按。\n" +
                    "How long the key must be held before hold-to-repeat begins. Tapping equipment does not count as a hold while the key is still down.",
                    new AcceptableValueRange<float>(0.18f, 0.80f)));
            RepeatInterval = BindMigrated(legacySection, "连续转移间隔（秒）", "Transfer", "Repeat interval (seconds)", 0.09f,
                new ConfigDescription(
                    "长按已经生效后，同一件普通物品再次转移的间隔。换到另一件普通物品会立刻转移。\n" +
                    "Once hold-to-repeat is active, the delay before the same ordinary item is transferred again. Moving to another ordinary item transfers it immediately.",
                    new AcceptableValueRange<float>(0.04f, 0.50f)));
            OnlyTakeIntoInventory = BindMigrated(legacySection, "只把战利品拿进自己背包", "Transfer", "Only take loot into inventory", false,
                new ConfigDescription(
                    "打开后，F 只会把容器、尸体里的东西拿进自己的口袋、弹挂或背包，不会把自己的东西转出去。\n" +
                    "When enabled, F only moves items from containers and corpses into your pockets, rig, or backpack. It will not transfer your own items out."));
            AutoEquip = BindMigrated(legacySection, "装备按 F 穿上", "Transfer", "Auto equip on F", true,
                new ConfigDescription(
                    "背包、护甲、头盔、耳机、弹挂、面罩和眼镜按 F 会直接换上，身上原来的那件换下来。武器按 F 会装进空着的武器槽；槽满了只拾取，不替换。\n" +
                    "Backpacks, armor, helmets, headsets, rigs, face covers, and eyewear are equipped immediately on F, replacing the worn item. Weapons go into an empty weapon slot; if it is full, they are only picked up, not swapped."));
            PlaySound = BindMigrated(legacySection, "播放拾取音效", "Transfer", "Play pickup sound", true,
                new ConfigDescription(
                    "转移成功时播放和 Ctrl+单击一样的拾取音效。\n" +
                    "Play the same pickup sound as Ctrl+Click after a successful transfer."));

            new PatchManager(this, true).EnablePatches();
            Log.LogInfo("Loaded. Hover an item and press F to transfer it; hold F to keep taking ordinary items one after another.");
        }

        /// <summary>
        /// Binds a new bilingual configuration entry and migrates the old
        /// Chinese-keyed entry. ConfigFile does not expose file entries until
        /// they are bound, so the legacy key is bound first to read its value.
        /// A non-default legacy value is copied to the new key, and the old
        /// entry is removed. On later launches the old key binds to its
        /// default and no longer overrides the new key.
        /// </summary>
        private ConfigEntry<T> BindMigrated<T>(
            string legacySection,
            string legacyKey,
            string section,
            string key,
            T defaultValue,
            ConfigDescription description)
        {
            ConfigEntry<T> legacyEntry = Config.Bind(
                legacySection,
                legacyKey,
                defaultValue,
                "Legacy single-language setting; automatically moved to the bilingual " + section + " section.");
            ConfigEntry<T> entry = Config.Bind(section, key, defaultValue, description);
            if (!EqualityComparer<T>.Default.Equals(legacyEntry.Value, defaultValue))
            {
                entry.Value = legacyEntry.Value;
            }

            Config.Remove(legacyEntry.Definition);
            return entry;
        }
    }

    public class QuickTransferPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(ItemUiContext), nameof(ItemUiContext.Update));

        // KeycardPouch (6a1f0c0e0a11a00000000001) is locked into a synthetic equipment slot.
        // FKeyLootTransfer must not touch the pouch itself, otherwise the move bypasses that slot
        // and the server copy can be duplicated. Keys inside its pages are still normal items.
        private const string KeycardPouchTemplateId = "6a1f0c0e0a11a00000000001";
        private const string TkfNearbyGridId = "TKF_NearbyLootGrid";

        private static readonly HashSet<EItemViewType> AllowedViews = new HashSet<EItemViewType>
        {
            EItemViewType.Inventory,
            EItemViewType.ScavInventory,
            EItemViewType.InventoryWithoutDiscard,
            EItemViewType.HideoutAreaStash,
            EItemViewType.TransferToHideoutAreaStash,
            EItemViewType.TransferPlayer,
            EItemViewType.TransferTrader,
            EItemViewType.Search,
            EItemViewType.SearchMinimal,
        };

        private static string _lastItemId;
        private static string _consumedItemId;
        private static bool _lastFailed;
        private static float _lastAttemptTime;
        private static float _holdStartTime = -1f;

                [PatchPostfix]
        public static void Postfix(ItemUiContext __instance)
        {
            try
            {
                if (!Plugin.Enabled.Value || __instance == null)
                {
                    return;
                }

                // SPT 5.0 / IL2CPP: ItemUiContext's fields are interop properties;
                // field injection by Harmony name does not work for them.
                ItemController ____itemController = __instance._itemController;
                DragItemContext ____dragItemContext = __instance._dragItemContext;
                if (____itemController == null || ____dragItemContext != null)
                {
                    return;
                }

                KeyCode key = ParseKey(Plugin.TransferKey.Value);
                bool firstPress = Input.GetKeyDown(key);
                if (firstPress)
                {
                    _holdStartTime = Time.unscaledTime;
                }
                else if (!Input.GetKey(key))
                {
                    _holdStartTime = -1f;
                    return;
                }
                else if (!Plugin.HoldToRepeat.Value || _holdStartTime < 0f || Time.unscaledTime - _holdStartTime < Plugin.HoldDelay.Value)
                {
                    return;
                }

                if (IsTyping())
                {
                    return;
                }

                ItemContext context = __instance.CurrentItemContext;
                Item item = context?.Item;
                if (context == null || item == null || !context.Searched || !AllowedViews.Contains(context.ViewType))
                {
                    return;
                }

                // Do not let F quick-transfer/equip the KeycardPouch container itself.
                // Its slot is synthetic and outside the real equipment slot list; moving the
                // pouch through ItemManipulator bypasses that slot and duplicates its contents.
                if (string.Equals(item.StringTemplateId, KeycardPouchTemplateId, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }

                // Items shown in previews and custom panels have no address yet. Item.Parent throws on them, and there
                // is nothing to move either.
                if (item.CurrentAddress == null)
                {
                    return;
                }

                if (Plugin.OnlyTakeIntoInventory.Value && IsInsidePlayerInventory(item, __instance))
                {
                    return;
                }

                // A tap still has the key down for a moment. Equipment must not be processed again during that time,
                // or the piece just swapped into the cell gets equipped immediately.
                if (!firstPress && IsEquipment(item))
                {
                    return;
                }

                // A finished move must not bounce back while F is still held over the same icon.
                if (!firstPress && item.Id == _consumedItemId)
                {
                    return;
                }

                bool sameItem = item.Id == _lastItemId;
                float now = Time.unscaledTime;
                if (!firstPress && sameItem)
                {
                    float wait = _lastFailed ? 0.45f : Plugin.RepeatInterval.Value;
                    if (now < _lastAttemptTime + wait)
                    {
                        return;
                    }
                }

                _lastItemId = item.Id;
                _lastAttemptTime = now;
                string placeBefore = PlaceKey(item);
                bool moved = TrySmartMove(__instance, ____itemController, context, item, firstPress);
                _lastFailed = !moved;
                _consumedItemId = moved && PlaceKey(item) != placeBefore ? item.Id : null;
            }
            catch (Exception exception)
            {
                Plugin.Log.LogError(exception);
            }
        }

        private static KeyCode ParseKey(string name)
        {
            if (!string.IsNullOrWhiteSpace(name) && Enum.TryParse<KeyCode>(name.Trim(), true, out KeyCode key) && key != KeyCode.None)
            {
                return key;
            }

            return KeyCode.F;
        }

        private enum GearResult
        {
            NotHandled,
            Done,
            Blocked,
        }

        private static readonly EquipmentSlot[] PrimaryThenHolster =
        {
            EquipmentSlot.FirstPrimaryWeapon,
            EquipmentSlot.SecondPrimaryWeapon,
            EquipmentSlot.Holster,
        };

        private static readonly EquipmentSlot[] HolsterThenPrimary =
        {
            EquipmentSlot.Holster,
            EquipmentSlot.FirstPrimaryWeapon,
            EquipmentSlot.SecondPrimaryWeapon,
        };

        private static bool TrySmartMove(ItemUiContext ui, ItemController controller, ItemContext context, Item item, bool showWarnings)
        {
            if (!Plugin.AutoEquip.Value || IsTransferTargetScreen(ui))
            {
                return TryTransfer(ui, controller, context, item, showWarnings);
            }

            Inventory inventory = GetInventory(ui);
            InventoryEquipment equipment = inventory?.Equipment;
            if (equipment == null || IsDirectlyEquipped(item, equipment))
            {
                return TryTransfer(ui, controller, context, item, showWarnings);
            }

            if (IsWeaponLike(item))
            {
                return TryEquipEmptyWeaponSlot(ui, controller, item, equipment) || TryTransfer(ui, controller, context, item, showWarnings);
            }

            if (TryGetGearSlot(item, out EquipmentSlot slotName))
            {
                switch (TryReplaceGear(ui, controller, item, inventory, slotName, showWarnings))
                {
                    case GearResult.Done:
                        return true;
                    case GearResult.Blocked:
                        return false;
                    default:
                        return TryTransfer(ui, controller, context, item, showWarnings);
                }
            }

            return TryTransfer(ui, controller, context, item, showWarnings);
        }

        private static bool IsEquipment(Item item)
        {
            return IsWeaponLike(item) || TryGetGearSlot(item, out _);
        }

        private static bool IsWeaponLike(Item item)
        {
            return item is Weapon || item.GetItemComponent<KnifeComponent>() != null;
        }

        private static bool TryGetGearSlot(Item item, out EquipmentSlot slotName)
        {
            switch (item)
            {
                case Armor:
                    slotName = EquipmentSlot.ArmorVest;
                    return true;
                case Vest:
                    slotName = EquipmentSlot.TacticalVest;
                    return true;
                case Backpack:
                    slotName = EquipmentSlot.Backpack;
                    return true;
                case Headwear:
                    slotName = EquipmentSlot.Headwear;
                    return true;
                case FaceCover:
                    slotName = EquipmentSlot.FaceCover;
                    return true;
                case Headphones:
                    slotName = EquipmentSlot.Earpiece;
                    return true;
                case Visors:
                    slotName = EquipmentSlot.Eyewear;
                    return true;
                case ArmBand:
                    slotName = EquipmentSlot.ArmBand;
                    return true;
                default:
                    slotName = default;
                    return false;
            }
        }

        private static bool TryEquipEmptyWeaponSlot(ItemUiContext ui, ItemController controller, Item item, InventoryEquipment equipment)
        {
            EquipmentSlot[] order = item is Pistol || item is Revolver
                ? HolsterThenPrimary
                : item.GetItemComponent<KnifeComponent>() != null && item is not Weapon
                    ? new[] { EquipmentSlot.Scabbard }
                    : PrimaryThenHolster;

            foreach (EquipmentSlot slotName in order)
            {
                Slot slot = equipment.GetSlot(slotName);
                if (slot == null || slot.Deleted || slot.ContainedItem != null || slot.CheckConditions(item).Failed)
                {
                    continue;
                }

                if (Commit(ui, controller, item, ItemManipulator.Move(item, slot.CreateItemAddress(), controller, true)))
                {
                    return true;
                }
            }

            return false;
        }

        private static GearResult TryReplaceGear(ItemUiContext ui, ItemController controller, Item item, Inventory inventory, EquipmentSlot slotName, bool showWarnings)
        {
            InventoryEquipment equipment = inventory.Equipment;
            Slot slot = equipment.GetSlot(slotName);
            if (slot == null || slot.Deleted || slot.ContainedItem == item)
            {
                return GearResult.NotHandled;
            }

            if (slot.ContainedItem == null && slot.CheckConditions(item).Succeeded)
            {
                return Commit(ui, controller, item, ItemManipulator.Move(item, slot.CreateItemAddress(), controller, true))
                    ? GearResult.Done
                    : GearResult.Blocked;
            }

            if (!slot.CheckCompatibility(item))
            {
                return GearResult.NotHandled;
            }

            if (slot.ContainedItem != null && !slot.CanReplace(item))
            {
                Warn(showWarnings, FKeyLocalization.T(
                    "这件装备换不上去。",
                    "This gear cannot be equipped."));
                return GearResult.Blocked;
            }

            if (!MoveConflictsAside(ui, controller, item, inventory, slot))
            {
                Warn(showWarnings, FKeyLocalization.T(
                    "身上有冲突的装备，腾不出位置。",
                    "Conflicting gear is occupying the slot, so there is no room for this item."));
                return GearResult.Blocked;
            }

            if (slot.ContainedItem == null)
            {
                bool equipped = Commit(ui, controller, item, ItemManipulator.Move(item, slot.CreateItemAddress(), controller, true));
                if (!equipped)
                {
                    Warn(showWarnings, FKeyLocalization.T(
                        "这件装备换不上去。",
                        "This gear cannot be equipped."));
                }

                return equipped ? GearResult.Done : GearResult.Blocked;
            }

            Item worn = slot.ContainedItem;
            ItemAddress slotAddress = slot.CreateItemAddress();
            if (item.CurrentAddress != null && Commit(ui, controller, item, ItemManipulator.Swap(item, slotAddress, worn, item.CurrentAddress, controller, true)))
            {
                return GearResult.Done;
            }

            foreach (Grid grid in PlayerStorageGrids(inventory, worn, item))
            {
                GridItemAddress place = grid.FindLocationForItem(worn);
                if (place == null)
                {
                    continue;
                }

                if (Commit(ui, controller, item, ItemManipulator.Swap(item, slotAddress, worn, place, controller, true)))
                {
                    return GearResult.Done;
                }
            }

            Warn(showWarnings, FKeyLocalization.T(
                "没有空位放下身上原来的装备。",
                "No free space is available to store the gear you were wearing."));
            return GearResult.Blocked;
        }

        private static bool MoveConflictsAside(ItemUiContext ui, ItemController controller, Item incoming, Inventory inventory, Slot target)
        {
            foreach (Slot conflict in target.GetConflictingSlot(incoming))
            {
                if (conflict == null || conflict == target)
                {
                    continue;
                }

                Item blocking = conflict.ContainedItem;
                if (blocking == null || blocking == target.ContainedItem)
                {
                    continue;
                }

                bool moved = false;
                foreach (Grid grid in PlayerStorageGrids(inventory, blocking, target.ContainedItem, incoming))
                {
                    GridItemAddress place = grid.FindLocationForItem(blocking);
                    if (place == null)
                    {
                        continue;
                    }

                    if (Commit(ui, controller, blocking, ItemManipulator.Move(blocking, place, controller, true)))
                    {
                        moved = true;
                        break;
                    }
                }

                if (!moved)
                {
                    return false;
                }
            }

            return true;
        }

        private static IEnumerable<Grid> PlayerStorageGrids(Inventory inventory, params Item[] skipRoots)
        {
            EquipmentSlot[] sources =
            {
                EquipmentSlot.Pockets,
                EquipmentSlot.TacticalVest,
                EquipmentSlot.Backpack,
            };

            foreach (EquipmentSlot slotName in sources)
            {
                Item contained = inventory.Equipment.GetSlot(slotName)?.ContainedItem;
                foreach (Grid grid in GridsOf(contained, skipRoots))
                {
                    yield return grid;
                }
            }

            foreach (Grid grid in GridsOf(inventory.Stash, skipRoots))
            {
                yield return grid;
            }
        }

        private static IEnumerable<Grid> GridsOf(Item container, Item[] skipRoots)
        {
            if (container == null || ContainsItem(skipRoots, container) || container is not CompoundItem compound || compound.Grids == null)
            {
                yield break;
            }

            foreach (Grid grid in compound.Grids)
            {
                if (grid != null)
                {
                    yield return grid;
                }
            }
        }

        private static bool ContainsItem(Item[] items, Item candidate)
        {
            if (items == null || candidate == null)
            {
                return false;
            }

            foreach (Item item in items)
            {
                if (item == candidate)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsDirectlyEquipped(Item item, InventoryEquipment equipment)
        {
            return item.CurrentAddress?.Container is Slot slot && slot.ParentItem == equipment;
        }

        private static Inventory GetInventory(ItemUiContext ui)
        {
            InventoryController inventoryController = ui._inventoryController;
            return inventoryController?.Inventory;
        }

        // TKF Nearby Loot shows real world items in a temporary mirrored grid and puts that
        // mirrored stash in ItemUiContext._rightPanelItem. The normal UI quick-find then tries
        // to use the mirror stash as its destination, which makes the move fail. Detect that
        // specific fake grid and send quick-find straight at the player's real equipment.
        private static bool IsTkfNearbyPanel(ItemUiContext ui)
        {
            var rightPanel = ui != null ? ui._rightPanelItem : null;
            if (rightPanel == null)
            {
                return false;
            }

            for (int i = 0; i < rightPanel.Length; i++)
            {
                CompoundItem root = rightPanel[i];
                if (root == null)
                {
                    continue;
                }

                var grids = root.Grids;
                if (grids == null)
                {
                    continue;
                }

                for (int j = 0; j < grids.Length; j++)
                {
                    Grid grid = grids[j];
                    if (grid != null && string.Equals(grid.ID, TkfNearbyGridId, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // Hideout areas (the cultist circle, the mannequin, the generator) show a second container in the left panel
        // and move items into it. Their stash grid still reports the plain Inventory view, so auto-equip would grab
        // the weapon that is being donated, or the reward that is being claimed, instead of moving it.
        private static bool IsTransferTargetScreen(ItemUiContext ui)
        {
            return ui._leftPanelItem != null;
        }

        private static bool Commit<T>(ItemUiContext ui, ItemController controller, Item item, OperationResult<T> operation) where T : IOperationResult
        {
            if (operation.Failed || !controller.CanExecute(operation.Value))
            {
                return false;
            }

            if (operation.Value is IDestroyResult destroyResult && destroyResult.ItemsDestroyRequired)
            {
                NotificationManager.DisplayWarningNotification(FKeyLocalization.T(
                    "没有足够空间，这次转移会丢掉物品，已取消。",
                    "Not enough space: this transfer would discard an item, so it was canceled."), ENotificationDurationType.Default);
                return false;
            }

            controller.RunNetworkTransaction(operation.Value, null);
            ui.Tooltip?.Close();
            if (Plugin.PlaySound.Value)
            {
                Singleton<GUISounds>.Instance?.PlayItemSound(item.ItemSound, EInventorySoundType.pickup, false);
            }

            return true;
        }

        private static void Warn(bool showWarnings, string message)
        {
            if (showWarnings)
            {
                NotificationManager.DisplayWarningNotification(message, ENotificationDurationType.Default);
            }
        }

        private static bool TryTransfer(ItemUiContext ui, ItemController controller, ItemContext context, Item item, bool showWarnings)
        {
            if (IsTkfNearbyPanel(ui))
            {
                return TryTransferFromTkfNearby(ui, controller, item, showWarnings);
            }

            OperationResult operation = ui.QuickFindAppropriatePlace(context, controller, false, showWarnings, true);
            if (operation.Failed || operation.Value == null || !controller.CanExecute(operation.Value))
            {
                return false;
            }

            if (operation.Value is IDestroyResult destroyResult && destroyResult.ItemsDestroyRequired)
            {
                if (showWarnings)
                {
                    NotificationManager.DisplayWarningNotification(FKeyLocalization.T(
                        "没有足够空间，这次转移会丢掉物品，已取消。",
                        "Not enough space: this transfer would discard an item, so it was canceled."), ENotificationDurationType.Default);
                }

                return false;
            }

            controller.RunNetworkTransaction(operation.Value, null);
            ui.Tooltip?.Close();

            if (Plugin.PlaySound.Value)
            {
                Singleton<GUISounds>.Instance?.PlayItemSound(item.ItemSound, EInventorySoundType.pickup, false);
            }

            return true;
        }

        private static bool TryTransferFromTkfNearby(ItemUiContext ui, ItemController fallbackController, Item item, bool showWarnings)
        {
            Inventory inventory = GetInventory(ui);
            InventoryEquipment equipment = inventory?.Equipment;
            ItemController controller = ui._inventoryController ?? fallbackController;
            if (equipment == null || controller == null)
            {
                return false;
            }

            // These are real world items: use the same quick-find path as EFT's normal ground
            // loot pickup, with the real player equipment as the only target list.
            var targets = new CompoundItem[] { equipment }.ToIl2CppList();
            OperationResult<IItemOperationResult> operation = ItemManipulator.QuickFindAppropriatePlace(
                item, controller, targets, ItemManipulator.EMoveItemOrder.PickUp, true);
            if (operation.Failed)
            {
                Plugin.Log.LogWarning("TKF nearby F-transfer failed for " + item.Id + ": "
                    + (operation.Error != null ? operation.Error.ToString() : "unknown reason"));
                Warn(showWarnings, FKeyLocalization.T(
                    "没有空间存放此物品",
                    "There is no room to store this item."));
                return false;
            }

            if (!Commit(ui, controller, item, operation))
            {
                return false;
            }

            Plugin.Log.LogInfo("TKF nearby F-transfer: " + item.StringTemplateId + " (" + item.Id + ")");
            return true;
        }

        private static string PlaceKey(Item item)
        {
            ItemAddress address = item.CurrentAddress;
            if (address?.Container == null)
            {
                return string.Empty;
            }

            if (address is GridItemAddress grid)
            {
                return grid.Container.ID + ":" + grid.LocationInGrid.x + "," + grid.LocationInGrid.y;
            }

            return address.Container.ID;
        }

        private static bool IsInsidePlayerInventory(Item item, ItemUiContext ui)
        {
            InventoryController inventoryController = ui._inventoryController;
            Inventory inventory = inventoryController?.Inventory;
            if (inventory == null)
            {
                return false;
            }

            Item cursor = item;
            for (int i = 0; i < 32 && cursor.CurrentAddress?.Container?.ParentItem is Item parent; i++)
            {
                cursor = parent;
            }

            return cursor == inventory.Equipment || cursor == inventory.Stash;
        }

        private static bool IsTyping()
        {
            EventSystem eventSystem = EventSystem.current;
            GameObject selected = eventSystem?.currentSelectedGameObject;
            if (selected == null)
            {
                return false;
            }

            return selected.GetComponent<TMP_InputField>() != null;
        }
    }
}
