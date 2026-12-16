namespace SmartRent.WinForms;

internal static class FormData
{
    internal static void Choices(this ComboBox box, IEnumerable<LookupItem> source, int? id = null)
    {
        box.Items.Clear();
        foreach (var item in source) box.Items.Add(item);
        if (box.Items.Count != 0)
            box.SelectedIndex = Math.Max(0, box.Items.Cast<LookupItem>().ToList().FindIndex(i => i.Id == id));
    }

    internal static int Key(this ComboBox box) => box.SelectedItem is LookupItem item ? item.Id :
        throw new InvalidOperationException("Vui lòng chọn " + box.AccessibleName + ".");
    internal static int? Optional(this ComboBox box) => box.Key() == 0 ? null : box.Key();

    internal static void Options<T>(this ComboBox box, T selected, Func<T, string> label) where T : struct, Enum =>
        box.Choices(Enum.GetValues<T>().Select(t => new LookupItem(Convert.ToInt32(t), label(t))), Convert.ToInt32(selected));
}
