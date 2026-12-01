using System;
using System.Collections.Generic;
using UnityEngine;

/// Tek bir çark: adı, rengi, kalan ve çıkmış seçenekleri.
[Serializable]
public class WheelSet
{
    public string id;
    public string name;
    public string category;   // varsayılan çarklarda DefaultTopics kategorisi ("" = tüm konular)
    public int colorIndex;
    public bool custom;
    public List<WheelItem> items = new List<WheelItem>();
    public List<WheelItem> removed = new List<WheelItem>();

    public int Total => items.Count + removed.Count;
}

/// Tüm çarklar + kaydet/yükle (PlayerPrefs, JSON).
[Serializable]
public class WheelLibrary
{
    const string Key = "CarkOyunu_Library_v3";
    public List<WheelSet> wheels = new List<WheelSet>();

    public static WheelLibrary Load()
    {
        string json = PlayerPrefs.GetString(Key, "");
        if (!string.IsNullOrEmpty(json))
        {
            try
            {
                var lib = JsonUtility.FromJson<WheelLibrary>(json);
                if (lib != null && lib.wheels != null && lib.wheels.Count > 0)
                {
                    foreach (var w in lib.wheels)
                    {
                        if (w.items == null) w.items = new List<WheelItem>();
                        if (w.removed == null) w.removed = new List<WheelItem>();
                    }
                    return lib;
                }
            }
            catch (Exception e) { Debug.LogWarning("Çark kaydı okunamadı, varsayılan yükleniyor: " + e.Message); }
        }
        return CreateDefault();
    }

    public void Save()
    {
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(this));
        PlayerPrefs.Save();
    }

    public static WheelLibrary CreateDefault()
    {
        var lib = new WheelLibrary();
        var all = new WheelSet { id = "all", name = "Tüm Konular", category = "", colorIndex = 0 };
        all.items.AddRange(DefaultTopics.All);
        lib.wheels.Add(all);

        var cats = new List<string>();
        foreach (var t in DefaultTopics.All)
            if (!cats.Contains(t.category)) cats.Add(t.category);

        for (int i = 0; i < cats.Count; i++)
        {
            var w = new WheelSet { id = "cat_" + i, name = cats[i], category = cats[i], colorIndex = i + 1 };
            w.items.AddRange(DefaultItemsFor(w));
            lib.wheels.Add(w);
        }
        return lib;
    }

    public static List<WheelItem> DefaultItemsFor(WheelSet w)
    {
        var list = new List<WheelItem>();
        if (w.custom) return list;
        foreach (var t in DefaultTopics.All)
            if (string.IsNullOrEmpty(w.category) || t.category == w.category)
                list.Add(t);
        return list;
    }

    public WheelSet AddCustom(string name)
    {
        var w = new WheelSet
        {
            id = "custom_" + DateTime.Now.Ticks,
            name = name,
            category = "Eklenen",
            colorIndex = wheels.Count,
            custom = true
        };
        wheels.Add(w);
        Save();
        return w;
    }
}
