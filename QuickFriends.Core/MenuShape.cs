namespace QuickFriends.Core;

// The values behind a game menu: a header, the item names, and then one mark per item if any of them is switched off.
public readonly struct MenuShape(int items, int values, uint submenus)
{
    private const int Header = 8;

    public int Items => items > 0 && values >= Header + items ? items : 0;

    public static int NameAt(int index) => Header + index;

    public int? OffMarkAt(int index) => values >= Header + (items * 2) ? Header + items + index : null;

    public bool OpensSubmenu(int index) => (submenus & (1u << index)) != 0;
}
