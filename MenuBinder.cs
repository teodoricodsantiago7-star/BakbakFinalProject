using System;
using System.Collections.Generic;
using System.Data;
using System.Windows.Forms;

namespace BakbakUI
{
    /// <summary>
    /// Which control on the menu screens belongs to which product (by ProductCode in the seed data).
    /// The key is the control name without its prefix: "lblPriceOriginalChicken6pcs" and
    /// "btnOriginalChicken6pcs" both become "OriginalChicken6pcs".
    /// </summary>
    internal static class MenuMap
    {
        public static readonly Dictionary<string, string> Codes = Build();

        private static string Code(int n)
        {
            return "PRD-" + n.ToString("000");
        }

        private static Dictionary<string, string> Build()
        {
            var map = new Dictionary<string, string>();

            // Rice meals: PRD-001..018 (2pcs, 3pcs per flavor)
            string[] rice = { "Original", "SoyGarlic", "BakbakSpec", "SmokeyBBQ", "JackDaniels",
                              "GarlicParmesan", "Yangnyeom", "SaltedEgg", "WhiteCheddar" };
            for (int i = 0; i < rice.Length; i++)
            {
                map[rice[i] + "RiceMeal2pcs"] = Code(1 + 2 * i);
                map[rice[i] + "RiceMeal3pcs"] = Code(2 + 2 * i);
            }

            // K-pop bowls: PRD-019..021
            map["OriginalKpopBowls"] = Code(19);
            map["BakbakSpecKpopBowls"] = Code(20);
            map["SoyGarlicKpopBowls"] = Code(21);

            // Chicken: PRD-022..039 (6pcs, 12pcs per flavor)
            string[] chicken = { "Original", "BakbakSpec", "SoyGarlic", "SmokeyBBQ", "JackDaniels",
                                 "WhiteCheddar", "GarlicParmesan", "Yangnyeom", "SaltedEgg" };
            for (int i = 0; i < chicken.Length; i++)
            {
                map[chicken[i] + "Chicken6pcs"] = Code(22 + 2 * i);
                map[chicken[i] + "Chicken12pcs"] = Code(23 + 2 * i);
            }

            // Others
            string[] others =
            {
                "SamyangCarbonara", "SamyangCarbonaraWithChicken",                                   // 40-41
                "BBuringkle", "SourCheese", "OriginalCheeseBalls",                                   // 42-44
                "Sotteok", "SpicyTteokbokki",                                                        // 45-46
                "PlainFries", "TruffleFries", "NoriNoriFries", "SourCheeseFries", "BBCOverloadFries",// 47-51
                "BottledWater", "LiptonSoda", "Sprite", "Coke", "RitenLite", "Coke15L",              // 52-57
                "JinroSoju", "Yakult",                                                               // 58-59
                "RanchSmall", "RanchLarge", "CheeseSmall", "CheeseLarge",                            // 60-63
                "KoreanMayoSmall", "KoreanMayoLarge",                                                // 64-65
                "PlainRice", "KimchiFriedRice", "RadishPickle", "AddSauce", "Kimchi", "KimchiTub"    // 66-71
            };
            for (int i = 0; i < others.Length; i++)
                map[others[i]] = Code(40 + i);

            return map;
        }

        /// <summary>Control name -> menu key, or null when the control is not a menu control.</summary>
        public static string KeyFor(string controlName)
        {
            string key;
            if (controlName.StartsWith("lblPrice")) key = controlName.Substring(8);
            else if (controlName.StartsWith("btnPlusPrice")) key = controlName.Substring(12);
            else if (controlName.StartsWith("btnPlus")) key = controlName.Substring(7);
            else if (controlName.StartsWith("btn")) key = controlName.Substring(3);
            else return null;

            // old spellings that exist in the designers
            key = key.Replace("JaclDaniels", "JackDaniels").Replace("BakbakSpecial", "BakbakSpec");
            return Codes.ContainsKey(key) ? key : null;
        }
    }

    internal sealed class MenuItemState
    {
        public int ProductId;
        public string Display;
        public decimal Price;
        public int Stock;
        public string Status;
        public readonly List<Control> Labels = new List<Control>();
        public readonly List<Control> Buttons = new List<Control>();
    }

