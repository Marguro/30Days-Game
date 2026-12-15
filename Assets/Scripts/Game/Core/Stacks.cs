using System.Collections.Generic;

namespace ThirtyDays.Core
{
    /// <summary>The few things done to a list of item stacks, in one place.</summary>
    public static class Stacks
    {
        public static int Count(List<Stack> stacks, string id)
        {
            int total = 0;
            foreach (Stack stack in stacks)
                if (stack != null && stack.id == id && stack.count > 0)
                    total += stack.count;

            return total;
        }

        public static int Total(List<Stack> stacks)
        {
            int total = 0;
            foreach (Stack stack in stacks)
                if (stack != null && stack.count > 0)
                    total += stack.count;

            return total;
        }

        public static void Add(List<Stack> stacks, string id, int amount)
        {
            if (amount <= 0)
                return;

            Stack stack = stacks.Find(s => s != null && s.id == id);
            if (stack == null)
                stacks.Add(new Stack { id = id, count = amount });
            else
                stack.count = System.Math.Max(0, stack.count) + amount;
        }

        /// <summary>Takes up to <paramref name="amount"/> and returns how many were taken. Empty stacks are removed.</summary>
        public static int Take(List<Stack> stacks, string id, int amount)
        {
            int taken = System.Math.Min(amount, Count(stacks, id));
            if (taken <= 0)
                return 0;

            Stack stack = stacks.Find(s => s != null && s.id == id && s.count > 0);
            stack.count -= taken;
            if (stack.count <= 0)
                stacks.Remove(stack);

            return taken;
        }
    }
}
