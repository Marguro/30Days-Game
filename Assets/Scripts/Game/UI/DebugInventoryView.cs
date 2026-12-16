using System;
using System.Collections.Generic;
using System.Text;
using ThirtyDays.Core;
using ThirtyDays.Flow;
using TMPro;
using UnityEngine;

namespace ThirtyDays.UI
{
    /// <summary>
    /// What the run owns, listed in the debug panel: stall goods, tomes, storage, shelf and closeness.
    /// It only reads. It sits inside the debug panel, so F1 shows it and release builds remove it with the panel.
    /// </summary>
    public class DebugInventoryView : ScreenView
    {
        [SerializeField] private TMP_Text text;

        protected override bool IsVisible(GameState state) => state == GameState.Playing;

        protected override void Draw()
        {
            GameSession session = game.Session;
            GameConfig config = game.Config;
            RunState run = session.State;
            var list = new StringBuilder();
            list.AppendLine($"💰 เงิน {run.Money}");

            Section(list, "วัตถุดิบ", run.inventory.materials, id => config.FindIngredient(id)?.displayName);
            Section(list, "หมึก", run.inventory.ink, id => config.FindInk(id)?.displayName);

            var tomes = new List<string>();
            foreach (TomeDefinition tome in config.tomes)
            {
                switch (session.Town.StateOf(tome))
                {
                    case TomeState.Owned: tomes.Add($"{tome.displayName} (มีตำรา)"); break;
                    case TomeState.Studying: tomes.Add($"{tome.displayName} (กำลังเรียน)"); break;
                    case TomeState.Learned: tomes.Add($"{tome.displayName} (เรียนแล้ว)"); break;
                }
            }

            Section(list, "ตำราเวท", tomes);
            Section(list, "คลังสินค้า", run.inventory.warehouse, id => config.FindProduct(id)?.displayName);
            Section(list, "ชั้นวาง", run.inventory.shelf, id => config.FindProduct(id)?.displayName);

            var stalls = new List<string>();
            foreach (VendorRelation relation in run.vendors)
            {
                string name = config.FindVendor(relation.vendorId)?.npcName ?? relation.vendorId;
                stalls.Add($"{name}: สนิท {relation.affinity}/{config.maxAffinity} · ซื้อรวม {relation.purchases} ชิ้น");
            }

            Section(list, "แผง", stalls);
            text.text = list.ToString();
        }

        // An item whose asset is gone is shown by its ID, so it can still be found.
        private static void Section(StringBuilder list, string title, List<Stack> stacks, Func<string, string> nameOf)
        {
            var lines = new List<string>();
            foreach (Stack stack in stacks)
                if (stack.count > 0)
                    lines.Add($"{nameOf(stack.id) ?? stack.id} ×{stack.count}");

            Section(list, title, lines);
        }

        private static void Section(StringBuilder list, string title, List<string> lines)
        {
            list.AppendLine().AppendLine($"<color=#E49B1C>{title}</color>");
            if (lines.Count == 0)
                list.AppendLine("-");

            foreach (string line in lines)
                list.AppendLine(line);
        }
    }
}
