using System;

[Serializable]
public class WheelItem
{
    public string category;
    public string title; // tarihsel olaylarda başlık; diğerlerinde boş
    public string text;

    public WheelItem() { }

    public WheelItem(string category, string title, string text)
    {
        this.category = category;
        this.title = title;
        this.text = text;
    }

    /// Listede gösterilecek kısa metin.
    public string Label => string.IsNullOrEmpty(title) ? text : title;
}
