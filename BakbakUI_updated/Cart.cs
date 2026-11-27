using System;
using System.Collections.Generic;
using System.Linq;

namespace BakbakUI
{
    internal sealed class CartLine
    {
        public int ProductId;
        public string Display;
        public decimal Price;
        public int Quantity;
        public int Stock;
        public string Note = "";

        public decimal Total { get { return Price * Quantity; } }
    }

    /// <summary>
    /// The order being built by the cashier. Static so it survives moving between the
    /// Chickens / Others / Orders screens.
    /// </summary>
    internal static class Cart
    {
        private static readonly List<CartLine> _lines = new List<CartLine>();

        public static IList<CartLine> Lines { get { return _lines; } }
        public static event EventHandler Changed;

        public static int Count { get { return _lines.Sum(l => l.Quantity); } }
        public static decimal Total { get { return _lines.Sum(l => l.Total); } }

        private static void Raise()
        {
            EventHandler handler = Changed;
            if (handler != null) handler(null, EventArgs.Empty);
        }

        public static bool TryAdd(int productId, string display, decimal price, int stock, out string message)
        {
            message = null;
            CartLine line = _lines.FirstOrDefault(l => l.ProductId == productId);
            int newQty = (line == null ? 0 : line.Quantity) + 1;

            if (newQty > stock)
            {
                message = stock <= 0
                    ? display + " is out of stock."
                    : "Only " + stock + " left of " + display + ".";
                return false;
            }

            if (line == null)
            {
                line = new CartLine { ProductId = productId, Display = display };
                _lines.Add(line);
            }
            line.Price = price;
            line.Stock = stock;
            line.Quantity = newQty;
            Raise();
            return true;
        }

        /// <summary>+1 / -1 on an existing line. Going to zero removes it.</summary>
        public static bool TryChange(int productId, int delta, out string message)
        {
            message = null;
            CartLine line = _lines.FirstOrDefault(l => l.ProductId == productId);
            if (line == null) return false;

            int newQty = line.Quantity + delta;
            if (newQty <= 0)
            {
                _lines.Remove(line);
            }
            else
            {
                if (delta > 0 && newQty > line.Stock)
                {
                    message = "Only " + line.Stock + " left of " + line.Display + ".";
                    return false;
                }
                line.Quantity = newQty;
            }
            Raise();
            return true;
        }

        public static void SetNote(int productId, string note)
        {
            CartLine line = _lines.FirstOrDefault(l => l.ProductId == productId);
            if (line == null) return;
            line.Note = (note ?? "").Trim();
            Raise();
        }

        public static void Remove(int productId)
        {
            _lines.RemoveAll(l => l.ProductId == productId);
            Raise();
        }

        public static void Clear()
        {
            _lines.Clear();
            Raise();
        }
    }
}
