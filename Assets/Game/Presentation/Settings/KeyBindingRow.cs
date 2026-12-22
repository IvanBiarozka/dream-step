namespace DreamDuelArena.Presentation
{
    /// <summary>One rebindable key: caption, action and, for the move keys, the part of the WASD composite.</summary>
    public readonly struct KeyBindingRow
    {
        public readonly string Caption;
        public readonly string Action;
        public readonly string Part;

        public KeyBindingRow(string caption, string action, string part)
        {
            Caption = caption;
            Action = action;
            Part = part;
        }
    }
}
