namespace RealismCommonLib.Server.ItemStats;

// Guesses whether a weapon has a built-in stock (AUG, ASH-12, ...). The game has no flag for it.
public static class IntegralStockRule
{
    private const string PistolClassId = "5447b5cf4bdc2d65278b4567";
    private const string GrenadeLauncherClassId = "5447bedf4bdc2d87278b4568";

    // Pistols are checked by weapClass too: revolver handguns aren't in the Pistol class.
    public static bool IsStocklessClass(string parentId, string? weapClass) =>
        parentId is PistolClassId or GrenadeLauncherClassId ||
        string.Equals(weapClass, "pistol", StringComparison.OrdinalIgnoreCase);

    // slotItems: every item that fits any slot of the given item. givesContact: the item is a stock with shoulder contact.
    public static bool HasIntegralStock<TId>(TId weapon, string parentId, string? weapClass, int width,
        Func<TId, IEnumerable<TId>> slotItems, Func<TId, bool> givesContact) where TId : notnull
    {
        if (IsStocklessClass(parentId, weapClass)) return false;

        // One cell wide without attachments is too short for a stock (MP5K, sawn-off MR-43).
        if (width <= 1) return false;

        return !CanAttachStock(weapon, slotItems, givesContact);
    }

    // Searches the slots of attachments too: many stocks go on a receiver or buffer tube.
    private static bool CanAttachStock<TId>(TId weapon, Func<TId, IEnumerable<TId>> slotItems, Func<TId, bool> givesContact) where TId : notnull
    {
        var seen = new HashSet<TId> { weapon };
        var pending = new Stack<TId>();
        pending.Push(weapon);

        while (pending.TryPop(out TId? current))
        {
            foreach (TId item in slotItems(current))
            {
                if (!seen.Add(item)) continue;
                if (givesContact(item)) return true;
                pending.Push(item);
            }
        }
        return false;
    }
}