    /// <summary>
    /// Connects the price labels and buttons of a form to the Products table.
    /// Admin mode: clicking changes the price. Staff mode: clicking adds the item to the order.
    /// </summary>
    internal static class MenuBinder
    {
        /// <summary>Binds the form and returns a function that re-reads prices and stock.</summary>
        public static Action Bind(Form form, bool adminMode)
        {
            var labels = new Dictionary<string, List<Control>>();
            var buttons = new Dictionary<string, List<Control>>();
            Collect(form, labels, buttons);

            var states = new Dictionary<string, MenuItemState>();   // key -> state
            DataTable products = Repo.MenuProducts();
            var byCode = new Dictionary<string, DataRow>(StringComparer.OrdinalIgnoreCase);
            foreach (DataRow r in products.Rows) byCode[Convert.ToString(r["ProductCode"])] = r;

            foreach (KeyValuePair<string, string> item in MenuMap.Codes)
            {
                List<Control> lbls, btns;
                labels.TryGetValue(item.Key, out lbls);
                buttons.TryGetValue(item.Key, out btns);
                if (lbls == null && btns == null) continue;

                var state = new MenuItemState();
                if (lbls != null) state.Labels.AddRange(lbls);
                if (btns != null) state.Buttons.AddRange(btns);
                states[item.Key] = state;

                DataRow row;
                if (!byCode.TryGetValue(item.Value, out row))
                {
                    // product code is not in the database
                    state.ProductId = 0;
                    state.Display = item.Key;
                    state.Status = "Missing";
                }
                else
                {
                    Apply(state, row);
                }

                ShowState(state, adminMode);

                MenuItemState captured = state;
                EventHandler handler;
                if (adminMode)
                    handler = (s, e) => ChangePrice(form, captured);
                else
                    handler = (s, e) => AddToCart(captured);

                foreach (Control c in state.Labels) { c.Cursor = Cursors.Hand; c.Click += handler; }
                foreach (Control c in state.Buttons) { c.Cursor = Cursors.Hand; c.Click += handler; }
            }

            // re-read from the database (after an order or a price change elsewhere)
            return () =>
            {
                DataTable fresh = Repo.MenuProducts();
                var freshByCode = new Dictionary<string, DataRow>(StringComparer.OrdinalIgnoreCase);
                foreach (DataRow r in fresh.Rows) freshByCode[Convert.ToString(r["ProductCode"])] = r;

                foreach (KeyValuePair<string, MenuItemState> kv in states)
                {
                    DataRow row;
                    if (freshByCode.TryGetValue(MenuMap.Codes[kv.Key], out row))
                    {
                        Apply(kv.Value, row);
                        ShowState(kv.Value, adminMode);
                    }
                }
            };
        }

        private static void Apply(MenuItemState state, DataRow row)
        {
            state.ProductId = Convert.ToInt32(row["ProductID"]);
            state.Price = Convert.ToDecimal(row["UnitPrice"]);
            state.Stock = Convert.ToInt32(row["CurrentStock"]);
            state.Status = Convert.ToString(row["Status"]);

            string display = Ui.ProductName(row["Name"], row["SizeOrVariant"]);
            string cat = Convert.ToString(row["CategoryCode"]);
            if (cat == "CAT-RICE" || cat == "CAT-KPOP" || cat == "CAT-CHK")
                display += " - " + Convert.ToString(row["CategoryName"]);
            state.Display = display;
        }

        private static void ShowState(MenuItemState state, bool adminMode)
        {
            string text;
            bool canOrder = state.ProductId != 0 && state.Status == "Available" && state.Stock > 0;

            if (state.ProductId == 0) text = "N/A";
            else if (adminMode || canOrder) text = Ui.PriceTag(state.Price);
            else text = state.Status == "Discontinued" ? "Unavailable" : "Sold out";

            foreach (Control c in state.Labels) c.Text = text;

            bool enabled = adminMode ? state.ProductId != 0 : canOrder;
            foreach (Control c in state.Buttons) c.Enabled = enabled;
        }

        private static void ChangePrice(Form form, MenuItemState state)
        {
            if (state.ProductId == 0)
            {
                Ui.Warn("This item is not in the Products table yet. Add it under Products first.");
                return;
            }

            try
            {
                decimal? chosen = Dialogs.Price(form, state.Display, state.Price);
                if (!chosen.HasValue || chosen.Value == state.Price) return;

                Repo.UpdatePrice(state.ProductId, chosen.Value);
                state.Price = chosen.Value;
                ShowState(state, true);
            }
            catch (Exception ex)
            {
                Ui.ShowError("Could not update the price.", ex);
            }
        }

        private static void AddToCart(MenuItemState state)
        {
            string message;
            if (!Cart.TryAdd(state.ProductId, state.Display, state.Price, state.Stock, out message))
                Ui.Warn(message);
        }

        private static void Collect(Control parent,
            Dictionary<string, List<Control>> labels, Dictionary<string, List<Control>> buttons)
        {
            foreach (Control c in parent.Controls)
            {
                string key = MenuMap.KeyFor(c.Name ?? "");
                if (key != null)
                {
                    Dictionary<string, List<Control>> target = c.Name.StartsWith("lblPrice") ? labels : buttons;
                    List<Control> list;
                    if (!target.TryGetValue(key, out list))
                    {
                        list = new List<Control>();
                        target[key] = list;
                    }
                    list.Add(c);
                }
                if (c.HasChildren) Collect(c, labels, buttons);
            }
        }
    }
}
