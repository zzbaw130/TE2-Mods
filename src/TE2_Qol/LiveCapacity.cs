using System;
using System.Collections.Generic;
using UnityEngine;

namespace TE2_Qol
{
    internal static class LiveCapacity
    {
        private static bool Applying;

        internal static T[] SceneObjects<T>() where T : Component
        {
            var result = new List<T>();
            var all = Resources.FindObjectsOfTypeAll<T>();
            for (int i = 0; i < all.Length; i++)
                if (all[i] != null && all[i].gameObject.scene.IsValid()) result.Add(all[i]);
            return result.ToArray();
        }

        internal static bool TryApply(int backpack, int hidden, out string message)
        {
            message = string.Empty;
            if (Applying) { message = "正在应用配置。"; return false; }
            backpack = Mathf.Clamp(Mathf.RoundToInt(backpack / 10f) * 10, 10, 100);
            hidden = Mathf.Clamp(Mathf.RoundToInt(hidden / 6f) * 6, 6, 60);
            Applying = true;
            try
            {
                var backpacks = new List<ItemContainer>();
                var containers = SceneObjects<ItemContainer>();
                for (int i = 0; i < containers.Length; i++)
                {
                    var c = containers[i];
                    if (c.m_ContainerType != ItemContainer.ItemContainerType.Inmate
                        && c.m_ContainerType != ItemContainer.ItemContainerType.Guard) continue;
                    if (c.GetItemCount() > backpack)
                    {
                        message = "现有背包内有 " + c.GetItemCount() + " 件物品，容量不能缩为 " + backpack + "。";
                        return false;
                    }
                    backpacks.Add(c);
                }
                var hiddenContainers = new HashSet<ItemContainer>();
                var players = SceneObjects<Player>();
                for (int i = 0; i < players.Length; i++)
                {
                    var desk = players[i].GetMyDesk();
                    if (desk != null && desk.m_LinkedItemContainer != null) hiddenContainers.Add(desk.m_LinkedItemContainer);
                }
                var desks = SceneObjects<DeskMenu>();
                for (int i = 0; i < desks.Length; i++)
                {
                    var container = HarmonyLib.Traverse.Create(desks[i]).Field("m_HiddenCompContainer").GetValue<ItemContainer>();
                    if (container != null) hiddenContainers.Add(container);
                }
                foreach (var c in hiddenContainers)
                {
                    if (c.GetHiddenItemCount() > hidden)
                    {
                        message = "隐藏隔间内有 " + c.GetHiddenItemCount() + " 件物品，容量不能缩为 " + hidden + "。";
                        return false;
                    }
                }

                bool saveOnSet = Plugin.Cfg.SaveOnConfigSet;
                Plugin.Cfg.SaveOnConfigSet = false;
                try
                {
                    Plugin.BackpackSlots.Value = backpack;
                    Plugin.DeskHiddenSlots.Value = hidden;
                    foreach (var c in backpacks) c.m_MaxSize = backpack;
                    foreach (var c in hiddenContainers) c.m_MaxHiddenSize = hidden;
                    var menus = SceneObjects<PlayerInventoryMenu>();
                    for (int i = 0; i < menus.Length; i++)
                    {
                        if (!menus[i].HasPerformedFirstTimeInitialise()) continue;
                        InventoryPaging.ResetAll(menus[i]);
                        menus[i].RefreshAllSlotsWithCurrentContainer();
                    }
                    var huds = SceneObjects<PlayerInventoryHUD>();
                    for (int i = 0; i < huds.Length; i++) HudPaging.Adjust(huds[i]);
                    for (int i = 0; i < desks.Length; i++)
                    {
                        if (!desks[i].HasPerformedFirstTimeInitialise()) continue;
                        DeskLayout.Apply(desks[i], "live");
                        desks[i].RefreshAllSlotsWithCurrentContainer();
                    }
                    Plugin.Cfg.Save();
                }
                finally { Plugin.Cfg.SaveOnConfigSet = saveOnSet; }
                message = "已应用并保存：背包 " + backpack + " 格，隐藏空间 " + hidden + " 格。";
                Plugin.Log.LogInfo("[live] backpack=" + backpack + " hidden=" + hidden + " applied");
                return true;
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("[live] apply failed: " + e);
                message = "应用失败，请查看日志。";
                return false;
            }
            finally { Applying = false; }
        }
    }
}
